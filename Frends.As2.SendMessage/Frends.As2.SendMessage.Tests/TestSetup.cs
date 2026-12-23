using System;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Frends.As2.SendMessage.Definitions;

namespace Frends.As2.SendMessage.Tests;

public static class TestSetup
{
    private static readonly string TestFilePath = Path.Combine(AppContext.BaseDirectory, "testData", "mess.txt");

    public static Input Input() => new()
    {
        SenderAs2Id = "Sender",
        ReceiverAs2Id = "Receiver",
        Subject = "Test Connection",
        MessageFilePath = TestFilePath,
    };

    public static Connection Connection() =>
        new()
        {
            As2EndpointUrl = "http://localhost:4080",
            SignMessage = false,
            EncryptMessage = false,
            SenderCertificatePassword = "sender123",
            SenderCertificatePath = Path.Combine(AppContext.BaseDirectory, "certs", "sender.pfx"),
            ReceiverCertificatePath = Path.Combine(AppContext.BaseDirectory, "certs", "receiver.pem"),
            ContentTypeHeader = "text/plain",
            MdnReceiver = "usr@example.com",
        };

    public static Connection HttpsConnection()
    {
        var connection = Connection();
        connection.As2EndpointUrl = "https://localhost:4443";

        return connection;
    }

    public static async Task<string> GetOpenAs2ServerCertificateBase64Async(CancellationToken token)
    {
        using var certificate = await GetOpenAs2ServerCertificateAsync(token);

        return Convert.ToBase64String(certificate.Export(X509ContentType.Cert));
    }

    public static async Task<string> GetOpenAs2ServerCertificatePemBase64Async(CancellationToken token)
    {
        using var certificate = await GetOpenAs2ServerCertificateAsync(token);

        return Convert.ToBase64String(Encoding.UTF8.GetBytes(certificate.ExportCertificatePem()));
    }

    public static string GetSenderCertificateBase64()
    {
        var certificatePath = Path.Combine(AppContext.BaseDirectory, "certs", "sender.pfx");
#if NET9_0_OR_GREATER
        using var certificate = X509CertificateLoader.LoadPkcs12FromFile(certificatePath, "sender123");
#else
        using var certificate = new X509Certificate2(certificatePath, "sender123");
#endif

        return Convert.ToBase64String(certificate.Export(X509ContentType.Cert));
    }

    public static string InboxFilePath(string messageId) => Path.Combine(
        ProjectDirectory(),
        "docker",
        "data",
        "Sender-Receiver",
        "inbox",
        messageId.Trim('<', '>'));

    public static async Task<byte[]> ReadReceivedFileAsync(string messageId)
    {
        var path = InboxFilePath(messageId);

        for (var i = 0; i < 50; i++)
        {
            if (File.Exists(path))
            {
                try
                {
                    return await File.ReadAllBytesAsync(path);
                }
                catch (IOException)
                {
                    // The server may still be writing the file.
                }
            }

            await Task.Delay(200);
        }

        return null;
    }

    public static Options Options() => new()
    {
        ThrowErrorOnFailure = false,
        ErrorMessageOnFailure = null,
        AsyncMdnUrl = "http://host.docker.internal:9090/mdn-receiver/",
    };

    public static async Task<string> StartMdnReceiver(CancellationToken token)
    {
        var listener = new HttpListener();
        listener.Prefixes.Add(OperatingSystem.IsWindows()
            ? "http://+:9090/mdn-receiver/"
            : "http://*:9090/mdn-receiver/");
        listener.Start();

        try
        {
            var context = await GetContextAsync(listener, token);
            if (context == null) return null;

            using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
            var rawMdn = await reader.ReadToEndAsync(token);

            context.Response.StatusCode = 200;
            await context.Response.OutputStream.WriteAsync("OK"u8.ToArray(), token);
            context.Response.Close();

            return rawMdn;
        }
        finally
        {
            listener.Stop();
            listener.Close();
        }
    }

    private static string ProjectDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Frends.As2.SendMessage.Tests.csproj")))
            dir = dir.Parent;

        return dir?.FullName ?? throw new DirectoryNotFoundException("Test project directory not found.");
    }

    private static async Task<X509Certificate2> GetOpenAs2ServerCertificateAsync(CancellationToken token)
    {
        using var client = new TcpClient();
        await client.ConnectAsync("localhost", 4443, token);

        await using var ssl = new SslStream(client.GetStream(), false, (_, _, _, _) => true);
        await ssl.AuthenticateAsClientAsync(
            new SslClientAuthenticationOptions
            {
                TargetHost = "localhost",
            },
            token);

        return new X509Certificate2(ssl.RemoteCertificate);
    }

    private static async Task<HttpListenerContext> GetContextAsync(HttpListener listener, CancellationToken token)
    {
        var contextTask = listener.GetContextAsync();

        var tcs = new TaskCompletionSource<HttpListenerContext>();

        await using (token.Register(() => tcs.TrySetResult(null)))
        {
            var completedTask = await Task.WhenAny(contextTask, tcs.Task);

            if (completedTask == tcs.Task)
            {
                return null;
            }

            try
            {
                return await contextTask;
            }
            catch (ObjectDisposedException)
            {
                return null;
            }
            catch (HttpListenerException ex) when (ex.ErrorCode == 995)
            {
                return null;
            }
        }
    }
}
