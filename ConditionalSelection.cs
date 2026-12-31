using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace AstralPartyHeroGroups;

internal sealed unsafe partial class PanelObserver
{
    private readonly ConfigEntry<bool> conditionalEnabled;
    private readonly ConfigEntry<bool> emergencyEnabled;
    private readonly ConfigEntry<int> emergencyMinimum;
    private readonly ConfigEntry<string> emergencyRoles;
    private readonly ConfigEntry<string> emergencyCandidates;
    private readonly ConfigEntry<string> combinationOrder;
    private readonly ConfigEntry<string> disabledCombinations;
    private readonly ConfigEntry<string> requiredSynergies;
    private IntPtr conditionalPanel;
    private IntPtr gameLogicClass;
    private int pendingSelection;
    private bool emergencyChecked;
    private bool sawMoreThanFiveSeconds;
    private bool conditionalArmed;
    private bool warnedMissingSelectionTimer;
    private bool selectionAcknowledged;
    private int lastRecommendationAttempt;
    private float selectionDeadline;
    private int[] previousTeam = Array.Empty<int>();
    private int[] previousRoomChoices = Array.Empty<int>();
    private IntPtr recommendationLabel;
    private string recommendationReason = "";
    private float recommendationWidth;

    private void SetRecommendationReason(string reason)
    {
        recommendationReason = reason;
        if (recommendationLabel == IntPtr.Zero) return;
        WriteRecommendationText(reason);
        if (FloatValue(Call(recommendationLabel, "get_textWidth")) <= recommendationWidth) return;
        var boundaries = System.Globalization.StringInfo.ParseCombiningCharacters(reason);
        for (var index = boundaries.Length - 1; index >= 0; index--)
        {
            WriteRecommendationText(reason[..boundaries[index]].TrimEnd() + "…");
            if (FloatValue(Call(recommendationLabel, "get_textWidth")) <= recommendationWidth) return;
        }
        WriteRecommendationText("");
    }

    private void WriteRecommendationText(string text)
    {
        void* value = (void*)IL2CPP.ManagedStringToIl2Cpp(text);
        Exact(recommendationLabel, "set_text", "System.String", &value);
    }
    private string ConditionalLabel() => EffectiveLanguage switch
    {
        UiLanguage.Korean => "조건 선택",
        UiLanguage.Japanese => "条件選択",
        UiLanguage.SimplifiedChinese => "条件选择",
        UiLanguage.TraditionalChinese => "條件選擇",
        _ => "Team Pick"
    };

