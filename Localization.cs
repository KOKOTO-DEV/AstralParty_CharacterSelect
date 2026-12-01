using System;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace AstralPartyHeroGroups;

internal sealed unsafe partial class PanelObserver
{
    private enum UiLanguage { Auto, Korean, English, Japanese, SimplifiedChinese, TraditionalChinese }
    private readonly ConfigEntry<UiLanguage> languageSetting;
    private UiLanguage detectedLanguage;
    private string displayedLanguage = "";
    internal Action<Func<Version, string>>? UpdateCheck { private get; set; }

    private UiLanguage EffectiveLanguage => languageSetting is not null && languageSetting.Value != UiLanguage.Auto
        ? languageSetting.Value : detectedLanguage != UiLanguage.Auto ? detectedLanguage : SystemUiLanguage;

    private static UiLanguage SystemUiLanguage => Application.systemLanguage switch
        {
            SystemLanguage.Korean => UiLanguage.Korean,
            SystemLanguage.Japanese => UiLanguage.Japanese,
            SystemLanguage.ChineseTraditional => UiLanguage.TraditionalChinese,
            SystemLanguage.ChineseSimplified => UiLanguage.SimplifiedChinese,
            _ => UiLanguage.English
        };

    private bool ModeAvailable(SortMode mode) => mode switch
    {
        SortMode.Custom => customOrder.Value.Split(',').Any(value =>
            TagKeys.Contains(value.Trim(), StringComparer.OrdinalIgnoreCase) ||
            GroupNames.Contains(value.Trim()) || LegacySeatKeys.Contains(value.Trim()) ||
            tagLabels.Any(label => label.Value.Length > 0 && label.Value == value.Trim())),
        SortMode.Manual => manualOrder.Value.Split(',').Any(value => int.TryParse(value, out var id) && id > 0),
        _ => true
    };

    private void DetectLanguage(IntPtr panel)
    {
        if (languageSetting.Value == UiLanguage.Auto && panel != IntPtr.Zero)
        {
            var root = Call(panel, "get_UIObject", optional: true);
            if (root != IntPtr.Zero)
            {
                // Inspect native UI text before adding our own labels.
                var text = string.Join(" ", VisibleDetailNodes(root)
                    .Where(node => !IsOurLabel(node))
                    .Select(node => TextValue(Call(node, "get_text", optional: true))));
                if (text.Any(c => c is >= '\uac00' and <= '\ud7a3'))
                    detectedLanguage = UiLanguage.Korean;
                else if (text.Any(c => c is >= '\u3041' and <= '\u3096' or >= '\u30a1' and <= '\u30fa' or >= '\uff66' and <= '\uff9d')
                    || text.Contains("選択", StringComparison.Ordinal))
                    detectedLanguage = UiLanguage.Japanese;
                else if (text.Contains("選擇") || text.Contains("檔案") || text.Contains("載入中"))
                    detectedLanguage = UiLanguage.TraditionalChinese;
                else if (text.Contains("选择") || text.Contains("确认") || text.Contains("档案") || text.Contains("加载中"))
                    detectedLanguage = UiLanguage.SimplifiedChinese;
                else if (!text.Any(c => c is >= '\u4e00' and <= '\u9fff') &&
                    (text.Contains("Select") || text.Contains("Profile") || text.Contains("Confirm")))
                    detectedLanguage = UiLanguage.English;
                // Shared kanji such as 確認 are not evidence of a language change.
            }
        }
        var language = EffectiveLanguage.ToString();
        if (displayedLanguage != language)
        {
            Detach();
            displayedLanguage = language;
            CompactRosterConfig(settingsFile);
        }
        if (panel != IntPtr.Zero && UpdateCheck is { } startUpdateCheck &&
            (languageSetting.Value != UiLanguage.Auto || detectedLanguage != UiLanguage.Auto || Time.unscaledTime >= 15f))
        {
            UpdateCheck = null;
            var selectedLanguage = EffectiveLanguage;
            startUpdateCheck(version => FormatUpdate(selectedLanguage, version));
        }
    }

    private static string FormatUpdate(UiLanguage language, Version version) => language switch
    {
        UiLanguage.Korean => $"Character Select {version} 버전을 사용할 수 있습니다.\n다운로드 페이지를 열까요? 설치 전 게임을 종료하세요.",
        UiLanguage.Japanese => $"Character Select {version} が利用できます。\nダウンロードページを開きますか？インストール前にゲームを終了してください。",
        UiLanguage.SimplifiedChinese => $"Character Select {version} 已发布。\n打开下载页面？请先退出游戏再安装。",
        UiLanguage.TraditionalChinese => $"Character Select {version} 已發布。\n開啟下載頁面？請先結束遊戲再安裝。",
        _ => $"Character Select {version} is available.\nOpen the download page? Close the game before installing."
    };

    private bool IsOurLabel(IntPtr node)
    {
        for (var parent = node; parent != IntPtr.Zero; parent = Call(parent, "get_parent", optional: true))
            if (parent == container) return true;
        return false;
    }

    private string Localized(int index) => (EffectiveLanguage switch
    {
        UiLanguage.Korean => KoreanLabels,
        UiLanguage.Japanese => JapaneseLabels,
        UiLanguage.SimplifiedChinese => ChineseLabels,
        UiLanguage.TraditionalChinese => TraditionalLabels,
        _ => EnglishLabels
    })[index];

    private static readonly string[] KoreanLabels = { "딜러", "서포터", "카드특화", "탱커", "랜덤", "정렬", "자리", "역할", "사용자", "수동", "기본" };
    private static readonly string[] EnglishLabels = { "Dealer", "Support", "Card", "Tank", "Random", "Sort", "Seat", "Role", "Custom", "Manual", "Default" };
    private static readonly string[] JapaneseLabels = { "火力", "支援", "カード", "タンク", "ランダム", "並び", "席順", "役割", "カスタム", "手動", "標準" };
    private static readonly string[] ChineseLabels = { "输出", "辅助", "卡牌", "坦克", "随机", "排序", "座位", "定位", "自定义", "手动", "默认" };
    private static readonly string[] TraditionalLabels = { "輸出", "輔助", "卡牌", "坦克", "隨機", "排序", "座位", "定位", "自訂", "手動", "預設" };
}
