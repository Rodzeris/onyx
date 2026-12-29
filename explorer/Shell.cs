using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Onyx;

[ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IShellItem { void BindToHandler(IntPtr bc, ref Guid bhid, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object o); void GetParent(out IShellItem p); void GetDisplayName(uint kind, out IntPtr name); void GetAttributes(uint mask, out uint a); void Compare(IShellItem o, uint hint, out int order); }
[ComImport, Guid("b63ea76d-1f85-456f-a19c-48159efa858b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IShellItemArray { void BindToHandler(IntPtr bc, ref Guid bhid, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object o); void GetPropertyStore(int f, ref Guid iid, out IntPtr o); void GetPropertyDescriptionList(IntPtr k, ref Guid iid, out IntPtr o); void GetAttributes(int f, uint mask, out uint a); void GetCount(out uint n); void GetItemAt(uint i, out IShellItem item); void EnumItems(out IntPtr e); }
[ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, uint flags, out IntPtr bmp); }
[ComImport, Guid("000214e6-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IShellFolder { void ParseDisplayName(); void EnumObjects(); void BindToObject(); void BindToStorage(); void CompareIDs(); void CreateViewObject(IntPtr hwnd, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object o); void GetAttributesOf(); void GetUIObjectOf(); void GetDisplayNameOf(); void SetNameOf(); }
[StructLayout(LayoutKind.Sequential)]
struct InvokeInfo { public int Size; public uint Mask; public IntPtr Hwnd, Verb; public IntPtr Params, Dir; public int Show; public uint HotKey; public IntPtr Icon, Title, VerbW, ParamsW, DirW, TitleW; public POINT Pt; }
[ComImport, Guid("000214e4-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IContextMenu { [PreserveSig] int QueryContextMenu(IntPtr menu, uint index, uint first, uint last, uint flags); [PreserveSig] int InvokeCommand(ref InvokeInfo i); [PreserveSig] int GetCommandString(UIntPtr id, uint type, IntPtr r, IntPtr name, uint n); }
[ComImport, Guid("000214f4-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IContextMenu2 { void Q(); void I(); void G(); [PreserveSig] int HandleMenuMsg(uint msg, IntPtr w, IntPtr l); }
[ComImport, Guid("bcfce0a0-ec17-11d0-8d10-00a0c90f2719"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IContextMenu3 { void Q(); void I(); void G(); void H(); [PreserveSig] int HandleMenuMsg2(uint msg, IntPtr w, IntPtr l, out IntPtr r); }

[ComImport, Guid("6d5140c1-7436-11ce-8034-00aa006009fa"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IServiceProvider { void QueryService(ref Guid service, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object o); }
[ComImport, Guid("000214e2-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IShellBrowser { void GetWindow(out IntPtr h); void ContextSensitiveHelp(bool b); void InsertMenusSB(); void SetMenuSB(); void RemoveMenusSB(); void SetStatusTextSB(); void EnableModelessSB(); void TranslateAcceleratorSB(); void BrowseObject(IntPtr pidl, uint flags); void GetViewStateStream(); void GetControlWindow(); void SendControlMsg(); void QueryActiveShellView([MarshalAs(UnmanagedType.Interface)] out object view); void OnViewWindowActive(); void SetToolbarItems(); }
[ComImport, Guid("000214e3-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IShellView { void GetWindow(out IntPtr h); void ContextSensitiveHelp(bool b); void TranslateAccelerator(); void EnableModeless(); void UIActivate(uint s); void Refresh(); }
[StructLayout(LayoutKind.Sequential)] public struct PropertyKey { public Guid Id; public uint Pid; }
[StructLayout(LayoutKind.Sequential)] public struct SortColumn { public PropertyKey Key; public int Direction; }
[ComImport, Guid("1af3a467-214f-4298-908e-06b03e0b39f9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IFolderView2
{
    void GetCurrentViewMode(out uint m); void SetCurrentViewMode(uint m); void GetFolder(ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object o); void Item(int i, out IntPtr pidl); void ItemCount(uint f, out int n); void Items(uint f, ref Guid iid, out IntPtr o);
    void GetSelectionMarkedItem(out int i); void GetFocusedItem(out int i); void GetItemPosition(IntPtr pidl, out POINT p); void GetSpacing(ref POINT p); void GetDefaultSpacing(out POINT p); [PreserveSig] int GetAutoArrange(); void SelectItem(int i, uint f); void SelectAndPositionItems(uint n, IntPtr p, IntPtr pt, uint f);
    void SetGroupBy(ref PropertyKey k, bool up); void GetGroupBy(out PropertyKey k, out bool up); void SetViewProperty(); void GetViewProperty(); void SetTileViewProperties(); void SetExtendedTileViewProperties(); void SetText(); void SetCurrentFolderFlags(uint mask, uint f); void GetCurrentFolderFlags(out uint f);
    void GetSortColumnCount(out int n); void SetSortColumns([MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] SortColumn[] c, int n); void GetSortColumns([Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] SortColumn[] c, int n);
    void GetItem(int i, ref Guid iid, out IntPtr o); void GetVisibleItem(int start, bool prev, out int i); void GetSelectedItem(int start, out int i); [PreserveSig] int GetSelection(bool noneMeansFolder, out IShellItemArray items); void GetSelectionState(IntPtr pidl, out uint f); void InvokeVerbOnSelection([MarshalAs(UnmanagedType.LPStr)] string? verb);
    void SetViewModeAndIconSize(uint mode, int size); void GetViewModeAndIconSize(out uint mode, out int size); void SetGroupSubsetCount(uint n); void GetGroupSubsetCount(out uint n); void SetRedraw(bool b); void IsMoveInSameFolder(); void DoRename();
}
[ComImport, Guid("9ba05972-f6a8-11cf-a442-00a0c90a8f39")] class ShellWindowsClass { }
[ComImport, Guid("85cb6900-4d95-11cf-960c-0080c7f4ee85"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
interface IShellWindows { int Count { get; } [return: MarshalAs(UnmanagedType.IDispatch)] object? Item([MarshalAs(UnmanagedType.Struct)] object i); [return: MarshalAs(UnmanagedType.IUnknown)] object _NewEnum(); void Register(); void RegisterPending(); void Revoke(); void OnNavigate(); void OnActivated(); [return: MarshalAs(UnmanagedType.IDispatch)] object? FindWindowSW([In] ref object loc, [In] ref object root, int cls, out int hwnd, int options); }

/// <summary>How Windows itself writes the lines of its menus, in whatever language it speaks: read from where Windows keeps them.</summary>
public static class Lines
{
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibraryExW(string n, IntPtr zero, uint f);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int LoadStringW(IntPtr m, uint id, StringBuilder s, int n);
    static string[] Get(params (string dll, uint id)[] l) { var o = new List<string>(); foreach (var (dll, id) in l) try { var m = LoadLibraryExW(dll, IntPtr.Zero, 0x822); if (m == IntPtr.Zero) continue; var s = new StringBuilder(300); if (LoadStringW(m, id, s, 300) > 0 && Plain(s.ToString()) is { Length: > 0 } t) o.Add(t); } catch { } return o.ToArray(); }
    /// <summary>Without the mark of its key: "Siųs&amp;ti" and "送る(&amp;N)" alike.</summary>
    public static string Plain(string s) => System.Text.RegularExpressions.Regex.Replace(s, @"\s?\(&\w\)", "").Replace("&&", "\u0001").Replace("&", "").Replace('\u0001', '&').Trim();
    public static readonly string[] SendTo = [.. Get(("shell32.dll", 30312)), "Send to"], Access = [.. Get(("ntshrui.dll", 103)), "Give access to"], Cast = [.. Get(("shell32.dll", 31289), ("playtomenu.dll", 101)), "Cast to"], OpenWith = [.. Get(("shell32.dll", 5376)), "Open with"], Rest = [.. Get(("shell32.dll", 34593), ("shell32.dll", 37460), ("shell32.dll", 37462), ("themecpl.dll", 10), ("display.dll", 4)), "Include in library", "Sort by", "Group by", "Personalize", "Display settings", "Open in Terminal"];
    /// <summary>The zip in "Send to": we have a line of our own for it.</summary>
    public static readonly string[] Zip = Zips(); static string[] Zips() { try { return Directory.GetFiles(Environment.GetFolderPath(Environment.SpecialFolder.SendTo), "*.ZFSendToTarget").Select(f => { Shell.Item(f).GetDisplayName(0, out var p); var s = Marshal.PtrToStringUni(p) ?? ""; Marshal.FreeCoTaskMem(p); return s; }).ToArray(); } catch { return []; } }
}

/// <summary>What Windows calls its own places. Asked only when Windows speaks the same language as we do.</summary>
public static class Names
{
    static readonly bool same = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == Say.Code;
    public static string Of(string place, string other) { if (!same) return other; try { Shell.Item(place).GetDisplayName(0, out var p); var s = Marshal.PtrToStringUni(p); Marshal.FreeCoTaskMem(p); return string.IsNullOrWhiteSpace(s) ? other : s; } catch { return other; } }
    public static readonly string Bin = Of("::{645FF040-5081-101B-9F08-00AA002F954E}", Say.T("Šiukšlinė")), Pc = Of("::{20D04FE0-3AEA-1069-A2D8-08002B30309D}", Say.T("Šis kompiuteris"));
    /// <summary>The path Windows knows such a place of its desktop by.</summary>
    public static string Clsid(string place) => place switch { "::net" => "::{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}", "::control" => "::{5399E694-6CE5-4D6C-8FCE-1D8870FDCBA0}", "::pc" => "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}", _ => place };
}

public static class Shell
{
    [DllImport("shell32", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHCreateItemFromParsingName(string path, IntPtr bc, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object o);
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern int SHParseDisplayName(string name, IntPtr bc, out IntPtr pidl, uint a, out uint b);
    [DllImport("shell32", PreserveSig = false)] static extern void SHCreateShellItemArrayFromIDLists(uint n, IntPtr[] pidls, out IShellItemArray a);
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern uint AssocStub();
    static readonly Guid FolderObject = new("3981e224-f559-11d3-8e3a-00c04f6837d5"), UiObject = new("3981e225-f559-11d3-8e3a-00c04f6837d5"), IidFolder = typeof(IShellFolder).GUID, IidMenu = typeof(IContextMenu).GUID, IidItem = typeof(IShellItem).GUID;

    public static IShellItem Item(string path) { var g = IidItem; SHCreateItemFromParsingName(path, IntPtr.Zero, ref g, out var o); return (IShellItem)o; }
    [DllImport("shell32", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHCreateItemFromRelativeName(IShellItem dir, string name, IntPtr bc, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object o);
    /// <summary>Things of one folder after another: Windows walks the whole path for each, 2 to 5 ms; from the folder they lie in it is a tenth of one. For one piece of work, on one thread.</summary>
    public sealed class Kin { IShellItem? dir; string at = ""; public IShellItem Item(string path) { try { if (path.Length > 3 && path[1] == ':' && Path.GetDirectoryName(path) is { } d && path[^1] != '\\') { if (dir == null || at != d) { dir = Shell.Item(d); at = d; } var g = IidItem; SHCreateItemFromRelativeName(dir, Path.GetFileName(path), IntPtr.Zero, ref g, out var o); /* it must be that very one */ if (PathOf((IShellItem)o) == path) return (IShellItem)o; } } catch { dir = null; } return Shell.Item(path); } }
    public static string? PathOf(IShellItem i) { foreach (var kind in new[] { 0x80058000u, 0x80028000u }) try { i.GetDisplayName(kind, out var p); var s = Marshal.PtrToStringUni(p); Marshal.FreeCoTaskMem(p); if (s != null) return s; } catch { } return null; }
    static IContextMenu MenuFor(List<IntPtr> ids) { SHCreateShellItemArrayFromIDLists((uint)ids.Count, ids.ToArray(), out var a); Guid h = UiObject, g = IidMenu; a.BindToHandler(IntPtr.Zero, ref h, ref g, out var o); return (IContextMenu)o; }
    internal static void Verb(List<IntPtr> ids, string verb) { var m = MenuFor(ids); var h = ShellMenu.CreatePopupMenu(); try { m.QueryContextMenu(h, 0, 1, 0x7fff, 0); Invoke(m, IntPtr.Zero, verb, IntPtr.Zero); } finally { ShellMenu.DestroyMenu(h); } }
    internal static bool Has(List<IntPtr> ids, string verb) { var m = MenuFor(ids); var h = ShellMenu.CreatePopupMenu(); try { int n = m.QueryContextMenu(h, 0, 1, 0x7fff, 0) & 0xFFFF; var b = Marshal.AllocHGlobal(600); try { for (int i = 0; i < n; i++) { Marshal.WriteInt16(b, 0); try { if (m.GetCommandString((UIntPtr)i, 4, IntPtr.Zero, b, 256) == 0 && string.Equals(Marshal.PtrToStringUni(b), verb, StringComparison.OrdinalIgnoreCase)) return true; } catch { } } } finally { Marshal.FreeHGlobal(b); } return false; } finally { ShellMenu.DestroyMenu(h); } }
    internal static IContextMenu MenuFor(IReadOnlyList<string> paths)
    {
        var ids = new List<IntPtr>(); try { foreach (var p in paths) if (SHParseDisplayName(p, IntPtr.Zero, out var id, 0, out _) == 0) ids.Add(id); return MenuFor(ids); }
        finally { foreach (var i in ids) Marshal.FreeCoTaskMem(i); }
    }
    internal static IContextMenu MenuOfFolder(string folder, IntPtr owner) { Guid h = FolderObject, f = IidFolder, g = IidMenu; Item(folder).BindToHandler(IntPtr.Zero, ref h, ref f, out var o); ((IShellFolder)o).CreateViewObject(owner, ref g, out var m); return (IContextMenu)m; }

    [ComImport, Guid("00000122-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ITarget { void Enter(System.Runtime.InteropServices.ComTypes.IDataObject o, uint keys, POINT p, ref uint e); void Over(uint keys, POINT p, ref uint e); void Leave(); void Drop(System.Runtime.InteropServices.ComTypes.IDataObject o, uint keys, POINT p, ref uint e); }
    /// <summary>Hands what was dropped to Windows' own folder: it can save pictures, links and pieces of text.</summary>
    public static System.Windows.DragDropEffects Give(string folder, System.Runtime.InteropServices.ComTypes.IDataObject data, IntPtr owner, System.Windows.DragDropEffects wish)
    {
        Guid h = FolderObject, f = IidFolder, g = typeof(ITarget).GUID; Item(folder).BindToHandler(IntPtr.Zero, ref h, ref f, out var o); ((IShellFolder)o).CreateViewObject(owner, ref g, out var t); var to = (ITarget)t; Native.GetCursorPos(out var p); uint e = (uint)wish; to.Enter(data, 1, p, ref e); e = (uint)wish; to.Drop(data, 1, p, ref e); return (System.Windows.DragDropEffects)e;
    }

    /// <summary>One verb of Windows itself (copy, cut, delete, paste, properties, openas…) for files.</summary>
    public static void Verb(IReadOnlyList<string> paths, string verb, IntPtr owner, string? folder = null)
    {
        if (verb is "delete" or "cut" or "rename") { var may = Fixed.Out(paths); if (may.Count == 0) return; paths = may; }
        /* Windows has one menu only for what lies in one folder */ var parts = paths.GroupBy(p => Path.GetDirectoryName(p) ?? p, StringComparer.OrdinalIgnoreCase).ToList(); if (parts.Count > 1) { foreach (var part in parts) try { Verb(part.ToList(), verb, owner, folder); } catch (Exception x) { App.Note(x); } return; }
        var m = paths.Count > 0 ? MenuFor(paths) : MenuOfFolder(folder!, owner); var h = ShellMenu.CreatePopupMenu();
        try { m.QueryContextMenu(h, 0, 1, 0x7fff, 0); Invoke(m, IntPtr.Zero, verb, owner); } finally { ShellMenu.DestroyMenu(h); }
    }
    internal static void Invoke(IContextMenu m, IntPtr id, string? verb, IntPtr owner)
    {
        IntPtr a = verb == null ? id : Marshal.StringToHGlobalAnsi(verb), w = verb == null ? id : Marshal.StringToHGlobalUni(verb);
        try { Native.GetCursorPos(out var p); var i = new InvokeInfo { Size = Marshal.SizeOf<InvokeInfo>(), Mask = 0x4000 | 0x20000000, Hwnd = owner, Verb = a, VerbW = w, Show = 1, Pt = p }; m.InvokeCommand(ref i); }
        finally { if (verb != null) { Marshal.FreeHGlobal(a); Marshal.FreeHGlobal(w); } }
    }
    [DllImport("shlwapi", CharSet = CharSet.Unicode)] static extern int StrCmpLogicalW(string a, string b);
    public static int Compare(string a, string b) => StrCmpLogicalW(a, b);
    public static string Size(long b) { double v = b; int i = 0; while (v >= 1000 && i < 4) { v /= 1024; i++; } var n = v.ToString(i < 2 || v >= 100 ? "0" : "0.#", Onyx.Say.Culture); return i switch { 0 => Onyx.Say.F("{0} B", n), 1 => Onyx.Say.F("{0} KB", n), 2 => Onyx.Say.F("{0} MB", n), 3 => Onyx.Say.F("{0} GB", n), _ => Onyx.Say.F("{0} TB", n) }; }
}

public sealed class ShellEntry { public string Text = ""; public bool Separator, Enabled = true, Checked; public uint Id; public string? Verb; public System.Windows.Media.Imaging.BitmapSource? Icon; public List<ShellEntry>? Children; }

/// <summary>What Windows and other programs would put into their menu, read out so that it can be drawn our way.</summary>
public sealed class ShellMenu : IDisposable
{
    [DllImport("user32")] internal static extern IntPtr CreatePopupMenu();
    [DllImport("user32")] internal static extern bool DestroyMenu(IntPtr m);
    [DllImport("user32")] static extern int GetMenuItemCount(IntPtr m);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct ItemInfo { public int Size; public uint Mask, Type, State, Id; public IntPtr Sub, Checked, Unchecked, Data, Text; public uint Count; public IntPtr Bitmap; }
    [DllImport("user32", CharSet = CharSet.Unicode, EntryPoint = "GetMenuItemInfoW")] static extern bool GetMenuItemInfo(IntPtr m, uint i, bool byPos, ref ItemInfo info);
    readonly IContextMenu menu; readonly IntPtr handle = CreatePopupMenu(), owner; const uint First = 1; public System.Windows.Threading.Dispatcher? Home; bool gone;
    public ShellMenu(IReadOnlyList<string> paths, string? folder, IntPtr owner, bool all) { this.owner = owner; menu = paths.Count > 0 ? Shell.MenuFor(paths) : Shell.MenuOfFolder(folder!, owner); menu.QueryContextMenu(handle, 0, First, 0x7fff, all ? 0x100u : 0u); }
    public List<ShellEntry> Read() => Read(handle, 0);
    List<ShellEntry> Read(IntPtr m, int depth)
    {
        var list = new List<ShellEntry>(); int n = GetMenuItemCount(m);
        for (uint i = 0; i < n; i++)
        {
            var info = new ItemInfo { Mask = 0x1 | 0x2 | 0x4 | 0x40 | 0x80 | 0x100 }; info.Size = Marshal.SizeOf<ItemInfo>(); var buf = Marshal.AllocHGlobal(1024);
            try
            {
                info.Text = buf; info.Count = 500; if (!GetMenuItemInfo(m, i, true, ref info)) continue; if ((info.Type & 0x800) != 0) { if (list.Count > 0 && !list[^1].Separator) list.Add(new() { Separator = true }); continue; }
                var text = info.Count > 0 ? Marshal.PtrToStringUni(buf) ?? "" : ""; int tab = text.IndexOf('\t'); if (tab >= 0) text = text[..tab]; text = Lines.Plain(text); if (text == "") continue;
                var e = new ShellEntry { Text = text, Id = info.Id, Enabled = (info.State & 3) == 0, Checked = (info.State & 8) != 0, Icon = Images.FromHandle(info.Bitmap, false) };
                if (info.Sub != IntPtr.Zero && depth < 3) { Tell(info.Sub, (int)i); e.Children = Read(info.Sub, depth + 1); if (e.Children.Count == 0) continue; } else e.Verb = VerbOf(info.Id);
                list.Add(e);
            }
            finally { Marshal.FreeHGlobal(buf); }
        }
        while (list.Count > 0 && list[^1].Separator) list.RemoveAt(list.Count - 1); return list;
    }
    void Tell(IntPtr sub, int index) { try { if (menu is IContextMenu3 c3) c3.HandleMenuMsg2(0x117, sub, index, out _); else if (menu is IContextMenu2 c2) c2.HandleMenuMsg(0x117, sub, index); } catch { } }
    string? VerbOf(uint id) { if (id < First || id > 0x7fff) return null; var b = Marshal.AllocHGlobal(520); try { Marshal.WriteInt16(b, 0); return menu.GetCommandString((UIntPtr)(id - First), 4, IntPtr.Zero, b, 256) == 0 ? Marshal.PtrToStringUni(b)?.ToLowerInvariant() : null; } catch { return null; } finally { Marshal.FreeHGlobal(b); } }
    public void Run(ShellEntry e) => Shell.Invoke(menu, (IntPtr)(e.Id - First), null, owner);
    public void Dispose() { if (gone) return; gone = true; GC.SuppressFinalize(this); DestroyMenu(handle); try { Marshal.FinalReleaseComObject(menu); } catch { } }
    /* its lines may be pressed long after they were read: it goes when nobody holds them any more */ ~ShellMenu() { if (!gone) DestroyMenu(handle); }
}
