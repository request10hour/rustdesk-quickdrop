using System;
using System.Text;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Linq;
using System.IO;
using Accessibility;

namespace QuickDrop {
internal static class Win {
    public delegate bool Visit(IntPtr h, IntPtr l);
    [DllImport("user32")] public static extern bool EnumWindows(Visit f, IntPtr l);
    [DllImport("user32")] public static extern bool EnumChildWindows(IntPtr h, Visit f, IntPtr l);
    [DllImport("user32", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder b, int n);
    [DllImport("user32", CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder b, int n);
    [DllImport("user32")] public static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32")] public static extern bool ShowWindowAsync(IntPtr h, int cmd);
    [DllImport("user32")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] public static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32")] public static extern short GetAsyncKeyState(int vk);
    [DllImport("user32")] public static extern bool ScreenToClient(IntPtr h, ref XY p);
    [DllImport("user32",CharSet=CharSet.Unicode)] public static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("oleacc")] public static extern int AccessibleObjectFromWindow(IntPtr h, uint id, ref Guid iid, [MarshalAs(UnmanagedType.Interface)]out IAccessible acc);
    [DllImport("oleacc")] public static extern int AccessibleChildren(IAccessible acc, int start, int count, [Out, MarshalAs(UnmanagedType.LPArray,SizeParamIndex=2)] object[] kids, out int actual);
    [StructLayout(LayoutKind.Sequential)] public struct XY {public int x,y;}
    public static string Title(IntPtr h){var b=new StringBuilder(1024); GetWindowText(h,b,b.Capacity);return b.ToString();}
    public static int Pid(IntPtr h){int pid;GetWindowThreadProcessId(h,out pid);return pid;}
    public static IntPtr View(IntPtr h){
        IntPtr v=IntPtr.Zero;
        EnumChildWindows(h,delegate(IntPtr c,IntPtr l){
            var b=new StringBuilder(256);GetClassName(c,b,b.Capacity);
            if(b.ToString().IndexOf("flutter",StringComparison.OrdinalIgnoreCase)>=0 && IsWindowVisible(c)) {v=c;return false;}return true;
        },IntPtr.Zero);
        return v;
    }
}

internal class Node {
    public IAccessible Acc;
    public int X,Y,W,H,Role,State;
    public string Name="",Value="";
    public Node Parent;
    public int Cx {get{return X+W/2;}}
    public int Cy {get{return Y+H/2;}}
    public bool Enabled {get{return (State&1)==0;}}
    public bool Focused {get{return (State&4)!=0;}}
    public bool Is(string en){return RustDeskLabels.Matches(Name,en);}
    public static List<Node> Read(IntPtr v, bool tabsOnly){
        var items=new List<Node>();
        if(v==IntPtr.Zero)return items;
        IAccessible a; var iid=typeof(IAccessible).GUID;
        if(Win.AccessibleObjectFromWindow(v,0xfffffffc,ref iid,out a)==0 && a!=null)
            Walk(items,a,null,0,tabsOnly);
        return items;
    }
    static void Walk(List<Node> items, IAccessible a, Node parent, int level, bool tabsOnly) {
        if(level>28 || items.Count>1600)return;
        var n =new Node{Acc=a,Parent=parent};
        n.Role=Convert.ToInt32(a.get_accRole(0));
        n.Name=a.get_accName(0)??"";
        if(tabsOnly && level>=5 && RustDeskLabels.IsPanel(n.Name)) return;
        a.accLocation(out n.X,out n.Y,out n.W,out n.H,0);
        if(n.Role==42){
            n.State=Convert.ToInt32(a.get_accState(0));
            if((n.State&0x20000000)==0)n.Value=a.get_accValue(0)??"";
        }
        items.Add(n);
        int cnt=a.accChildCount;
        if(cnt<=0 || cnt>1600) return;
        object[] kids = new object[cnt];int actual;
        if(Win.AccessibleChildren(a,0,cnt,kids,out actual)<0)return;
        for(int i=0;i<actual;i++) if(kids[i] is IAccessible) Walk(items,(IAccessible)kids[i],n,level+1,tabsOnly);
    }
}
internal class Desk {
    public IntPtr H;
    public int Pid;
    public string Label, Exe;
    public bool Transfer;
    public const string FtSuffix=" - File Transfer - RustDesk", RdSuffix=" - Remote Desktop - RustDesk";
    public static List<Desk> Open() {
        var result=new List<Desk>();
        Win.EnumWindows(delegate(IntPtr h,IntPtr l){
            if(!Win.IsWindowVisible(h))return true;
            string t=Win.Title(h);bool ft=t.EndsWith(FtSuffix,StringComparison.Ordinal);
            if(!ft && !t.EndsWith(RdSuffix,StringComparison.Ordinal))return true;
            try {
                int pid=Win.Pid(h);
                using(var proc=Process.GetProcessById(pid)){
                    if(!proc.ProcessName.Equals("rustdesk",StringComparison.OrdinalIgnoreCase))return true;
                    string exe=Path.GetFullPath(proc.MainModule.FileName);
                    string label=t.Substring(0,t.Length-(ft?FtSuffix:RdSuffix).Length);
                    if(label.Length>0)result.Add(new Desk{H=h,Pid=pid,Label=label,Exe=exe,Transfer=ft});
                }
            }catch(Exception){}
            return true;
        },IntPtr.Zero);
        return result;
    }
}
}
