using AngleSharp.Css.Parser;

namespace WebsiteOfflineDownloader.Tests.Unit;

public sealed class CssParserTests
{
    [Fact]
    public void ParsesStylesheetWithRelativeImage()
    {
        var sheet = new CssParser().ParseStyleSheet(".hero { background-image: url('../img/a.png'); }");
        var rule = Assert.Single(sheet.Rules);
        Assert.Contains("../img/a.png", rule.CssText);
    }
}
