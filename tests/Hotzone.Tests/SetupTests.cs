extern alias setup;
using System.IO.Compression;
using setup::Hotzone.Setup;

namespace Hotzone.Tests;

/// <summary>설치 프로그램이 앱 폴더를 바꾸는 부분. 실패해도 쓰던 버전이 온전히 남아야 한다.</summary>
public sealed class SetupTests : IDisposable
{
    private const string Exe = "HotzoneConverter.exe";
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(600);

    private readonly TempDir _dir = new();
    private string Target => Beside("Hotzone Converter");
    private string Beside(string name) => Path.Combine(_dir.Path, name.Replace('/', Path.DirectorySeparatorChar));

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void 업데이트하면_새_파일로_바뀌고_예전에만_있던_파일은_없어진다()
    {
        Install("1", ("only-old.dll", "x"));
        Install("2");
        AssertVersion("2");
        Assert.False(File.Exists(At("only-old.dll")));
        AssertNothingLeft();
    }

    [Fact]
    public void 사용자가_넣은_파일과_바꿔_끼운_FFmpeg를_버리지_않는다()
    {
        Install("1");
        Write(At("메모/내 파일.txt"), "mine");
        Write(At("tools/ffmpeg/ffmpeg.exe"), "my ffmpeg");
        Install("2");
        AssertVersion("2");
        Assert.Equal("mine", File.ReadAllText(At("메모/내 파일.txt")));
        Assert.Equal("ffmpeg 2", File.ReadAllText(At("tools/ffmpeg/ffmpeg.exe")));
        Assert.Equal("my ffmpeg", File.ReadAllText(At("replaced-files/old/tools/ffmpeg/ffmpeg.exe")));
        Install("3");
        Assert.Equal("my ffmpeg", File.ReadAllText(At("replaced-files/old/tools/ffmpeg/ffmpeg.exe")));
    }

    [Fact]
    public void zip을_덮어_풀었던_폴더는_바뀐_파일을_모아_두지_않는다()
    {
        Install("1");
        foreach (var (name, text) in Files("1b")) Write(At(name), text);
        Install("2");
        AssertVersion("2");
        Assert.False(Directory.Exists(At("replaced-files")));
    }

    [Theory]
    [InlineData(1500)]
    [InlineData(3000)]
    public void 파일이_잠깐_잡혀_있으면_기다렸다_바꾼다(int milliseconds)
    {
        Install("1");
        var until = DateTime.UtcNow.AddMilliseconds(milliseconds);
        var tries = 0;
        Swap("2", TimeSpan.FromSeconds(15), (from, to) =>
        {
            if (DateTime.UtcNow < until) { tries++; throw new IOException("잡혀 있음"); }
            Directory.Move(from, to);
        });
        Assert.True(tries > 1);
        AssertVersion("2");
        AssertNothingLeft();
    }

    [Theory]
    [InlineData(1500)]
    [InlineData(3000)]
    public void 새_파일이_잠깐_잡혀_있어도_기다렸다_바꾼다(int milliseconds)
    {
        Install("1");
        DateTime? until = null;
        Swap("2", TimeSpan.FromSeconds(15), (from, to) =>
        {
            if (from.EndsWith(".new") && DateTime.UtcNow < (until ??= DateTime.UtcNow.AddMilliseconds(milliseconds))) throw new UnauthorizedAccessException("백신");
            Directory.Move(from, to);
        });
        AssertVersion("2");
        AssertNothingLeft();
    }

    [Fact]
    public void 쓰던_파일이_끝내_안_풀리면_쓰던_버전이_그대로다()
    {
        Install("1");
        Assert.Throws<FolderInUseException>(() => Swap("2", Short, (_, _) => throw new IOException("잡혀 있음")));
        AssertVersion("1");
        AssertNothingLeft();
    }

    [Fact]
    public void 새_파일이_끝내_안_풀리면_쓰던_버전으로_되돌린다()
    {
        Install("1");
        Write(At("mine.txt"), "mine");
        Assert.Throws<FolderInUseException>(() => Swap("2", Short, (from, to) =>
        {
            if (from.EndsWith(".new")) throw new IOException("백신");
            Directory.Move(from, to);
        }));
        AssertVersion("1");
        Assert.Equal("mine", File.ReadAllText(At("mine.txt")));
        AssertNothingLeft();
    }