    private void UpdateConditionalSelection(IntPtr panel, IntPtr list, int[] order,
        Dictionary<int, IntPtr> rows, HeroTags tags, bool virtualList, bool listMatches, bool requested)
    {
        if (!listMatches) return;
        var root = Call(panel, "get_UIObject");
        var confirm = ReadField(root, "btn_SureHero");
        if (!BoolValue(Call(confirm, "get_onStage")) || !BoolValue(Call(confirm, "get_touchable"))) return;
        var checkEmergency = CrossedEmergencyThreshold(panel);
        if (!requested && !checkEmergency && !conditionalArmed) return;
        var room = ReadCurrentRoom();
        var self = room == IntPtr.Zero ? IntPtr.Zero : Call(room, "GetSelfInfo");
        if (self == IntPtr.Zero) return;
        var own = ReadOwnChoice(room, self);
        if (!own.HasValue) return;
        var slot = IntValue(Call(self, "get_Slot"));
        if (slot is < 0 or > 3) return;
        var roomChoices = ReadRoomChoices(room, self);
        var team = roomChoices.Where(id => id > 0).Concat(order.Where(id => id != own.Value && IsChosen(panel, id)))
            .Distinct().OrderBy(id => id).ToArray();
        var occupiedTeammateSlots = Math.Max(roomChoices.Count(id => id > 0), team.Length);

        var emergencyOnly = !requested && !conditionalArmed;
        if (emergencyOnly && own.Value != 0) return;
        if (!requested && conditionalArmed)
        {
            if (own.Value == pendingSelection) selectionAcknowledged = true;
            if (!selectionAcknowledged)
            {
                if (Time.unscaledTime >= selectionDeadline) conditionalArmed = false;
                return;
            }
            if (own.Value != pendingSelection)
            {
                conditionalArmed = false;
                SetRecommendationReason("");
                return;
            }
        }
        var teamChanged = !team.SequenceEqual(previousTeam) || !roomChoices.SequenceEqual(previousRoomChoices);
        if (requested && !teamChanged && conditionalArmed && !selectionAcknowledged &&
            own.Value != pendingSelection && Time.unscaledTime < selectionDeadline) return;
        var advance = requested && conditionalArmed && !teamChanged &&
            own.Value == pendingSelection;
        if (requested)
        {
            if (!advance) lastRecommendationAttempt = 0;
            conditionalArmed = true;
            pendingSelection = own.Value;
            selectionAcknowledged = true;
        }
        if (!requested && !checkEmergency) return;
        if (requested)
        {
            previousTeam = team;
            previousRoomChoices = roomChoices;
        }
        var candidates = order.Where(id => tags.HasTag(id) &&
            (id == own.Value || IsAvailable(panel, rows[id], id))).ToArray();
        var (preferred, excluded) = ReadMatchMapRules(panel);
        var emergencyPick = checkEmergency && team.Length > 0 ? PickForBalance(team, candidates, tags, own.Value, preferred.ToHashSet(), excluded) : 0;
        var pick = emergencyPick;
        var reason = emergencyPick != 0 ? EmergencySettingsLabel() : "";
        if (pick == 0 && requested)
        {
            var eligible = order.Where(id => tags.HasTag(id) &&
                (id == own.Value || IsEligibleForPick(panel, rows[id], id))).ToArray();
            var ranked = RankForTeam(team, Math.Max(0, 3 - occupiedTeammateSlots),
                eligible, preferred, excluded, tags, (HeroTag)slot, out var matches);
            if (recommendationDiagnostics.Value)
            {
                logger.LogInfo($"Team Pick P{slot + 1}: team [{string.Join(", ", team)}], " +
                    $"room choices [{string.Join(", ", roomChoices)}], " +
                    $"available tagged heroes [{string.Join(", ", candidates)}], " +
                    $"map discouraged [{string.Join(", ", excluded)}], " +
                    $"ranked candidates [{string.Join(", ", ranked)}], " +
                    $"map candidates [{string.Join(", ", ranked.Where(preferred.Contains))}], " +
                    $"seat candidates [{string.Join(", ", ranked.Where(id => tags.HasTag(id, (HeroTag)slot)))}].");
            }
            var currentRank = advance ? Array.IndexOf(ranked,
                lastRecommendationAttempt != 0 ? lastRecommendationAttempt : own.Value) : -1;
            var nextRank = ranked.Length == 0 ? -1 : (currentRank + 1) % ranked.Length;
            pick = nextRank < 0 ? 0 : ranked[nextRank];
            if (pick != 0)
            {
                var rankLabel = EditorText($"{nextRank + 1}/{ranked.Length} 순위",
                    $"Rank {nextRank + 1}/{ranked.Length}", $"順位 {nextRank + 1}/{ranked.Length}",
                    $"排名 {nextRank + 1}/{ranked.Length}", $"排名 {nextRank + 1}/{ranked.Length}");
                reason = rankLabel + " · " + (matches.TryGetValue(pick, out var name) ? name
                    : preferred.Contains(pick)
                        ? EditorText("맵 추천", "Map recommendation", "マップ推薦", "地图推荐", "地圖推薦")
                        : EditorText("자리 추천", "Seat recommendation", "席順推薦", "座位推荐", "座位推薦"));
            }
        }
        if (pick == 0)
        {
            if (requested) SetRecommendationReason(EditorText("해당 조건 없음", "No matching rule", "該当する条件なし", "没有符合的条件", "沒有符合的條件"));
            return;
        }
        if (emergencyPick == 0) lastRecommendationAttempt = pick;
        if (pick == own.Value)
        {
            if (requested) SetRecommendationReason(reason);
            return;
        }
        if (emergencyPick == 0)
        {
            if (team.Contains(pick))
            {
                SelectRow(panel, list, Array.IndexOf(order, pick), pick, virtualList);
                SetRecommendationReason(reason);
                return;
            }
        }
        if (!SelectRow(panel, list, Array.IndexOf(order, pick), pick, virtualList)) return;
        SetRecommendationReason(reason);
        if (emergencyPick != 0)
        {
            conditionalArmed = false;
            lastRecommendationAttempt = 0;
        }
        pendingSelection = pick;
        selectionAcknowledged = false;
        selectionDeadline = Time.unscaledTime + 2f;
    }

