
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Sylvercode.SiteExtractor.Observation;
using Sylvercode.SiteExtractor.Resources;
using Sylvercode.SiteExtractor.Resources.Processors;
using Sylvercode.SiteExtractor.Sources;
using Sylvercode.SiteExtractor.Store;
using Sylvercode.SiteExtractor.UriUtils;

namespace Sylvercode.SiteExtractor.Tests;

/// <summary>Tests for <see cref="ResourceCopier.Download"/> copying bytes to the data store.</summary>
public class ResourceCopierTests_Download
{
    /// <summary>Creates a default DI host configured with an in-memory source, memory data store, and <see cref="ResourceCopier"/>.</summary>
    /// <param name="isOutputPathAbsolute">When <see langword="true"/>, the output path is treated as an absolute path segment.</param>
    /// <param name="useHelper">Whether to register the copier through the image processor helper.</param>
    /// <param name="preserveQuery">Whether to register a filter that preserves query parameters.</param>
    /// <returns>A built <see cref="IHost"/> ready for test use.</returns>
    public static IHost GetDefaultHost(
        bool isOutputPathAbsolute,
        bool useHelper = false,
        bool preserveQuery = false)
    {
        IHostBuilder builder = Host.CreateDefaultBuilder();

        builder.ConfigureServices(services =>
        {
            services.AddOptions<SiteExtractorOptions>().Configure((options) =>
            {
                options.SourceAuthority = "memory://example.com";
                options.SourceBasePath = "input";
                options.OutputDirectory = "memory://output";
            });

            services.AddOptions<MemorySiteSource<byte[]>.Options>().Configure<IOptions<SiteExtractorOptions>>(
                (option, siteOptions) => option.BaseUri = siteOptions.Value.GetSourceBaseUri());
            services.AddMemorySiteSource<byte[]>();

            services.AddMemoryDataStore();
            if (preserveQuery)
                services.AddSingleton<IUriQueryIdentityFilter, PreserveAllUriQueryIdentityFilter>();

            services.AddOptions<ResourceCopierOptions>().Configure((options) =>
            {
                options.IsOutputPathAbsolute = isOutputPathAbsolute;
                options.OutputPath = "store";
            });

            if (useHelper)
                services.AddImageCopierProcessor();
            else
                services.AddSingleton<ResourceCopier>();
        });

        return builder.Build();
    }

    /// <summary>Verifies that an existing resource is copied to the absolute output path in the data store.</summary>
    [Fact]
    public void ExistingToAbsolutePath_Copied()
    {
        // Given
        IHost host = GetDefaultHost(isOutputPathAbsolute: true);
        var source = host.Services.GetRequiredService<MemorySiteSource<byte[]>>();

        Uri sourceUri = new("memory://example.com/input/dir/data1.bin");
        byte[] data = [1, 2, 3];
        source.Add(sourceUri, data);

        var copier = host.Services.GetRequiredService<ResourceCopier>();

        // When
        copier.Download(sourceUri);

        // Then
        var dataStore = host.Services.GetRequiredService<MemoryDataStore>();
        MemoryStream result = Assert.Contains(new Uri("memory://output/store/data1.bin"), dataStore);
        Assert.Equal(data, result.ToArray());
    }

    /// <summary>Verifies that an existing resource is copied to the relative output path in the data store.</summary>
    [Fact]
    public void ExistingToRelativePath_Copied()
    {
        // Given
        IHost host = GetDefaultHost(isOutputPathAbsolute: false);
        var source = host.Services.GetRequiredService<MemorySiteSource<byte[]>>();

        Uri sourceUri = new("memory://example.com/input/dir/data1.bin");
        byte[] data = [1, 2, 3];
        source.Add(sourceUri, data);

        var copier = host.Services.GetRequiredService<ResourceCopier>();

        // When
        copier.Download(sourceUri);

        // Then
        var dataStore = host.Services.GetRequiredService<MemoryDataStore>();
        MemoryStream result = Assert.Contains(new Uri("memory://output/dir/store/data1.bin"), dataStore);
        Assert.Equal([1, 2, 3], result.ToArray());
    }

    [Theory]
    [InlineData(false, false, "dir/store/logo.png")]
    [InlineData(true, false, "dir/store/logo.png")]
    [InlineData(false, true, "dir/logo.png")]
    [InlineData(true, true, "dir/logo.png")]
    public void StandaloneCopier_UsesConfiguredOrDefaultQueryFilter(
        bool useHelper,
        bool preserveQuery,
        string expectedPath)
    {
        using IHost host = GetDefaultHost(
            isOutputPathAbsolute: false,
            useHelper: useHelper,
            preserveQuery: preserveQuery);
        Uri sourceUri = new("memory://example.com/input/dir/logo.png?token=a/b");
        host.Services.GetRequiredService<MemorySiteSource<byte[]>>().Add(sourceUri, [1, 2, 3]);

        host.Services.GetRequiredService<ResourceCopier>().Download(sourceUri);

        MemoryDataStore store = host.Services.GetRequiredService<MemoryDataStore>();
        MemoryStream copied = Assert.Contains(new Uri(store.BaseUri, expectedPath), store);
        Assert.Equal(new byte[] { 1, 2, 3 }, copied.ToArray());
    }

