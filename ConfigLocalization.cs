using System;
using System.Text.RegularExpressions;

namespace AstralPartyHeroGroups;

internal sealed unsafe partial class PanelObserver
{
    private string ConfigDescriptionText(string key) => key switch
    {
        "조건 선택/Enabled" => EditorText("조건 선택 버튼을 표시합니다.", "Show the Team Pick button.", "条件選択ボタンを表示します。", "显示条件选择按钮。", "顯示條件選擇按鈕。"),
        "긴급 추천/Enabled" => EditorText("남은 시간이 5초일 때 긴급 추천을 사용합니다.", "Enable Emergency Pick at five seconds remaining.", "残り5秒で緊急推薦を有効にします。", "在剩余 5 秒时启用紧急推荐。", "在剩餘 5 秒時啟用緊急推薦。"),
        "긴급 추천/MinimumPerRole" => EditorText("역할별 목표 인원입니다 (1~4명).", "Target players per role (1–4).", "役割ごとの目標人数（1～4人）。", "每种定位的目标人数（1–4 人）。", "每種定位的目標人數（1–4 人）。"),
        "긴급 추천/Roles" => EditorText("게임 내 전체 설정에서 확인할 역할 태그를 선택할 수 있습니다.", "Choose the role tags to check in the in-game global settings.", "確認する役割タグはゲーム内の全体設定で選べます。", "可在游戏内全局设置中选择要检查的定位标签。", "可在遊戲內全域設定選擇要檢查的定位標籤。"),
        "EmergencySupports" => EditorText("긴급 추천 후보 캐릭터 ID입니다. 게임 내 개별 설정에서 바꿀 수 있습니다.", "Emergency Pick candidate IDs. Edit these in the in-game character settings.", "緊急推薦候補のキャラクター ID。ゲーム内の個別設定で変更できます。", "紧急推荐候选角色 ID，可在游戏内的角色设置中修改。", "緊急推薦候選角色 ID，可在遊戲內的角色設定中修改。"),
        "Combinations" => EditorText("+로 캐릭터 ID를 연결하고 조합은 세미콜론으로 구분합니다.", "Join character IDs with + and separate combinations with semicolons.", "キャラクター ID は + でつなぎ、組み合わせはセミコロンで区切ります。", "用 + 连接角色 ID，用分号分隔组合。", "用 + 連接角色 ID，用分號分隔組合。"),
        "DisabledCombinations" => EditorText("미사용 조합을 세미콜론으로 구분합니다.", "Separate disabled combinations with semicolons.", "無効な組み合わせはセミコロンで区切ります。", "用分号分隔停用的组合。", "用分號分隔停用的組合。"),
        "CombinationNames" => EditorText("게임 내 편집기에서 지정한 조합 이름입니다.", "Combination names saved by the in-game editor.", "ゲーム内エディターで保存した組み合わせ名。", "在游戏内编辑器中保存的组合名称。", "在遊戲內編輯器中儲存的組合名稱。"),
        "RequiredSynergies" => EditorText("의존 캐릭터 ID>필요 캐릭터 ID 형식이며 세미콜론으로 구분합니다. 빈 값은 사용하지 않습니다.", "Directional dependent ID>required ID rules, separated by semicolons. Leave empty to disable.", "依存するキャラID>必要なキャラIDをセミコロンで区切ります。空欄で無効。", "依赖角色ID>所需角色ID，以分号分隔。留空禁用。", "依賴角色ID>所需角色ID，以分號分隔。留空停用。"),
        "FixedSeatCombinations" => EditorText("내 자리와 같은 자리 태그를 요구하는 조합입니다.", "Combinations that require a matching seat tag.", "現在の席と一致するタグが必要な組み合わせ。", "要求当前座位标签匹配的组合。", "要求目前座位標籤相符的組合。"),
        "TagLabels" => EditorText("게임에 표시할 태그 이름입니다.", "Tag labels shown in game.", "ゲームに表示するタグ名。", "游戏中显示的标签名称。", "遊戲中顯示的標籤名稱。"),
        "TagIds" => EditorText("캐릭터 ID를 쉼표로 구분해 입력합니다.", "Enter comma-separated character IDs.", "キャラクター ID をコンマで区切ります。", "输入以逗号分隔的角色 ID。", "輸入以逗號分隔的角色 ID。"),
        "Mode" => EditorText("Default = 기본, Seat = 자리, Role = 역할, Custom = 사용자 지정, Manual = 수동", "Default = game order, Seat = seats first, Role = roles first, Custom = custom tags, Manual = character IDs.", "Default = 標準、Seat = 席順、Role = 役割、Custom = カスタムタグ、Manual = キャラクター ID。", "Default = 默认，Seat = 座位优先，Role = 定位优先，Custom = 自定义标签，Manual = 角色 ID。", "Default = 預設，Seat = 座位優先，Role = 定位優先，Custom = 自訂標籤，Manual = 角色 ID。"),
        "CustomOrder" => EditorText("태그 키 또는 표시명을 쉼표로 구분합니다. 빠진 태그는 기본 순서로 이어집니다.", "Separate tag keys or labels with commas. Missing tags follow in default order.", "タグのキーまたは表示名をコンマで区切ります。残りのタグは標準順になります。", "用逗号分隔标签键或名称，遗漏的标签按默认顺序追加。", "用逗號分隔標籤鍵或名稱，遺漏的標籤按預設順序附加。"),
        "ManualOrder" => EditorText("캐릭터 ID를 쉼표로 구분합니다. 빠진 캐릭터는 게임 순서로 이어집니다.", "Separate character IDs with commas. Missing characters follow in game order.", "キャラクター ID をコンマで区切ります。残りのキャラクターはゲーム標準順になります。", "用逗号分隔角色 ID，遗漏的角色按游戏顺序追加。", "用逗號分隔角色 ID，遺漏的角色按遊戲順序附加。"),
        "Language" => EditorText("Auto는 게임 표시 언어를 따릅니다. 언어를 선택하면 고정됩니다.", "Auto follows the game's display language. Choose a language to override it.", "Auto はゲームの表示言語に従います。言語を選ぶと固定できます。", "Auto 跟随游戏显示语言，也可选择固定语言。", "Auto 跟隨遊戲顯示語言，也可選擇固定語言。"),
        "RecommendationDiagnostics" => EditorText("추천 및 PvE 경고 판정 정보를 로그에 기록합니다.", "Log recommendation and PvE warning diagnostics.", "推薦と PvE 警告の判定情報をログに記録します。", "将推荐与 PvE 警告诊断写入日志。", "將推薦與 PvE 警告診斷寫入記錄。"),
        "Preferred" => EditorText("맵 추천(+3점) 캐릭터 ID를 쉼표로 구분합니다. 목록 순서는 점수에 영향을 주지 않습니다.", "Comma-separated map recommendations (+3 points); list order does not affect score.", "マップ推薦（+3点）のIDをコンマで区切ります。順序は得点に影響しません。", "逗号分隔地图推荐角色 ID（+3分），顺序不影响得分。", "逗號分隔地圖推薦角色 ID（+3分），順序不影響得分。"),
        "Excluded" => EditorText("맵 비추천(-3점) 캐릭터 ID를 쉼표로 구분합니다. 후보에서 제거하지 않습니다.", "Comma-separated discouraged character IDs (-3 points); does not remove candidates.", "マップ非推薦（-3点）のIDをコンマで区切ります。候補から除外しません。", "逗号分隔地图不推荐角色 ID（-3分），不移除候选。", "逗號分隔地圖不推薦角色 ID（-3分），不移除候選。"),
        "CheckForUpdates" => EditorText("게임을 시작할 때 GitHub에서 최신 정식 버전을 확인합니다.", "Check GitHub Releases for a newer stable version on startup.", "起動時に GitHub で最新の正式版を確認します。", "启动时在 GitHub 上检查最新正式版本。", "啟動時在 GitHub 上檢查最新正式版本。"),
        "Source" => EditorText("게임의 캐릭터 선택창에서 갱신됩니다.", "Updated from the in-game character selection screen.", "ゲームのキャラクター選択画面で更新されます。", "在游戏的角色选择界面中更新。", "在遊戲的角色選擇畫面中更新。"),
        "ManosabaCombinationsAdded" => EditorText("콜라보 기본 조합 추가 완료 여부입니다.", "Internal flag for the one-time crossover combination update.", "コラボ組み合わせの初回追加済みフラグ。", "联动组合的一次性更新标记。", "聯動組合的一次性更新標記。"),
        "DefaultTagsPending" => EditorText("첫 협동 선택창에서 기본 태그를 적용할지 나타내는 내부 값입니다.", "Internal flag for applying default tags on the first co-op selection screen.", "初回の協力選択画面で既定タグを適用するための内部フラグ。", "用于首次合作选人时应用默认标签的内部标记。", "用於首次合作選角時套用預設標籤的內部旗標。"),
        _ => ""
    };

    private string LocalizeConfigDescriptions(string content, string newline)
    {
        return Regex.Replace(content, @"(?m)^\[([^\r\n]+)\]\r?\n(?:(?!^\[)[\s\S])*", section =>
        {
            var name = section.Groups[1].Value;
            var sharedKey = name switch { "태그 이름" => "TagLabels", "캐릭터 ID" => "TagIds", _ => "" };
            var sharedWritten = false;
            return Regex.Replace(section.Value, @"(?m)(?:^## [^\r\n]*\r?\n)*(^([^#=\[\r\n]+?)[\t ]*=[^\r\n]*)", entry =>
            {
                var key = entry.Groups[2].Value.Trim();
                if (name == RosterSection && key == "Source") return "Source = " + ConfigDescriptionText("Source");
                var descriptionKey = sharedKey.Length != 0 ? sharedKey : key is "Enabled" or "MinimumPerRole" or "Roles"
                    ? name + "/" + key : key;
                var description = ConfigDescriptionText(descriptionKey);
                if (description.Length == 0) return entry.Value;
                if (sharedKey.Length != 0 && sharedWritten) return entry.Groups[1].Value;
                sharedWritten = true;
                return "## " + description + newline + entry.Groups[1].Value;
            });
        });
    }
}