    private bool CrossedEmergencyThreshold(IntPtr panel)
    {
        if (emergencyChecked || !emergencyEnabled.Value ||
            ReadSelectionSeconds(panel) is not float remaining) return false;
        if (remaining > 5f)
        {
            sawMoreThanFiveSeconds = true;
            return false;
        }
        emergencyChecked = true;
        return sawMoreThanFiveSeconds && remaining > 0f;
    }

    private float? ReadSelectionSeconds(IntPtr panel)
    {
        var timer = ReadField(panel, "timeLimiter", optional: true);
        if (timer == IntPtr.Zero) return null;
        var remaining = Call(timer, "GetTimeRemaining", optional: true);
        if (ClassName(remaining) == "Single") return FloatValue(remaining);
        if (ClassName(remaining) == "Double")
            return (float)*(double*)IL2CPP.il2cpp_object_unbox(remaining);
        if (!warnedMissingSelectionTimer)
        {
            warnedMissingSelectionTimer = true;
            logger.LogWarning("Emergency support: selection timer does not expose GetTimeRemaining.");
        }
        return null;
    }

    private int PickForBalance(int[] team, int[] candidates, HeroTags tags, int own,
        HashSet<int> preferred, HashSet<int> discouraged)
    {
        var roles = ReadEmergencyRoles();
        var missing = roles.ToDictionary(role => role, role => emergencyMinimum.Value -
            team.Count(id => tags.HasTag(id, role)));
        int Unfilled(int hero) => roles.Sum(role => Math.Max(0,
            missing[role] - (tags.HasTag(hero, role) ? 1 : 0)));

        var current = Unfilled(own);
        if (current == 0) return 0;
        var allowed = ParseMapHeroIds(emergencyCandidates.Value).ToHashSet();
        var ranked = candidates.Where(id => id != own && !team.Contains(id) && allowed.Contains(id))
            .Select(id => (Id: id, Missing: Unfilled(id), Map: MapScore(id, preferred, discouraged)))
            .Where(candidate => candidate.Missing < current)
            .OrderBy(candidate => candidate.Missing).ThenByDescending(candidate => candidate.Map).ToArray();
        if (ranked.Length == 0) return 0;
        return ranked[System.Random.Shared.Next(ranked.Count(candidate => candidate.Missing == ranked[0].Missing && candidate.Map == ranked[0].Map))].Id;
    }

    private HeroTag[] ReadEmergencyRoles()
    {
        var keys = emergencyRoles.Value.Split(',', StringSplitOptions.TrimEntries);
        return RoleOrder.Take(4).Where(tag => keys.Contains(TagKeys[(int)tag], StringComparer.OrdinalIgnoreCase)).ToArray();
    }

