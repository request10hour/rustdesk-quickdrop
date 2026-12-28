using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Accessibility;

namespace QuickDrop {
// Read only the session window titles, process image paths and tab labels.
// A foreground change, a tab click or an open file manager is never required.
internal sealed class SessionWindows {
    const string FileSuffix = " - File Transfer - RustDesk";
    const string RemoteSuffix = " - Remote Desktop - RustDesk";
    const uint QueryLimitedInformation = 0x1000;
    const uint ClientObject = 0xfffffffc;
    const int Graphic = 40, StaticText = 41;
    IntPtr handle;
    string titleLabel;
    bool fileTransfer;
    public int Pid { get; private set; }
    public string Exe { get; private set; }

    delegate bool Visit(IntPtr window, IntPtr data);
    [DllImport("user32")] static extern bool EnumWindows(Visit callback, IntPtr data);
    [DllImport("user32")] static extern bool EnumChildWindows(IntPtr window, Visit callback, IntPtr data);
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr window, out int pid);
    [DllImport("user32")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr window, StringBuilder title, int capacity);
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr window, StringBuilder name, int capacity);
    [DllImport("kernel32")] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
    [DllImport("kernel32", CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder path, ref int capacity);
    [DllImport("kernel32")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("oleacc")] static extern int AccessibleObjectFromWindow(IntPtr window, uint id, ref Guid iid,
        [MarshalAs(UnmanagedType.Interface)] out IAccessible accessible);
    [DllImport("oleacc")] static extern int AccessibleChildren(IAccessible accessible, int start, int count,
        [Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex=2)] object[] children, out int actual);

    static string ImagePath(int pid) {
        IntPtr process = OpenProcess(QueryLimitedInformation, false, pid);
        if (process == IntPtr.Zero) return null;
        try {
            int size = 32768;
            var path = new StringBuilder(size);
            if (!QueryFullProcessImageName(process, 0, path, ref size)) return null;
            string exe = Path.GetFullPath(path.ToString());
            return String.Equals(Path.GetFileName(exe), "rustdesk.exe", StringComparison.OrdinalIgnoreCase) ? exe : null;
        } finally { CloseHandle(process); }
    }

    public static List<SessionWindows> Open() {
        var result = new List<SessionWindows>();
        EnumWindows(delegate(IntPtr h, IntPtr unused) {
            if (!IsWindowVisible(h)) return true;
            var text = new StringBuilder(1024);
            if (GetWindowText(h, text, text.Capacity) <= 0) return true;
            string title = text.ToString();
            bool transfer = title.EndsWith(FileSuffix, StringComparison.Ordinal);
            if (!transfer && !title.EndsWith(RemoteSuffix, StringComparison.Ordinal)) return true;
            try {
                int pid;
                GetWindowThreadProcessId(h, out pid);
                string exe = ImagePath(pid);
                string label = title.Substring(0, title.Length - (transfer ? FileSuffix : RemoteSuffix).Length);
                if (exe != null && !String.IsNullOrWhiteSpace(label))
                    result.Add(new SessionWindows { handle=h, Pid=pid, Exe=exe, fileTransfer=transfer, titleLabel=label });
            } catch (Exception) { /* Window may have closed during enumeration. */ }
            return true;
        }, IntPtr.Zero);
        return result;
    }

    IntPtr FlutterView() {
        IntPtr view = IntPtr.Zero;
        EnumChildWindows(handle, delegate(IntPtr child, IntPtr unused) {
            int pid;
            GetWindowThreadProcessId(child, out pid);
            if (pid != Pid || !IsWindowVisible(child)) return true;
            var name = new StringBuilder(256);
            GetClassName(child, name, name.Capacity);
            if (name.ToString().IndexOf("flutter", StringComparison.OrdinalIgnoreCase) < 0) return true;
            view = child;
            return false;
        }, IntPtr.Zero);
        return view;
    }

    // Flutter exposes a remote tab as "label. connection details" and a
    // transfer tab as "label. label". Only retain the text of the label.
    string TabLabel(string name) {
        if (String.IsNullOrEmpty(name)) return null;
        if (!fileTransfer) {
            int delimiter = name.IndexOf(". ", StringComparison.Ordinal);
            return delimiter > 0 ? name.Substring(0, delimiter) : null;
        }
        int split = (name.Length - 2) / 2;
        if (split <= 0 || name.Length % 2 != 0 || name.Substring(split, 2) != ". ") return null;
        string label = name.Substring(0, split);
        return label == name.Substring(split + 2) ? label : null;
    }

    void ReadTabs(IAccessible item, int top, int level, ref int remaining, List<string> labels) {
        if (level > 18 || --remaining < 0) return;
        int x, y, width, height;
        item.accLocation(out x, out y, out width, out height, 0);
        if (level == 0) top = y;
        if (y > top + 75) return;
        // Reading only names on the tab strip avoids file names, editable
        // values and all controls in the remote computer's work area.
        if (y + height / 2 >= top && y + height / 2 <= top + 75 &&
            Convert.ToInt32(item.get_accRole(0)) == (fileTransfer ? StaticText : Graphic)) {
            string label = TabLabel(item.get_accName(0));
            if (!String.IsNullOrWhiteSpace(label)) labels.Add(label);
        }
        int count = item.accChildCount;
        if (count <= 0 || count > 512) return;
        object[] children = new object[count];
        int actual;
        if (AccessibleChildren(item, 0, count, children, out actual) < 0) return;
        for (int i=0; i<actual && remaining>0; i++) {
            var child = children[i] as IAccessible;
            if (child != null) ReadTabs(child, top, level + 1, ref remaining, labels);
        }
    }

    public List<string> Labels() {
        var names = new List<string> { titleLabel };
        try {
            IntPtr view = FlutterView();
            if (view == IntPtr.Zero) return names;
            IAccessible root;
            Guid iid = typeof(IAccessible).GUID;
            if (AccessibleObjectFromWindow(view, ClientObject, ref iid, out root) != 0 || root == null)
                return names;
            var tabs = new List<string>();
            int remaining = 512;
            ReadTabs(root, 0, 0, ref remaining, tabs);
            if (tabs.Contains(titleLabel)) names.AddRange(tabs);
        } catch (Exception) { /* A hidden or changing tab strip still has its window title. */ }
        return names;
    }
}
}
