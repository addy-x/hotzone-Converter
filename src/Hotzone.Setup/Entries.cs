using System.Runtime.Versioning;
using Microsoft.Win32;

namespace Hotzone.Setup;

/// <summary>설치된 앱 목록, 시작 메뉴, 자동 실행. 모두 이 사용자 계정의 것(HKCU)이다.</summary>
[SupportedOSPlatform("windows")]
internal static class Entries
{
    private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + App.Name;
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    /// <summary>앱이 쓰는 이름 (Hotzone.App의 StartupRegistration).</summary>
    private const string RunName = "HotzoneConverter";

    private static string Link => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), App.Name + ".lnk");

    public static string? InstalledVersion => Read(UninstallKey, "DisplayVersion");

    /// <summary>자동 실행으로 등록된 exe. 없으면 null.</summary>
    public static string? Startup
    {
        get
        {
            var command = Read(RunKey, RunName)?.Trim();
            if (string.IsNullOrEmpty(command)) return null;
            return command[0] == '"' ? command[1..].Split('"')[0] : command;
        }
    }

    /// <summary>등록하고, 도로 물리는 방법을 돌려준다. 중간에 실패하면 스스로 물린다.</summary>
    public static Action Register(string folder, string version, Action<string> log)
    {
        var exe = Path.Combine(folder, App.Exe);
        var before = Snapshot(UninstallKey);
        var startup = Read(RunKey, RunName);
        void Undo()
        {
            Restore(UninstallKey, before);
            if (startup is not null) Write(RunKey, RunName, startup);
        }
        try
        {
            using (var key = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                var remove = $"\"{Path.Combine(folder, App.Uninstaller)}\"";
                key.SetValue("DisplayName", App.Name);
                key.SetValue("DisplayVersion", version);
                key.SetValue("DisplayIcon", exe);
                key.SetValue("Publisher", "ADER");
                key.SetValue("InstallLocation", folder);
                key.SetValue("UninstallString", remove);
                key.SetValue("QuietUninstallString", remove + " /S");
                key.SetValue("EstimatedSize", (int)(new DirectoryInfo(folder).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length) / 1024), RegistryValueKind.DWord);
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
            // 압축을 풀어 쓰던 앱이 켜 둔 자동 실행은 설치한 쪽으로 옮긴다. 꺼 두었으면 켜지 않는다
            // (처음 설치한 사람은 앱이 처음 켜질 때 스스로 등록한다)
            if (Startup is { } other && Path.GetFileName(other).Equals(App.Exe, StringComparison.OrdinalIgnoreCase)
                && !other.Equals(exe, StringComparison.OrdinalIgnoreCase))
            {
                Write(RunKey, RunName, $"\"{exe}\"");
                log($"자동 실행을 옮김: {other} → {exe}");
            }
        }
        catch
        {
            Undo();
            throw;
        }
        try { Native.CreateShortcut(Link, exe, "끌던 파일을 스페이스 한 번으로 변환"); }
        catch (Exception ex) { log($"시작 메뉴에 넣지 못함: {ex.Message}"); } // 없어도 앱은 쓸 수 있다
        return Undo;
    }

    public static void Unregister(string folder)
    {
        if (Startup is { } exe && exe.StartsWith(folder + "\\", StringComparison.OrdinalIgnoreCase))
            foreach (var name in new[] { RunKey, ApprovedKey })
                using (var key = Registry.CurrentUser.OpenSubKey(name, writable: true))
                    key?.DeleteValue(RunName, throwOnMissingValue: false);
        File.Delete(Link);
        Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, throwOnMissingSubKey: false);
    }

    private static string? Read(string path, string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(path);
        return key?.GetValue(name) as string;
    }

    private static void Write(string path, string name, string value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(path);
        key.SetValue(name, value);
    }

    private static List<(string, object, RegistryValueKind)>? Snapshot(string path)
    {
        using var key = Registry.CurrentUser.OpenSubKey(path);
        return key?.GetValueNames().Select(n => (n, key.GetValue(n)!, key.GetValueKind(n))).ToList();
    }

    private static void Restore(string path, List<(string Name, object Value, RegistryValueKind Kind)>? values)
    {
        Registry.CurrentUser.DeleteSubKeyTree(path, throwOnMissingSubKey: false);
        if (values is null) return;
        using var key = Registry.CurrentUser.CreateSubKey(path);
        foreach (var (name, value, kind) in values) key.SetValue(name, value, kind);
    }
}