    private int[] RankForTeam(int[] team, int openSlots, int[] candidates, int[] preferred, HashSet<int> discouraged, HeroTags tags, HeroTag seat,
        out Dictionary<int, string> reasons)
    {
        var disabled = DisabledSets();
        var fixedSeats = FixedSeatSets();
        var matches = new Dictionary<int, int>();
        var possible = new Dictionary<int, int>();
        reasons = new Dictionary<int, string>();
        var names = ReadCombinationNames();
        var combinations = ReadCombinations().DistinctBy(CombinationKey).ToArray();
        var eligibleCombinations = combinations.Where(set => !disabled.Contains(CombinationKey(set))).ToArray();
        foreach (var combination in eligibleCombinations)
        {
            var key = CombinationKey(combination);
            foreach (var id in combination)
            {
                if (!candidates.Contains(id) ||
                    (fixedSeats.Contains(key) && !tags.HasTag(id, seat))) continue;
                var partners = combination.Where(member => member != id).ToArray();
                var active = partners.Any(team.Contains);
                if (!active && (partners.Length == 0 || partners.Length > openSlots)) continue;
                var title = names.TryGetValue(key, out var name) && ShowCombinationName(key, name)
                    ? name : string.Join(" + ", combination.Select(ShortCombinationHeroName));
                if (active)
                {
                    if (!matches.ContainsKey(id)) reasons[id] = title;
                    matches[id] = matches.GetValueOrDefault(id) + 1;
                }
                else
                {
                    possible[id] = possible.GetValueOrDefault(id) + 1;
                    reasons.TryAdd(id, EditorText("가능 조합", "Potential combo", "組み合わせ候補",
                        "可选组合", "可選組合") + " · " + title);
                }
            }
        }

        // A directional dependency is only active if a teammate needs an absent candidate,
        // and an enabled combination containing both heroes permits the candidate's seat.
        var required = RequiredSynergyRules.FindMissing(requiredSynergies.Value, team, candidates,
            eligibleCombinations, (id, set) => !fixedSeats.Contains(CombinationKey(set)) || tags.HasTag(id, seat));
        foreach (var pair in required)
            reasons[pair.Key] = EditorText("필수 시너지", "Essential synergy", "必須シナジー", "必要联动", "必要聯動")
                + " · " + string.Join(" / ", pair.Value.Select(id => ShortCombinationHeroName(id)
                    + " → " + ShortCombinationHeroName(pair.Key)));
        if (recommendationDiagnostics.Value && required.Count > 0)
            logger.LogInfo("Team Pick essential synergy: " + string.Join(", ", required.Select(pair =>
                $"{pair.Key} <- [{string.Join(", ", pair.Value)}]")));

        var mapPreferred = preferred.ToHashSet();
        mapPreferred.ExceptWith(discouraged);
        // All recommendation conditions, including essential synergy, contribute to total score.
        // Preserve original candidate order within equal keys if usage data is incomplete.
        var groups = candidates.Where(id => matches.ContainsKey(id) || possible.ContainsKey(id)
                || required.ContainsKey(id) || mapPreferred.Contains(id) || tags.HasTag(id, seat)
                || SeatRoleScore(id, tags, seat) > 0)
            .Select(id => (Id: id,
                RequiredCount: required.TryGetValue(id, out var dependents) ? dependents.Length : 0,
                ActiveCount: matches.GetValueOrDefault(id),
                PossibleCount: possible.GetValueOrDefault(id),
                MapPoint: MapScore(id, mapPreferred, discouraged),
                SeatPoint: tags.HasTag(id, seat) ? SeatMatchPoints : 0,
                RolePoint: SeatRoleScore(id, tags, seat),
                Chosen: team.Contains(id)))
            .Select(row => (row.Id,
                Score: 3 * row.RequiredCount + 2 * row.ActiveCount + row.PossibleCount + row.MapPoint + row.SeatPoint + row.RolePoint,
                row.Chosen, row.RequiredCount, row.ActiveCount, row.PossibleCount, row.MapPoint, row.SeatPoint, row.RolePoint))
            .ToArray();
        if (recommendationDiagnostics.Value)
            logger.LogInfo("Team Pick score: " + string.Join(", ", groups.Select(row =>
                $"{row.Id}={row.Score} (required={row.RequiredCount}, active={row.ActiveCount}, " +
                $"possible={row.PossibleCount}, map={row.MapPoint}, seat={row.SeatPoint}, role={row.RolePoint})")));
        var rankedGroups = groups.GroupBy(row => (row.Score, row.Chosen))
            .OrderByDescending(group => group.Key.Score)
            .ThenBy(group => group.Key.Chosen)
            .Select(group => group.Select(row => row.Id).ToArray()).ToArray();
        foreach (var row in groups)
        {
            var title = reasons.TryGetValue(row.Id, out var existing) ? existing
                : row.MapPoint > 0 ? EditorText("맵 추천", "Map recommendation", "マップ推薦", "地图推荐", "地圖推薦")
                : row.SeatPoint > 0 ? EditorText("자리 추천", "Seat recommendation", "席順推薦", "座位推荐", "座位推薦")
                : EditorText("역할 추천", "Role recommendation", "役割推薦", "定位推荐", "定位推薦");
            if (row.RolePoint > 0)
                title += " · " + ((seat is HeroTag.Player1 or HeroTag.Player2)
                    ? EditorText("서포터 +2", "Support +2", "支援 +2", "辅助 +2", "輔助 +2")
                    : EditorText("딜러 +2", "Dealer +2", "攻撃 +2", "输出 +2", "輸出 +2"));
            if (row.MapPoint < 0)
                title += " · " + EditorText("맵 -3", "Map -3", "マップ -3", "地图 -3", "地圖 -3");
            reasons[row.Id] = EditorText($"{row.Score}점", $"{row.Score} pts", $"{row.Score}点",
                $"{row.Score}分", $"{row.Score}分") + " · " + title;
        }
        var tied = rankedGroups.Where(group => group.Length > 1).SelectMany(group => group).ToArray();
        var usageCounts = tied.Length == 0 ? new Dictionary<int, int>() : ReadPersonalHeroUsageCounts(tied);
        if (recommendationDiagnostics.Value && tied.Length > 0)
            logger.LogInfo("Team Pick personal character usage: " + string.Join(", ", tied.Select(id =>
                $"{id}={(usageCounts.TryGetValue(id, out var value) ? value.ToString() : "?")}")));
        return rankedGroups.SelectMany(group => group.Length > 1 && group.All(usageCounts.ContainsKey)
            ? group.OrderByDescending(id => usageCounts[id]).ToArray() : group).ToArray();

    }

