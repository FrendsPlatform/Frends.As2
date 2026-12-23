using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Frends.As2.SendMessage.Definitions;
using NUnit.Framework;

namespace Frends.As2.SendMessage.Tests;

// Start the OpenAS2 Docker environment first: docker-compose up -d.
[TestFixture]
public class IntegrationTests
{
    [Test]
    public async Task ShouldSendPlainMessage()
    {
        var result = await As2.SendMessage(
            TestSetup.Input(),
            TestSetup.Connection(),
            TestSetup.Options(),
            CancellationToken.None);
        Assert.That(result.Success, Is.True);
    }

    [Test]
    public async Task ShouldSendPlainTextFileAsText()
    {
        var input = TestSetup.Input();
        input.FileType = FileType.PlainText;

        var result = await As2.SendMessage(input, TestSetup.Connection(), TestSetup.Options(), CancellationToken.None);

        Assert.That(result.Success, Is.True, result.Error?.Message);
        var received = await TestSetup.ReadReceivedFileAsync(result.MessageId);
        Assert.That(received, Is.EqualTo(await File.ReadAllBytesAsync(input.MessageFilePath)));
    }

    [TestCase(false, false)]
    [TestCase(true, true)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    public async Task ShouldSendBinaryFileUnchanged(bool sign, bool encrypt)
    {
        // Every byte value, repeated, so the content is not valid UTF-8 text.
        var bytes = new byte[1024];
        for (var i = 0; i < bytes.Length; i++) bytes[i] = (byte)(i % 256);

        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.bin");
        await File.WriteAllBytesAsync(path, bytes);

        try
        {
            var input = TestSetup.Input();
            input.MessageFilePath = path;
            input.FileType = FileType.Binary;

            var con = TestSetup.Connection();
            con.ContentTypeHeader = "application/octet-stream";
            con.SignMessage = sign;
            con.EncryptMessage = encrypt;

            var result = await As2.SendMessage(input, con, TestSetup.Options(), CancellationToken.None);

            Assert.That(result.Success, Is.True, result.Error?.Message);
            var received = await TestSetup.ReadReceivedFileAsync(result.MessageId);
            Assert.That(received, Is.EqualTo(bytes));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public async Task ShouldSendSignedMessage()
    {
        var con = TestSetup.Connection();
        con.SignMessage = true;

        var result = await As2.SendMessage(TestSetup.Input(), con, TestSetup.Options(), CancellationToken.None);
        Assert.That(result.Success, Is.True, result.Error?.Message);
    }

    [Test]
    public async Task ShouldSendSignedMessageWithoutReceiverCertificate()
    {
        var con = TestSetup.Connection();
        con.SignMessage = true;
        con.ReceiverCertificatePath = null;

        var result = await As2.SendMessage(TestSetup.Input(), con, TestSetup.Options(), CancellationToken.None);

        Assert.That(result.Success, Is.True, result.Error?.Message);
    }

    [Test]
    public async Task ShouldSendEncryptedMessage()
    {
        var con = TestSetup.Connection();
        con.EncryptMessage = true;

        var result = await As2.SendMessage(TestSetup.Input(), con, TestSetup.Options(), CancellationToken.None);
        Assert.That(result.Success, Is.True);
    }

    [Test]
    public async Task ShouldSendSignedAndEncryptedMessage()
    {
        var con = TestSetup.Connection();
        con.SignMessage = true;
        con.EncryptMessage = true;

        var opt = TestSetup.Options();
        opt.MdnMode = MdnMode.Sync;
        opt.ThrowErrorOnFailure = true;

        var result = await As2.SendMessage(TestSetup.Input(), con, opt, CancellationToken.None);
        Assert.That(result.Success, Is.True);
        Assert.That(result.IsMdnPending, Is.False);
    }

    [Test]
    public async Task ShouldSendMessageWithAsyncMdn()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var mdnTask = TestSetup.StartMdnReceiver(cts.Token);

        var opt = TestSetup.Options();
        opt.MdnMode = MdnMode.Async;

        var result = await As2.SendMessage(TestSetup.Input(), TestSetup.Connection(), opt, CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(result.IsMdnPending, Is.True, "Async MDN should be pending");

        var rawMdn = await mdnTask;

        Assert.That(rawMdn, Is.Not.Null.And.Not.Empty, "Async MDN should have been posted");
        Assert.That(rawMdn, Does.Contain("Disposition:"), "MDN should contain Disposition header");
    }

    [Test]
    public async Task ShouldSendSignedMessageWithAsyncMdn()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));

        var mdnTask = TestSetup.StartMdnReceiver(cts.Token);

        var opt = TestSetup.Options();
        opt.MdnMode = MdnMode.Async;

        var con = TestSetup.Connection();
        con.SignMessage = true;

        var result = await As2.SendMessage(TestSetup.Input(), con, opt, CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(result.IsMdnPending, Is.True, "Async MDN should be pending");

        var rawMdn = await mdnTask;

        Assert.That(rawMdn, Is.Not.Null.And.Not.Empty, "Async MDN should have been posted to listener");
        Assert.That(rawMdn, Does.Contain("Disposition:"), "MDN should contain Disposition header");
    }

    [Test]
    public async Task ShouldSendEncryptedMessageWithAsyncMdn()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var mdnTask = TestSetup.StartMdnReceiver(cts.Token);

        var opt = TestSetup.Options();
        opt.MdnMode = MdnMode.Async;

        var con = TestSetup.Connection();
        con.EncryptMessage = true;

        var result = await As2.SendMessage(TestSetup.Input(), con, opt, CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(result.IsMdnPending, Is.True);

        var rawMdn = await mdnTask;

        Assert.That(rawMdn, Is.Not.Null.And.Not.Empty);
        Assert.That(rawMdn, Does.Contain("Disposition:"));
    }

    [Test]
    public async Task ShouldFailWithInvalidEndpointUrl()
    {
        var con = TestSetup.Connection();
        con.As2EndpointUrl = "http://invalid-endpoint:9999";

        var opt = TestSetup.Options();
        opt.ThrowErrorOnFailure = false;

        var result = await As2.SendMessage(TestSetup.Input(), con, opt, CancellationToken.None);

        Assert.That(result.Success, Is.False);
        var expectedMessage = OperatingSystem.IsWindows()
            ? "No such host is known"
            : "System error: Resource temporarily unavailable";
        Assert.That(result.Error.Message, Does.Contain(expectedMessage));
    }

    [Test]
    public async Task ShouldFailWithInvalidCertificatePath()
    {
        var con = TestSetup.Connection();
        con.SenderCertificatePath = "invalid/path/sender.pfx";
        con.SignMessage = true;

        var opt = TestSetup.Options();
        opt.ThrowErrorOnFailure = false;

        var result = await As2.SendMessage(TestSetup.Input(), con, opt, CancellationToken.None);

        Assert.That(result.Success, Is.False);
        var expectedMessage = OperatingSystem.IsWindows()
            ? "Cannot open certificate store: The system cannot find the file specified"
            : "The storeName value was invalid.";
        Assert.That(result.Error.Message, Does.Contain(expectedMessage));
    }

    [Test]
    public async Task ShouldFailWithInvalidMessageFilePath()
    {
        var input = TestSetup.Input();
        input.MessageFilePath = "invalid/path/message.txt";

        var opt = TestSetup.Options();
        opt.ThrowErrorOnFailure = false;

        var result = await As2.SendMessage(input, TestSetup.Connection(), opt, CancellationToken.None);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Error.Message, Does.Contain("Could not find a part of the path"));
    }

