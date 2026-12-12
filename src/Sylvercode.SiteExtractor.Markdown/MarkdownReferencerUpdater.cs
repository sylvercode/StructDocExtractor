using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sylvercode.SiteExtractor.Resources;
using Sylvercode.SiteExtractor.UriUtils;
using Sylvercode.StructDocExtractor.Markdown.Serialization;
using Sylvercode.StructDocExtractor.Model;

namespace Sylvercode.SiteExtractor.Markdown;

/// <summary><see cref="IReferencerUpdater"/> implementation that rewrites embedded URIs in Markdown content to their final translated output paths after site extraction.</summary>
/// <remarks>
/// Processes each reference node by resolving it against the resource repository and converting URIs to
/// Markdown-compatible wiki-link format. Handles fragment-only references, same-resource self-links, unique
/// file name substitution, and relative-path calculation for translated resources. References for resources
/// that did not produce output are left unchanged. Depends on <see cref="IReadOnlyResourceRepository"/> to locate resources
/// and their translated URIs.
/// </remarks>
public partial class MarkdownReferencerUpdater(ILogger<MarkdownReferencerUpdater>? logger = null) : IReferencerUpdater
{
    private static readonly Uri _tempBaseUri = new("temp://fake.host");

    private static readonly ImageUriMatcher _imageUriMatcher = new();

    private readonly ILogger<MarkdownReferencerUpdater> _logger = logger ?? NullLogger<MarkdownReferencerUpdater>.Instance;

    /// <inheritdoc/>
    public void UpdateReferencers(Resource referencerResource,
                                  List<IStructDocReferencer> referencers,
                                  IReadOnlyResourceRepository resourceRepository)
    {
        Dictionary<Resource, string> uniqueFileNameRes = GetUniqueFileNameResource(resourceRepository);

        foreach (IStructDocReferencer referencer in referencers)
            UpdateReferencers(referencerResource, referencer, resourceRepository, uniqueFileNameRes);
    }

    private void UpdateReferencers(Resource referencerResource,
                                   IStructDocReferencer referencer,
                                   IReadOnlyResourceRepository resourceRepository,
                                   Dictionary<Resource, string> uniqueFileNameRes)
    {
        string refStr = referencer.GetReference();
        if (refStr.StartsWith('#'))
        {
            UriBuilder uriBuilder = new()
            {
                Scheme = MarkdownLinkFormater.WikiScheme,
                Host = string.Empty,
                Fragment = FragmentAsBlockReference(refStr),
                Path = string.Empty,
            };
            LogFragmentReferencer(uriBuilder.Uri);
            referencer.UpdateReference(uriBuilder.Uri.ToString());
            return;
        }

        Uri refUri = new(refStr);
        if (!resourceRepository.TryGetResourceForUri(refUri, out Resource? reference))
        {
            LogNotFoundReference(refUri);
            return;
        }

        if (reference.State.ExtractionState is not
            ResourceExtractionState.ExtractionPrepared and not
            ResourceExtractionState.OutputProduced)
        {
            LogReferenceWithoutKnownDestination(refUri, reference.State.ExtractionState);
            return;
        }

        if (reference == referencerResource)
        {
            UriBuilder uriBuilder = new()
            {
                Scheme = MarkdownLinkFormater.WikiScheme,
                Host = string.Empty,
                Path = string.Empty,
                Fragment = FragmentAsBlockReference(refUri.Fragment)
            };
            LogKeepFragmentOnly(uriBuilder.Uri);
            referencer.UpdateReference(uriBuilder.Uri.ToString());
            return;
        }

        if (uniqueFileNameRes.TryGetValue(reference, out string? uniqueFimeName))
        {
            UriBuilder uriBuilder = new()
            {
                Scheme = MarkdownLinkFormater.WikiScheme,
                Host = string.Empty,
                Path = uniqueFimeName,
                Fragment = FragmentAsBlockReference(refUri.Fragment)
            };
            LogUpdateToUniqueName(refUri, uriBuilder.Uri);
            referencer.UpdateReference(uriBuilder.Uri.ToString());
            return;
        }

        Uri translateUri = reference.TranslateReference(refUri);
        LogUpdateToNoneUniqueRes(refUri, translateUri);
        string result = GetRelativeFromResource(referencerResource, translateUri);
        LogRelativeTransation(result);
        referencer.UpdateReference(result);
    }

    private static string GetRelativeFromResource(Resource referencerResource, Uri refefernceUri)
    {
        Uri AbsoluteReferencerUri = new(_tempBaseUri, referencerResource.TranslateUri());
        Uri AbsoluteReferenceUri = new(_tempBaseUri, refefernceUri);
        string result = AbsoluteReferencerUri.MakeRelativeUri(AbsoluteReferenceUri).ToString();
        return result;
    }

    private static string FragmentAsBlockReference(string fragment) => fragment.Replace("#", "#^");

    private static Dictionary<Resource, string> GetUniqueFileNameResource(IReadOnlyResourceRepository resourceRepository)
    {
        Dictionary<string, (int count, Resource resource)> fileNameMap = [];
        foreach (Resource resource in resourceRepository)
        {
            if (resource.State.ExtractionState is not
                ResourceExtractionState.ExtractionPrepared and not
                ResourceExtractionState.OutputProduced)
                continue;

            Uri fakeAbsoluteUri = new(_tempBaseUri, resource.TranslatedResourceUri);
            if (_imageUriMatcher.IsMatching(fakeAbsoluteUri))
                continue;

            UriBuilder uriBuilder = new(fakeAbsoluteUri);
            string fileName = Path.GetFileNameWithoutExtension(uriBuilder.Path);
            if (fileNameMap.TryGetValue(fileName, out var value))
            {
                value.count++;
                fileNameMap[fileName] = value;
            }
            else
                fileNameMap[fileName] = (1, resource);
        }

        return fileNameMap.Where(pair => pair.Value.count == 1).Select((kv) => (kv.Value.resource, kv.Key)).ToDictionary();
    }

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Relative translation result: {Result}")]
    private partial void LogRelativeTransation(string result);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Referenced Uri not found in tracked resources: {RefUri}")]
    private partial void LogNotFoundReference(Uri refUri);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Referenced resource has no known output destination: {RefUri} ({ExtractionState})")]
    private partial void LogReferenceWithoutKnownDestination(
        Uri refUri,
        ResourceExtractionState extractionState);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Update reference {RefUri} to unique file name: {UniqueFileName}")]
    private partial void LogUpdateToUniqueName(Uri refUri, Uri uniqueFileName);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Update reference {RefUri} to no unique resource: {TranslateUri}")]
    private partial void LogUpdateToNoneUniqueRes(Uri refUri, Uri translateUri);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Skip fragmentonly  referencer: {Referencer}")]
    private partial void LogFragmentReferencer(Uri referencer);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Updated to keep fragment only: {RefUri}")]
    private partial void LogKeepFragmentOnly(Uri refUri);
}
