using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.Win32;

internal static partial class Program
{
    private const string Title = "Astral Party Character Select Setup";
    private const string GameExe = "AstralParty_INT.exe";
    private const string PluginDll = "AstralParty_CharacterSelect.dll";
    private const string BepInExUrl = "https://builds.bepinex.dev/projects/bepinex_be/788/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.788%2B5b766a3.zip";
    private const string BepInExHash = "F4CC496BD098A0DF4164B81E3737297707F13A47C2478DBA2F60EEFAB784817A";

    [STAThread]
    private static int Main(string[] args)
    {
        var unattended = args is ["--game-dir", _, "--quiet"];
        try
        {
            ApplicationConfiguration.Initialize();
            var game = args.Length switch
            {
                0 => PickFolder(),
                2 when args[0] == "--game-dir" => args[1],
                3 when unattended => args[1],
                _ => throw new ArgumentException(SetupText("Usage"))
            };
            if (game == null) return 0;
            game = Path.GetFullPath(game);
            if (!IsGameFolder(game)) throw new IOException(SetupText("InvalidFolder"));
            RejectRunningGame(game);

            var bepinex = Path.Combine(game, "BepInEx");
            var existing = File.Exists(Path.Combine(bepinex, "core", "BepInEx.Unity.IL2CPP.dll")) &&
                File.Exists(Path.Combine(bepinex, "core", "BepInEx.Core.dll")) &&
                File.Exists(Path.Combine(game, "doorstop_config.ini"));
            if (!existing && (Directory.Exists(Path.Combine(bepinex, "core")) ||
                File.Exists(Path.Combine(game, "winhttp.dll")) || File.Exists(Path.Combine(game, "doorstop_config.ini"))))
                throw new IOException(SetupText("InvalidLoader"));

            var summary = existing ? SetupText("Existing")
                : SetupText("Fresh");
            if (!unattended && MessageBox.Show(summary + "\n\n" + game, Title,
                MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK) return 0;

            Install(game, existing);
            if (!unattended) MessageBox.Show(SetupText("Complete"), Title);
            return 0;
        }
        catch (Exception error)
        {
            if (!unattended) MessageBox.Show(SetupText("Failed") + "\n\n" + error.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            else Console.Error.WriteLine(error.Message);
            return 1;
        }
    }

    private static string? PickFolder()
    {
        using var picker = new FolderBrowserDialog
        {
            Description = SetupText("GameFolder"),
            UseDescriptionForTitle = true,
            SelectedPath = FindSteamGame() ?? ""
        };
        return picker.ShowDialog() == DialogResult.OK ? picker.SelectedPath : null;
    }

    private static string? FindSteamGame()
    {
        var steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
        if (string.IsNullOrWhiteSpace(steam)) return null;
        var libraries = new List<string> { steam };
        var folders = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
        if (File.Exists(folders))
        {
            foreach (Match match in Regex.Matches(File.ReadAllText(folders), "\"path\"\\s+\"([^\"]+)\""))
                libraries.Add(match.Groups[1].Value.Replace(@"\\", @"\"));
        }
        foreach (var library in libraries)
        {
            var root = Path.Combine(library, "steamapps", "common", "Astral Party");
            if (!Directory.Exists(root)) continue;
            if (IsGameFolder(root)) return root;
            var match = Directory.EnumerateDirectories(root).FirstOrDefault(IsGameFolder);
            if (match != null) return match;
        }
        return null;
    }

    private static bool IsGameFolder(string path) =>
        File.Exists(Path.Combine(path, GameExe)) && File.Exists(Path.Combine(path, "GameAssembly.dll"));

    private static void RejectRunningGame(string game)
    {
        foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(GameExe)))
        {
            using (process)
            {
                if (!process.HasExited && string.Equals(process.MainModule?.FileName,
                    Path.Combine(game, GameExe), StringComparison.OrdinalIgnoreCase))
                    throw new IOException(SetupText("CloseGame"));
            }
        }
    }

    private static void Install(string game, bool existing)
    {
        using var plugin = Assembly.GetExecutingAssembly().GetManifestResourceStream("CharacterSelect.Plugin.dll")
            ?? throw new IOException(SetupText("MissingPlugin"));
        var plugins = Path.Combine(game, "BepInEx", "plugins");
        var matches = Directory.Exists(plugins)
            ? Directory.GetFiles(plugins, PluginDll, SearchOption.AllDirectories)
            : [];
        if (matches.Length > 1)
            throw new IOException(SetupText("Duplicate"));
        var target = matches.SingleOrDefault() ?? Path.Combine(plugins, "AstralParty_CharacterSelect", PluginDll);
        var created = new List<string>();
        string? archive = null;
        string? staged = null;
        try
        {
            if (!existing)
            {
                archive = Path.GetTempFileName();
                using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
                using (var download = http.GetStreamAsync(BepInExUrl).GetAwaiter().GetResult())
                using (var file = File.Create(archive))
                    download.CopyTo(file);
                using (var file = File.OpenRead(archive))
                    if (!Convert.ToHexString(SHA256.HashData(file)).Equals(BepInExHash, StringComparison.Ordinal))
                        throw new IOException(SetupText("Checksum"));
            }

            RejectRunningGame(game);
            if (archive != null) InstallBepInEx(archive, game, created);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            staged = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            using (var file = File.Create(staged)) plugin.CopyTo(file);
            File.Move(staged, target, overwrite: true);
        }
        catch
        {
            foreach (var path in created.AsEnumerable().Reverse()) File.Delete(path);
            throw;
        }
        finally
        {
            if (archive != null) File.Delete(archive);
            if (staged != null) File.Delete(staged);
        }
    }

    private static void InstallBepInEx(string archive, string game, List<string> created)
    {
        using var zip = ZipFile.OpenRead(archive);
        var root = Path.TrimEndingDirectorySeparator(game) + Path.DirectorySeparatorChar;
        var files = zip.Entries.Where(entry => entry.Name.Length > 0)
            .Select(entry => (Entry: entry, Path: Path.GetFullPath(Path.Combine(root, entry.FullName)))).ToArray();
        foreach (var file in files)
            if (!file.Path.StartsWith(root, StringComparison.OrdinalIgnoreCase) || File.Exists(file.Path))
                throw new IOException(SetupText("Conflict") + file.Entry.FullName);
        foreach (var file in files)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file.Path)!);
            using var output = new FileStream(file.Path, FileMode.CreateNew);
            created.Add(file.Path);
            using var input = file.Entry.Open();
            input.CopyTo(output);
        }
    }
}
