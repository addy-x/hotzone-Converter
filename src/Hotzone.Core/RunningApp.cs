using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Hotzone.Core;

/// <summary>
/// 켜져 있는 앱과 설치 프로그램(Hotzone.Setup)이 주고받는 신호. 이름 있는 Windows 개체만 쓴다 (네트워크·파일 없음).
/// 이름을 바꾸면 이미 깔린 앱을 새 설치 프로그램이 알아보지 못한다. <see cref="Running"/>은 Peddy도 본다.
/// </summary>
public static class AppSignals
{
    /// <summary>앱이 켜져 있는 동안만 있는 뮤텍스.</summary>
    public const string Running = @"Local\HotzoneConverter_SingleInstance";
    /// <summary>설치 프로그램이 켜 두면 앱이 하던 변환을 마치고 스스로 끝난다. 다시 끄면 없던 일이 된다.</summary>
    public const string Quit = @"Local\HotzoneConverter_Quit";
    /// <summary>변환하는 동안 켜져 있다.</summary>
    public const string Busy = @"Local\HotzoneConverter_Busy";
    /// <summary>앱을 한 번 더 켰을 때, 켜져 있던 쪽이 환경설정을 연다.</summary>
    public const string Show = @"Local\HotzoneConverter_Show";
}

/// <summary>켜져 있는 앱 쪽: 하나만 켜지게 하고, 설치 프로그램이 끝내 달라고 하면 변환이 끝난 뒤에 알린다.</summary>
[SupportedOSPlatform("windows")]
public sealed class RunningApp : IDisposable
{
    private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(200);

    private readonly object _gate = new();
    private readonly Mutex _mutex;
    private readonly EventWaitHandle _quit = new(false, EventResetMode.ManualReset, AppSignals.Quit);
    private readonly EventWaitHandle _busy = new(false, EventResetMode.ManualReset, AppSignals.Busy);
    private readonly EventWaitHandle _show = new(false, EventResetMode.AutoReset, AppSignals.Show);
    private readonly ManualResetEvent _stop = new(false);
    private readonly TimeSpan _grace;
    private int _jobs;
    private long _idleSince;

    private RunningApp(Mutex mutex, TimeSpan grace)
    {
        _mutex = mutex;
        _grace = grace;
        _idleSince = Stopwatch.GetTimestamp() - Stopwatch.Frequency * 60;
        _busy.Reset();
    }

    /// <summary>이미 켜져 있으면 null. <paramref name="grace"/>: 변환이 끝난 뒤 결과를 볼 수 있게 끝내기 전에 두는 시간.</summary>
    public static RunningApp? TryStart(TimeSpan? grace = null)
    {
        var mutex = new Mutex(false, AppSignals.Running, out var first);
        if (first) return new RunningApp(mutex, grace ?? TimeSpan.FromSeconds(3));
        mutex.Dispose();
        return null;
    }

    /// <summary>켜져 있는 앱에게 환경설정을 열어 달라고 한다.</summary>
    public static void ShowOther()
    {
        if (!EventWaitHandle.TryOpenExisting(AppSignals.Show, out var show)) return;
        using (show)
        {
            AllowSetForegroundWindow(-1); // 저쪽 창이 앞으로 나올 수 있게
            show.Set();
        }
    }

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int processId);

    public bool IsBusy { get { lock (_gate) return _jobs > 0; } }

    /// <summary>변환 하나가 도는 동안 쥐고 있는다.</summary>
    public IDisposable Working()
    {
        lock (_gate)
            if (_jobs++ == 0) _busy.Set();
        return new Job(this);
    }

    /// <summary>
    /// 신호를 기다리기 시작한다. 콜백은 이 클래스의 스레드에서 불린다.
    /// <paramref name="quit"/>: 끝내도 될 때. 그사이 새 변환이 시작돼 못 끝냈으면 false를 돌려주면 다시 기다린다.
    /// <paramref name="waiting"/>: 끝내 달라고 했는데 변환 중이라 기다릴 때 한 번.
    /// </summary>
    public void Listen(Func<bool> quit, Action waiting, Action show) =>
        new Thread(() => Loop(quit, waiting, show)) { IsBackground = true, Name = "signals" }.Start();

    private void Loop(Func<bool> quit, Action waiting, Action show)
    {
        try { Wait(quit, waiting, show); }
        catch (OperationCanceledException) { } // 앱이 이미 끝나는 중
    }

    private void Wait(Func<bool> quit, Action waiting, Action show)
    {
        WaitHandle[] handles = [_stop, _quit, _show];
        while (true)
        {
            switch (WaitHandle.WaitAny(handles))
            {
                case 0: return;
                case 2: show(); continue;
            }
            var told = false;
            while (_quit.WaitOne(0)) // 설치 프로그램이 그만두면 꺼진다
            {
                if (Rested()) { if (quit()) return; }
                else if (!told && IsBusy) { told = true; waiting(); }
                if (_stop.WaitOne(Poll)) return;
            }
        }
    }

    private bool Rested() { lock (_gate) return _jobs == 0 && Stopwatch.GetElapsedTime(_idleSince) >= _grace; }

    private void Done()
    {
        lock (_gate)
        {
            if (--_jobs > 0) return;
            _idleSince = Stopwatch.GetTimestamp();
            _busy.Reset();
        }
    }

    /// <summary>프로세스가 끝나기 직전에만 부른다. 핸들은 듣는 스레드가 아직 쓸 수 있어 Windows가 거두게 둔다.</summary>
    public void Dispose()
    {
        _stop.Set();
        _mutex.Dispose();
    }

    private sealed class Job(RunningApp app) : IDisposable
    {
        private int _done;
        public void Dispose() { if (Interlocked.Exchange(ref _done, 1) == 0) app.Done(); }
    }
}
