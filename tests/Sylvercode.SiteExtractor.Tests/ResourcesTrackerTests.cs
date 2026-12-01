using Sylvercode.SiteExtractor.Resources;
using Sylvercode.SiteExtractor.Tests.Fakes;
using Sylvercode.SiteExtractor.Tests.Stubs;
using Sylvercode.SiteExtractor.UriUtils;
using Sylvercode.StructDocExtractor.Extraction;
using Sylvercode.StructDocExtractor.Tests.Stubs;

namespace Sylvercode.SiteExtractor.Tests;

/// <summary>Tests for <see cref="ResourcesTracker.AddResource"/> discovery and deduplication.</summary>
public class ResourcesTrackerTests_AddResource
{
    private static ExtractionTask AsTask(UriNode uri)
    {
        ExtractionTask result = new(uri.Uri);
        result.SetResult(new BasicProcessTaskResult(uri));
        return result;
    }

    /// <summary>Verifies that adding a new URI registers it in the resource tracker with the correct pullability.</summary>
    [Fact]
    public void NewUriResult_UriAdded()
    {
        // Arrange
        ResourcesTracker resourcesTracker = new(new FakeResourceProcessoProvider(returnsProcessor: false));
        resourcesTracker.AddResource(new Uri("http://example.com"));
        Uri uri = new("http://other.example.com");

        // Act
        resourcesTracker.AddResource(uri);

        // Assert
        Resource entry = Assert.Contains(uri, resourcesTracker.Resources.AsDictionary());
        Assert.False(entry.State.IsPullable);
    }

    /// <summary>Verifies that adding an already-tracked URI is silently ignored without creating a duplicate entry.</summary>
    [Fact]
    public void ExistingUriResult_UriIgnored()
    {
        // Arrange
        ResourcesTracker resourcesTracker = new(new FakeResourceProcessoProvider(returnsProcessor: true));
        resourcesTracker.AddResource(new Uri("http://example.com"));
        Uri uri = new("http://example.com");

        // Act
        resourcesTracker.AddResource(uri);

        // Assert
        Resource entry = Assert.Contains(uri, resourcesTracker.Resources.AsDictionary());
        Assert.True(entry.State.IsPullable);
    }

    [Fact]
    public void AddResource_QueryVariantsShareFilteredIdentity()
    {
        ResourcesTracker tracker = new(new FakeResourceProcessoProvider(returnsProcessor: true));
        Uri first = new("https://example.com/image.png?token=first");
        Uri second = new("https://example.com/image.png?token=second");

        Assert.True(tracker.AddResource(first));
        Assert.False(tracker.AddResource(second));
        Resource resource = Assert.Single(tracker.Resources);
        Assert.Equal(new Uri("https://example.com/image.png"), resource.IdentityUri);
        Assert.Equal(first, resource.SourceUri);
        Assert.Same(resource, tracker.Resources[second]);
        Assert.True(tracker.Resources.TryGetResourceForUri(
            new Uri("https://example.com/image.png?token=second#detail"), out Resource? found));
        Assert.Same(resource, found);
    }

    [Fact]
    public void AddResource_PreserveAllKeepsQueryVariantsDistinct()
    {
        ResourcesTracker tracker = new(
            new FakeResourceProcessoProvider(
                returnsProcessor: true,
                new PreserveAllUriQueryIdentityFilter()));
        Uri first = new("https://example.com/image.png?token=first");
        Uri second = new("https://example.com/image.png?token=second");

        Assert.True(tracker.AddResource(first));
        Assert.True(tracker.AddResource(second));
        Assert.Equal(2, tracker.Resources.Count);
        Assert.Equal(first, tracker.Resources[first].IdentityUri);
        Assert.Equal(second, tracker.Resources[second].SourceUri);
    }
}