    [Test]
    public async Task ShouldFailWhenAsyncMdnUrlIsMissing()
    {
        var opt = TestSetup.Options();
        opt.MdnMode = MdnMode.Async;
        opt.AsyncMdnUrl = null;
        opt.ThrowErrorOnFailure = false;
        var result = await As2.SendMessage(TestSetup.Input(), TestSetup.Connection(), opt, CancellationToken.None);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Error.Message, Does.Contain("AsyncMdnUrl must be provided when MdnMode is set to Async"));
    }

    [Test]
    public async Task ShouldFailWithUntrustedCertificateOverHttpsByDefault()
    {
        var con = TestSetup.HttpsConnection();
        var opt = TestSetup.Options();

        var result = await As2.SendMessage(TestSetup.Input(), con, opt, CancellationToken.None);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Error.Message, Does.Contain("certificate").IgnoreCase);
    }

    [Test]
    public async Task ShouldSendMessageOverHttpsWhenAllowInvalidCertificateIsTrue()
    {
        var con = TestSetup.HttpsConnection();
        var opt = TestSetup.Options();
        opt.AllowInvalidCertificate = true;

        var result = await As2.SendMessage(TestSetup.Input(), con, opt, CancellationToken.None);

        Assert.That(result.Success, Is.True);
    }

    [Test]
    public async Task ShouldSendMessageOverHttpsWhenTrustedCertificateBase64MatchesServerCertificate()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var trustedCertificateBase64 = await TestSetup.GetOpenAs2ServerCertificateBase64Async(cts.Token);

        var con = TestSetup.HttpsConnection();
        var opt = TestSetup.Options();
        opt.TrustedCertificateBase64 = trustedCertificateBase64;

        var result = await As2.SendMessage(TestSetup.Input(), con, opt, CancellationToken.None);

        Assert.That(result.Success, Is.True);
    }

    [Test]
    public async Task ShouldSendMessageOverHttpsWhenTrustedCertificateBase64ContainsPemEncodedServerCertificate()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var trustedCertificateBase64 = await TestSetup.GetOpenAs2ServerCertificatePemBase64Async(cts.Token);

        var con = TestSetup.HttpsConnection();
        var opt = TestSetup.Options();
        opt.TrustedCertificateBase64 = trustedCertificateBase64;

        var result = await As2.SendMessage(TestSetup.Input(), con, opt, CancellationToken.None);

        Assert.That(result.Success, Is.True);
    }

    [Test]
    public async Task ShouldFailWhenTrustedCertificateBase64ContainsDifferentValidCertificate()
    {
        var con = TestSetup.HttpsConnection();
        var opt = TestSetup.Options();
        opt.TrustedCertificateBase64 = TestSetup.GetSenderCertificateBase64();

        var result = await As2.SendMessage(TestSetup.Input(), con, opt, CancellationToken.None);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Error.Message, Does.Contain("certificate").IgnoreCase);
    }

    [Test]
    public async Task ShouldFailWithInvalidTrustedCertificateBase64Format()
    {
        var con = TestSetup.HttpsConnection();
        var opt = TestSetup.Options();
        opt.TrustedCertificateBase64 = "not-a-valid-base64-certificate!!";

        var result = await As2.SendMessage(TestSetup.Input(), con, opt, CancellationToken.None);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Error.Message, Does.Contain("TrustedCertificateBase64 is not a valid base64-encoded string."));
    }
}
