namespace Sylvercode.SiteExtractor.UriUtils;

/// <summary>Provides the default query identity policy used by site extraction.</summary>
public static class UriQueryIdentityFilters
{
    /// <summary>Gets the default policy, which removes all query parameters.</summary>
    public static IUriQueryIdentityFilter Default { get; } = new RemoveAllUriQueryIdentityFilter();
}
