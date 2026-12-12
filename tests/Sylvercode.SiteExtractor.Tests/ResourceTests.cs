using Sylvercode.SiteExtractor.Resources;

namespace Sylvercode.SiteExtractor.Tests;

/// <summary>Tests for <see cref="Resource.TranslateUri"/> producing correct output URIs.</summary>
public class ResourceTests_TranslateUri
{
    /// <summary>Verifies that translating a URI with no fragment changes only the base to the configured output base.</summary>
    [Fact]
    public void NoFragmentUrl_ResultOnlyBaseChange()
    {
        // Given
        Uri sourceUri = new("https://example.com/resource");
        Resource resource = new(sourceUri)
        {
            UriTranslater = ResourceUriTranslater.NewBaseTranslater(new Uri("https://example.com/"), new Uri("https://test.com/"))
        };

        // When
        Uri result = resource.TranslateUri();

        // Then
        Assert.Equal(new Uri("https://test.com/resource"), result);
    }

    /// <summary>Verifies that translating a URI with a fragment changes the base and preserves the fragment.</summary>
    [Fact]
    public void WithFragmentUrl_ResultBaseChangePlusFragment()
    {
        // Given
        Uri sourceUri = new("https://example.com/resource");
        Resource resource = new(sourceUri)
        {
            UriTranslater = ResourceUriTranslater.NewBaseTranslater(new Uri("https://example.com/"), new Uri("https://test.com/"))
        };

        // When
        Uri result = resource.TranslateReference(new Uri("https://example.com/resource#fragment"));

        // Then
        Assert.Equal("https://test.com/resource#fragment", result.AbsoluteUri);
    }

    [Fact]
    public void Identity_PreservesEscapedPathAndOriginalQuery()
    {
        Uri sourceUri = new("https://example.com/report%23a.md?token=a%2Fb#section");
        Resource resource = new(
            sourceUri,
            new Uri("https://example.com/report%23a.md"),
            isPullable: true);

        Assert.Equal("https://example.com/report%23a.md", resource.IdentityUri.AbsoluteUri);
        Assert.Equal("https://example.com/report%23a.md?token=a%2Fb", resource.SourceUri.AbsoluteUri);
    }

    [Fact]
    public void QueryVariantWithFragment_UsesIdentityAndPreservesFragment()
    {
        Resource resource = new(
            new Uri("https://example.com/resource?token=first"),
            new Uri("https://example.com/resource"),
            isPullable: true)
        {
            UriTranslater = ResourceUriTranslater.NewBaseTranslater(
                new Uri("https://example.com/"), new Uri("https://test.com/")),
        };

        Uri result = resource.TranslateReference(
            new Uri("https://example.com/resource?token=second#fragment"));

        Assert.Equal("https://test.com/resource#fragment", result.AbsoluteUri);
    }

    /// <summary>Verifies that translation uses the resource identity rather than an alternative reference URI.</summary>
    [Fact]
    public void ReferenceUri_UsesResourceIdentity()
    {
        // Given
        Uri sourceUri = new("https://example.com/resource");
        Resource resource = new(sourceUri)
        {
            UriTranslater = ResourceUriTranslater.NewBaseTranslater(new Uri("https://example.com/"), new Uri("https://test.com/"))
        };

        // When
        Uri result = resource.TranslateReference(
            new Uri("https://wrong.com/resource#fragment"));

        // Then
        Assert.Equal("https://test.com/resource#fragment", result.AbsoluteUri);
    }
}