    [Fact]
    public void 되돌릴_때_이름도_못_바꾸면_복사해서_되돌린다()
    {
        Install("1");
        Assert.Throws<FolderInUseException>(() => Swap("2", Short, (from, to) =>
        {
            if (from != Target) throw new IOException("백신");
            Directory.Move(from, to);
        }));
        AssertVersion("1");
        Install("3"); // 남은 예전 폴더가 다음 설치를 막지 않는다
        AssertVersion("3");
        AssertNothingLeft();
    }

    [Fact]
    public void 되돌리는_동안_누가_빈_폴더를_만들어도_쓰던_버전이_한_칸_안으로_들어가지_않는다()
    {
        Install("1");
        Assert.Throws<FolderInUseException>(() => Swap("2", Short, (from, to) =>
        {
            if (from.EndsWith(".new")) { Directory.CreateDirectory(to); throw new IOException("백신"); }
            Directory.Move(from, to);
        }));
        AssertVersion("1");
        AssertNothingLeft();
    }

    [Fact]
    public void 푸는_중에_실패하면_쓰던_버전을_건드리지_않는다()
    {
        Install("1");
        var bytes = Zip("2").ToArray();
        for (var i = 40; i < 90; i++) bytes[i] ^= 0x5A; // 첫 파일의 내용이 깨진 설치 파일
        Assert.ThrowsAny<Exception>(() => Folder(Short).Unpack(new MemoryStream(bytes)));
        Assert.ThrowsAny<Exception>(() => Folder(Short).Unpack(new Broken(Zip("2").ToArray())));
        AssertVersion("1");
        AssertNothingLeft();
    }

    [Fact]
    public void 앱이_안_든_설치_파일은_설치하지_않는다()
    {
        Install("1");
        Assert.Throws<InvalidDataException>(() => Folder(Short).Unpack(Zip(("readme.txt", "x"))));
        Assert.Throws<InvalidDataException>(() => Folder(Short).Unpack(Zip((Exe, "x"), ("../밖.txt", "x"))));
        Assert.False(File.Exists(Beside("밖.txt")));
        AssertVersion("1");
        AssertNothingLeft();
    }

    [Fact]
    public void 바꾸다_전원이_꺼졌으면_다음에_되돌린다()
    {
        Install("1");
        Directory.Move(Target, Target + ".old");
        Folder(Short).Recover();
        AssertVersion("1");

        Directory.Move(Target, Target + ".old");
        Write(At("그사이 만든 것.txt"), "mine");
        Folder(Short).Recover();
        AssertVersion("1");
        Assert.Equal("mine", File.ReadAllText(At("그사이 만든 것.txt")));
        AssertNothingLeft();
    }

    [Fact]
    public void 등록에_실패하면_바꾼_것을_물릴_수_있다()
    {
        Install("1");
        var folder = Folder(Short);
        folder.Unpack(Zip("2"));
        var undo = folder.Swap();
        AssertVersion("2");
        undo();
        folder.Discard();
        AssertVersion("1");
        AssertNothingLeft();
    }

    [Fact]
    public void 폴더_링크_너머의_파일은_지우지_않는다()
    {
        if (OperatingSystem.IsWindows()) return; // Windows에서 링크를 만들려면 권한이 필요하다
        Write(Beside("바깥/중요.txt"), "keep");
        Install("1");
        Directory.CreateSymbolicLink(At("link"), Beside("바깥"));
        Install("2");
        Assert.Equal("keep", File.ReadAllText(Beside("바깥/중요.txt")));
        AssertNothingLeft();
    }

