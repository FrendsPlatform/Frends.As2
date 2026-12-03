using Frends.As2.SendMessage.Helpers;
using NUnit.Framework;

namespace Frends.As2.SendMessage.Tests.HelpersTests;

[TestFixture]
internal class MdnStatusParserTests
{
    [TestCase(null)]
    [TestCase("")]
    public void GetDispositionReturnsNullWhenMdnIsMissingOrEmpty(string mdn)
    {
        Assert.That(MdnStatusParser.GetDisposition(mdn), Is.Null);
    }

    [TestCase("Disposition: automatic-action/MDN-sent-automatically; processed", "Disposition: automatic-action/MDN-sent-automatically; processed")]
    [TestCase("Other: header\nDisposition: automatic-action/MDN-sent-automatically; processed", "Disposition: automatic-action/MDN-sent-automatically; processed")]
    [TestCase("Other: header\r\nDisposition: automatic-action/MDN-sent-automatically; processed\r\n", "Disposition: automatic-action/MDN-sent-automatically; processed")]
    public void GetDispositionFindsDispositionWithDifferentLineEndings(string mdn, string expected)
    {
        Assert.That(MdnStatusParser.GetDisposition(mdn), Is.EqualTo(expected));
    }
}