    /// <summary>Verifies that attempting to download a non-existent resource throws an <see cref="InvalidOperationException"/>.</summary>
    [Fact]
    public void NotExisting_Throws()
    {
        // Given
        IHost host = GetDefaultHost(isOutputPathAbsolute: true);
        var copier = host.Services.GetRequiredService<ResourceCopier>();

        // When
        void act() => copier.Download(new Uri("memory://example.com/input/dir/data1.bin"));

        // Then
        Assert.Throws<InvalidOperationException>(act);
    }
}

/// <summary>Tests for <see cref="ResourceCopier.Process"/> returning a finished result after a successful download.</summary>
public class ResourceCopierTests_Process
{
    [Theory]
    [InlineData(false, "dir/store/logo.png")]
    [InlineData(true, "dir/logo.png")]
    public void Process_StandaloneTranslatorMatchesCopiedDestination(bool preserveQuery, string expectedPath)
    {
        using IHost host = ResourceCopierTests_Download.GetDefaultHost(
            isOutputPathAbsolute: false, preserveQuery: preserveQuery);
        Uri sourceUri = new("memory://example.com/input/dir/logo.png?token=a/b");
        host.Services.GetRequiredService<MemorySiteSource<byte[]>>().Add(sourceUri, [1, 2, 3]);
        IUriQueryIdentityFilter filter = preserveQuery
            ? new PreserveAllUriQueryIdentityFilter()
            : UriQueryIdentityFilters.Default;
        Resource resource = new(sourceUri, filter.Filter(sourceUri), isPullable: true);

        IResourceProcessorResult result = host.Services.GetRequiredService<ResourceCopier>()
            .Process(resource, new ResourceRepository());

        Uri translated = Assert.IsAssignableFrom<IResourceUriTranslater>(
            result.ResourceUriTranslaterToSet).Translate(resource, resource.IdentityUri);
        MemoryDataStore store = host.Services.GetRequiredService<MemoryDataStore>();
        string path = DataStorePathResolver.Resolve(store.BaseUri, translated).RelativePath;
        Assert.Equal(expectedPath, path);
        Assert.Equal(new byte[] { 1, 2, 3 }, store[new Uri(store.BaseUri, path)].ToArray());
    }

    [Fact]
    public void Process_DoesNotApplyIdentityFilterToTrackedResource()
    {
        using IHost host = ResourceCopierTests_Download.GetDefaultHost(isOutputPathAbsolute: false);
        CountingQueryFilter filter = new();
        Uri sourceUri = new("memory://example.com/input/dir/logo.png?token=a/b");
        host.Services.GetRequiredService<MemorySiteSource<byte[]>>().Add(sourceUri, [1, 2, 3]);
        Resource resource = new(
            sourceUri,
            new Uri("memory://example.com/input/dir/logo.png"),
            isPullable: true);
        ResourceCopier copier = new(
            host.Services.GetRequiredService<ISiteSource<byte[]>>(),
            host.Services.GetRequiredService<IDataStore>(),
            host.Services.GetRequiredService<IOptions<ResourceCopierOptions>>(),
            filter);
        IResourceProcessorResult result = copier.Process(resource, new ResourceRepository());
        int callsAfterCopy = filter.Calls;

        new ExtractionUriTranslaterHandler().OnNext(new ResourceProcessed(resource, result));
        resource.TranslateUri();

        Assert.Equal(0, callsAfterCopy);
    }

    /// <summary>Verifies that a successful copy produces a finished, non-continuing processor result with a URI translater set.</summary>
    [Fact]
    public void Success_FinishedProcess()
    {
        // Given

        IHost host = ResourceCopierTests_Download.GetDefaultHost(isOutputPathAbsolute: true);
        var source = host.Services.GetRequiredService<MemorySiteSource<byte[]>>();

        Uri sourceUri = new("memory://example.com/input/dir/data1.bin");
        byte[] data = [1, 2, 3];
        source.Add(sourceUri, data);

        var copier = host.Services.GetRequiredService<ResourceCopier>();
        Resource resource = new(sourceUri, isPullable: true);

        // When
        IResourceProcessorResult result = copier.Process(resource, new ResourceRepository());

        // Then
        Assert.Same(copier, result.Processor);
        Assert.Equal(ResourceExtractionState.OutputProduced, result.ExtractionState);
        Assert.NotNull(result.ResourceUriTranslaterToSet);
        Assert.False(result.IsUnfinished);
        Assert.Empty(result.GetResourceDependencies());
        Assert.Throws<InvalidOperationException>(() => result.ContinueProcess(resource));
    }

    private sealed class CountingQueryFilter : IUriQueryIdentityFilter
    {
        public int Calls { get; private set; }

        public Uri Filter(Uri uri)
        {
            Calls++;
            return uri;
        }
    }
}