    private static bool IsChosen(IntPtr panel, int id)
    {
        void* argument = &id;
        return BoolValue(Call(panel, "GetHeroHasChoice", &argument));
    }

    private int? ReadOwnChoice(IntPtr room, IntPtr self)
    {
        var bar = ReadChoiceBar(room, self);
        return !bar.HasValue ? null : bar.Value == IntPtr.Zero ? 0 : IntValue(Call(bar.Value, "get_HeroId"));
    }

    private static IntPtr? ReadChoiceBar(IntPtr room, IntPtr player)
    {
        var boxedId = Call(player, "get_Id");
        if (ClassName(boxedId) != "Int64") return null;
        var id = *(long*)IL2CPP.il2cpp_object_unbox(boxedId);
        void* argument = &id;
        return Exact(room, "GetHeroBarById", "System.Int64", &argument);
    }

    private static int[] ReadRoomChoices(IntPtr room, IntPtr self)
    {
        var ownBar = ReadChoiceBar(room, self);
        return ReadRoomChoiceBars(room).Where(bar => bar != ownBar)
            .Select(bar => Call(bar, "get_HeroId", optional: true))
            .Select(hero => ClassName(hero) == "Int32" ? Math.Max(0, IntValue(hero)) : 0).ToArray();
    }

    private static IntPtr[] ReadRoomChoiceBars(IntPtr room)
    {
        var box = Call(room, "get_Box", optional: true);
        if (box == IntPtr.Zero) return Array.Empty<IntPtr>();
        var values = Call(box, "get_Values", optional: true);
        if (values == IntPtr.Zero) values = box;
        var count = Call(values, "get_Count", optional: true);
        if (ClassName(count) != "Int32" || IntValue(count) is < 1 or > 4)
            return Array.Empty<IntPtr>();
        var item = FindMethod(IL2CPP.il2cpp_object_get_class(values), "get_Item", "System.Int32");
        // Collection interfaces return a boxed enumerator for value-type implementations.
        var enumerator = item == IntPtr.Zero
            ? Call(values, "System.Collections.IEnumerable.GetEnumerator", optional: true)
            : IntPtr.Zero;
        if (item == IntPtr.Zero && enumerator == IntPtr.Zero) return Array.Empty<IntPtr>();
        var enumeratorType = enumerator == IntPtr.Zero ? IntPtr.Zero : IL2CPP.il2cpp_object_get_class(enumerator);
        var moveNext = enumeratorType == IntPtr.Zero ? IntPtr.Zero : FindMethod(enumeratorType, "MoveNext", "");
        var current = enumeratorType == IntPtr.Zero ? IntPtr.Zero :
            FindMethod(enumeratorType, "System.Collections.IEnumerator.get_Current", "");
        if (item == IntPtr.Zero && (moveNext == IntPtr.Zero || current == IntPtr.Zero)) return Array.Empty<IntPtr>();
        var iterator = enumeratorType != IntPtr.Zero && IL2CPP.il2cpp_class_is_valuetype(enumeratorType)
            ? IL2CPP.il2cpp_object_unbox(enumerator) : enumerator;
        var result = new List<IntPtr>(4);
        for (var index = 0; index < IntValue(count); index++)
        {
            IntPtr bar;
            if (item != IntPtr.Zero)
            {
                var position = index;
                void* argument = &position;
                bar = Invoke(item, values, &argument);
            }
            else
            {
                var next = Invoke(moveNext, iterator, null);
                if (ClassName(next) != "Boolean" || !BoolValue(next)) break;
                bar = Invoke(current, iterator, null);
            }
            result.Add(bar);
        }
        return result.ToArray();
    }

