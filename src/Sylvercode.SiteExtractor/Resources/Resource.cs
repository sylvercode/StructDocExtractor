using Sylvercode.SiteExtractor.UriUtils;
using Sylvercode.StructDocExtractor.Metadatas;

namespace Sylvercode.SiteExtractor.Resources;

/// <summary>Represents a site resource (page or asset), tracking pull state, URI translation, and attached metadata.</summary>
/// <remarks>
/// A resource is considered pullable when it requires downloading; non-pullable resources (e.g. external links
/// that are only referenced) are tracked but never pulled. URI translation is delegated to the assigned
/// <see cref="UriTranslater"/>; the no-op translater is used by default.
/// </remarks>
/// <remarks>Initializes a resource with separate source and identity URIs.</remarks>
/// <param name="sourceUri">The source URI used to access the resource.</param>
/// <param name="identityUri">The fragment-free URI identifying the resource.</param>
/// <param name="isPullable">Whether a matching processor requires this resource to be processed.</param>
public class Resource(Uri sourceUri, Uri identityUri, bool isPullable = false)
{
    /// <summary>Initializes a resource whose source URI is also its identity.</summary>
    /// <param name="sourceUri">The source URI used to access the resource.</param>
    /// <param name="isPullable">Whether a matching processor requires this resource to be processed.</param>
    public Resource(Uri sourceUri, bool isPullable = false)
        : this(sourceUri, sourceUri, isPullable)
    {
    }

    /// <summary>Gets the first discovered source URI, without its fragment, for downloading the resource.</summary>
    public Uri SourceUri { get; } = sourceUri.GetUriAndFragment().Item1;

    /// <summary>Gets the fragment-free identity of this resource.</summary>
    public Uri IdentityUri { get; } = identityUri.GetUriAndFragment().Item1;

    /// <summary>Gets the current pull state of this resource.</summary>
    public ResourceState State { get; private set; } = new(isPullable);

    /// <summary>Gets the kind of output associated with this resource.</summary>
    public ResourceOutputKind OutputKind { get; private set; } = ResourceOutputKind.None;

    /// <summary>Gets or sets the URI translater used to compute the output path for this resource.</summary>
    public IResourceUriTranslater UriTranslater { get; set; } = ResourceUriTranslater.NoopInstance;

    /// <summary>Gets the translated output URI of this resource using the current <see cref="UriTranslater"/>.</summary>
    public Uri TranslatedResourceUri => TranslateUri();

    /// <summary>Gets a value indicating whether the translated output URI is identical to the source URI.</summary>
    public bool IsTranslationUriUnchaged => TranslatedResourceUri == IdentityUri;

    /// <summary>Gets the metadata dictionary attached to this resource.</summary>
    public MetadataDictionary Metadata { get; } = [];

    /// <summary>Translates this resource's identity URI using its <see cref="UriTranslater"/>.</summary>
    /// <returns>The translated output URI.</returns>
    public Uri TranslateUri() => UriTranslater.Translate(this, IdentityUri);

    /// <summary>Translates this resource while preserving the fragment of a resolved reference URI.</summary>
    /// <param name="referenceUri">A reference already resolved to this resource.</param>
    /// <returns>The translated output URI with the reference fragment.</returns>
    public Uri TranslateReference(Uri referenceUri)
    {
        UriBuilder identityWithFragment = new(IdentityUri)
        {
            Fragment = referenceUri.Fragment,
        };
        return UriTranslater.Translate(this, identityWithFragment.Uri);
    }

    /// <summary>Transitions the resource state to <see cref="ResourcePullState.Pulling"/>.</summary>
    public void MarkAsPulling()
        => State = State.AsPulling();

    /// <summary>Transitions the resource to pulled while recording the completed extraction outcome.</summary>
    /// <param name="extractionState">The outcome produced by the completed processing.</param>
    /// <param name="outputKind">The kind of output produced by the processing.</param>
    public void MarkAsPulled(
        ResourceExtractionState extractionState)
        => State = State.AsPulled(extractionState);

    /// <summary>Records that initial extraction has prepared a usable output destination.</summary>
    public void MarkAsExtractionPrepared()
        => State = State.WithExtractionPrepared();

    internal void SetOutputKind(ResourceOutputKind outputKind)
        => OutputKind = outputKind;

    /// <summary>Marks the current processing attempt as failed.</summary>
    public void MarkAsFailed()
        => State = State.AsFailed();

    internal void SetUriTranslater(IResourceUriTranslater translater)
        => UriTranslater = translater;
}
