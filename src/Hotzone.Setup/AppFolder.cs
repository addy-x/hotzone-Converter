using System.IO.Compression;
using System.Security.Cryptography;

namespace Hotzone.Setup;

/// <summary>파일이 끝내 풀리지 않아 폴더를 바꾸지 못했다. 쓰던 것은 그대로다.</summary>
internal sealed class FolderInUseException(string message, Exception inner) : Exception(message, inner);

/// <summary>
/// 앱 폴더를 새 것으로 바꾼다. 새 파일을 옆(<c>.new</c>)에 다 만든 다음 폴더 이름만 두 번 바꾸므로, 어디서 멈춰도
/// 쓰던 것이 온전하게 남아 있다. 복사로 이름 바꾸기를 대신하지 않는다: 일부만 옮겨진 폴더가 남을 수 있다.
/// 레지스트리나 프로세스는 모른다 (어느 OS에서나 시험할 수 있게).
/// </summary>
internal sealed class AppFolder(string target, string exeName)
{
    /// <summary>설치한 파일 목록: 한 줄에 "SHA-256 경로". 여기 없는 파일은 사용자의 것이다.</summary>
    public const string ListName = "install-files.txt";
    /// <summary>설치한 파일을 사용자가 다른 것으로 바꿔 두었으면(예: 다른 FFmpeg) 업데이트할 때 여기로 옮겨 둔다.</summary>
    public const string ReplacedName = "replaced-files";

    /// <summary>막 꺼진 앱이나 백신이 파일을 잠깐 잡고 있을 수 있어 이만큼 다시 해 본다.</summary>
    public TimeSpan Patience { get; init; } = TimeSpan.FromSeconds(15);
    public Action<string> Log { get; init; } = _ => { };
    /// <summary>시험에서 실패를 흉내 낼 때만 바꾼다.</summary>
    public Action<string, string> Rename { get; init; } = Directory.Move;

    // 숨긴 파일도 보되, 사용자가 걸어 둔 폴더 링크(정션) 너머로는 가지 않는다. 그쪽 파일을 지우면 안 된다
    private static readonly EnumerationOptions Everything = new() { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };

    public string Target { get; } = target;
    public string Exe => Path.Combine(Target, exeName);
    private string New => Target + ".new";
    private IEnumerable<string> Olds => Enumerable.Range(0, 10).Select(n => Target + ".old" + (n == 0 ? "" : n));
    private bool Complete(string folder) => File.Exists(Path.Combine(folder, exeName));

    /// <summary>지난번에 바꾸다 끊겨(전원 꺼짐 등) 앱 폴더가 없으면 쓰던 것을 되돌린다.</summary>
    public void Recover()
    {
        if (Complete(Target)) return;
        var old = Olds.Where(Complete).OrderByDescending(o => File.GetLastWriteTimeUtc(Path.Combine(o, exeName))).FirstOrDefault();
        if (old is null) return;
        Log($"지난번에 끊긴 것을 되돌림: {old}");
        PutBack(old);
    }

    /// <summary>새 버전을 옆에 푼다. 쓰던 것은 아직 건드리지 않는다.</summary>
    public void Unpack(Stream zip)
    {
        Remove(New);
        try
        {
            Directory.CreateDirectory(New);
            var list = new List<string>();
            using (var archive = new ZipArchive(zip, ZipArchiveMode.Read))
                foreach (var entry in archive.Entries)
                {
                    var name = entry.FullName.Replace('\\', '/'); // Windows PowerShell의 Compress-Archive는 \로 적는다
                    if (name.EndsWith('/')) continue;
                    var path = Inside(New, name) ?? throw new InvalidDataException($"설치 파일 안의 경로가 잘못됐습니다: {name}");
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    using (var from = entry.Open())
                    using (var to = File.Create(path))
                        from.CopyTo(to);
                    if (new FileInfo(path).Length != entry.Length) throw new InvalidDataException($"설치 파일이 온전하지 않습니다: {name}");
                    list.Add($"{Hash(path)} {name}");
                }
            if (!Complete(New)) throw new InvalidDataException($"설치 파일에 {exeName}이 없습니다");
            File.WriteAllLines(Path.Combine(New, ListName), list);
        }
        catch
        {
            Discard();
            throw;
        }
    }

