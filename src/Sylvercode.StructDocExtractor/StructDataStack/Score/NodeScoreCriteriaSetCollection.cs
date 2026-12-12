using System.Collections;

namespace Sylvercode.StructDocExtractor.StructDataStack.Score;

/// <summary>Reusable collection of scoring criteria that can match a discriminator as a group.</summary>
/// <typeparam name="TDiscriminator">The discriminator type evaluated by the criteria.</typeparam>
public class NodeScoreCriteriaSetCollection<TDiscriminator>(
    IEnumerable<NodeScoreCriteriaSet<TDiscriminator>> criteriaSets)
    : IReadOnlyList<NodeScoreCriteriaSet<TDiscriminator>>
{
    private readonly IReadOnlyList<NodeScoreCriteriaSet<TDiscriminator>> _criteriaSets = [.. criteriaSets];

    /// <inheritdoc/>
    public int Count => _criteriaSets.Count;

    /// <inheritdoc/>
    public NodeScoreCriteriaSet<TDiscriminator> this[int index] => _criteriaSets[index];

    /// <summary>Determines whether any criterion set produces a non-empty score.</summary>
    /// <param name="node">The discriminator to evaluate.</param>
    /// <returns><see langword="true"/> when at least one criterion set matches.</returns>
    public bool MatchesAny(TDiscriminator node)
        => _criteriaSets.Any(criteria => !criteria.CalculateScore(node).IsEmpty);

    /// <inheritdoc/>
    public IEnumerator<NodeScoreCriteriaSet<TDiscriminator>> GetEnumerator()
        => _criteriaSets.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
