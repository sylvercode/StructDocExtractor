using Sylvercode.StructDocExtractor.StdHtml.Model;
using Sylvercode.StructDocExtractor.StructDataStack.Score;

namespace Sylvercode.StructDocExtractor.StdHtml.StructDataStack.Score;

/// <summary>Builds score criteria collections from HTML discriminators.</summary>
public static class HtmlNodeDiscriminatorCollectionExtensions
{
    /// <summary>Compiles HTML discriminators into reusable score criteria.</summary>
    /// <param name="selectors">The HTML discriminators describing accepted nodes.</param>
    /// <returns>A criteria collection that supports matching a single HTML discriminator.</returns>
    public static NodeScoreCriteriaSetCollection<HtmlNodeDiscriminator> AsCriteriaSetCollection(
        this IEnumerable<HtmlNodeDiscriminator> selectors)
        => new(selectors.Select(selector => selector.AsCriteriaSet()));
}
