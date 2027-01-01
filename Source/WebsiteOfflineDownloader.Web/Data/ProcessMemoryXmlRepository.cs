using System.Collections.Concurrent;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;

namespace WebsiteOfflineDownloader.Web.Data;

/// <summary>
/// Keeps framework data-protection keys in process memory for the Phase 2 shell.
/// Tokens are intentionally invalidated when the process restarts.
/// </summary>
public sealed class ProcessMemoryXmlRepository : IXmlRepository
{
    private readonly ConcurrentDictionary<string, XElement> _elements = new();

    public IReadOnlyCollection<XElement> GetAllElements()
    {
        return _elements.Values.Select(element => new XElement(element)).ToArray();
    }

    public void StoreElement(XElement element, string? friendlyName)
    {
        var key = string.IsNullOrWhiteSpace(friendlyName) ? Guid.NewGuid().ToString("N") : friendlyName;
        _elements[key] = new XElement(element);
    }
}
