using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading.Tasks;
using Frends.As2.ValidateAndParsePayload.Definitions;
using nsoftware.async.IPWorksEDI;

namespace Frends.As2.ValidateAndParsePayload.Tests;

public static class TestSetup
{
    public static Options DefaultOptions()
    {
        return new Options
        {
            ThrowErrorOnFailure = false,
            ErrorMessageOnFailure = "Error occurred",
        };
    }

    public static Connection DefaultConnection()
    {
        return new Connection
        {
            RequireSigned = false,
            RequireEncrypted = false,
            OwnCertificatePath = Path.Combine(AppContext.BaseDirectory, "certs", "receiver.pfx"),
            OwnCertificatePassword = "receiver123",
            PartnerCertificatePath = Path.Combine(AppContext.BaseDirectory, "certs", "sender.pem"),
        };
    }

    public static async Task<Input> SpecifiedInput(string testDirName)
    {
        var headersJson = await File.ReadAllTextAsync(TestHeadersFilePath(testDirName));
        var headers = JsonSerializer.Deserialize<Dictionary<string, string>>(headersJson);
        var bodyBytes = await File.ReadAllBytesAsync(TestBodyFilePath(testDirName));

        return new Input
        {
            Headers = headers,
            Body = bodyBytes,
        };
    }

    public static string TestBodyFilePath(string testDirName)
    {
        return Path.Combine(AppContext.BaseDirectory, "testData", testDirName, "body.bin");
    }

    public static string TestHeadersFilePath(string testDirName)
    {
        return Path.Combine(AppContext.BaseDirectory, "testData", testDirName, "headers.json");
    }

    // Builds a real AS2 request by letting AS2Sender post it to a local listener and capturing it.
    public static async Task<Input> CreateInput(byte[] data, string contentType, bool sign, bool encrypt)
    {
        var port = GetFreePort();
        var prefix = $"http://{IPAddress.Loopback}:{port}/";
        using var listener = new HttpListener();
        listener.Prefixes.Add(prefix);
        listener.Start();

        var captured = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            using var ms = new MemoryStream();
            await context.Request.InputStream.CopyToAsync(ms);
            var headers = new Dictionary<string, string>();
            foreach (var key in context.Request.Headers.AllKeys)
                headers[key] = context.Request.Headers[key];

            context.Response.StatusCode = 200;
            context.Response.Close();

            return new Input
            {
                Headers = headers,
                Body = ms.ToArray(),
            };
        });

        using var as2 = NSoftware.Activation.NSoftware.ActivateAs2Sender();
        as2.AS2From = "Sender";
        as2.AS2To = "Receiver";
        as2.URL = prefix;
        as2.MessageId = $"<{Guid.NewGuid()}@localhost>";
        as2.MDNOptions = string.Empty;
        if (!encrypt)
            as2.EncryptionAlgorithm = string.Empty;

        if (sign)
        {
            as2.SigningCert = new Certificate(
                CertStoreTypes.cstAuto,
                Path.Combine(AppContext.BaseDirectory, "certs", "sender.pfx"),
                "sender123",
                "*");
        }

        if (encrypt)
            as2.RecipientCerts.Add(new Certificate(Path.Combine(AppContext.BaseDirectory, "certs", "receiver.pem")));

        as2.EDIData = new EDIData
        {
            EDIType = contentType,
            DataB = data,
        };
        await as2.Post();

        return await captured;
    }

    // Every byte value, repeated, so the content is not valid UTF-8 text.
    public static byte[] BinaryData()
    {
        var bytes = new byte[1024];
        for (var i = 0; i < bytes.Length; i++) bytes[i] = (byte)(i % 256);

        return bytes;
    }

    private static int GetFreePort()
    {
        var tcp = new TcpListener(IPAddress.Loopback, 0);
        tcp.Start();
        var port = ((IPEndPoint)tcp.LocalEndpoint).Port;
        tcp.Stop();

        return port;
    }
}
