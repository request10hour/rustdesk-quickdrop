using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Threading;
using System.Web.Script.Serialization;

namespace QuickDrop {
// The worker is another instance of this executable, with a private pair of
// inherited pipes. No peer, file path or password is passed on a command line.
internal sealed class Packet {
    public string Kind,Text,SessionKey,Folder,Language;
    public string[] Paths;
    public bool Send;
    public string Encode(){
        return "QD2 "+Convert.ToBase64String(Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(this)));
    }
    public static Packet Decode(string line){
        if(line==null||!line.StartsWith("QD2 ",StringComparison.Ordinal))return null;
        return new JavaScriptSerializer().Deserialize<Packet>(Encoding.UTF8.GetString(Convert.FromBase64String(line.Substring(4))));
    }
}

internal sealed class Transfer {
    readonly Session selected;
    public volatile bool Cancelled=false;
    string answer;
    public Transfer(Session selected){this.selected=selected;}
    public void Answer(string value){Interlocked.Exchange(ref answer,value);}
    public string Batch(TransferPath[] paths,bool send,string folder,Action<string> progress,Action<string> authPrompt){
        string[] items=paths.Select(p=>p.Full+(p.IsDirectory?(p.Windows?"\\":"/"):"")).ToArray();
        var request=new Packet{Kind="begin",SessionKey=selected.Key,Paths=items,Send=send,Folder=folder,Language=Lang.Choice};
        var start=new ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location,"--worker"){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,
            RedirectStandardError=true,WorkingDirectory=Environment.GetFolderPath(Environment.SpecialFolder.System)
        };
        using(var child=new Process{StartInfo=start}){
            child.Start();
            try{
                child.BeginErrorReadLine();
                child.StandardInput.AutoFlush=true;
                child.StandardInput.WriteLine(request.Encode());
                var reader=child.StandardOutput;
                var read=reader.ReadLineAsync();
                for(;;){
                    if(Cancelled)throw new OperationCanceledException();
                    var secret=Interlocked.Exchange(ref answer,null);
                    if(secret!=null)child.StandardInput.WriteLine(new Packet{Kind="answer",Text=secret}.Encode());
                    if(!read.Wait(75))continue;
                    if(read.Result==null)throw new InvalidOperationException(Lang.T("전송을 완료하지 못했습니다. 잠시 후 다시 시도하세요."));
                    Packet result=Packet.Decode(read.Result);
                    if(result!=null){
                        switch(result.Kind){
                            case "ok":return result.Text;
                            case "error":throw new InvalidOperationException(result.Text);
                            case "cancel":throw new OperationCanceledException();
                            case "auth":authPrompt(result.Text);break;
                            case "status":progress(result.Text);break;
                        }
                    }
                    read=reader.ReadLineAsync();
                }
            }finally{
                Interlocked.Exchange(ref answer,null);
                // EOF requests cancellation, including when the parent exits.
                try{child.StandardInput.Close();}catch(IOException){}
                if(!child.WaitForExit(3500)){
                    try{child.Kill();}catch(InvalidOperationException){}
                }
            }
        }
    }
}

internal sealed class Worker {
    volatile bool stopped;
    string answer;
    readonly StreamReader input=new StreamReader(Console.OpenStandardInput(),Encoding.ASCII);
    readonly StreamWriter output=new StreamWriter(Console.OpenStandardOutput(),Encoding.ASCII){AutoFlush=true};
    public static void Run(){new Worker().Serve();}
    void Emit(string kind,string text){output.WriteLine(new Packet{Kind=kind,Text=text}.Encode());}
    void Listen(){
        try{
            string line;
            while((line=input.ReadLine())!=null){
                var p=Packet.Decode(line);
                if(p==null||p.Kind!="answer")break;
                Interlocked.Exchange(ref answer,p.Text);
            }
        }catch(Exception){}
        finally{stopped=true;}
    }
    void Serve(){
        try{
            var r=Packet.Decode(input.ReadLine());
            if(r==null||r.Kind!="begin")return;
            Lang.Pick(r.Language,false);
            new Thread(Listen){IsBackground=true}.Start();
            var selected=Session.All().FirstOrDefault(s=>s.Key==r.SessionKey);
            if(selected==null)throw new InvalidOperationException(Lang.T("세션이 닫혔습니다. 다시 선택하세요."));
            var items=TransferPath.ParseMany(string.Join("\n",r.Paths),r.Send);
            var engine=new Engine(new Bridge(),()=>stopped,()=>Interlocked.Exchange(ref answer,null),
                s=>Emit("status",s),s=>Emit("auth",s));
            Emit("ok",engine.Run(selected,items,r.Send,r.Folder));
        }catch(OperationCanceledException){Finish("cancel","");}
        catch(InvalidOperationException ex){Finish("error",ex.Message);}
        catch(Exception){Finish("error",Lang.T("파일 전송에 실패했습니다."));}
    }
    void Finish(string kind,string text){try{Emit(kind,text);}catch(IOException){}}
}
}
