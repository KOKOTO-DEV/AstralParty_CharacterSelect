using System;
using System.Collections.Generic;
using System.Linq;

namespace AstralPartyHeroGroups;

internal static class RequiredSynergyRules
{
    // Each rule is directional: dependent > required. Duplicate or invalid rules are ignored.
    internal static Dictionary<int, int[]> FindMissing(string configuration, int[] team, int[] candidates,
        int[][] enabledCombinations, Func<int, int[], bool> seatAllowed)
    {
        var missing = new Dictionary<int, HashSet<int>>();
        var teammates = team.ToHashSet();
        var eligible = candidates.ToHashSet();
        foreach (var entry in configuration.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var pair = entry.Split('>', StringSplitOptions.TrimEntries);
            if (pair.Length != 2 || !int.TryParse(pair[0], out var dependent) ||
                !int.TryParse(pair[1], out var required) || dependent <= 0 || required <= 0 || dependent == required)
                continue;
            if (!teammates.Contains(dependent) || teammates.Contains(required) || !eligible.Contains(required))
                continue;
            if (!enabledCombinations.Any(set => set.Contains(dependent) && set.Contains(required) && seatAllowed(required, set)))
                continue;
            if (!missing.TryGetValue(required, out var dependents))
                missing[required] = dependents = new HashSet<int>();
            dependents.Add(dependent);
        }
        return missing.ToDictionary(pair => pair.Key, pair => pair.Value.OrderBy(id => id).ToArray());
    }
}