    private IntPtr ReadGameLogicManager()
    {
        if (gameLogicClass == IntPtr.Zero)
        {
            var assemblies = Assemblies(IL2CPP.il2cpp_domain_get(), out var count);
            for (nuint index = 0; index < count && gameLogicClass == IntPtr.Zero; index++)
                gameLogicClass = IL2CPP.il2cpp_class_from_name(IL2CPP.il2cpp_assembly_get_image(assemblies[index]),
                    "GameLogic", "GameLogicManager");
            if (gameLogicClass == IntPtr.Zero) return IntPtr.Zero;
        }
        var field = IL2CPP.il2cpp_class_get_field_from_name(gameLogicClass, "_inst");
        if (field == IntPtr.Zero) return IntPtr.Zero;
        IntPtr manager = IntPtr.Zero;
        IL2CPP.il2cpp_field_static_get_value(field, &manager);
        return manager;
    }

    private IntPtr ReadCurrentRoom()
    {
        var manager = ReadGameLogicManager();
        if (manager == IntPtr.Zero) return IntPtr.Zero;
        var roomLogic = ReadField(manager, "<room>k__BackingField");
        if (roomLogic == IntPtr.Zero) return IntPtr.Zero;
        var controller = ReadField(roomLogic, "roomController");
        return controller == IntPtr.Zero ? IntPtr.Zero : ReadField(controller, "_LocalRoom");
    }
}
