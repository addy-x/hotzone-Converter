using System.Diagnostics;
using System.Runtime.Versioning;
using Hotzone.Core;

namespace Hotzone.Setup;

/// <summary>왜 아직 바꿀 수 없는지.</summary>
internal enum Blocker
{
    None,
    /// <summary>변환하는 중 (앱, 또는 앱 폴더의 hzc·FFmpeg).</summary>
    Converting,
    /// <summary>끝내 달라는 신호를 모르는 0.3.0 이하. 사람이 트레이에서 끝내야 한다.</summary>
    Older,
    /// <summary>신호를 받고도 끝나지 않는다.</summary>
    Stuck,
}

/// <summary>켜져 있는 앱을 찾고, 스스로 끝내 달라고 한다. 강제로 끄지 않는다.</summary>
[SupportedOSPlatform("windows")]
internal sealed class RunningApps(string folder) : IDisposable
{
    private readonly int _session = Process.GetCurrentProcess().SessionId;
    private EventWaitHandle? _quit;

    /// <summary>처음에 켜져 있던 앱의 exe. 끝난 다음 다시 켤지 정하는 데 쓴다. 꺼져 있었으면 null.</summary>
    public string? WasOn { get; private set; }

    /// <summary>모두 끝나면 None (그사이 누가 앱을 켜도 바로 끝나게 신호는 켜 둔다). <paramref name="converting"/>까지는 변환을, <paramref name="closing"/>까지는 앱이 닫히기를 기다린다.</summary>
    public Blocker Close(TimeSpan converting, TimeSpan closing)
    {
        var started = Stopwatch.GetTimestamp();
        var idleSince = started;
        while (true)
        {
            var paths = Find();
            var app = paths.Find(p => IsApp(p));
            WasOn ??= app;
            var knows = Mutex.TryOpenExisting(AppSignals.Running, out var mutex);
            mutex?.Dispose();
            if (paths.Count == 0 && !knows) return Blocker.None;

            if (knows && _quit is null && EventWaitHandle.TryOpenExisting(AppSignals.Quit, out _quit)) _quit.Set();
            var busy = IsSet(AppSignals.Busy) || paths.Exists(p => !IsApp(p));
            if (busy) idleSince = Stopwatch.GetTimestamp();
            var limit = knows ? closing : TimeSpan.FromSeconds(3); // 신호를 모르는 앱은 막 끝나는 중이 아니면 기다려도 소용없다
            if (busy ? Stopwatch.GetElapsedTime(started) > converting : Stopwatch.GetElapsedTime(idleSince) > limit)
            {
                Release();
                return busy ? Blocker.Converting : knows ? Blocker.Stuck : Blocker.Older;
            }
            Thread.Sleep(200);
        }
    }

    /// <summary>설치한 앱을 켜고, 켜졌다고 할 때까지 기다린다. Peddy가 그사이 하나를 더 켜지 않게.</summary>
    public static bool Start(string exe, TimeSpan patience)
    {
        // 작업 폴더를 앱 폴더로 두면 다음 업데이트 때 그 폴더를 바꿀 수 없다
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = home })?.Dispose();
        return SpinWait.SpinUntil(() =>
        {
            Thread.Sleep(100);
            if (!Mutex.TryOpenExisting(AppSignals.Running, out var mutex)) return false;
            mutex.Dispose();
            return true;
        }, patience);
    }

    public void Dispose() => Release();

    /// <summary>끝내 달라던 것을 물린다. 다시 켜기 전에 꼭 부른다: 켜 둔 채면 새로 켠 앱도 바로 끝난다.</summary>
    public void Release()
    {
        _quit?.Reset();
        _quit?.Dispose();
        _quit = null;
    }

    /// <summary>내 세션에서 도는 앱(어느 폴더에 있든)과, 앱 폴더 안의 다른 프로그램.</summary>
    private List<string> Find()
    {
        var found = new List<string>();
        foreach (var process in Process.GetProcesses())
            using (process)
            {
                try
                {
                    if (process.Id == Environment.ProcessId || process.SessionId != _session) continue;
                }
                catch (InvalidOperationException) { continue; } // 막 끝났다
                if (Native.ProcessPath(process.Id) is { } path && (IsApp(path) || path.StartsWith(folder + "\\", StringComparison.OrdinalIgnoreCase)))
                    found.Add(path);
            }
        return found;
    }

    private static bool IsApp(string path) => Path.GetFileName(path).Equals(App.Exe, StringComparison.OrdinalIgnoreCase);

    private static bool IsSet(string name)
    {
        if (!EventWaitHandle.TryOpenExisting(name, out var signal)) return false;
        using (signal) return signal.WaitOne(0);
    }
}
