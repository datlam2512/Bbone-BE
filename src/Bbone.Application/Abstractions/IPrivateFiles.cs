namespace Bbone.Application;

public interface IFileScanner
{
    Task ScanAsync(byte[] bytes, CancellationToken cancellationToken);
}
public interface IPrivateFileStore
{
    Task WriteAsync(string key, byte[] bytes, CancellationToken cancellationToken);
    Task<byte[]> ReadAsync(string key, CancellationToken cancellationToken);
}