    /// <summary>풀어 둔 새 버전을 버린다.</summary>
    public void Discard()
    {
        try { Remove(New); }
        catch (Exception ex) when (IsIo(ex)) { Log($"임시 폴더가 남음 (다음에 지움): {ex.Message}"); }
    }

    /// <summary>
    /// 사용자가 앱 폴더에 넣어 둔 파일을 새 폴더로 복사한다. 설치한 파일을 바꿔 둔 것은 <see cref="ReplacedName"/>로.
    /// 앱을 끈 다음에 부른다.
    /// </summary>
    public void KeepUserFiles(string oldVersion)
    {
        if (!Directory.Exists(Target)) return;
        var installed = ReadList(Target);
        // 앱 exe까지 다르면 zip을 덮어 푼 것이다. 이때는 달라진 파일이 사용자가 고른 것이 아니다
        var overwritten = installed.TryGetValue(exeName, out var app) && Complete(Target) && Retry(() => Hash(Exe)) != app;
        foreach (var path in Directory.EnumerateFiles(Target, "*", Everything))
        {
            var name = Path.GetRelativePath(Target, path).Replace('\\', '/');
            if (name == ListName) continue;
            string to;
            if (installed.TryGetValue(name, out var hash))
            {
                if (overwritten || Retry(() => Hash(path)) == hash) continue;
                to = $"{ReplacedName}/{oldVersion}/{name}";
            }
            else
            {
                to = name;
            }
            var copy = Path.Combine(New, to);
            if (File.Exists(copy)) continue; // 새 버전에도 있는 파일
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            Retry(() => { File.Copy(path, copy); return 0; });
            Log($"사용자 파일을 남김: {to}");
        }
    }

    /// <summary>
    /// 바꾼다. 실패하면 쓰던 것이 제자리에 있고 <see cref="FolderInUseException"/>. 성공하면 되돌리기를 돌려준다.
    /// </summary>
    public Action Swap()
    {
        string? old = null;
        if (Directory.Exists(Target))
        {
            Tidy();
            old = Olds.FirstOrDefault(o => !Directory.Exists(o)) ?? throw new IOException($"예전 폴더를 지울 수 없습니다: {Target}.old");
            try { Retry(() => { Rename(Target, old); return 0; }); }
            catch (Exception ex) when (IsIo(ex)) { throw new FolderInUseException($"앱 폴더의 파일이 쓰이고 있습니다: {Target}", ex); }
        }
        try
        {
            Retry(() => { Rename(New, Target); return 0; });
        }
        catch (Exception ex) when (IsIo(ex))
        {
            Log($"새 폴더를 옮기지 못함: {ex.Message}");
            if (old is not null) PutBack(old);
            throw new FolderInUseException($"새 파일이 다른 프로그램에 잡혀 있습니다: {New}", ex);
        }
        return () =>
        {
            Retry(() => { Rename(Target, New); return 0; });
            if (old is not null) PutBack(old);
        };
    }

    /// <summary>예전 폴더를 지운다. 못 지운 것은 다음에 지운다.</summary>
    public void Tidy()
    {
        if (!Complete(Target)) return; // 되돌릴 때 필요할 수 있다
        foreach (var old in Olds.Where(Directory.Exists))
        {
            try { Remove(old); }
            catch (Exception ex) when (IsIo(ex)) { Log($"예전 폴더가 남음 (다음에 지움): {ex.Message}"); }
        }
    }

    /// <summary>설치한 파일만 지운다. 못 지운 파일과 남은 사용자 파일을 돌려준다.</summary>
    public (List<string> Failed, List<string> Kept) Uninstall(string last)
    {
        var failed = new List<string>();
        var names = ReadList(Target).Keys.Where(n => n != last).ToList();
        // exe를 먼저: 다 지우지 못해도 반쪽짜리 앱이 켜지지 않게
        foreach (var name in names.OrderByDescending(n => n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)))
            Delete(name);
        if (failed.Count == 0)
        {
            Delete(last);
            Delete(ListName);
            foreach (var extra in Olds.Append(New).Where(Directory.Exists))
                try { Remove(extra); }
                catch (Exception ex) when (IsIo(ex)) { failed.Add(extra); }
        }
        RemoveEmpty(Target);
        var kept = Directory.Exists(Target) && failed.Count == 0
            ? Directory.EnumerateFiles(Target, "*", Everything).ToList() : [];
        return (failed, kept);

