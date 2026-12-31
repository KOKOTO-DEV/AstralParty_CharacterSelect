using System;
using System.Linq;
using BepInEx.Configuration;

namespace AstralPartyHeroGroups;

internal sealed unsafe partial class PanelObserver
{
    private void Apply140RecommendationDefaults(ConfigFile config)
    {
        var migrated = config.Bind("일반", "RecommendationDefaults140Migrated", false,
            "1.4.0 필수 시너지 및 이변 도서관 기본값 갱신 완료 여부입니다.");
        if (migrated.Value) return;
        var saveOnChange = config.SaveOnConfigSet;
        config.SaveOnConfigSet = false;
        try
        {
            // Do not override deliberately customized rules or an empty (disabled) list.
            var rules = requiredSynergies.Value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(rule => rule.Replace(" ", "")).ToArray();
            if (rules.Length == 2 && rules.Contains("121>102") && rules.Contains("113>123"))
                requiredSynergies.Value = (string)requiredSynergies.DefaultValue;

            var (preferred, excluded) = BindMapRules(82016);
            // Only upgrade the shipped 1.3.2–1.3.5 map defaults. Keep user edits and exclusions.
            var previous = ParseMapHeroIds(preferred.Value);
            if (previous.ToHashSet().SetEquals(new[] { 306, 305, 102, 122 }))
            {
                var blocked = ParseMapHeroIds(excluded.Value).ToHashSet();
                var additions = ParseMapHeroIds((string)preferred.DefaultValue)
                    .Where(id => !previous.Contains(id) && !blocked.Contains(id));
                preferred.Value = string.Join(", ", previous.Concat(additions));
            }

            migrated.Value = true;
            config.Save();
        }
        finally { config.SaveOnConfigSet = saveOnChange; }
    }

    private void Apply140ExpandedMapDefaults(ConfigFile config)
    {
        var migrated = config.Bind("일반", "RecommendationMapDefaults140ExpandedMigrated", false,
            "1.4.0 전체 협동 맵 추천 기본값 갱신 완료 여부입니다.");
        if (migrated.Value) return;
        var saveOnChange = config.SaveOnConfigSet;
        config.SaveOnConfigSet = false;
        try
        {
            // Existing empty lists on formerly unconfigured maps may be intentional.
            // New installations or absent entries receive BindMapRules defaults.
            var previousDefaults = new (int MapId, int[] Preferred)[]
            {
                (82007, new[] { 122, 118, 120 }),
                (82008, new[] { 122, 118, 120 }),
                (82010, new[] { 122, 118 }),
                (82012, new[] { 118, 122, 104 }),
                (82013, new[] { 119, 118, 110 }),
                (82014, new[] { 104, 122, 304, 124, 126, 110 }),
                (82015, new[] { 112, 123, 304, 110, 101, 120 }),
                (82017, new[] { 117, 119, 120, 122, 306 }),
                (83003, new[] { 112 }),
            };
            foreach (var (mapId, oldPreferred) in previousDefaults)
            {
                var (preferred, excluded) = BindMapRules(mapId);
                var current = ParseMapHeroIds(preferred.Value);
                // Preserve custom preferred lists (including explicit empty lists).
                if (!current.ToHashSet().SetEquals(oldPreferred)) continue;
                var blocked = ParseMapHeroIds(excluded.Value).ToHashSet();
                var additions = ParseMapHeroIds((string)preferred.DefaultValue)
                    .Where(id => !current.Contains(id) && !blocked.Contains(id));
                preferred.Value = string.Join(", ", current.Concat(additions));
            }
            // Initialize newly shipped presets only if no stored value exists.
            BindMapRules(83001);
            BindMapRules(83002);
            migrated.Value = true;
            config.Save();
        }
        finally { config.SaveOnConfigSet = saveOnChange; }
    }
}
