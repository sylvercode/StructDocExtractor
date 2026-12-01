using Sylvercode.SiteExtractor.Resources;
using Sylvercode.SiteExtractor.Resources.Processors;
using Sylvercode.SiteExtractor.UriUtils;

namespace Sylvercode.SiteExtractor.Tests.Mocks;

/// <summary>Mock <see cref="IResourceProcessor"/> capturing process calls for verification.</summary>
/// <remarks>
/// Dequeues pre-configured result factories on each <see cref="Process"/> call,
/// or returns a default <see cref="ResourceProcessorResultMock"/> when none are queued.
/// </remarks>
public class ResourceProcessorMock(
    bool returnsFinishedResultByDefault = true,
    IUriQueryIdentityFilter? queryIdentityFilter = null) : IResourceProcessor
{
    private readonly Queue<Func<IResourceProcessor, Resource, IResourceProcessorResult>> _results = new();
    private readonly IUriQueryIdentityFilter _queryIdentityFilter =
        queryIdentityFilter ?? UriQueryIdentityFilters.Default;

    /// <inheritdoc/>
    public Uri GetIdentityUri(Uri sourceUri)
        => _queryIdentityFilter.Filter(sourceUri.GetUriAndFragment().Item1);

    /// <inheritdoc/>
    public Resource CreateResource(Uri sourceUri)
        => new(sourceUri, GetIdentityUri(sourceUri), isPullable: true);

    /// <inheritdoc/>
    public IResourceProcessorResult Process(Resource resource, IReadOnlyResourceRepository resourceRepository)
        => ProcessResult(resource, resourceRepository);

    /// <summary>Enqueues a result factory to be returned on the next <see cref="Process"/> call.</summary>
    /// <param name="result">A factory that receives the processor and resource and returns the configured result.</param>
    public void AddResult(Func<IResourceProcessor, Resource, IResourceProcessorResult> result)
            => _results.Enqueue(result);

    /// <summary>Gets a value indicating whether any pre-configured results remain in the queue.</summary>
    public bool HasResults => _results.Count > 0;

    /// <summary>Gets the number of resources processed by this mock.</summary>
    public int ProcessCount { get; private set; }

    private IResourceProcessorResult ProcessResult(
        Resource resource,
        IReadOnlyResourceRepository resourceRepository)
    {
        ProcessCount++;
        return (_results.Count > 0)
            ? _results.Dequeue().Invoke(this, resource)
            : returnsFinishedResultByDefault
                ? new ResourceProcessorResultMock(this, resource)
                : throw new InvalidOperationException($"No result for: {resource.IdentityUri}");
    }
}
