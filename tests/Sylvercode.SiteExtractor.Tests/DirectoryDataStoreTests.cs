using Microsoft.Extensions.Options;
using Sylvercode.SiteExtractor.Store;

namespace Sylvercode.SiteExtractor.Tests;

/// <summary>Verifies directory-backed output URIs are rooted absolute for relative configuration values.</summary>
public class DirectoryDataStoreTests
{
    /// <summary>Verifies a relative output directory becomes an absolute file URI.</summary>
    [Fact]
    public void RelativeOutputDirectory_IsConvertedToAbsoluteBaseUri()
    {
        IOptions<SiteExtractorOptions> options = Options.Create(new SiteExtractorOptions
        {
            OutputDirectory = "./relative-output",
        });
        DirectoryDataStore store = new(options);

        Assert.True(store.BaseUri.IsAbsoluteUri);
        Assert.EndsWith("/relative-output/", store.BaseUri.LocalPath);
    }
}
