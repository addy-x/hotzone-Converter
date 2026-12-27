using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Hotzone.Setup;

internal static partial class Native
{
    public const uint OkCancel = 0x1, YesNo = 0x4, RetryCancel = 0x5;
    public const uint Error = 0x10, Question = 0x20, Warning = 0x30, Info = 0x40;
    public const int Ok = 1, Retry = 4, Yes = 6;
    private const uint Foreground = 0x10000;

    public static int Ask(string text, string title, uint kind) => MessageBoxW(0, text, title, kind | Foreground);

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int MessageBoxW(nint owner, string text, string caption, uint type);

    /// <summary>프로세스의 exe 경로. 볼 수 없으면 null.</summary>
    public static unsafe string? ProcessPath(int id)
    {
        var process = OpenProcess(0x1000 /* PROCESS_QUERY_LIMITED_INFORMATION */, false, id);
        if (process == 0) return null;
        try
        {
            var buffer = stackalloc char[1024];
            var size = 1024u;
            return QueryFullProcessImageNameW(process, 0, buffer, ref size) ? new string(buffer, 0, (int)size) : null;
        }
        finally { CloseHandle(process); }
    }

    [LibraryImport("kernel32.dll")]
    private static partial nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, int id);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool QueryFullProcessImageNameW(nint process, uint flags, char* name, ref uint size);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);

    /// <summary>시작 메뉴 바로 가기.</summary>
    public static void CreateShortcut(string link, string exe, string description)
    {
        Marshal.ThrowExceptionForHR(CoInitializeEx(0, 2));
        Marshal.ThrowExceptionForHR(CoCreateInstance(new Guid("00021401-0000-0000-C000-000000000046"), 0, 1, typeof(IShellLinkW).GUID, out var unknown));
        try
        {
            var shell = (IShellLinkW)new StrategyBasedComWrappers().GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.None);
            shell.SetPath(exe);
            shell.SetWorkingDirectory(Path.GetDirectoryName(exe)!);
            shell.SetDescription(description);
            ((IPersistFile)shell).Save(link, true);
        }
        finally { Marshal.Release(unknown); }
    }

    [LibraryImport("ole32.dll")]
    private static partial int CoInitializeEx(nint reserved, uint mode);

    [LibraryImport("ole32.dll")]
    private static partial int CoCreateInstance(in Guid clsid, nint outer, uint context, in Guid iid, out nint instance);
}

/// <summary>쓰지 않는 메서드도 순서를 맞추려고 적는다 (shobjidl_core.h).</summary>
[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16), Guid("000214F9-0000-0000-C000-000000000046")]
internal partial interface IShellLinkW
{
    void GetPath(nint file, int size, nint data, uint flags);
    void GetIDList(out nint list);
    void SetIDList(nint list);
    void GetDescription(nint name, int size);
    void SetDescription(string name);
    void GetWorkingDirectory(nint folder, int size);
    void SetWorkingDirectory(string folder);
    void GetArguments(nint arguments, int size);
    void SetArguments(string arguments);
    void GetHotkey(out ushort key);
    void SetHotkey(ushort key);
    void GetShowCmd(out int show);
    void SetShowCmd(int show);
    void GetIconLocation(nint path, int size, out int index);
    void SetIconLocation(string path, int index);
    void SetRelativePath(string path, uint reserved);
    void Resolve(nint window, uint flags);
    void SetPath(string file);
}

[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16), Guid("0000010b-0000-0000-C000-000000000046")]
internal partial interface IPersistFile
{
    void GetClassID(out Guid id); // IPersist
    [PreserveSig] int IsDirty();
    void Load(string file, uint mode);
    void Save(string file, [MarshalAs(UnmanagedType.Bool)] bool remember);
    void SaveCompleted(string file);
    void GetCurFile(out nint file);
}
