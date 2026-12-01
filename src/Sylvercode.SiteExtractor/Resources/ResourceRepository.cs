using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Sylvercode.SiteExtractor.Resources.Processors;
using Sylvercode.SiteExtractor.UriUtils;
namespace Sylvercode.SiteExtractor.Resources;

/// <summary>Writable repository that stores and indexes all discovered <see cref="Resource"/> objects, implementing <see cref="IReadOnlyResourceRepository"/> for read-only consumers.</summary>
/// <remarks>
/// Resources are keyed by the identity URI prepared by their processor. Source URI lookups ask the matching
/// processor for the corresponding identity before consulting the canonical index.
/// Adding an existing URI returns the stored resource without creating a duplicate; attempting to re-add with a
/// different <c>isPullable</c> flag throws <see cref="InvalidOperationException"/>.
/// </remarks>
/// <remarks>Initializes an empty repository.</remarks>
/// <param name="processorProvider">The provider used to resolve source URI identities during lookups.</param>
public class ResourceRepository(IResourceProcessorProvider? processorProvider = null) : IReadOnlyResourceRepository
{
    private readonly IResourceProcessorProvider? _processorProvider = processorProvider;
    private readonly Dictionary<Uri, Resource> _resources = [];

    /// <summary>Adds a resource for the specified URI, or returns the existing one if already tracked.</summary>
    /// <param name="uri">The source URI to add. The first source URI for an identity is retained for downloading.</param>
    /// <param name="isPullable">Whether the resource requires downloading.</param>
    /// <returns>The existing or newly created <see cref="Resource"/>, and a flag indicating whether it was newly added.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the URI is already tracked with a different pullability setting.</exception>
    public (Resource resource, bool isNew) Add(Uri uri, bool isPullable = true)
        => Add(_processorProvider?.GetProcessor(uri)?.CreateResource(uri)
            ?? new Resource(uri, isPullable));

    /// <summary>Adds a processor-created resource, or returns the existing resource with the same identity.</summary>
    /// <param name="candidate">The resource whose source and identity URIs have been prepared by its processor.</param>
    /// <returns>The existing or newly created <see cref="Resource"/>, and a flag indicating whether it was newly added.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the identity already has a different pullability setting.</exception>
    public (Resource resource, bool isNew) Add(Resource candidate)
    {
        Uri identityUri = candidate.IdentityUri;
        if (_resources.TryGetValue(identityUri, out Resource? resource))
        {
            if (resource.State.IsPullable != candidate.State.IsPullable)
                throw new InvalidOperationException("The resource already exists with a different pull type.");
            return (resource, false);
        }

        var result = (resource: candidate, isNew: true);
        _resources[identityUri] = result.resource;

        return result;
    }

    /// <summary>Initializes a new <see cref="ResourceRepository"/> pre-populated with non-pullable resources for each URI string.</summary>
    /// <param name="uris">The URI strings to pre-populate as non-pullable resources.</param>
    public ResourceRepository(
        IEnumerable<string> uris,
        IResourceProcessorProvider? processorProvider = null)
        : this(processorProvider)
    {
        foreach (var uriString in uris)
            Add(new Uri(uriString));
    }

    /// <inheritdoc/>
    public Resource this[Uri key]
    {
        get
        {
            var result = GetResource(key);
            return result;
        }
    }

    /// <inheritdoc/>
    public IReadOnlyDictionary<Uri, Resource> AsDictionary() => _resources.AsReadOnly();

    /// <inheritdoc/>
    public IEnumerable<Uri> UriResources => _resources.Keys;

    /// <inheritdoc/>
    public int Count => _resources.Count;

    /// <inheritdoc/>
    public bool ContainsResourceForUri(Uri key)
        => _resources.ContainsKey(GetIdentityUri(key));

    /// <inheritdoc/>
    public bool TryGetResourceForUri(Uri key, [MaybeNullWhen(false)] out Resource value)
        => _resources.TryGetValue(GetIdentityUri(key), out value);

    private Resource GetResource(Uri key)
        => _resources[GetIdentityUri(key)];

    private Uri GetIdentityUri(Uri uri)
    {
        Uri sourceUri = uri.GetUriAndFragment().Item1;
        return _processorProvider?.GetProcessor(sourceUri)?.GetIdentityUri(sourceUri)
            ?? sourceUri;
    }

    #region IEnumerable<Resource> implementation
    /// <inheritdoc/>
    public IEnumerator<Resource> GetEnumerator()
        => _resources.Values.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator()
        => _resources.Values.GetEnumerator();
    #endregion
}
