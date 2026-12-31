using System;
using System.Collections.Generic;
using System.Linq;

namespace AstralPartyHeroGroups;

internal sealed unsafe partial class PanelObserver
{
    private const int MapPreferredPoints = 3;
    private const int MapDiscouragedPoints = -3;
    private const int SeatMatchPoints = 1;
    private const int SeatRoleMatchPoints = 2;

    private static int SeatRoleScore(int id, HeroTags tags, HeroTag seat) => seat switch
    {
        HeroTag.Player1 or HeroTag.Player2 => tags.HasTag(id, HeroTag.Support) ? SeatRoleMatchPoints : 0,
        HeroTag.Player3 or HeroTag.Player4 => tags.HasTag(id, HeroTag.Damage) ? SeatRoleMatchPoints : 0,
        _ => 0
    };

    // A manually conflicting entry is discouraged, not both rewarded and penalized.
    private static int MapScore(int id, HashSet<int> preferred, HashSet<int> discouraged)
        => discouraged.Contains(id) ? MapDiscouragedPoints : preferred.Contains(id) ? MapPreferredPoints : 0;

    private static int ReadMatchMapId(IntPtr panel)
    {
        var room = ReadField(panel, "roomInfo", optional: true);
        if (room == IntPtr.Zero) return 0;
        var value = Call(room, "get_MapId", optional: true);
        return ClassName(value) == "Int32" ? IntValue(value) : 0;
    }

    private (int[] Preferred, HashSet<int> Excluded) ReadMatchMapRules(IntPtr panel)
    {
        var mapId = ReadMatchMapId(panel);
        if (mapId <= 0) return (Array.Empty<int>(), new HashSet<int>());
        var (preferred, excluded) = BindMapRules(mapId);
        return (ParseMapHeroIds(preferred.Value), ParseMapHeroIds(excluded.Value).ToHashSet());
    }

    private static int[] ParseMapHeroIds(string value) => value.Split(',')
        .Select(token => int.TryParse(token, out var id) ? id : 0)
        .Where(id => id > 0).Distinct().ToArray();
}
