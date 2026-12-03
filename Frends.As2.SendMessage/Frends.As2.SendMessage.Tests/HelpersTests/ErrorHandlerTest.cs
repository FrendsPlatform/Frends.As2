using System;
using System.Threading;
using System.Threading.Tasks;
using Frends.As2.SendMessage.Definitions;
using NUnit.Framework;

namespace Frends.As2.SendMessage.Tests.HelpersTests;

[TestFixture]
internal class ErrorHandlerTest
{
    private const string CustomErrorMessage = "CustomErrorMessage";

    [Test]
    public void ShouldThrowErrorWhenThrowErrorOnFailureIsTrue()
    {
        var ex = Assert.CatchAsync<Exception>(async () =>
            await As2.SendMessage(TestSetup.Input(), TestSetup.Connection(), InvalidOptions(true, null), CancellationToken.None));
        Assert.That(ex, Is.Not.Null);
    }

    [Test]
    public async Task ShouldReturnFailedResultWhenThrowErrorOnFailureIsFalse()
    {
        var result = await As2.SendMessage(TestSetup.Input(), TestSetup.Connection(), InvalidOptions(false, null), CancellationToken.None);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Error.Message, Does.Not.StartWith("\n"));
        Assert.That(result.Error.AdditionalInfo, Is.Not.Null);
    }

    [Test]
    public void ShouldUseCustomErrorMessageOnFailureAndKeepInnerException()
    {
        var ex = Assert.ThrowsAsync<Exception>(async () =>
            await As2.SendMessage(TestSetup.Input(), TestSetup.Connection(), InvalidOptions(true, CustomErrorMessage), CancellationToken.None));
        Assert.That(ex.Message, Does.Contain(CustomErrorMessage));
        Assert.That(ex.InnerException, Is.TypeOf<ArgumentException>());
    }

    private static Options InvalidOptions(bool throwOnFailure, string message)
    {
        var opt = TestSetup.Options();
        opt.MdnMode = MdnMode.Async;
        opt.AsyncMdnUrl = string.Empty;
        opt.ThrowErrorOnFailure = throwOnFailure;
        opt.ErrorMessageOnFailure = message;
        return opt;
    }
}
