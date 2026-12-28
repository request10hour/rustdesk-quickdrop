using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuickDrop {
internal interface IChannel {
    void Init(string exe);
    void Open(string peer);
    string Poll(int ms);
    void Login(string text,bool twoFactor);
    void List(string path);
    void MakeFolder(int job,string path);
    void Copy(int job,string src,string dst,bool download);
    void Cancel(int job);
    void Close();
}

// Only one outstanding operation per file connection. Directory reads have
// no unique request ID in RustDesk, so both path and event type must match.
internal sealed class Engine {
    sealed class Item {
        public string Name;
        public long Size;
        public int Type;
        public bool Dir {get{return Type==0;}}
        public void Check(){
            if(Type!=4 && Type!=0)throw Fail("링크는 전송할 수 없습니다.");
        }
    }
    readonly IChannel core;
    readonly Func<bool> cancelled;
    readonly Func<string> answer;
    readonly Action<string> progress,auth;
    readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=33554432,RecursionLimit=16};
    int nextJob,activeJob;
    bool remoteWindows,sending;
    string prefix="";
    const string Changed="파일이 변경되었습니다. 다시 확인하세요.";
    const string Denied="파일 전송 권한이 없습니다.";
    const string FolderError="폴더를 열 수 없습니다. 경로와 권한을 확인하세요.";
    const string Failed="파일 전송에 실패했습니다.";
    const string TimedOut="연결 시간이 초과되었습니다.";
    const string Unsupported="지원하지 않는 세션입니다.";
    const string Conflict="같은 이름이 있습니다. 다른 폴더를 선택하세요.";

    public Engine(IChannel channel,Func<bool> cancelled,Func<string> answer,Action<string> progress,Action<string> authPrompt){
        core=channel;this.cancelled=cancelled;this.answer=answer;this.progress=progress;auth=authPrompt;
    }
    static InvalidOperationException Fail(string key){return new InvalidOperationException(Lang.T(key));}
    static InvalidOperationException Exists(string name){return new InvalidOperationException(Lang.F("이미 있습니다 · {0}",name));}
    static string Field(Map data,string key){
        object value;return data.TryGetValue(key,out value)?Convert.ToString(value,CultureInfo.InvariantCulture):"";
    }
    static int Number(Map data,string key){
        int n;if(!int.TryParse(Field(data,key),out n))throw Fail(Failed);
        return n;
    }
    static IEnumerable<Item> Items(Map dir){
        object list;
        if(!dir.TryGetValue("entries",out list)||!(list is IEnumerable))throw Fail(FolderError);
        foreach(Map entry in (IEnumerable)list){
            int type=Number(entry,"entry_type");
            long size;
            if(!long.TryParse(Field(entry,"size"),out size)||size<0){
                if(type==4)throw Fail(Changed);
                size=0;
            }
            yield return new Item{Type=type,Name=Field(entry,"name"),Size=size};
        }
    }
    void Check(){
        if(cancelled())throw new OperationCanceledException();
    }
    Map Event(){
        Check();
        string raw=core.Poll(100);
        if(raw==null)return null;
        if(raw=="close")throw Fail("연결이 끊어졌습니다.");
        var ev=json.Deserialize<Map>(raw);
        switch(Field(ev,"name")){
            case "permission":if(Field(ev,"file")=="false")throw Fail(Denied);break;
            case "set_multiple_windows_session":throw Fail(Unsupported);
            case "job_error":
                if(Field(ev,"err")=="one-way-file-transfer-tip")throw Fail(Denied);
                throw Fail(activeJob==0?FolderError:Failed);
            case "override_file_confirm":throw Fail(Conflict);
        }
        return ev;
    }
    void Connect(Session session){
        if(session.PeerId==null)throw Fail(Unsupported);
        progress(Lang.T("세션 연결 중…"));
        Check();
        core.Init(session.Exe);
        Check();
        core.Open(session.PeerId);
        var clock=Stopwatch.StartNew();
        int seconds=35;
        bool authenticated=false;
        string pending="";
        while(clock.Elapsed.TotalSeconds<seconds){
            Check();
            if(pending!=""){
                var text=answer();
                if(!String.IsNullOrEmpty(text)){
                    core.Login(text,pending=="2fa");
                    pending="";auth("");
                    progress(Lang.T("세션 연결 중…"));
                    clock.Restart();
                }
            }
            Map ev=Event();if(ev==null)continue;
            switch(Field(ev,"name")){
                case "msgbox":
                    var type=Field(ev,"type");
                    if(type=="input-password"||type=="re-input-password"||type=="input-2fa"){
                        pending=type=="input-2fa"?"2fa":"password";
                        progress(Lang.T(type=="re-input-password"?"다시 시도하세요.":pending=="2fa"?"인증 코드":"비밀번호"));
                        auth(pending);
                    }else if(type.StartsWith("wait-remote-accept",StringComparison.Ordinal)){
                        progress(Lang.T("원격 승인을 기다리는 중…"));
                    }else throw Fail("연결이 끊어졌습니다.");
                    seconds=180;clock.Restart();
                    break;
                case "peer_info":
                    int sep=session.Label.IndexOf('@');
                    if(sep>=0&&!String.Equals(session.Label.Substring(sep+1),Field(ev,"hostname"),StringComparison.OrdinalIgnoreCase))
                        throw Fail("원격 기기가 일치하지 않습니다.");
                    remoteWindows=Field(ev,"platform").Equals("Windows",StringComparison.OrdinalIgnoreCase);
                    authenticated=true;
                    if(pending!=""){pending="";auth("");}
                    seconds=30;clock.Restart();
                    break;
                case "file_dir":
                    // Drain the automatic home/last-folder listing before explicit reads.
                    if(authenticated)return;
                    break;
            }
        }
        throw Fail(TimedOut);
    }
    Map Next(){
        var ev=Event();
        if(ev!=null && Field(ev,"name")=="msgbox")throw Fail("연결이 끊어졌습니다.");
        return ev;
    }
    List<Item> Remote(string folder){
        Check();
        core.List(folder);
        var timer=Stopwatch.StartNew();
        while(timer.Elapsed.TotalSeconds<45){
            Map ev=Next();if(ev==null||Field(ev,"name")!="file_dir")continue;
            Map dir=json.Deserialize<Map>(Field(ev,"value"));
            if(Number(dir,"id")>0)continue;
            if(TransferPath.SameFolder(Field(dir,"path"),folder))return Items(dir).ToList();
        }
        throw Fail(TimedOut);
    }
    Item Find(IEnumerable<Item> items,string name){
        var matches=items.Where(e=>TransferPath.SameName(e.Name,name,remoteWindows)).Take(2).ToArray();
        if(matches.Length>1)throw Fail("같은 이름의 항목이 여러 개입니다.");
        return matches.FirstOrDefault();
    }
    static void NoLink(string path){
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw Fail("링크는 전송할 수 없습니다.");
    }
    static void CheckLocal(string path){
        for(string part=path;part!=null;part=Path.GetDirectoryName(part))NoLink(part);
    }
    static Item Local(string path){
        NoLink(path);
        bool dir=Directory.Exists(path);
        return new Item{Name=Path.GetFileName(path),Type=dir?0:4,Size=dir?0:new FileInfo(path).Length};
    }
    static string Join(string folder,string name,bool windows){
        if(String.IsNullOrEmpty(name)||name.Contains("/")||name.Contains("\\")||name=="."||name=="..")throw Fail(Changed);
        char sep=windows?'\\':'/';
        var full=folder.TrimEnd(sep)+sep+name;
        // Use the same strict Windows component validation for every child.
        var parsed=TransferPath.Parse(full,false);
        if(parsed.Name!=name||parsed.Full!=full)throw Fail(Changed);
        return full;
    }
    static void Vacant(string path){
        if(File.Exists(path)||Directory.Exists(path))throw Exists(Path.GetFileName(path));
        // File.Exists can be false for a dangling link.
        try{File.GetAttributes(path);throw Exists(Path.GetFileName(path));}
        catch(FileNotFoundException){}
        catch(DirectoryNotFoundException){}
    }
    void CheckRemoteTarget(IEnumerable<Item> contents,string name){
        if(Find(contents,name)!=null||Find(contents,name+".download")!=null||Find(contents,name+".digest")!=null)
            throw Exists(name);
    }
    void CheckUploadNames(HashSet<string> names){
        if(!sending)return;
        // A second source must not double as RustDesk's transfer sidecar.
        foreach(string name in names)
            if(names.Contains(name+".download")||names.Contains(name+".digest"))throw Fail("같은 이름은 따로 전송하세요.");
    }
    void CancelActive(){
        if(activeJob==0)return;
        try{core.Cancel(activeJob);}catch(Exception){}
        activeJob=0;
    }
    void WaitForJob(string src,Item item){
        bool receivedMetadata=false;
        var clock=Stopwatch.StartNew();
        while(clock.Elapsed.TotalSeconds<120){
            var ev=Next();if(ev==null)continue;
            string kind=Field(ev,"name");
            if(kind=="file_dir" && !sending){
                Map dir=json.Deserialize<Map>(Field(ev,"value"));
                if(Number(dir,"id")!=activeJob)continue;
                Item[] files=Items(dir).Take(2).ToArray();
                if(files.Length!=1||files[0].Type!=4||files[0].Name!=""||files[0].Size!=item.Size||
                   !TransferPath.SameName(src,Field(dir,"path"),remoteWindows))throw Fail(Changed);
                receivedMetadata=true;
                clock.Restart();
                continue;
            }
            if(kind!="job_progress"&&kind!="job_done")continue;
            if(Number(ev,"id")!=activeJob)continue;
            if(kind=="job_done"){
                if(!sending&&!receivedMetadata)throw Fail(Changed);
                activeJob=0;
                return;
            }
            double done;
            if(item.Size>0&&double.TryParse(Field(ev,"finished_size"),NumberStyles.Float,CultureInfo.InvariantCulture,out done)){
                int percent=(int)Math.Min(99,Math.Max(0,done*100/item.Size));
                progress(prefix+percent+"%  "+item.Name);
            }
            clock.Restart();
        }
        throw Fail(TimedOut);
    }
    void ReceiveFile(string src,string dst,Item item){
        // RustDesk uses .download and .digest sidecars. Keep these away from
        // user filenames and publish with a same-volume, no-replace move.
        string temp=Path.Combine(Path.GetDirectoryName(dst),".qd-"+Guid.NewGuid().ToString("N"));
        Vacant(temp);Vacant(temp+".download");Vacant(temp+".digest");
        try{
            activeJob=++nextJob;
            core.Copy(activeJob,src,temp,true);
            WaitForJob(src,item);
            Check();
            if(!File.Exists(temp)||Local(temp).Size!=item.Size)throw Fail(Changed);
            Vacant(dst);
            File.Move(temp,dst);
        }finally{
            CancelActive();
            foreach(var suffix in new[]{"",".download",".digest"}){
                try{File.Delete(temp+suffix);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
    void Upload(string src,string dst,string parent,Item item){
        Item current=Local(src);
        if(current.Type!=item.Type||current.Size!=item.Size)throw Fail(Changed);
        activeJob=++nextJob;
        if(item.Dir)core.MakeFolder(activeJob,dst);
        else core.Copy(activeJob,src,dst,false);
        WaitForJob(src,item);
        var check=Find(Remote(parent),item.Name);
        if(check==null||check.Type!=item.Type||(!item.Dir&&check.Size!=item.Size))throw Fail(Changed);
    }
    void Copy(string src,string parent,Item item,int depth){
        Check();
        if(depth>192)throw Fail(FolderError);
        item.Check();
        bool win=!sending||remoteWindows;
        string dst=Join(parent,item.Name,win);
        if(!sending)Vacant(dst);
        progress(prefix+Lang.T(item.Dir?"폴더 확인 중…":"전송 중…")+"  "+item.Name);
        if(!item.Dir){
            if(sending)Upload(src,dst,parent,item);
            else ReceiveFile(src,dst,item);
            return;
        }
        // Enumerate explicitly so empty directories survive, including when
        // transferring between file systems with different case sensitivity.
        var entries=sending?Directory.EnumerateFileSystemEntries(src).Select(path=>{Check();return Local(path);}).ToList():Remote(src);
        var seen=new HashSet<string>(win?StringComparer.OrdinalIgnoreCase:StringComparer.Ordinal);
        foreach(var entry in entries){
            Check();entry.Check();
            Join(dst,entry.Name,win);
            if(!seen.Add(entry.Name))throw Fail("같은 이름은 따로 전송하세요.");
        }
        CheckUploadNames(seen);
        Check();
        if(sending)Upload(src,dst,parent,item);
        else{Vacant(dst);Directory.CreateDirectory(dst);NoLink(dst);}
        foreach(var entry in entries){
            string child=Join(src,entry.Name,sending||remoteWindows);
            Copy(child,dst,entry,depth+1);
        }
    }
    public string Run(Session selected,TransferPath[] paths,bool send,string folder){
        sending=send;
        try{
            folder=TransferPath.DirectoryPath(folder,!send);
            if(!send){
                CheckLocal(folder);
                foreach(var path in paths)Vacant(Join(folder,path.Name,true));
            }
            Connect(selected);
            progress(Lang.T("폴더 확인 중…"));
            if(send && remoteWindows==folder.StartsWith("/",StringComparison.Ordinal))throw Fail(FolderError);
            var dest=send?Remote(folder):null;
            var seen=new HashSet<string>(!send||remoteWindows?StringComparer.OrdinalIgnoreCase:StringComparer.Ordinal);
            var items=new List<Item>();
            var cache=new Dictionary<string,List<Item>>(remoteWindows?StringComparer.OrdinalIgnoreCase:StringComparer.Ordinal);
            foreach(var path in paths){
                Check();
                if(!seen.Add(path.Name))throw Fail("같은 이름은 따로 전송하세요.");
                Item item;
                if(send){
                    CheckLocal(path.Full);
                    item=Local(path.Full);
                    CheckRemoteTarget(dest,item.Name);
                }else{
                    if(remoteWindows!=path.Windows)throw Fail(FolderError);
                    Vacant(Join(folder,path.Name,true));
                    List<Item> listing;
                    if(!cache.TryGetValue(path.Folder,out listing))cache[path.Folder]=listing=Remote(path.Folder);
                    item=Find(listing,path.Name);
                    if(item==null)throw Fail("일치하는 파일이 없습니다. 경로와 파일명을 확인하세요.");
                    item.Check();
                    item.Name=path.Name;
                }
                if(path.IsDirectory&&!item.Dir)throw Fail("파일과 폴더 구분을 확인하세요.");
                items.Add(item);
            }
            CheckUploadNames(seen);
            for(int i=0;i<paths.Length;i++){
                prefix=paths.Length==1?"":(i+1)+"/"+paths.Length+"  ";
                Copy(paths[i].Full,folder,items[i],0);
            }
            return Lang.F(send?"{0}개 보내기 완료":"{0}개 받기 완료",paths.Length);
        }catch(IOException){throw Fail(FolderError);}
        catch(UnauthorizedAccessException){throw Fail(FolderError);}
        finally{CancelActive();core.Close();}
    }
}
}
