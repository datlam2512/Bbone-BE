using Bbone.Domain;

namespace Bbone.Application;

public static class PublicMedia
{
    public static string ImageUrl(string? value)
    {
        var url = Guard.Text(value, "URL ảnh", 500, false);
        if (url.Length == 0) return url;
        var local = url.StartsWith("/media/", StringComparison.Ordinal) &&
            url.All(c => char.IsAsciiLetterOrDigit(c) || c is '/' or '-' or '_' or '.') &&
            !url.Split('/').Contains("..");
        var secure = Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
            uri.Scheme == "https" && string.IsNullOrEmpty(uri.UserInfo);
        Guard.Against(!local && !secure, "INVALID_IMAGE_URL", "Ảnh cần URL HTTPS hoặc đường dẫn /media/ hợp lệ.");
        return url;
    }
}
