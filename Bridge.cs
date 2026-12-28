using System;
using System.Collections.Concurrent;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace QuickDrop {
// RustDesk 1.5.5 (Windows x64 / ARM64), flutter_rust_bridge 1.80.1.
// Only load a matching published core in a one-batch worker.
internal sealed class Bridge : IChannel {
    const string Core="librustdesk.dll";
#if ARM64
    const string Digest="6B6C169F95ED76F705D307767A2E9EA64146768C6D99D18C62ED45FD04DC70F9";
    const string Arch="ARM64";
#else
    const string Digest="0CD52912D9A428044627A2F74CFB8FE7E7D0BA05D48F1296428442F2F4DCF05E";
    const string Arch="x64";
#endif
    const long Stream=10, Command=11, Exit=12;
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr LoadLibraryEx(string name,IntPtr file,uint flags);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool SetDefaultDllDirectories(uint flags);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate byte Post(long port,IntPtr msg);
    [DllImport(Core)] static extern void store_dart_post_cobject(Post callback);
    [DllImport(Core)] static extern IntPtr new_uint_8_list_0(int n);
    [DllImport(Core)] static extern void free_WireSyncReturn(IntPtr ret);
    [DllImport(Core)] static extern void wire_main_get_version(long port);
    [DllImport(Core)] static extern void wire_main_device_id(long port,IntPtr id);
    [DllImport(Core)] static extern void wire_main_device_name(long port,IntPtr name);
    [DllImport(Core)] static extern void wire_main_init(long port,IntPtr appDir,IntPtr config);
    [DllImport(Core)] static extern IntPtr wire_session_add_sync(IntPtr sid,IntPtr peer,byte transfer,byte camera,
        byte forward,byte rdp,byte terminal,IntPtr switchId,byte relay,IntPtr password,byte shared,IntPtr token,IntPtr method);
    [DllImport(Core)] static extern void wire_session_start(long port,IntPtr sid,IntPtr peer);
    [DllImport(Core)] static extern void wire_session_read_remote_dir(long port,IntPtr sid,IntPtr path,byte hidden);
    [DllImport(Core)] static extern void wire_session_send_files(long port,IntPtr sid,int job,IntPtr src,IntPtr dst,
        int index,byte hidden,byte download,byte directory);
    [DllImport(Core)] static extern void wire_session_create_dir(long port,IntPtr sid,int job,IntPtr dir,byte remote);
    [DllImport(Core)] static extern void wire_session_login(long port,IntPtr sid,IntPtr user,IntPtr osPassword,IntPtr pw,byte remember);
    [DllImport(Core)] static extern void wire_session_send2fa(long port,IntPtr sid,IntPtr code,byte trust);
    [DllImport(Core)] static extern void wire_session_cancel_job(long port,IntPtr sid,int job);
    [DllImport(Core)] static extern void wire_session_close(long port,IntPtr sid);
    static Post callback;
    readonly byte[] session=Guid.NewGuid().ToByteArray();
    readonly BlockingCollection<Tuple<long,object[]>> queue=new BlockingCollection<Tuple<long,object[]>>();
    bool opened;

    // Wire input allocations are consumed by Rust, including zero-length strings.
    static IntPtr Bytes(byte[] b){
        IntPtr list=new_uint_8_list_0(b.Length);
        if(b.Length!=0)Marshal.Copy(b,0,Marshal.ReadIntPtr(list),b.Length);
        return list;
    }
    static IntPtr Str(string s){return Bytes(Encoding.UTF8.GetBytes(s));}
    IntPtr Id(){return Bytes(session);}
    // Copy Dart_CObject values while the callback still owns their storage.
    static object Read(IntPtr p,int depth=0){
        if(p==IntPtr.Zero || depth>8)throw new InvalidDataException();
        switch(Marshal.ReadInt32(p)){
            case 0:return null;
            case 1:return Marshal.ReadByte(p,8)!=0;
            case 2:return Marshal.ReadInt32(p,8);
            case 3:return Marshal.ReadInt64(p,8);
            case 4:return BitConverter.Int64BitsToDouble(Marshal.ReadInt64(p,8));
            case 5:
                IntPtr data=Marshal.ReadIntPtr(p,8);
                int size=0;
                while(Marshal.ReadByte(data,size)!=0){
                    if(++size>33554432)throw new InvalidDataException();
                }
                var buf=new byte[size];Marshal.Copy(data,buf,0,size);
                return Encoding.UTF8.GetString(buf);
            case 6:
                long count=Marshal.ReadInt64(p,8);
                if(count<0||count>64)throw new InvalidDataException();
                var list=new object[count];
                IntPtr array=Marshal.ReadIntPtr(p,16);
                for(int i=0;i<count;i++)list[i]=Read(Marshal.ReadIntPtr(array,i*8),depth+1);
                return list;
            default:throw new InvalidDataException();
        }
    }
    byte OnMessage(long port,IntPtr p){
        try{
            object[] value=(object[])Read(p);
            if(port!=Command||Convert.ToInt32(value[0])!=0)queue.Add(Tuple.Create(port,value));
            return 1;
        }catch(Exception){queue.Add(Tuple.Create(port,new object[]{1}));return 0;}
    }
    static Exception Unsupported(){return new InvalidOperationException(Lang.F("RustDesk 1.5.5 {0} 필요",Arch));}
    object InitResult(long port){
        Tuple<long,object[]> x;
        if(!queue.TryTake(out x,10000)||x.Item1!=port||Convert.ToInt32(x.Item2[0])!=0)throw Unsupported();
        return x.Item2[1];
    }
    public void Init(string exe){
        string dll=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(exe)),Core);
        if(IntPtr.Size!=8||!File.Exists(dll))throw Unsupported();
        using(var file=File.OpenRead(dll))
        using(var hash=SHA256.Create()){
            if(BitConverter.ToString(hash.ComputeHash(file)).Replace("-","")!=Digest)throw Unsupported();
            // Keep dependencies out of both the launch directory and the
            // RustDesk directory. This worker needs only the verified core.
            const uint system32=0x800;
            if(!SetDefaultDllDirectories(system32)||LoadLibraryEx(dll,IntPtr.Zero,system32)==IntPtr.Zero)throw Unsupported();
        }
        callback=OnMessage;
        store_dart_post_cobject(callback);
        wire_main_get_version(1);
        if((string)InitResult(1)!="1.5.5")throw Unsupported();
        wire_main_device_id(2,Str(Environment.MachineName));InitResult(2);
        wire_main_device_name(3,Str(Environment.MachineName));InitResult(3);
        wire_main_init(4,Str(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)),Str(""));InitResult(4);
    }
    public void Open(string peer){
        IntPtr ret=wire_session_add_sync(Id(),Str(peer),1,0,0,0,0,Str(""),0,Str(""),0,IntPtr.Zero,Str(""));
        if(ret==IntPtr.Zero)throw Unsupported();
        try{
            var result=(object[])Read(ret);
            if(!Equals(result[1],true)||!Equals(result[0],""))throw new InvalidOperationException(Lang.T("지원하지 않는 세션입니다."));
        }finally{free_WireSyncReturn(ret);}
        opened=true;
        wire_session_start(Stream,Id(),Str(peer));
    }
    public string Poll(int ms){
        Tuple<long,object[]> item;
        if(!queue.TryTake(out item,ms))return null;
        var body=item.Item2;
        if(item.Item1!=Stream||body.Length<2||Convert.ToInt32(body[0])!=0)
            throw new InvalidOperationException(Lang.T("연결이 끊어졌습니다."));
        var ev=body[1] as object[];
        if(ev==null||ev.Length<2||Convert.ToInt32(ev[0])!=0)return null;
        return ev[1] as string;
    }
    public void Login(string text,bool twoFactor){
        if(twoFactor)wire_session_send2fa(Command,Id(),Str(text),0);
        else wire_session_login(Command,Id(),Str(""),Str(""),Str(text),0);
    }
    public void List(string path){wire_session_read_remote_dir(Command,Id(),Str(path),1);}
    public void MakeFolder(int job,string path){wire_session_create_dir(Command,Id(),job,Str(path),1);}
    public void Copy(int job,string src,string dst,bool download){
        wire_session_send_files(Command,Id(),job,Str(src),Str(dst),0,1,(byte)(download?1:0),0);
    }
    public void Cancel(int job){wire_session_cancel_job(Command,Id(),job);}
    public void Close(){
        if(!opened)return;
        opened=false;
        wire_session_close(Exit,Id());
        Tuple<long,object[]> item;
        var watch=System.Diagnostics.Stopwatch.StartNew();
        while(watch.ElapsedMilliseconds<1200 && queue.TryTake(out item,1200) && item.Item1!=Exit){}
    }
}
}
