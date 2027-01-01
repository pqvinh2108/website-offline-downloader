using HtmlAgilityPack;
using WebsiteOfflineDownloader.Core;

namespace WebsiteOfflineDownloader.Tests.Services;

public sealed class DependencySmokeTests
{
    [Fact]
    public void CoreAssemblyDoesNotReferenceMvc()
    {
        var references = typeof(CoreAssemblyMarker).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(
            references,
            reference => reference.Name?.StartsWith("Microsoft.AspNetCore.Mvc", StringComparison.Ordinal) == true);
    }

    [Fact]
    public void HtmlAgilityPackCanParseAnInternalAnchor()
    {
        var document = new HtmlDocument();
        document.LoadHtml("<html><body><a href=\"/about\">About</a></body></html>");

        var anchor = document.DocumentNode.SelectSingleNode("//a");

        Assert.NotNull(anchor);
        Assert.Equal("/about", anchor.GetAttributeValue("href", string.Empty));
    }
}
