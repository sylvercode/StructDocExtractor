namespace Sylvercode.SiteExtractor.Resources.Processors;

/// <summary>Contract for processing a single resource by extracting data, copying bytes, or performing similar pipeline work.</summary>
public interface IResourceProcessor
{
    /// <summary>Gets the identity URI used to deduplicate the specified source URI.</summary>
    /// <param name="sourceUri">The source URI whose identity is requested.</param>
    /// <returns>The fragment-free identity URI for the resource.</returns>
    Uri GetIdentityUri(Uri sourceUri);

    /// <summary>Creates a resource using the identity policy of this processor.</summary>
    /// <param name="sourceUri">The source URI used to access the resource.</param>
    /// <returns>A pullable resource whose source and identity URIs are prepared for processing.</returns>
    Resource CreateResource(Uri sourceUri);

    /// <summary>Processes the given resource and returns the outcome of that processing step.</summary>
    /// <param name="resource">The resource to process.</param>
    /// <param name="resourceRepository">The read-only repository of all tracked resources, used to resolve cross-references.</param>
    /// <returns>An <see cref="IResourceProcessorResult"/> describing the outcome; may be unfinished if post-processing is needed.</returns>
    IResourceProcessorResult Process(Resource resource, IReadOnlyResourceRepository resourceRepository);
}
