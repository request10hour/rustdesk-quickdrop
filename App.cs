using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

[assembly: AssemblyTitle("QuickDrop")]
[assembly: AssemblyDescription("QuickDrop for RustDesk")]
[assembly: AssemblyVersion("2.0.0.0")]

namespace QuickDrop {
internal class App {
    Window w;
    TextBox file,dest;
    PasswordBox secret;
    TextBlock peer,status;
    Session current;
    List<Session> sessions=new List<Session>();
    readonly Dictionary<string,string> remoteFolders=new Dictionary<string,string>(StringComparer.Ordinal);
    bool busy,reading,closed,cancelPending;
    string challenge;
    string lastPeer;
    string download;
    Transfer active;
    DispatcherTimer dismiss=new DispatcherTimer{Interval=TimeSpan.FromSeconds(4)};
    T Get<T>(string name) where T:class{return (T)w.FindName(name);}
    Button Btn(string name){return Get<Button>(name);}
    TextBlock Label(string name){return Get<TextBlock>(name);}
    [STAThread] static void Main(string[] args){
        if(args.Length==1 && args[0]=="--worker"){Worker.Run();return;}
        try{
            var a=new Application();
            var panel=new App();
            a.Run(panel.w);
        }catch(Exception e){ MessageBox.Show(e.GetBaseException().Message,"QuickDrop",MessageBoxButton.OK,MessageBoxImage.Error); }
    }
    readonly List<Action> translations=new List<Action>();
    void BindText(DependencyObject element){
        var control=element as FrameworkElement;
        if(control==null)return;
        string tooltip=control.ToolTip as string;
        if(tooltip!=null)translations.Add(()=>control.ToolTip=Lang.T(tooltip));
        var text=control as TextBlock;
        if(text!=null&&!string.IsNullOrEmpty(text.Text)){
            string original=text.Text;
            translations.Add(()=>text.Text=Lang.T(original));
        }
        string name=System.Windows.Automation.AutomationProperties.GetName(control);
        if(!string.IsNullOrEmpty(name))
            translations.Add(()=>System.Windows.Automation.AutomationProperties.SetName(control,Lang.T(name)));
        foreach(object child in LogicalTreeHelper.GetChildren(element)){
            if(child is FrameworkElement)BindText((FrameworkElement)child);
        }
    }
    void RefreshText(){
        foreach(var set in translations)set();
        var actions=(Grid)Btn("Receive").Parent;
        actions.ColumnDefinitions[1].Width=new GridLength(Lang.T("받기")=="Empfangen"?0.83:1,GridUnitType.Star);
        UpdateSendTip();
        file.ToolTip=file.Text.Length==0?Lang.T("파일·폴더 경로 · 한 줄에 하나씩"):file.Text;
        int n=file.Text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Length;
        Label("Count").Text=n>1?Lang.F("{0}개",n):"";
        UpdateFolder();
        if(w.IsLoaded)Select(current);
        status.Visibility=Visibility.Collapsed;
    }
    App(){
        var asm=Assembly.GetExecutingAssembly();
        using(var stream=asm.GetManifestResourceStream("Panel.xaml"))w=(Window)XamlReader.Load(stream);
        using(var stream=asm.GetManifestResourceStream("QuickDrop.ico")){
            var image=new IconBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            w.Icon=image.Frames.Last();Get<Image>("Logo").Source=image.Frames.Last();
        }
        file=Get<TextBox>("File");dest=Get<TextBox>("Dest");status=Label("Status");peer=Label("Peer");
        secret=Get<PasswordBox>("Secret");
        file.AcceptsReturn=true; file.MaxLines=3;file.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        BindText(Get<Border>("Surface"));
        file.TextChanged+=delegate{
            int count=file.Text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Length;
            Label("FileHint").Visibility=file.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
            Label("Count").Text=count>1?Lang.F("{0}개",count):"";
            file.ToolTip=file.Text.Length==0?Lang.T("파일·폴더 경로 · 한 줄에 하나씩"):file.Text;
            Get<Border>("InputBox").Height=count<2?32:count==2?48:64;
            if(!busy)status.Visibility=Visibility.Collapsed;
        };
        dest.TextChanged+=delegate{
            Label("DestHint").Visibility=dest.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
            if(dest.IsVisible && current!=null && current.PeerId!=null && string.IsNullOrWhiteSpace(dest.Text)){
                remoteFolders.Remove(current.PeerId);
                UpdateSendTip();
            }
        };
        secret.PasswordChanged+=delegate{
            using(var value=secret.SecurePassword){
                Btn("Answer").IsEnabled=value.Length>0;
                Label("SecretHint").Visibility=value.Length==0?Visibility.Visible:Visibility.Collapsed;
            }
        };
        Get<Border>("Surface").PreviewMouseLeftButtonDown+=DragSurface;
        Btn("Close").Click+=delegate{w.Close();};
        Btn("Min").Click+=delegate{w.WindowState=WindowState.Minimized;};
        Btn("Pin").Click+=delegate{
            w.Topmost=!w.Topmost;
            Btn("Pin").Background=w.Topmost?(Brush)w.Resources["Pale"]:Brushes.Transparent;
            Btn("Pin").Foreground=w.Topmost?(Brush)w.Resources["Blue"]:Brushes.DimGray;
        };
        Btn("Choose").Click+=async delegate{await Scan(); ShowSessions();};
        Btn("Folder").Click+=delegate{ChooseFolder();};
        Btn("Send").PreviewMouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){
            e.Handled=true;if(!busy && Supported())EditDestination();
        };
        Btn("Browse").Click+=delegate{
            if(current!=null && current.PeerId!=null)remoteFolders.Remove(current.PeerId);
            ResetDestination();file.Focus();
        };
        Btn("Send").Click+=delegate{Run(true);};
        Btn("Receive").Click+=delegate{Run(false);};
        Btn("Paste").Click+=delegate{Paste();};
        Btn("Cancel").Click+=delegate{Cancel();};
        Btn("Answer").Click+=delegate{Answer();};
        w.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
            if(e.Key==Key.Escape) {
                if(busy)Cancel();
                else if(status.IsVisible)status.Visibility=Visibility.Collapsed;
                else if(dest.IsVisible){ResetDestination();file.Focus();}
                else {file.Clear();file.Focus();}
                e.Handled=true;return;
            }
            // Leave paste in the password field entirely to PasswordBox.
            if(busy){
                if(e.Key==Key.Enter && secret.IsKeyboardFocusWithin){e.Handled=true;Answer();}
                return;
            }
            if(e.Key==Key.Enter && dest.IsKeyboardFocused){
                e.Handled=true;Run(true);return;
            }
            if(Keyboard.Modifiers==ModifierKeys.Control && e.Key==Key.V && !dest.IsKeyboardFocused){e.Handled=true;Paste();}
            if(Keyboard.Modifiers==ModifierKeys.Control && e.Key==Key.Enter && file.IsKeyboardFocused){
                e.Handled=true;Run(false);
            }
        };
        w.PreviewDragOver+=delegate(object sender,DragEventArgs e){
            e.Effects=!busy && (e.Data.GetDataPresent(DataFormats.FileDrop)||e.Data.GetDataPresent(DataFormats.UnicodeText))?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;
        };
        w.PreviewDrop+=delegate(object sender,DragEventArgs e){
            e.Handled=true;if(busy)return;
            if(e.Data.GetDataPresent(DataFormats.FileDrop))Fill(string.Join("\r\n",(string[])e.Data.GetData(DataFormats.FileDrop)));
            else if(e.Data.GetDataPresent(DataFormats.UnicodeText))Fill(e.Data.GetData(DataFormats.UnicodeText) as string);
        };
        download=Destination.Read();RefreshText();
        dismiss.Tick+=delegate{dismiss.Stop();if(!busy)status.Visibility=Visibility.Collapsed;};
        w.Closing+=delegate{closed=true;Cancel();secret.Clear();};
        w.Loaded+=async delegate{file.Focus();await Scan();};
        w.Activated+=async delegate{if(w.IsLoaded&&!busy)await Scan();};
        var poll=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};
        poll.Tick+=async delegate{if(!busy && !closed && w.IsActive)await Scan();};poll.Start();
    }
    // Keep controls interactive, including the empty space inside each field.
    void DragSurface(object sender,MouseButtonEventArgs e){
        if(e.LeftButton!=MouseButtonState.Pressed)return;
        var item=e.OriginalSource as DependencyObject;
        while(item!=null && item!=sender){
            if(item is System.Windows.Controls.Primitives.ButtonBase ||
               item is System.Windows.Controls.Primitives.TextBoxBase ||
               item is PasswordBox || item==Get<Border>("AuthBox") ||
               item==Get<Border>("InputBox") || item==Get<Border>("DestBox"))return;
            item=item is Visual ? VisualTreeHelper.GetParent(item) : LogicalTreeHelper.GetParent(item);
        }
        if(item!=sender)return;
        e.Handled=true;
        w.DragMove();
    }
    void Fill(string text){
        if(busy||string.IsNullOrWhiteSpace(text))return;
        string incoming=text.Trim('\r','\n');
        bool append=file.IsKeyboardFocused && file.SelectionLength==0 && file.CaretIndex==file.Text.Length &&
            file.Text.EndsWith("\n",StringComparison.Ordinal);
        file.Text=append?file.Text+incoming:incoming;
        file.Focus();file.CaretIndex=file.Text.Length;file.ScrollToEnd();
    }
    void Paste(){
        if(busy)return;
        try{
            if(Clipboard.ContainsFileDropList())Fill(string.Join("\r\n",Clipboard.GetFileDropList().Cast<string>()));
            else if(Clipboard.ContainsText())Fill(Clipboard.GetText());
            else Info(Lang.T("경로를 복사해 주세요."),true);
        }catch(Exception){Info(Lang.T("클립보드를 읽지 못했습니다."),true);}
    }
    void UpdateFolder(){
        bool set=!string.IsNullOrEmpty(download);
        Label("FolderName").Text=set?new DirectoryInfo(download).Name:Lang.T("폴더 선택");
        Btn("Folder").ToolTip=set?download:Lang.T("받을 폴더 선택");
    }
    bool ChooseFolder(){
        try{
            string chosen=Destination.Choose(new WindowInteropHelper(w).Handle,download);
            if(chosen==null)return false;
            download=chosen;UpdateFolder();status.Visibility=Visibility.Collapsed;return true;
        }catch(Exception ex){Info(ex.Message,true);return false;}
    }
    bool Supported(){
        if(current==null){Info(Lang.T("RustDesk 세션을 선택하세요."),true);return false;}
        if(current.PeerId==null){Info(Lang.T("지원하지 않는 세션입니다."),true);return false;}
        return true;
    }
    void EditDestination(){
        status.Visibility=Visibility.Collapsed;
        Get<Border>("DestBox").Visibility=Visibility.Visible;
        dest.Focus();dest.SelectAll();
    }
    string RememberedFolder(){
        string path;
        return current!=null && current.PeerId!=null && remoteFolders.TryGetValue(current.PeerId,out path)?path:"";
    }
    void UpdateSendTip(){
        string path=RememberedFolder();
        string help=Lang.T("보내기 · 우클릭으로 원격 폴더 지정");
        Btn("Send").ToolTip=path.Length==0?help:path+Environment.NewLine+help;
    }
    void ResetDestination(){
        Get<Border>("DestBox").Visibility=Visibility.Collapsed;
        dest.Text=RememberedFolder();
        UpdateSendTip();
    }
    void Select(Session s){
        bool changed=(current==null?s!=null:s==null || current.Key!=s.Key);
        if(s!=null)lastPeer=s.PeerId;
        current=s;
        if(changed){ResetDestination();status.Visibility=Visibility.Collapsed;}
        peer.Text=s!=null?s.Label:sessions.Count==0?Lang.T("연결 없음"):Lang.T("세션 선택");
        Btn("Choose").ToolTip=s==null?Lang.T("RustDesk 세션 새로 고침"):s.Label;
    }
    async Task Scan(){
        if(reading || busy || closed)return;
        reading=true;
        try {
            var found=await Task.Run(()=>Session.All());
            if(busy||closed)return;
            sessions=found;
            if(current!=null)Select(found.FirstOrDefault(s=>s.Key==current.Key));
            else Select(found.Count==1 && (lastPeer==null||file.Text.Length==0||found[0].PeerId==lastPeer)?found[0]:null);
        }catch(Exception){if(current==null)peer.Text=Lang.T("새로 고침");}
        finally{reading=false;}
    }
    void ShowSessions(){
        if(busy||closed)return;
        var menu=new ContextMenu{PlacementTarget=Btn("Choose"),Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,FontSize=13};
        foreach(var s in sessions){
            var item=new MenuItem{Header=new TextBlock{Text=s.Label}, IsChecked=current!=null && current.Key==s.Key};
            item.Click+=delegate{Select(s);file.Focus();};
            menu.Items.Add(item);
        }
        if(sessions.Count>0)menu.Items.Add(new Separator());
        var refresh=new MenuItem{Header=Lang.T("새로 고침")};
        refresh.Click+=async delegate{await Scan();}; menu.Items.Add(refresh);
        var languages=new MenuItem{Header=Lang.T("언어")+(Lang.T("언어")=="Language"?"":" / Language")};
        for(int i=-1;i<Lang.Ids.Length;i++){
            string id=i<0?"":Lang.Ids[i];
            var option=new MenuItem{Header=i<0?Lang.T("자동"):Lang.Names[i],IsChecked=Lang.Choice==id};
            option.Click+=delegate{Lang.Pick(id,true);RefreshText();file.Focus();};
            languages.Items.Add(option);
        }
        menu.Items.Add(languages);
        menu.IsOpen=true;
    }
    void Info(string text,bool error=false){
        if(closed)return;
        dismiss.Stop();status.Text=text;status.ToolTip=busy?text:null;
        status.Foreground=error?Brushes.Firebrick:(Brush)w.Resources["Blue"];
        status.Visibility=Visibility.Visible;
        if(!busy&&!error)dismiss.Start();
    }
    void Lock(bool value){
        busy=value;file.IsReadOnly=dest.IsReadOnly=value;
        foreach(string name in new[]{"Choose","Folder","Paste","Send","Receive","Browse"})Btn(name).IsEnabled=!value;
        Btn("Cancel").Visibility=value?Visibility.Visible:Visibility.Collapsed;
        Btn("Cancel").IsEnabled=value;
        cancelPending=false;
        status.TextWrapping=value?TextWrapping.NoWrap:TextWrapping.Wrap;
    }
    void Cancel(){
        if(active==null || cancelPending)return;
        cancelPending=true;
        Btn("Cancel").IsEnabled=false;
        Prompt("");
        active.Cancelled=true;
    }
    void Prompt(string kind){
        if(kind!="password" && kind!="2fa"){
            challenge=null;
            secret.Clear();
            Get<Border>("AuthBox").Visibility=Visibility.Collapsed;
            return;
        }
        if(challenge==kind)return;
        challenge=kind;
        secret.Clear();
        string label=Lang.T(kind=="2fa"?"인증 코드":"비밀번호");
        Label("SecretHint").Text=label;
        System.Windows.Automation.AutomationProperties.SetName(secret,label);
        Get<Border>("AuthBox").Visibility=Visibility.Visible;
        secret.Focus();
    }
    void Answer(){
        if(active==null || cancelPending || challenge==null || !Btn("Answer").IsEnabled)return;
        string answer=secret.Password;
        Prompt("");
        active.Answer(answer);
    }
    // Worker callbacks never block on the UI thread or update a later batch.
    Action<string> Callback(Transfer runner,Action<string> update){
        return message=>w.Dispatcher.BeginInvoke(new Action(delegate{
            if(!closed && active==runner && !cancelPending)update(message);
        }));
    }
    async void Run(bool send){
        if(busy || closed)return;
        if(!Supported()){if(current==null)await Scan();return;}
        Session chosen=current;
        if(send && string.IsNullOrWhiteSpace(dest.Text)){EditDestination();return;}
        TransferPath[] paths;
        try{paths=TransferPath.ParseMany(file.Text,send);}
        catch(Exception e){Info(e.Message,true);file.Focus();return;}
        string folder;
        if(send){
            try{folder=TransferPath.DirectoryPath(dest.Text,false);}
            catch(InvalidOperationException e){EditDestination();Info(e.Message,true);return;}
            remoteFolders[chosen.PeerId]=folder;
            ResetDestination();
        }else{
            if((string.IsNullOrEmpty(download)||!Directory.Exists(download)) && !ChooseFolder())return;
            folder=download;
        }
        if(current==null || current.Key!=chosen.Key){Info(Lang.T("세션을 다시 선택하세요."),true);return;}
        Lock(true);
        string outcome="";bool error=false;
        try{
            Info(Lang.T("준비 중…"));
            var runner=active=new Transfer(chosen);
            var progress=Callback(runner,msg=>Info(msg));
            var auth=Callback(runner,Prompt);
            outcome=await Task.Run(()=>runner.Batch(paths,send,folder,progress,auth));
        }catch(OperationCanceledException){outcome=Lang.T("전송이 취소되었습니다.");}
        catch(Exception e){
            error=true;
            outcome=e is InvalidOperationException ? e.Message : Lang.T("전송을 완료하지 못했습니다. 잠시 후 다시 시도하세요.");
        }
        finally{
            active=null;
            if(!closed){
                Prompt("");
                Lock(false);
                Info(outcome,error);
            }
        }
    }
}
}
