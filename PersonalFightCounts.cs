using System;
using System.Collections.Generic;
using System.Linq;

namespace AstralPartyHeroGroups;

internal sealed unsafe partial class PanelObserver
{
    // Reads the local account's per-character play history. The game uses the same
    // RoleCard.FightCount values to derive its preferred-character ordering.
    // This is the stored character play count, not lobby selection-button clicks.
    private Dictionary<int, int> ReadPersonalHeroUsageCounts(int[] ids)
    {
        var result = new Dictionary<int, int>();
        try
        {
            var manager = ReadGameLogicManager();
            var account = Call(manager, "get_account", optional: true);
            var player = Call(account, "GetPlayerInfo", optional: true);
            var cards = Call(player, "get_RoleCard", optional: true);
            if (cards == IntPtr.Zero) return result;
            foreach (var id in ids.Distinct())
            {
                var key = id;
                void* argument = &key;
                var exists = Call(cards, "ContainsKey", &argument, optional: true);
                if (ClassName(exists) != "Boolean" || !BoolValue(exists)) continue;
                var card = Call(cards, "get_Item", &argument, optional: true);
                var count = Call(card, "get_FightCount", optional: true);
                if (ClassName(count) != "Int32") continue;
                var value = IntValue(count);
                if (value >= 0) result[id] = value;
            }
        }
        catch (Exception ex)
        {
            // Optional data must never prevent the existing recommendation from working.
            if (recommendationDiagnostics.Value)
                logger.LogWarning("Team Pick character usage count unavailable: " + ex.Message);
            result.Clear();
        }
        return result;
    }
}
