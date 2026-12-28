using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Diagnostics;

namespace QuickDrop {
internal sealed class Session {
    public string Label,Exe;
    public int Pid;
    public IntPtr FtWindow;
    public override string ToString() { return Label; }
    public string Key {get{return Pid+"|"+Label;}}
    public static string TabName(Node n,bool ft) {
        if(n.Role!=(ft?41:40) || n.Name.Length==0)return null;
        int pivot=n.Name.IndexOf(". ",StringComparison.Ordinal);
        if(pivot<=0)return null;
        if(ft){
            int m=(n.Name.Length-2)/2;
            if(m<=0||n.Name.Length%2!=0||n.Name.Substring(m,2)!=". "||n.Name.Substring(0,m)!=n.Name.Substring(m+2))return null;
            return n.Name.Substring(0,m);
        }
        return n.Name.Substring(0,pivot);
    }
    public static List<Node> Tabs(List<Node> tree,bool ft){
        if(tree.Count==0)return new List<Node>();
        Node root=tree[0];
        return tree.Where(n=>n.Cy>=root.Y && n.Cy<=root.Y+75 && TabName(n,ft)!=null).ToList();
    }
    public static List<Session> All() {
        var map=new Dictionary<string,Session>();
        foreach(var w in Desk.Open()){
            var names=new List<string>{w.Label};
            try{
                var tree=Node.Read(Win.View(w.H),true);
                var labels=Tabs(tree,w.Transfer).Select(n=>TabName(n,w.Transfer)).Where(x=>!string.IsNullOrWhiteSpace(x)).ToList();
                if(labels.Contains(w.Label))names.AddRange(labels);
            }catch(Exception){}
            foreach(string name in names.Distinct()){
                var s=new Session{Label=name,Pid=w.Pid,Exe=w.Exe};
                if(!map.ContainsKey(s.Key))map.Add(s.Key,s);
                if(w.Transfer) map[s.Key].FtWindow=w.H;
            }
        }
        return map.Values.ToList();
    }
    public Desk Connect(){
        var current=All().FirstOrDefault(x=>x.Key==Key);
        if(current==null)throw new InvalidOperationException(Lang.T("세션이 닫혔습니다. 다시 선택하세요."));
        if(current.FtWindow==IntPtr.Zero) {
            Match m=Regex.Match(Label,@"^([0-9]{5,16})(?:@.+)?$");
            if(!m.Success)throw new InvalidOperationException(Lang.T("RustDesk에서 이 세션의 파일 전송을 열어 주세요."));
            using(Process.Start(new ProcessStartInfo(current.Exe,"--file-transfer "+m.Groups[1].Value){
                UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(current.Exe)
            })){}
        } else {
            if(Win.IsIconic(current.FtWindow)) Win.ShowWindowAsync(current.FtWindow,9);
            Win.SetForegroundWindow(current.FtWindow);
        }
        var clock=Stopwatch.StartNew();
        bool switched=false;
        while(clock.ElapsedMilliseconds<10000){
            var windows=Desk.Open().Where(x=>x.Transfer && x.Pid==Pid).ToArray();
            Desk desk=windows.FirstOrDefault(x=>x.Label==Label);
            if(desk!=null){
                if(Win.IsIconic(desk.H))Win.ShowWindowAsync(desk.H,9);
                Win.SetForegroundWindow(desk.H);
                return desk;
            }
            desk=windows.FirstOrDefault(x=>x.H==current.FtWindow);
            if(desk!=null && !switched) {
                var tree=Node.Read(Win.View(desk.H),true);
                var tab=Tabs(tree,true).SingleOrDefault(n=>TabName(n,true)==Label);
                if(tab!=null && tab.Cx>tree[0].X && tab.Cx<tree[0].X+tree[0].W && tab.W>1) {
                    var v=Win.View(desk.H);
                    var p=new Win.XY{x=tab.Cx,y=tab.Cy};
                    if(v!=IntPtr.Zero && Win.ScreenToClient(v,ref p) && Win.Pid(v)==Pid && p.x>0 && p.y>0){
                        var point=(IntPtr)(p.x|(p.y<<16));
                        Win.PostMessage(v,0x200,IntPtr.Zero,point);
                        Win.PostMessage(v,0x201,(IntPtr)1,point);
                        Win.PostMessage(v,0x202,IntPtr.Zero,point);
                        switched=true;
                    }
                }
            }
            Thread.Sleep(150);
        }
        throw new InvalidOperationException(Lang.T("RustDesk에서 선택한 파일 전송 탭을 열어 주세요."));
    }
}
}