        void Delete(string name)
        {
            if (Inside(Target, name) is not { } path) return;
            try { Retry(() => { DeleteFile(path); return 0; }); }
            catch (Exception ex) when (IsIo(ex)) { Log($"지우지 못함: {ex.Message}"); failed.Add(path); }
        }
    }

    public static Dictionary<string, string> ReadList(string folder)
    {
        var list = Path.Combine(folder, ListName);
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(list)) return files;
        foreach (var line in File.ReadAllLines(list))
            if (line.Length > 65 && line[64] == ' ') files[line[65..]] = line[..64];
        return files;
    }

    // ---- 안에서 쓰는 것

    /// <summary>쓰던 폴더를 제자리로. 이름을 끝내 바꿀 수 없으면 복사한다 (읽을 수는 있는 때가 많다).</summary>
    private void PutBack(string old)
    {
        if (Directory.Exists(Target)) // 그사이 누가 만들었다. 안의 파일은 버리지 않는다
        {
            CopyMissing(Target, old);
            Remove(Target);
        }
        try
        {
            Retry(() => { Rename(old, Target); return 0; });
        }
        catch (Exception ex) when (IsIo(ex))
        {
            Log($"쓰던 폴더의 이름을 되돌리지 못해 복사함: {ex.Message}");
            CopyMissing(old, Target);
        }
        Log("쓰던 버전으로 되돌림");
    }

    private void CopyMissing(string from, string to)
    {
        foreach (var path in Directory.EnumerateFiles(from, "*", Everything))
        {
            var copy = Path.Combine(to, Path.GetRelativePath(from, path));
            if (File.Exists(copy)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            Retry(() => { File.Copy(path, copy, overwrite: true); return 0; });
        }
    }

    private void Remove(string folder)
    {
        if (!Directory.Exists(folder)) return;
        // exe부터: 지우다 멈춘 폴더를 온전한 것으로 잘못 보지 않게
        Retry(() => { DeleteFile(Path.Combine(folder, exeName)); return 0; });
        Retry(() =>
        {
            foreach (var file in Directory.GetFiles(folder, "*", Everything)) DeleteFile(file);
            Directory.Delete(folder, recursive: true);
            return 0;
        });
    }

    private static void DeleteFile(string path)
    {
        if (!File.Exists(path)) return;
        var attributes = File.GetAttributes(path);
        if (attributes.HasFlag(FileAttributes.ReadOnly)) File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
        File.Delete(path);
    }

    private static void RemoveEmpty(string folder)
    {
        if (!Directory.Exists(folder)) return;
        foreach (var child in Directory.GetDirectories(folder)) RemoveEmpty(child);
        try { if (!Directory.EnumerateFileSystemEntries(folder).Any()) Directory.Delete(folder); }
        catch (Exception ex) when (IsIo(ex)) { } // 빈 폴더 하나쯤은 남아도 된다
    }

    private T Retry<T>(Func<T> action)
    {
        var until = DateTime.UtcNow + Patience;
        while (true)
        {
            try { return action(); }
            catch (Exception ex) when (IsIo(ex) && DateTime.UtcNow < until) { Thread.Sleep(250); }
        }
    }

    private static bool IsIo(Exception ex) => ex is IOException or UnauthorizedAccessException;

    /// <summary>폴더 밖을 가리키는 이름이면 null.</summary>
    private static string? Inside(string folder, string name)
    {
        var root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(root, name));
        return path.StartsWith(root, StringComparison.OrdinalIgnoreCase) && path.Length > root.Length ? path : null;
    }

    private static string Hash(string path)
    {
        using var file = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(file));
    }
}
