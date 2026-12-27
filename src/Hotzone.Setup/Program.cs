using System.Diagnostics;
using System.Reflection;
using System.Runtime.Versioning;
using Hotzone.Core;

namespace Hotzone.Setup;

internal static class App
{
    /// <summary>설치된 앱 목록의 이름. Peddy가 이 이름으로 찾는다.</summary>
    public const string Name = "Hotzone Converter";
    public const string Exe = "HotzoneConverter.exe";
    public const string Uninstaller = "uninstall.exe";

    /// <summary>앱과 같은 버전 (Directory.Build.props).</summary>
    public static string Version { get; } =
        typeof(App).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

    private static string Local => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    /// <summary>설정과 기록이 있는 %LOCALAPPDATA%\HotzoneConverter와는 다른 폴더다.</summary>
    public static string Folder => Path.Combine(Local, "Programs", Name);

    public static void Log(string message)
    {
        try
        {
            var folder = Path.Combine(Local, "HotzoneConverter");
            Directory.CreateDirectory(folder);
            File.AppendAllText(Path.Combine(folder, "setup.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {Version} {message}\n");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } // 기록 때문에 설치를 멈추지 않는다
    }
}

/// <summary>
/// Hotzone-Converter-Setup.exe      묻고 설치한 뒤, 켤지 묻는다
/// Hotzone-Converter-Setup.exe /S   묻지 않고 설치한다. 켜져 있었으면 새 버전으로 다시 켠다
/// uninstall.exe [/S]               지운다 (설정과 기록은 남긴다)
///
/// 종료 코드: 0 성공, 2 앱이 켜져 있어 못 함(변환이 오래 걸리거나 0.3.0 이하), 1 그 밖의 실패나 취소.
/// 0이 아니면 쓰던 버전이 그대로 있다. 자세한 것은 %LOCALAPPDATA%\HotzoneConverter\setup.log.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class Program
{
    private const int Done = 0, Failed = 1, StillOn = 2;
    // Peddy는 설치 프로그램을 10분까지 기다린다. 그 안에 끝나야 한다
    private static readonly TimeSpan QuietConverting = TimeSpan.FromMinutes(7), QuietClosing = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan AskConverting = TimeSpan.FromSeconds(4), AskClosing = TimeSpan.FromSeconds(8);

    private static bool _quiet;

    [STAThread]
    private static int Main(string[] args)
    {
        _quiet = args.Any(a => a.ToLowerInvariant() is "/s" or "/silent");
        var payload = typeof(Program).Assembly.GetManifestResourceStream("payload.zip");
        try
        {
            Environment.CurrentDirectory = Path.GetTempPath(); // 바꿀 폴더 안에서 켜졌으면 그 폴더를 놓아준다
            using var one = new Mutex(false, @"Local\HotzoneConverter_Setup", out var first);
            if (payload is null) return Uninstall(args);
            if (!first)
            {
                Tell("설치 프로그램이 이미 켜져 있습니다.", Native.Info);
                return Failed;
            }
            return Install(payload);
        }
        catch (Exception ex)
        {
            App.Log($"실패: {ex}");
            Tell(payload is null ? $"지우지 못했습니다.\n\n{ex.Message}" : $"설치하지 못했습니다. 쓰던 버전은 그대로 있습니다.\n\n{Reason(ex)}", Native.Error);
            return Failed;
        }
    }

    // ---- 설치

    private static int Install(Stream payload)
    {
        var folder = new AppFolder(App.Folder, App.Exe) { Log = App.Log };
        var before = File.Exists(folder.Exe) ? Entries.InstalledVersion : null;
        var elsewhere = Unpacked(folder.Exe);
        App.Log($"설치 시작: {before ?? "없음"} → {App.Version}{(_quiet ? " (/S)" : "")}{(elsewhere is null ? "" : $", 압축을 풀어 쓰던 곳 {elsewhere}")}");
        if (!_quiet && Native.Ask(
                (before is null ? $"Hotzone Converter {App.Version} 버전을 설치할까요?" : $"Hotzone Converter {before} 버전을 {App.Version} 버전으로 바꿀까요?")
                + $"\n\n설치 위치: {App.Folder}\n설정과 작업 기록은 그대로 남습니다."
                + (elsewhere is null ? "" : $"\n압축을 풀어 쓰던 폴더({elsewhere})도 지우지 않습니다."),
                Title, Native.OkCancel | Native.Info) != Native.Ok)
            return Failed;

        folder.Recover();
        folder.Unpack(payload); // 오래 걸리는 일은 앱을 끄기 전에
        using var running = new RunningApps(App.Folder);
        try
        {
            if (!CloseApps(running)) { folder.Discard(); return StillOn; }
            folder.KeepUserFiles(before ?? "old");
            var undo = folder.Swap();
            try { Entries.Register(App.Folder, App.Version, App.Log); }
            catch
            {
                undo();
                throw;
            }
        }
        catch
        {
            folder.Discard();
            running.Release();
            Restart(running.WasOn); // 쓰던 것을 다시 켠다
            throw;
        }
        App.Log("설치 끝");
        running.Release();
        var on = running.WasOn is not null && Restart(folder.Exe);
        folder.Tidy();
        if (_quiet) return Done;

        var old = elsewhere is null ? "" :
            $"\n\n압축을 풀어 쓰던 폴더는 그대로 두었습니다. 앞으로는 시작 메뉴의 Hotzone Converter로 켜세요. 이 폴더는 지워도 됩니다.\n{elsewhere}";
        if (on) Tell($"{App.Version} 버전을 설치하고 다시 켰습니다.{old}", Native.Info);
        else if (Native.Ask($"설치가 끝났습니다. 시작 메뉴에서 'Hotzone Converter'로 찾을 수 있습니다.{old}\n\n지금 켤까요?", Title, Native.YesNo | Native.Info) == Native.Yes)
            Restart(folder.Exe);
        return Done;
    }

    /// <summary>앱이 스스로 끝나게 한다. 조용한 설치에서는 정해진 만큼 기다리고, 아니면 사용자에게 알린다.</summary>
    private static bool CloseApps(RunningApps running)
    {
        while (true)
        {
            var blocker = running.Close(_quiet ? QuietConverting : AskConverting, _quiet ? QuietClosing : AskClosing);
            if (blocker == Blocker.None) return true;
            App.Log($"앱이 켜져 있음: {blocker}");
            if (_quiet || Native.Ask(blocker switch
                {
                    Blocker.Converting => "파일을 변환하는 중입니다. 변환이 끝나면 [다시 시도]를 누르세요.",
                    Blocker.Older => "예전 버전의 Hotzone Converter가 켜져 있습니다.\n\n화면 오른쪽 아래 트레이에서 아이콘을 우클릭해 [종료]를 누른 뒤 [다시 시도]를 누르세요.",
                    _ => "Hotzone Converter가 닫히지 않습니다.\n\n트레이 아이콘을 우클릭해 [종료]를 누른 뒤 [다시 시도]를 누르세요.",
                }, Title, Native.RetryCancel | Native.Warning) != Native.Retry)
                return false;
        }
    }

    private static bool Restart(string? exe)
    {
        if (exe is null || !File.Exists(exe)) return false;
        try
        {
            var on = RunningApps.Start(exe, TimeSpan.FromSeconds(30));
            App.Log(on ? $"다시 켬: {exe}" : $"켰지만 30초 안에 답이 없음: {exe}");
            return true;
        }
        catch (Exception ex)
        {
            App.Log($"켜지 못함: {ex.Message}");
            return false;
        }
    }

    /// <summary>설치 전에 압축을 풀어 쓰던 폴더. 자동 실행에 적힌 곳, 없으면 README가 권하던 곳.</summary>
    private static string? Unpacked(string installed) =>
        new[] { Entries.Startup, Path.Combine(@"C:\Tools\HotzoneConverter", App.Exe) }
            .FirstOrDefault(p => p is not null && Path.GetFileName(p).Equals(App.Exe, StringComparison.OrdinalIgnoreCase)
                && !p.Equals(installed, StringComparison.OrdinalIgnoreCase) && File.Exists(p)) is { } exe
            ? Path.GetDirectoryName(exe) : null;

    // ---- 제거

    private static int Uninstall(string[] args)
    {
        // 앱 폴더 안의 exe는 자기 폴더를 지울 수 없다: 임시 폴더로 옮겨 가 거기서 한다
        var at = Array.IndexOf(args, "/from");
        if (at < 0) return MoveOut();
        if (at + 1 < args.Length && int.TryParse(args[at + 1], out var parent))
            try { using var process = Process.GetProcessById(parent); process.WaitForExit(10_000); }
            catch (ArgumentException) { } // 벌써 끝났다

        var folder = new AppFolder(App.Folder, App.Exe) { Log = App.Log };
        App.Log($"제거 시작{(_quiet ? " (/S)" : "")}");
        using var running = new RunningApps(App.Folder);
        if (!CloseApps(running)) return StillOn;
        var (failed, kept) = folder.Uninstall(App.Uninstaller);
        if (failed.Count > 0)
        {
            App.Log($"못 지운 것 {failed.Count}개: {failed[0]}");
            Tell($"다른 프로그램이 쓰고 있어 지우지 못한 파일이 있습니다. 그 프로그램을 닫고 다시 지워 주세요.\n\n{string.Join("\n", failed.Take(5))}", Native.Warning);
            return Failed;
        }
        Entries.Unregister(App.Folder);
        App.Log($"제거 끝, 남은 사용자 파일 {kept.Count}개");
        Tell("Hotzone Converter를 지웠습니다. 설정과 작업 기록은 남겨 두었습니다."
            + (kept.Count == 0 ? "" : $"\n\n직접 넣어 두신 파일이 있어 이 폴더는 남겼습니다.\n{App.Folder}"), Native.Info);
        return Done;
    }

    private static int MoveOut()
    {
        if (!Path.GetDirectoryName(Environment.ProcessPath!)!.Equals(App.Folder, StringComparison.OrdinalIgnoreCase))
        {
            Tell($"설치한 폴더에 있는 것만 지울 수 있습니다.\n{App.Folder}", Native.Info);
            return Failed;
        }
        if (!_quiet && Native.Ask("Hotzone Converter를 지울까요?\n\n설정과 작업 기록은 남습니다.", Title, Native.OkCancel | Native.Question) != Native.Ok)
            return Failed;
        var temp = Directory.CreateTempSubdirectory("hotzone-uninstall-").FullName;
        var copy = Path.Combine(temp, App.Uninstaller);
        File.Copy(Environment.ProcessPath!, copy);
        var start = new ProcessStartInfo(copy) { UseShellExecute = false, WorkingDirectory = temp };
        start.ArgumentList.Add("/from");
        start.ArgumentList.Add(Environment.ProcessId.ToString());
        if (_quiet) start.ArgumentList.Add("/S");
        Process.Start(start)!.Dispose();
        return Done;
    }

    // ---- 말하기

    private static string Title => $"{App.Name} {App.Version}";

    private static string Reason(Exception ex) => ex is FolderInUseException
        ? "다른 프로그램이 앱 폴더를 쓰고 있습니다. 그 폴더를 열어 둔 터미널이나 프로그램을 닫고 다시 해 주세요."
        : ex.Message;

    private static void Tell(string text, uint kind)
    {
        if (!_quiet) Native.Ask(text, Title, kind);
    }
}
