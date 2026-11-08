using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Bbone.Domain;
using Bbone.Infrastructure.Integrations;
using Microsoft.Extensions.Options;

namespace Bbone.Tests;

public sealed class ClamAvProtocolTests
{
    [Theory]
    [InlineData("stream: OK\0", null)]
    [InlineData("stream: Eicar-Test-Signature FOUND\0", "FILE_INFECTED")]
    [InlineData("INSTREAM size limit exceeded\0", "FILE_SCAN_FAILED")]
    public async Task Scanner_sends_framed_content_and_requires_an_explicit_clean_verdict(string reply, string? expectedError)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        var port = ((IPEndPoint)server.LocalEndpoint).Port;
        var content = Encoding.ASCII.GetBytes("synthetic protocol test");
        var conversation = Task.Run(async () =>
        {
            using var peer = await server.AcceptTcpClientAsync(timeout.Token);
            await using var stream = peer.GetStream();
            var command = new byte[10];
            await stream.ReadExactlyAsync(command, timeout.Token);
            Assert.Equal("zINSTREAM\0", Encoding.ASCII.GetString(command));
            var received = new MemoryStream();
            var size = new byte[4];
            while (true)
            {
                await stream.ReadExactlyAsync(size, timeout.Token);
                var count = BinaryPrimitives.ReadInt32BigEndian(size);
                if (count == 0) break;
                var data = new byte[count];
                await stream.ReadExactlyAsync(data, timeout.Token);
                await received.WriteAsync(data, timeout.Token);
            }
            Assert.Equal(content, received.ToArray());
            await stream.WriteAsync(Encoding.ASCII.GetBytes(reply), timeout.Token);
        }, timeout.Token);
        var scanner = new ClamAvScanner(Options.Create(new ClamAvOptions { Enabled = true, Host = "127.0.0.1", Port = port }));
        if (expectedError == null) await scanner.ScanAsync(content, timeout.Token);
        else Assert.Equal(expectedError, (await Assert.ThrowsAsync<BusinessException>(() => scanner.ScanAsync(content, timeout.Token))).Code);
        await conversation;
    }
}
