using System.Globalization;

internal static partial class Program
{
    private static readonly int SetupLanguage = CultureInfo.CurrentUICulture.Name switch
    {
        var name when name.StartsWith("ko", StringComparison.OrdinalIgnoreCase) => 0,
        var name when name.StartsWith("ja", StringComparison.OrdinalIgnoreCase) => 2,
        "zh-Hant" or "zh-TW" or "zh-HK" or "zh-MO" => 4,
        var name when name.StartsWith("zh", StringComparison.OrdinalIgnoreCase) => 3,
        _ => 1
    };

    private static string SetupText(string key) => (key switch
    {
        "GameFolder" => new[] { "아스트랄 파티 게임 폴더", "Astral Party game folder", "アストラルパーティーのゲームフォルダー", "星引擎游戏文件夹", "星引擎遊戲資料夾" },
        "InvalidFolder" => new[] { "AstralParty_INT.exe와 GameAssembly.dll이 있는 게임 폴더를 선택하세요.", "Select the game folder containing AstralParty_INT.exe and GameAssembly.dll.", "AstralParty_INT.exe と GameAssembly.dll があるゲームフォルダーを選択してください。", "请选择包含 AstralParty_INT.exe 和 GameAssembly.dll 的游戏文件夹。", "請選擇包含 AstralParty_INT.exe 和 GameAssembly.dll 的遊戲資料夾。" },
        "InvalidLoader" => new[] { "기존 로더 파일이 있지만 BepInEx 6 IL2CPP 설치로 확인되지 않았습니다. 기존 설치를 확인하세요.", "Existing loader files were found, but BepInEx 6 IL2CPP could not be verified. Check the existing installation.", "既存のローダーファイルがありますが、BepInEx 6 IL2CPP を確認できません。既存のインストールを確認してください。", "发现现有加载器文件，但无法确认 BepInEx 6 IL2CPP。请检查现有安装。", "發現現有載入器檔案，但無法確認 BepInEx 6 IL2CPP。請檢查現有安裝。" },
        "Existing" => new[] { "기존 BepInEx를 사용하고 Character Select DLL을 설치합니다.", "Install the Character Select DLL using the existing BepInEx installation.", "既存の BepInEx を使って Character Select DLL をインストールします。", "使用现有 BepInEx 安装 Character Select DLL。", "使用現有 BepInEx 安裝 Character Select DLL。" },
        "Fresh" => new[] { "공식 BepInEx 6 IL2CPP Windows x64 빌드 788과 Character Select DLL을 설치합니다.", "Install official BepInEx 6 IL2CPP Windows x64 build 788 and the Character Select DLL.", "公式の BepInEx 6 IL2CPP Windows x64 ビルド 788 と Character Select DLL をインストールします。", "安装官方 BepInEx 6 IL2CPP Windows x64 版本 788 和 Character Select DLL。", "安裝官方 BepInEx 6 IL2CPP Windows x64 版本 788 和 Character Select DLL。" },
        "Complete" => new[] { "설치가 완료됐습니다. Steam에서 게임을 실행하세요.", "Installation complete. Launch the game from Steam.", "インストールが完了しました。Steam からゲームを起動してください。", "安装完成。请从 Steam 启动游戏。", "安裝完成。請從 Steam 啟動遊戲。" },
        "CloseGame" => new[] { "게임을 종료한 다음 설치를 다시 실행하세요.", "Close the game and run Setup again.", "ゲームを終了してから、もう一度セットアップを実行してください。", "请关闭游戏并重新运行安装程序。", "請關閉遊戲並重新執行安裝程式。" },
        "MissingPlugin" => new[] { "설치 파일에 플러그인 DLL이 없습니다.", "The installer does not contain the plugin DLL.", "インストーラーにプラグイン DLL がありません。", "安装程序中缺少插件 DLL。", "安裝程式中缺少外掛 DLL。" },
        "Duplicate" => new[] { "Character Select DLL이 여러 곳에 있습니다. 한 사본만 남긴 뒤 다시 설치하세요.", "Multiple Character Select DLLs were found. Keep one copy and run Setup again.", "Character Select DLL が複数あります。一つだけ残してセットアップを再実行してください。", "找到多个 Character Select DLL。请仅保留一个副本，然后重新安装。", "找到多個 Character Select DLL。請僅保留一份副本，再重新安裝。" },
        "Checksum" => new[] { "BepInEx 다운로드의 SHA-256이 예상과 다릅니다.", "The BepInEx download failed SHA-256 verification.", "BepInEx のダウンロードが SHA-256 の検証に失敗しました。", "BepInEx 下载文件未通过 SHA-256 校验。", "BepInEx 下載檔案未通過 SHA-256 驗證。" },
        "Conflict" => new[] { "BepInEx 설치 파일이 기존 파일과 충돌합니다. ", "A BepInEx installation file conflicts with an existing file. ", "BepInEx のインストールファイルが既存のファイルと競合しています。 ", "BepInEx 安装文件与现有文件冲突。", "BepInEx 安裝檔案與現有檔案衝突。" },
        "Usage" => new[] { "사용법: Setup.exe [--game-dir <폴더> [--quiet]]", "Usage: Setup.exe [--game-dir <folder> [--quiet]]", "使い方: Setup.exe [--game-dir <フォルダー> [--quiet]]", "用法：Setup.exe [--game-dir <文件夹> [--quiet]]", "用法：Setup.exe [--game-dir <資料夾> [--quiet]]" },
        "Failed" => new[] { "설치에 실패했습니다.", "Installation failed.", "インストールに失敗しました。", "安装失败。", "安裝失敗。" },
        _ => throw new ArgumentOutOfRangeException(nameof(key))
    })[SetupLanguage];
}
