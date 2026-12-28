using System;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Collections.Generic;

namespace QuickDrop {
internal sealed class Transfer {
    readonly Session session;
    Desk desk;
    IntPtr view;
    int finished;
    public volatile bool Cancelled;
    public Transfer(Session s){session=s;}
    [DllImport("user32")] static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32")] static extern int ReleaseDC(IntPtr hwnd,IntPtr hdc);
    [DllImport("gdi32")] static extern uint GetPixel(IntPtr dc,int x,int y);

    static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    void Check(){
        if(Cancelled)throw new OperationCanceledException();
        Need(Win.Pid(desk.H)==desk.Pid && Win.Pid(view)==desk.Pid &&
            Win.Title(desk.H)==session.Label+Desk.FtSuffix && Win.IsWindowVisible(view) && !Win.IsIconic(desk.H),
            Lang.T("선택한 RustDesk 탭이 바뀌었습니다."));
    }
    Board Read(){
        Check();
        var nodes=Node.Read(view,false);
        Check();
        return Board.Parse(nodes,session.Label);
    }
    Board Wait(Func<Board,bool> ok, string error, int ms=4000){
        var watch=Stopwatch.StartNew();
        do {
            try {
                var board=Read();
                if(board!=null && ok(board))return board;
            } catch(COMException) {}
            Thread.Sleep(85);
        }while(watch.ElapsedMilliseconds<ms);
        throw new InvalidOperationException(error);
    }
    void Post(int message,int w,int l){
        Need(Win.PostMessage(view,message,(IntPtr)w,(IntPtr)l),Lang.T("RustDesk에 입력할 수 없습니다."));
    }
    void ClickAt(int x,int y){
        Check();
        var p=new Win.XY{x=x,y=y};
        Need(Win.ScreenToClient(view,ref p) && p.x>0 && p.y>0 && p.x<32768 && p.y<32768,Lang.T("창 위치가 바뀌었습니다."));
        int point=p.x|(p.y<<16);
        Post(0x200,0,point);Post(0x201,1,point);Post(0x202,0,point);
        Thread.Sleep(120);
    }
    void Click(Node n){
        int x,y,w,h;
        Need(n!=null,Lang.T("RustDesk 항목을 확인하지 못했습니다."));
        n.Acc.accLocation(out x,out y,out w,out h,0);
        Need(x==n.X && y==n.Y && w==n.W && h==n.H,Lang.T("RustDesk 창이 이동했습니다. 다시 시도하세요."));
        ClickAt(n.Cx,n.Cy);
    }
    void Key(int key,int scan){
        Post(0x100,key,1|(scan<<16));
        Post(0x101,key,unchecked((int)0xc0000001)|(scan<<16));
    }
    void Text(Node edit,string value){
        Check();
        Need(edit!=null && edit.Focused,Lang.T("RustDesk 입력 칸을 확인할 수 없습니다."));
        if(!string.IsNullOrEmpty(edit.Value)){
            Key(35,79);
            for(int i=0; i<edit.Value.Length+1; i++)Key(8,14);
            Thread.Sleep(120);
        }
        Check();
        foreach(char c in value)Post(0x102,c,1);
        Thread.Sleep(125);
    }
    Board Reset(bool local){
        var b=Wait(z=>true,Lang.T("파일 전송 창에서 연결을 확인하세요."),8000);
        var p=b.Side(local);
        if(p.Clear!=null)Click(p.Clear);
        else if(p.Edit!=null)ClickAt(p.Left+15,p.Refresh.Y-p.Refresh.H);
        else return b;
        return Wait(z=>z.Side(local).Find!=null,Lang.T("RustDesk 검색을 닫아 주세요."));
    }
    Board Navigate(bool local,string folder) {
        Board b=Reset(local); Pane p=b.Side(local);
        if(TransferPath.SameFolder(p.Folder,folder))return b;
        Need(p.Find!=null,Lang.T("RustDesk 경로 표시줄을 확인하세요."));
        var visible=p.Crumbs.Where(c=>c.X>=p.Up.X+p.Up.W && c.X+c.W<=p.Find.X).OrderBy(c=>c.X).ToArray();
        int x=p.Find.Cx-(int)Math.Round(p.Find.H*51.0/32);
        for(int i=visible.Length-1;i>0;i--){
            int prev=visible[i-1].X+visible[i-1].W;
            if(visible[i].X-prev>p.Find.H*0.45){x=(visible[i].X+prev)/2;break;}
        }
        ClickAt(x,p.Find.Cy);
        b=Wait(z=>z.Side(local).Edit!=null && z.Side(local).Edit.Focused && z.Side(local).Clear==null,Lang.T("RustDesk 주소 입력 칸을 열지 못했습니다."),2200);
        Text(b.Side(local).Edit,folder);
        b=Wait(z=>z.Side(local).Edit!=null && z.Side(local).Edit.Focused && z.Side(local).Edit.Value==folder,
           Lang.T("폴더 경로가 일치하지 않아 중단했습니다."),2500);
        Check(); Key(13,28);
        Thread.Sleep(250);
        return Wait(z=>TransferPath.SameFolder(z.Side(local).Folder,folder),Lang.T("폴더를 열 수 없습니다. 경로와 권한을 확인하세요."),7000);
    }
    static bool Blue(Node row){
        IntPtr dc=GetDC(IntPtr.Zero);
        try{
            int y=row.Y+row.H/4,hits=0;
            for(int x=row.X+4;x<row.X+row.W-2;x+=Math.Max(2,row.W/8)){
                uint color=GetPixel(dc,x,y);
                int r=(int)(color&255), g=(int)(color>>8&255), b=(int)(color>>16&255);
                if(b>222 && g>106 && g<176 && r<82 && b-r>155 && ++hits>=2)return true;
            }
            return false;
        }finally{ReleaseDC(IntPtr.Zero,dc);}
    }
    public string Batch(TransferPath[] paths, bool send, string dest, Action<string> status) {
        if(!send){
            dest=TransferPath.DirectoryPath(dest,true);
            foreach(var path in paths){
                string existing=Path.Combine(dest,path.Name);
                Need(!File.Exists(existing) && !Directory.Exists(existing),Lang.F("이미 있습니다 · {0}",path.Name));
            }
        }
        finished=0;
        status(Lang.T("세션 연결 중…"));
        desk=session.Connect(); view=Win.View(desk.H);
        for(int i=0;i<25 && view==IntPtr.Zero;i++){Thread.Sleep(120);view=Win.View(desk.H);}
        Need(view!=IntPtr.Zero,Lang.T("RustDesk 파일 전송 창을 확인하세요."));
        Thread.Sleep(165);
        if(string.IsNullOrEmpty(dest)){
            var ready=Reset(!send);
            if(ready.Side(!send).Folder==null)
                ready=Wait(z=>z.Side(!send).Folder!=null,Lang.T("원격 저장 폴더를 지정하세요."),6000);
            dest=ready.Side(!send).Folder;
            Need(!string.IsNullOrEmpty(dest),Lang.T("저장할 폴더를 지정하세요."));
            dest=TransferPath.DirectoryPath(dest,!send);
        }else{
            dest=TransferPath.DirectoryPath(dest,!send);
            Navigate(!send,dest);
        }
        if(send && dest.Length>=3 && dest[1]==':')
            Need(paths.Select(p=>p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()==paths.Length,Lang.T("같은 이름은 따로 전송하세요."));
        for(int i=0;i<paths.Length;i++) {
            string prefix=paths.Length==1?"":(i+1)+" / "+paths.Length+" · ";
            try {
                Go(paths[i],send,dest,msg=>status(prefix+msg));
            }catch(InvalidOperationException ex){
                if(paths.Length==1)throw;
                throw new InvalidOperationException(Lang.F("{0}개 요청 후 중지 · {1} · {2}",i,paths[i].Name,ex.Message));
            }
        }
        if(finished==paths.Length)return Lang.F(send?"{0}개 보내기 완료":"{0}개 받기 완료",paths.Length);
        return Lang.F("{0}개 전송 요청 · RustDesk에서 진행 확인",paths.Length);
    }
    void Go(TransferPath path,bool send,string dest,Action<string> status) {
        string target=null;
        if(!send) {
            target=Path.Combine(dest,path.Name);
            Need(!File.Exists(target) && !Directory.Exists(target),Lang.T("같은 이름이 있습니다. 다른 폴더를 선택하세요."));
        }
        status(Lang.T("폴더 확인 중…"));
        var board=Navigate(send,path.Folder);
        var side=board.Side(send);
        Need(TransferPath.SameFolder(board.Side(!send).Folder,dest),Lang.T("저장 폴더가 바뀌었습니다."));
        status(Lang.T("항목 찾는 중…"));
        if(!side.Rows.Any(n=>n.Name.EndsWith(". "+path.Name,StringComparison.Ordinal))){
            Click(side.Refresh);
            Thread.Sleep(160);
            board=Wait(z=>TransferPath.SameFolder(z.Side(send).Folder,path.Folder) &&
                TransferPath.SameFolder(z.Side(!send).Folder,dest),Lang.T("폴더가 바뀌었습니다."));
            side=board.Side(send);
        }
        Click(side.Find);
        board=Wait(z=>z.Side(send).Edit!=null && z.Side(send).Edit.Focused && z.Side(send).Clear!=null,Lang.T("검색 칸을 열지 못했습니다."),2200);
        Text(board.Side(send).Edit,path.Name);
        Func<Board,bool> correct=z=>{
            var a=z.Side(send);
            return a.Edit!=null && a.Edit.Value==path.Name && a.Clear!=null && a.Match(path)!=null &&
                   TransferPath.SameFolder(z.Side(!send).Folder,dest);
        };
        board=Wait(correct,Lang.T("일치하는 파일이 없습니다. 경로와 파일명을 확인하세요."),3500);
        side=board.Side(send);
        var row=side.Match(path);
        bool isDirectory=!side.FileRow(row);
        Need(send ? (path.IsDirectory==isDirectory) : (!path.IsDirectory || isDirectory),
            Lang.T("파일과 폴더 구분을 확인하세요."));
        path.IsDirectory=isDirectory;
        Need(!Blue(row),Lang.T("기존 선택을 해제한 뒤 다시 시도하세요."));
        Need(Win.GetAsyncKeyState(16)>=0 && Win.GetAsyncKeyState(17)>=0,Lang.T("Shift와 Ctrl을 놓고 다시 시도하세요."));
        Click(row);Thread.Sleep(150);
        board=Wait(correct,Lang.T("파일 선택을 확인하지 못했습니다."),2000);
        side=board.Side(send);
        row=side.Match(path);
        Need(Blue(row) && !side.Rows.Any(n=>n!=row && Blue(n)),Lang.T("RustDesk 창이 가려졌습니다. 다시 시도하세요."));
#if PREVIEW
        status("선택 검증 완료 · "+path.Name+(isDirectory?" [폴더]":" [파일]"));
        Click(side.Clear);
#else
        Need(send?(isDirectory?Directory.Exists(path.Full):File.Exists(path.Full)):!File.Exists(target) && !Directory.Exists(target),Lang.T("파일이 변경되었습니다. 다시 확인하세요."));
        Check();
        Click(side.Action);
        status(Lang.T("전송 요청 중…"));
        Thread.Sleep(230);
        var after=Wait(z=>correct(z) && !Blue(z.Side(send).Match(path)),
            Lang.T("요청 결과를 RustDesk에서 확인하세요."),3200);
        Func<Node,bool> completed=n=>n.Cx>after.Remote.Right && n.Name.EndsWith(". "+path.Full,StringComparison.Ordinal)
            && RustDeskLabels.Completed(n.Name);
        if(after.Tree.Count(completed)>board.Tree.Count(completed) &&
           (send || (isDirectory?Directory.Exists(target):File.Exists(target))))finished++;
        Click(after.Side(send).Clear);
#endif
    }
#if PREVIEW || INTEGRATION
    public void Restore(string local,string remote){
        Navigate(true,local);
        Navigate(false,remote);
    }
#endif
}
}
