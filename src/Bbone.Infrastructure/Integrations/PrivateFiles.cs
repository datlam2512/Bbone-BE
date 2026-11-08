using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using Bbone.Application;
using Bbone.Domain;
using Microsoft.Extensions.Options;

namespace Bbone.Infrastructure.Integrations;

public sealed class FileStorageOptions { public string Root { get; set; } = ""; }
public sealed class ClamAvOptions
{
    public bool Enabled { get; set; }
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 3310;
}

public sealed class PrivateFileStore(IOptions<FileStorageOptions> options) : IPrivateFileStore
{
    private string Location(string key)
    {
        Guard.Against(!Guid.TryParseExact(key, "N", out _), "INVALID_FILE_KEY", "Mã file không hợp lệ.");
        var root = Path.GetFullPath(options.Value.Root);
        Directory.CreateDirectory(root);
        return Path.Combine(root, key);
    }
    public Task WriteAsync(string key, byte[] bytes, CancellationToken cancellationToken) => File.WriteAllBytesAsync(Location(key), bytes, cancellationToken);
    public Task<byte[]> ReadAsync(string key, CancellationToken cancellationToken) => File.ReadAllBytesAsync(Location(key), cancellationToken);
}

public sealed class ClamAvScanner(IOptions<ClamAvOptions> options) : IFileScanner
{
    public async Task ScanAsync(byte[] bytes, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        Guard.Against(!settings.Enabled, "FILE_SCANNER_NOT_CONFIGURED", "Chưa có dịch vụ quét tệp; không nhận file chưa quét.", 503);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(settings.Host, settings.Port, timeout.Token);
            await using var stream = client.GetStream();
            await stream.WriteAsync(Encoding.ASCII.GetBytes("zINSTREAM\0"), timeout.Token);
            var size = new byte[4];
            for (var offset = 0; offset < bytes.Length; offset += 65536)
            {
                var count = Math.Min(65536, bytes.Length - offset);
                BinaryPrimitives.WriteInt32BigEndian(size, count);
                await stream.WriteAsync(size, timeout.Token);
                await stream.WriteAsync(bytes.AsMemory(offset, count), timeout.Token);
            }
            await stream.WriteAsync(new byte[4], timeout.Token);
            var reply = new byte[4096];
            var used = 0;
            while (used < reply.Length)
            {
                var read = await stream.ReadAsync(reply.AsMemory(used), timeout.Token);
                if (read == 0) break;
                used += read;
                if (reply.AsSpan(0, used).Contains((byte)0)) break;
            }
            var result = Encoding.UTF8.GetString(reply, 0, used).TrimEnd('\0', '\r', '\n');
            Guard.Against(result.Contains("FOUND", StringComparison.Ordinal), "FILE_INFECTED", "Tệp bị từ chối do phát hiện nội dung nguy hiểm.", 422);
            Guard.Against(result != "stream: OK", "FILE_SCAN_FAILED", "Chưa xác nhận tệp sạch.", 503);
        }
        catch (SocketException) { throw new BusinessException("FILE_SCANNER_UNAVAILABLE", "Không kết nối được dịch vụ quét tệp.", 503); }
        catch (IOException) { throw new BusinessException("FILE_SCANNER_UNAVAILABLE", "Dịch vụ quét tệp ngắt kết nối.", 503); }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        { throw new BusinessException("FILE_SCAN_TIMEOUT", "Dịch vụ quét tệp quá thời gian.", 503); }
    }
}
