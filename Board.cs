using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
namespace QuickDrop {
internal sealed class Pane {
    public Node Action, Refresh, Find, Clear, Edit, Up;
    public List<Node> Crumbs;
    public string Folder;
    public int Left,Right;
    public List<Node> Tree;
    public List<Node> Rows;
    public Pane(List<Node> tree, Node refresh,Node action) {
        Tree=tree; Refresh=refresh; Action=action;
        // Flutter changes traversal order when a transfer card appears. Locate the
        // navigation row by its bounds and keep offscreen breadcrumbs via their viewport.
        var line=tree.Where(n=>Math.Abs(n.Cy-refresh.Cy)<refresh.H/3).ToList();
        Up=line.Where(n=>n.Role==40 && n.Cx<refresh.Cx && n.Is("Parent directory")).OrderBy(n=>n.Cx).LastOrDefault();
        if(Up==null)throw new InvalidOperationException(Lang.T("RustDesk 경로 표시줄을 찾지 못했습니다."));
        var nav=line.Where(n=>n.Cx>Up.Cx && n.Cx<refresh.Cx).ToList();
        Find=nav.FirstOrDefault(n=>n.Role==40&&n.Is("Search"));
        Clear=nav.FirstOrDefault(n=>n.Role==40&&n.Is("Clear"));
        Edit=nav.FirstOrDefault(n=>n.Role==42);
        Crumbs=line.Where(n=>n.Role==43 && n.Parent!=null && n.Parent.Parent!=null &&
            n.Parent.Parent.Cx>Up.Cx && n.Parent.Parent.Cx<refresh.Cx).ToList();
        if(Crumbs.Any()){
            string root=Crumbs[0].Name;
            if(root=="/"||Regex.IsMatch(root,@"^[A-Za-z]:\\$")){
                string sep=root=="/"?"/":"\\";
                Folder=root+string.Join(sep,Crumbs.Skip(1).Select(n=>n.Name));
            }
        }
        var back=line.Where(n=>n.Role==40 && n.Cx<Up.Cx && n.Is("Back")).OrderBy(n=>n.Cx).Last();
        Left=back.X; Right=refresh.X+refresh.W;
        Rows=tree.Where(n=>n.Role==40 && n.Name.Length>0 && n.Cx>=Left && n.Cx<Right && n.Y>=Action.Y+Action.H && n.Cy<tree[0].Y+tree[0].H).ToList();
    }
    public bool FileRow(Node row){
        var cols=Tree.Where(n=>n.Parent==row.Parent && n.Role==41 && n.X>row.X).OrderBy(n=>n.X).ToList();
        return cols.Count==2 && cols[1].Name.Length>0 && char.IsDigit(cols[1].Name[0]);
    }
    public Node Match(TransferPath path){
        // Flutter uses a non-breaking space in the label, then the unmodified tooltip.
        string label=path.Name.Replace(' ','\u00A0')+". "+path.Name;
        var matches=Rows.Where(n=>TransferPath.SameName(n.Name,label,path.Windows)).ToList();
        if(matches.Count>1)throw new InvalidOperationException(Lang.T("같은 이름의 항목이 여러 개입니다."));
        if(matches.Count==0)return null;
        return matches[0];
    }
}
internal sealed class Board {
    public Pane Local,Remote;
    public List<Node> Tree;
    public Pane Side(bool local){return local?Local:Remote;}
    public static Board Parse(List<Node> tree,string label) {
        if(!Session.Tabs(tree,true).Any(n=>Session.TabName(n,true)==label))return null;
        var refresh=tree.Where(n=>n.Role==40 && n.Is("Refresh File")).OrderBy(n=>n.X).ToArray();
        if(refresh.Length!=2)return null;
        var send=tree.FirstOrDefault(n=>n.Role==43 && n.Is("Send") && n.Y>refresh[0].Cy && n.X<refresh[0].Cx);
        var recv=tree.FirstOrDefault(n=>n.Role==43 && n.Is("Receive") && n.Y>refresh[0].Cy && n.X>refresh[0].Cx);
        if(send==null||recv==null || Math.Abs(send.Cy-recv.Cy)>5)return null;
        return new Board{Tree=tree, Local=new Pane(tree,refresh[0],send),Remote=new Pane(tree,refresh[1],recv)};
    }
}
}
