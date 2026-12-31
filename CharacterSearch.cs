using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace AstralPartyHeroGroups;

internal sealed unsafe partial class PanelObserver
{
    private const float SearchWidthInButtons = 2.1f;
    private IntPtr searchInput;
    private Rect searchBounds;
    private bool searchFocused;
    private bool selectSearchText;
    private string lastSearch = "";
    private int lastSearchId;
    private int pendingSearchId;
    private int searchDeadline;

    private void AddSearchField(IntPtr host, float height)
    {
        var type = FindFairyType("GTextInput");
        if (type == IntPtr.Zero) return;
        var width = buttonWidth * SearchWidthInButtons;
        const float x = 0;
        searchBounds = new Rect(x, 0, width, height);
        AddMapTileShape(host, x, 0, width, height, Color.white,
            height * 0.055f, new Color(0.38f, 0.19f, 0.47f), height * 0.26f);
        var input = Create(type);
        AddChild(host, input);
        FloatPair(input, "SetXY", x + height * 0.25f, height * 0.06f);
        FloatPair(input, "SetSize", width - height * 0.5f, height * 0.88f);
        var format = Call(input, "get_textFormat");
        SetIntField(format, "size", Math.Max(1, (int)(height * 0.58f)));
        void* style = (void*)format;
        Exact(input, "set_textFormat", "FairyGUI.TextFormat", &style);
        byte enabled = 1;
        void* flag = &enabled;
        Exact(input, "set_singleLine", "System.Boolean", &flag);
        void* prompt = (void*)IL2CPP.ManagedStringToIl2Cpp(EditorText(
            "캐릭터 검색", "Search heroes", "キャラ検索", "搜索角色", "搜尋角色"));
        Exact(input, "set_promptText", "System.String", &prompt);
        searchInput = input;
    }

    private void UpdateSearch(IntPtr panel, IntPtr confirm, IntPtr list, int[] order,
        Dictionary<int, IntPtr> rows, bool virtualList, bool listMatches, bool clicked, bool enter)
    {
        if (clicked)
        {
            var mouse = Input.mousePosition;
            var point = TransformPoint(container, "GlobalToLocal", new Vector2(mouse.x, Screen.height - mouse.y));
            searchFocused = searchBounds.Contains(point);
            pendingSearchId = 0;
            selectSearchText = searchFocused && lastSearchId != 0;
            if (searchFocused) Call(searchInput, "RequestFocus", optional: true);
            return;
        }
        if (selectSearchText)
        {
            selectSearchText = false;
            SelectSearchText();
        }
        if (enter && listMatches && string.IsNullOrEmpty(Input.compositionString))
        {
            var query = TextValue(Call(searchInput, "get_text")).Trim();
            if (query.Length == 0) return;
            var matches = order.Where(id => IsEligibleForPick(panel, rows[id], id))
                .Where(id => CombinationHeroName(id).Contains(query, StringComparison.OrdinalIgnoreCase)
                || ShortCombinationHeroName(id).Contains(query, StringComparison.OrdinalIgnoreCase)
                || DetailNames.Any(pair => pair.Value == id && pair.Key.Contains(query, StringComparison.OrdinalIgnoreCase)))
                .ToArray();
            if (matches.Length == 0) return;
            var previous = query.Equals(lastSearch, StringComparison.OrdinalIgnoreCase)
                ? Array.IndexOf(matches, lastSearchId) : -1;
            pendingSearchId = matches[(previous + 1) % matches.Length];
            searchDeadline = Time.frameCount + 10;
            var index = Array.IndexOf(order, pendingSearchId);
            if (virtualList)
            {
                byte off = 0;
                void** args = stackalloc void*[3] { &index, &off, &off };
                Exact(list, "ScrollToView", "System.Int32,System.Boolean,System.Boolean", args);
            }
            else
            {
                var pane = Call(list, "get_scrollPane", optional: true);
                if (pane != IntPtr.Zero)
                {
                    var row = ChildAt(list, index);
                    byte off = 0;
                    void** args = stackalloc void*[3] { (void*)row, &off, &off };
                    Exact(pane, "ScrollToView", "FairyGUI.GObject,System.Boolean,System.Boolean", args);
                }
            }
            return;
        }
        if (pendingSearchId == 0) return;
        if (!listMatches || Time.frameCount > searchDeadline)
        {
            pendingSearchId = 0;
            return;
        }
        var item = Array.IndexOf(order, pendingSearchId);
        if (item < 0) return;
        void* argument = &item;
        var child = virtualList ? IntValue(Call(list, "ItemIndexToChildIndex", &argument)) : item;
        if (child < 0 || child >= IntValue(Call(list, "get_numChildren"))) return;
        var card = ChildAt(list, child);
        if (ClassName(card) != "UIRoomHero_Button_SelectHero_2" || !MatchesHero(card, pendingSearchId) ||
            !BoolValue(Call(card, "get_visible")) || !BoolValue(Call(card, "get_onStage"))) return;
        var heroId = pendingSearchId;
        pendingSearchId = 0;
        if (!BoolValue(Call(confirm, "get_touchable")) || !IsEligibleForPick(panel, rows[heroId], heroId)) return;
        var room = ReadCurrentRoom();
        var self = Call(room, "GetSelfInfo", optional: true);
        var alreadySelected = self != IntPtr.Zero && ReadOwnChoice(room, self) == heroId;
        if (!alreadySelected && !SelectRow(panel, list, item, heroId, virtualList)) return;
        ClearConditionalSelection();
        lastSearch = TextValue(Call(searchInput, "get_text")).Trim();
        lastSearchId = heroId;
    }

    private void SelectSearchText()
    {
        var length = TextValue(Call(searchInput, "get_text")).Length;
        if (length == 0) return;
        var start = 0;
        void** args = stackalloc void*[2] { &start, &length };
        foreach (var target in new[] { searchInput, Call(searchInput, "get_textField", optional: true) })
        {
            if (target == IntPtr.Zero) continue;
            var type = IL2CPP.il2cpp_object_get_class(target);
            var method = FindMethod(type, "SetSelection", "System.Int32,System.Int32");
            if (method != IntPtr.Zero)
            {
                Invoke(method, target, args);
                return;
            }
            method = FindMethod(type, "SelectAll", "");
            if (method == IntPtr.Zero) continue;
            Invoke(method, target, null);
            return;
        }
    }
}
