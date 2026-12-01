using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sylvercode.SiteExtractor.Sources;
using Sylvercode.SiteExtractor.Store;
using Sylvercode.SiteExtractor.UriUtils;

namespace Sylvercode.SiteExtractor.Resources.Processors;

/// <summary>Implementation of <see cref="IResourceCopiler"/> that downloads raw resource bytes from a site source and writes them verbatim to the data store.</summary>
/// <remarks>
/// The output path for each resource is resolved from <see cref="ResourceCopierOptions"/>: when
/// <see cref="ResourceCopierOptions.IsOutputPathAbsolute"/> is <see langword="true"/> a
/// <see cref="StaticDirUriTranslater"/> is used; otherwise a <see cref="RelativeUriTranslater"/> resolves
/// the path relative to the source base URI.  The resolved <see cref="ResourceUriTranslater"/> is applied
/// to the resource so that subsequent URI-translation calls reflect the copied output location.
/// The source URI is retained for downloading while the resource identity is used for the destination.
/// </remarks>
public partial class ResourceCopier : IResourceCopiler
{
    private readonly ISiteSource<byte[]> _siteSource;

    private readonly IDataStore _dataStore;

    private readonly IUriTranslater _uriTranslater;

    private readonly IUriQueryIdentityFilter _queryIdentityFilter;

    private readonly IResourceUriTranslater _resourceUriTranslater;

    /// <summary>Initializes a new instance of <see cref="ResourceCopier"/>.</summary>
    /// <param name="siteSource">The binary site source used to fetch raw resource bytes.</param>
    /// <param name="dataStore">The data store where copied bytes are written.</param>
    /// <param name="options">Options controlling the output path and whether it is absolute or relative.</param>
    /// <param name="queryIdentityFilter">The policy used to identify resources downloaded directly.</param>
    /// <param name="loggerFactory">Optional factory used to create loggers for URI translater components.</param>
    public ResourceCopier(
        ISiteSource<byte[]> siteSource,
        IDataStore dataStore,
        IOptions<ResourceCopierOptions> options,
        IUriQueryIdentityFilter? queryIdentityFilter = null,
        ILoggerFactory? loggerFactory = null)
    {
        _siteSource = siteSource;
        _dataStore = dataStore;
        _queryIdentityFilter = queryIdentityFilter ?? UriQueryIdentityFilters.Default;
        _uriTranslater = NewUriTranslater(options.Value, siteSource.BaseUri, loggerFactory);
        _resourceUriTranslater = new ResourceUriTranslater(_uriTranslater);
    }

    /// <inheritdoc/>
    public Uri GetIdentityUri(Uri sourceUri)
        => _queryIdentityFilter.Filter(sourceUri.GetUriAndFragment().Item1);

    /// <inheritdoc/>
    public Resource CreateResource(Uri sourceUri)
    {
        Uri sourceWithoutFragment = sourceUri.GetUriAndFragment().Item1;
        return new Resource(
            sourceWithoutFragment,
            GetIdentityUri(sourceWithoutFragment),
            isPullable: true);
    }

    /// <summary>Downloads the resource at <paramref name="uri"/> from the site source and writes its bytes to the data store.</summary>
    /// <param name="uri">The URI of the resource to copy.</param>
    public void Download(Uri uri)
        => Download(CreateResource(uri));

    private void Download(Resource resource)
    {
        byte[] file = _siteSource.GetData(resource.SourceUri);
        using var stream = _dataStore.GetStream(_uriTranslater.Translate(resource.IdentityUri));
        stream.Write(file);
    }

    private static IUriTranslater NewUriTranslater(
        ResourceCopierOptions options,
        Uri SourceBaseUri,
        ILoggerFactory? loggerFactory)
    {
        if (options.IsOutputPathAbsolute)
        {
            return new StaticDirUriTranslater(options.OutputPath,
                loggerFactory?.CreateLogger<StaticDirUriTranslater>());
        }
        else
        {
            return new RelativeUriTranslater(SourceBaseUri,
                options.OutputPath,
                loggerFactory?.CreateLogger<RelativeUriTranslater>());
        }
    }

    #region IResourceProcessor
    /// <inheritdoc/>
    public IResourceProcessorResult Process(Resource resource, IReadOnlyResourceRepository resourceRepository)
    {
        Download(resource);
        return new FinishedProcessResult(
            this,
            _resourceUriTranslater,
            ResourceExtractionState.OutputProduced,
            ResourceOutputKind.Asset);
    }
    #endregion
}
