using System;
using System.IO;
using System.Net;
using System.Security.Cryptography.Pkcs;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Frends.As2.SendMessage.Definitions;
using NUnit.Framework;

namespace Frends.As2.SendMessage.Tests;

// Uses a local listener that captures the request, so Docker is not required.
[TestFixture]
public class EncryptionAlgorithmTests
{
    private const string Aes128Cbc = "2.16.840.1.101.3.4.1.2";
    private const string Aes192Cbc = "2.16.840.1.101.3.4.1.22";
    private const string Aes256Cbc = "2.16.840.1.101.3.4.1.42";
    private const string TripleDes = "1.2.840.113549.3.7";
    private const string Des = "1.3.14.3.2.7";

    [Test]
    public void DefaultEncryptionAlgorithmShouldBeAesCbc256()
    {
        Assert.That(new Connection().EncryptionAlgorithm, Is.EqualTo(EncryptionAlgorithm.AesCbc256));
    }

    [TestCase(EncryptionAlgorithm.AesCbc256, Aes256Cbc)]
    [TestCase(EncryptionAlgorithm.AesCbc192, Aes192Cbc)]
    [TestCase(EncryptionAlgorithm.AesCbc128, Aes128Cbc)]
    [TestCase(EncryptionAlgorithm.TripleDes, TripleDes)]
    [TestCase(EncryptionAlgorithm.Des, Des)]
    public async Task ShouldEncryptWithSelectedAlgorithm(EncryptionAlgorithm algorithm, string expectedOid)
    {
        var connection = TestSetup.Connection();
        connection.EncryptMessage = true;
        connection.EncryptionAlgorithm = algorithm;

        var oid = await SendAndReadAlgorithmOid(connection);

        Assert.That(oid, Is.EqualTo(expectedOid));
    }

    [Test]
    public async Task ShouldEncryptWithAesCbc256WhenAlgorithmIsNotSet()
    {
        // Same as before the algorithm could be selected: the library default.
        var connection = TestSetup.Connection();
        connection.EncryptMessage = true;

        var oid = await SendAndReadAlgorithmOid(connection);

        Assert.That(oid, Is.EqualTo(Aes256Cbc));
    }

    private static async Task<string> SendAndReadAlgorithmOid(Connection connection)
    {
        var port = FreePort();
        var prefix = $"http://127.0.0.1:{port}/";
        using var listener = new HttpListener();
        listener.Prefixes.Add(prefix);
        listener.Start();

        var captured = CaptureRequest(listener);
        connection.As2EndpointUrl = prefix;

        await As2.SendMessage(TestSetup.Input(), connection, TestSetup.Options(), CancellationToken.None);

        var (body, transferEncoding) = await captured.WaitAsync(TimeSpan.FromSeconds(30));
        if (string.Equals(transferEncoding, "base64", StringComparison.OrdinalIgnoreCase))
            body = Convert.FromBase64String(Encoding.ASCII.GetString(body));

        var cms = new EnvelopedCms();
        cms.Decode(body);

        return cms.ContentEncryptionAlgorithm.Oid.Value;
    }

    private static async Task<(byte[] Body, string TransferEncoding)> CaptureRequest(HttpListener listener)
    {
        var context = await listener.GetContextAsync();

        using var ms = new MemoryStream();
        await context.Request.InputStream.CopyToAsync(ms);

        context.Response.StatusCode = 200;
        context.Response.Close();

        return (ms.ToArray(), context.Request.Headers["Content-Transfer-Encoding"]);
    }

    private static int FreePort()
    {
        var tcp = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        tcp.Start();
        var port = ((IPEndPoint)tcp.LocalEndpoint).Port;
        tcp.Stop();

        return port;
    }
}
