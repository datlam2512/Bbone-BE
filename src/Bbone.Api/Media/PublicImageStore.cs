using System.Net.Http.Headers;
using System.Net.Http.Json;
using Bbone.Application;
using Bbone.Domain;
using SkiaSharp;

namespace Bbone.Api.Media;

public sealed record UploadedImage(string Url, int Width, int Height, long Size, string ContentType);

/// <summary>Public catalogue pictures only. Decode and re-encode before uploading to Supabase Storage.</summary>
public sealed class PublicImageStore(
    IWebHostEnvironment environment,
    IConfiguration configuration,
    IBboneDb database,
    IHttpClientFactory httpClientFactory,
    IActor actor)
{
    public const long MaximumBytes = 5 * 1024 * 1024;
    private string Root => Path.GetFullPath(configuration["PublicMedia:Root"] ?? Path.Combine(environment.ContentRootPath, ".data", "public-media"));
    private string Bucket => configuration["SupabaseStorage:Bucket"]?.Trim() is { Length: > 0 } bucket ? bucket : "public-media";
    public string ActivePath(Guid id) => Path.Combine(Root, id.ToString("N") + ".webp");
    public string ArchivePath(Guid id) => Path.Combine(Root, "archive", id.ToString("N") + ".webp");
    // Old disk-backed media remains readable after migrating uploads to Supabase.
    public string FilePath(Guid id) => File.Exists(ActivePath(id)) ? ActivePath(id) : ArchivePath(id);
    public IEnumerable<FileInfo> Files(bool archived)
    {
        var path = archived ? Path.Combine(Root, "archive") : Root;
        return Directory.Exists(path) ? new DirectoryInfo(path).EnumerateFiles("*.webp", SearchOption.TopDirectoryOnly) : [];
    }
    public void SetArchived(Guid id, bool archived)
    {
        var from = archived ? ActivePath(id) : ArchivePath(id);
        var to = archived ? ArchivePath(id) : ActivePath(id);
        if (!File.Exists(from)) { Guard.Against(!File.Exists(to), "NOT_FOUND", "Không tìm thấy ảnh.", 404); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        File.Move(from, to);
    }

    public async Task<UploadedImage> SaveAsync(IFormFile file, string kind, CancellationToken cancellationToken)
    {
        Guard.Against(file.Length is < 1 or > MaximumBytes, "INVALID_IMAGE_SIZE", "Ảnh phải có dung lượng từ 1 byte đến 5 MB.");
        var expected = file.ContentType.ToLowerInvariant() switch
        {
            "image/jpeg" => SKEncodedImageFormat.Jpeg,
            "image/png" => SKEncodedImageFormat.Png,
            "image/webp" => SKEncodedImageFormat.Webp,
            _ => (SKEncodedImageFormat?)null
        };
        Guard.Against(expected == null, "INVALID_IMAGE_TYPE", "Chỉ hỗ trợ ảnh JPG, PNG hoặc WebP. Không nhận SVG, GIF hoặc tệp khác.");
        await using var input = new MemoryStream();
        await file.CopyToAsync(input, cancellationToken);
        using var encoded = SKData.CreateCopy(input.ToArray());
        using var codec = SKCodec.Create(encoded);
        Guard.Against(codec == null || codec.EncodedFormat != expected, "INVALID_IMAGE", "Nội dung tệp không phải ảnh đúng định dạng đã chọn.");
        var info = codec!.Info;
        Guard.Against(info.Width < 1 || info.Height < 1 || info.Width > 8192 || info.Height > 8192 || (long)info.Width * info.Height > 20_000_000,
            "IMAGE_DIMENSIONS", "Ảnh tối đa 8192 pixel mỗi chiều và 20 megapixel.");
        Guard.Against(codec.FrameCount > 1, "ANIMATED_IMAGE", "Vui lòng chọn ảnh tĩnh, không dùng ảnh động.");
        using var bitmap = new SKBitmap(new SKImageInfo(info.Width, info.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        Guard.Against(codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success, "INVALID_IMAGE", "Ảnh bị hỏng hoặc chưa tải đầy đủ.");
        var swap = (int)codec.EncodedOrigin >= 5;
        var width = swap ? info.Height : info.Width;
        var height = swap ? info.Width : info.Height;
        var scale = Math.Min(1d, 2560d / Math.Max(width, height));
        var outputWidth = Math.Max(1, (int)Math.Round(width * scale));
        var outputHeight = Math.Max(1, (int)Math.Round(height * scale));
        using var output = new SKBitmap(outputWidth, outputHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
        using (var canvas = new SKCanvas(output))
        {
            canvas.Clear(SKColors.Transparent);
            canvas.Scale((float)scale);
            var w = info.Width; var h = info.Height;
            var matrix = codec.EncodedOrigin switch
            {
                SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
                SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
                SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
                SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
                SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
                SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
                SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
                _ => SKMatrix.Identity
            };
            canvas.Concat(matrix);
            canvas.DrawBitmap(bitmap, 0, 0);
        }
        using var image = SKImage.FromBitmap(output);
        using var result = image.Encode(SKEncodedImageFormat.Webp, 88);
        Guard.Against(result == null, "IMAGE_ENCODING_FAILED", "Không thể xử lý ảnh. Vui lòng thử ảnh khác.");
        cancellationToken.ThrowIfCancellationRequested();

        var id = Guid.NewGuid();
        var objectPath = $"{kind}/{id:N}.webp";
        var bytes = result!.ToArray();
        var (supabaseUrl, apiKey) = SupabaseConfiguration();
        var publicUrl = $"{supabaseUrl}/storage/v1/object/public/{Uri.EscapeDataString(Bucket)}/{EscapePath(objectPath)}";
        await UploadObjectAsync(supabaseUrl, apiKey, objectPath, bytes, cancellationToken);
        var record = new PublicImage
        {
            Id = id,
            Bucket = Bucket,
            ObjectPath = objectPath,
            Url = publicUrl,
            Kind = kind,
            ContentType = "image/webp",
            Width = outputWidth,
            Height = outputHeight,
            Size = bytes.LongLength,
            UploadedBy = actor.UserId
        };
        database.PublicImages.Add(record);
        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await TryDeleteObjectAsync(supabaseUrl, apiKey, objectPath);
            throw;
        }

        return new(publicUrl, outputWidth, outputHeight, bytes.LongLength, "image/webp");
    }

    private (string Url, string ApiKey) SupabaseConfiguration()
    {
        var url = configuration["SupabaseStorage:Url"]?.Trim().TrimEnd('/');
        var apiKey = configuration["SupabaseStorage:SecretKey"]?.Trim();
        if (string.IsNullOrWhiteSpace(apiKey)) apiKey = configuration["SupabaseStorage:ServiceRoleKey"]?.Trim();
        Guard.Against(string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var parsed) || parsed.Scheme != Uri.UriSchemeHttps,
            "IMAGE_STORAGE_NOT_CONFIGURED", "Chưa cấu hình HTTPS URL của Supabase Storage.", 503);
        Guard.Against(string.IsNullOrWhiteSpace(apiKey), "IMAGE_STORAGE_NOT_CONFIGURED", "Chưa cấu hình khóa bí mật của Supabase Storage.", 503);
        return (url!, apiKey!);
    }

    private async Task UploadObjectAsync(string baseUrl, string apiKey, string objectPath, byte[] bytes, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, ObjectEndpoint(baseUrl, objectPath));
        AddStorageAuthentication(request, apiKey);
        request.Content = new ByteArrayContent(bytes);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("image/webp");
        using var response = await httpClientFactory.CreateClient().SendAsync(request, cancellationToken);
        Guard.Against(!response.IsSuccessStatusCode, "IMAGE_STORAGE_FAILED", $"Supabase Storage trả HTTP {(int)response.StatusCode}. Kiểm tra bucket và khóa Storage.", 502);
    }

    private async Task TryDeleteObjectAsync(string baseUrl, string apiKey, string objectPath)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Delete, $"{baseUrl}/storage/v1/object/{Uri.EscapeDataString(Bucket)}");
            AddStorageAuthentication(request, apiKey);
            request.Content = JsonContent.Create(new { prefixes = new[] { objectPath } });
            using var response = await httpClientFactory.CreateClient().SendAsync(request, CancellationToken.None);
        }
        catch (HttpRequestException)
        {
            // The database failure remains primary; a remote orphan can be cleaned up from the bucket.
        }
    }

    private string ObjectEndpoint(string baseUrl, string objectPath) =>
        $"{baseUrl}/storage/v1/object/{Uri.EscapeDataString(Bucket)}/{EscapePath(objectPath)}";

    private static string EscapePath(string path) => string.Join("/", path.Split('/').Select(Uri.EscapeDataString));

    private static void AddStorageAuthentication(HttpRequestMessage request, string apiKey)
    {
        request.Headers.Add("apikey", apiKey);
        // New sb_secret_* API keys are not JWTs and must not be sent as Bearer tokens.
        if (!apiKey.StartsWith("sb_secret_", StringComparison.Ordinal))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    }
}