    [Fact]
    public void 제거하면_설치한_파일만_지운다()
    {
        Install("1");
        Write(At("mine.txt"), "mine");
        Write(Beside("밖.txt"), "keep");
        File.AppendAllText(At(AppFolder.ListName), new string('0', 64) + " ../밖.txt\n");
        var (failed, kept) = Folder(Short).Uninstall("uninstall.exe");
        Assert.Empty(failed);
        Assert.Equal([At("mine.txt")], kept);
        Assert.Equal([At("mine.txt")], Directory.GetFileSystemEntries(Target));
        Assert.True(File.Exists(Beside("밖.txt")));

        File.Delete(At("mine.txt"));
        Install("2");
        Assert.Empty(Folder(Short).Uninstall("uninstall.exe").Kept);
        Assert.False(Directory.Exists(Target));
    }

    /// <summary>흉내가 아니라 진짜 파일을 잡는다. 열린 파일이 있는 폴더의 이름을 못 바꾸는 것은 Windows뿐이라 거기서만 돈다.</summary>
    [Theory]
    [InlineData(1500, true)]
    [InlineData(3000, true)]
    [InlineData(20000, false)]
    public void Windows에서_진짜로_잡힌_파일(int milliseconds, bool works)
    {
        if (!OperatingSystem.IsWindows()) return;
        Install("1");
        var held = File.Open(At("tools/ffmpeg/ffmpeg.exe"), FileMode.Open, FileAccess.Read, FileShare.Read);
        using var timer = new Timer(_ => held.Dispose(), null, milliseconds, Timeout.Infinite);
        var error = Record.Exception(() => Swap("2", TimeSpan.FromSeconds(works ? 15 : 2)));
        held.Dispose();
        Assert.Equal(works, error is null);
        if (!works) Assert.IsType<FolderInUseException>(error);
        AssertVersion(works ? "2" : "1");
        AssertNothingLeft();
    }

    // ---- 도우미

    private static (string, string)[] Files(string version) =>
    [
        (Exe, "app " + version), ("hzc.exe", "hzc " + version), ("uninstall.exe", "un " + version),
        ("tools/ffmpeg/ffmpeg.exe", "ffmpeg " + version), ("licenses\\고지.txt", "same"),
    ];

    private static MemoryStream Zip(string version, params (string, string)[] more) => Zip([.. Files(version), .. more]);

    private static MemoryStream Zip(params (string Name, string Text)[] files)
    {
        var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            foreach (var (name, text) in files)
                using (var writer = new StreamWriter(zip.CreateEntry(name).Open()))
                    writer.Write(text);
        stream.Position = 0;
        return stream;
    }

    private AppFolder Folder(TimeSpan patience, Action<string, string>? rename = null) =>
        new(Target, Exe) { Patience = patience, Rename = rename ?? Directory.Move };

    private void Install(string version, params (string, string)[] more) => Swap(version, Short, null, more);

    /// <summary>설치 프로그램과 같은 순서 (Program.Install).</summary>
    private void Swap(string version, TimeSpan patience, Action<string, string>? rename = null, params (string, string)[] more)
    {
        var folder = Folder(patience, rename);
        folder.Recover();
        folder.Unpack(Zip(version, more));
        try
        {
            folder.KeepUserFiles("old");
            folder.Swap();
        }
        catch
        {
            folder.Discard();
            throw;
        }
        folder.Tidy();
    }

    private string At(string name) => Path.Combine(Target, name.Replace('/', Path.DirectorySeparatorChar));

    private static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private void AssertVersion(string version)
    {
        foreach (var (name, text) in Files(version))
            Assert.Equal(text, File.ReadAllText(At(name.Replace('\\', '/'))));
        Assert.True(File.Exists(At(AppFolder.ListName)));
    }

    private void AssertNothingLeft() =>
        Assert.Empty(Directory.GetDirectories(_dir.Path).Where(d => d.StartsWith(Target + ".")));

    /// <summary>읽다가 끊기는 디스크.</summary>
    private sealed class Broken(byte[] data) : MemoryStream(data)
    {
        private int _reads;
        public override int Read(byte[] buffer, int offset, int count) => ++_reads > 12 ? throw new IOException("끊김") : base.Read(buffer, offset, count);
        public override int Read(Span<byte> buffer) => ++_reads > 12 ? throw new IOException("끊김") : base.Read(buffer);
    }
}
