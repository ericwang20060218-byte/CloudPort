using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Input;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Media.Imaging;
using Dialog=System.Windows.Forms.FolderBrowserDialog;
[assembly:System.Reflection.AssemblyFileVersion("0.3.2.0")]
namespace CloudPort {
partial class App {
 Window win; Engine engine; DataGrid files,tasks;
 string path=""; bool busy,connected,running,paused,viewQueue,listing;
 List<Item> rows=new List<Item>();
 Queue<Item> pending=new Queue<Item>();
 T C<T>(string name) where T:class{return (T)win.FindName(name);}
 Button B(string n){return C<Button>(n);}
 void Text(string n,string v){C<TextBlock>(n).Text=v;}
 void Show(string n,bool on){C<UIElement>(n).Visibility=on?Visibility.Visible:Visibility.Collapsed;}
 void Status(string s){Text("Status",s);C<TextBlock>("Status").ToolTip=s;}
 void Warn(string s){Status(s);Notice(s,false);}
 void Fail(Exception x){Warn(x.Message);}
 bool Confirm(string text){return Notice(text,true);}
 void Paint(){
  Show("Welcome",!connected);Show("Workspace",connected);Show("Disconnect",connected);
  bool saved=engine.Saved;
  B("Login").Content=busy&&!connected?"正在连接…":saved?"使用本机保存的登录":"连接 iCloud 云盘";
  B("Login").IsEnabled=B("Forget").IsEnabled=!busy;
  Show("Forget",saved&&!connected);Show("Remember",!saved&&!connected);C<CheckBox>("Remember").IsEnabled=!busy;
  B("Disconnect").IsEnabled=!busy&&!running&&!listing;
  Text("Connection",connected?"已连接   /   云上贵州 · 直连":"中国大陆区   /   应用直连");
  Show("FilesPane",!viewQueue);Show("TasksPane",viewQueue);
  foreach(string s in new[]{"DriveTab","QueueTab"}){
   bool selected=(s=="QueueTab")==viewQueue;
   B(s).Background=selected?Bright:Resting;B(s).BorderBrush=selected?Bright:Line;
   B(s).Foreground=selected?Brushes.White:Light;
  }
  Text("Location","iCloud 云盘"+(path==""?"":"   /   "+path.Replace("/","  /  ")));C<TextBlock>("Location").ToolTip="/"+path;
  B("Up").IsEnabled=path!=""&&!listing&&!busy&&!running;
  B("Refresh").IsEnabled=B("Create").IsEnabled=!listing&&!busy&&!running;
  bool manage=connected&&!listing&&!busy&&!running&&pending.Count==0;
  B("Rename").IsEnabled=manage&&files.SelectedItems.Count==1;
  B("Move").IsEnabled=B("Delete").IsEnabled=manage&&files.SelectedItems.Count>0;
  B("Download").IsEnabled=!listing&&!busy&&files.SelectedItems.Count>0&&files.SelectedItems.Cast<Entry>().All(x=>!x.IsDir);
  B("Upload").IsEnabled=B("Folder").IsEnabled=!listing&&!busy;
  B("Pause").Content=paused?"继续队列":"完成当前项后暂停";
  B("Pause").IsEnabled=running||pending.Count>0||paused;
  B("Clear").IsEnabled=rows.Any(x=>x.State.StartsWith("已完成")||x.State.StartsWith("未完成")||x.State.StartsWith("已跳过"));
  B("QueueTab").Content="传输列表"+(rows.Count==0?"":"   "+rows.Count);
  Text("Summary",running?"正在传输   ·   等待 "+pending.Count+" 项":pending.Count>0?"队列暂停   ·   等待 "+pending.Count+" 项":viewQueue?rows.Count+" 项传输":files.Items.Count+" 个项目");
  Show("Empty",!listing&&files.Items.Count==0);
 }
 void RenderQueue(){tasks.Items.Refresh();Paint();}
 void ConnectEvents(){
  files=C<DataGrid>("Files");tasks=C<DataGrid>("Tasks");tasks.ItemsSource=rows;
  ManagementEvents();
  B("Login").Click+=async(s,e)=>await Connect();
  B("Forget").Click+=(s,e)=>{if(Confirm("清除此 Windows 用户保存的云港登录？云端文件不受影响。"))Logout();};
  B("Disconnect").Click+=(s,e)=>{if(Confirm("退出并清除本机登录和本次传输列表？云端文件不受影响。"))Logout();};
  B("DriveTab").Click+=async(s,e)=>{viewQueue=false;Paint();if(!running&&!listing&&!busy)await Load(path);};
  B("QueueTab").Click+=(s,e)=>{viewQueue=true;RenderQueue();};
  B("Refresh").Click+=async(s,e)=>await Load(path);
  B("Up").Click+=async(s,e)=>await Load(path.LastIndexOf('/')<0?"":path.Substring(0,path.LastIndexOf('/')));
  files.SelectionChanged+=(s,e)=>Paint();
  files.MouseDoubleClick+=async(s,e)=>{
   if(listing||busy||running||files.SelectedItem==null||ItemsControl.ContainerFromElement(files,e.OriginalSource as DependencyObject)==null)return;
   var entry=(Entry)files.SelectedItem;
   if(entry.IsDir){try{await Load(Engine.Join(path,entry.Name));}catch(Exception x){Fail(x);}}
   else Status("已选中 "+entry.Name+"。点击“下载”选择保存位置。");
  };
  B("Create").Click+=async(s,e)=>{
   string name=Ask();if(name==null)return;
   busy=true;Paint();
   try{await Task.Run(()=>engine.NewFolder(path,name));await Load(path);}
   catch(Exception x){Fail(x);}finally{busy=false;Paint();}
  };
  B("Upload").Click+=(s,e)=>{var d=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Title="选择要上传的文件"};if(d.ShowDialog(win)==true)Upload(d.FileNames);};
  B("Folder").Click+=(s,e)=>{var dir=Pick("选择要上传的文件夹（包含子目录）");if(dir!=null)Upload(new[]{dir});};
  var pane=C<Grid>("FilesPane");
  pane.PreviewDragOver+=(s,e)=>{e.Effects=!listing&&!busy&&e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
  pane.PreviewDrop+=(s,e)=>{e.Handled=true;if(!listing&&!busy&&e.Data.GetDataPresent(DataFormats.FileDrop))Upload((string[])e.Data.GetData(DataFormats.FileDrop));};
  B("Download").Click+=(s,e)=>{
   var many=files.SelectedItems.Cast<Entry>().Where(f=>!f.IsDir).ToList();
   var dir=Pick("选择本地保存目录，覆盖同名文件前会逐项确认");if(dir==null)return;
   try{
    var items=many.Select(f=>new Item{Name=f.Name,Up=false,Path=Engine.Join(path,f.Name),Local=System.IO.Path.Combine(dir,f.Name)}).ToList();
    Enqueue(items);
   }catch(Exception x){Fail(x);}
  };
  B("Pause").Click+=(s,e)=>{paused=!paused;Paint();if(!paused)Pump();else Status("当前项目完成后暂停。");};
  B("Clear").Click+=(s,e)=>{rows.RemoveAll(x=>x.State.StartsWith("已完成")||x.State.StartsWith("未完成")||x.State.StartsWith("已跳过"));RenderQueue();};
  win.Closing+=(s,e)=>{
   if(running||busy||listing){Warn("正在处理任务，请等当前操作完成。可在传输列表中暂停后续任务。");e.Cancel=true;return;}
   if(pending.Count>0&&!Confirm("关闭将丢弃未开始的任务，已完成的文件不会删除。")){e.Cancel=true;return;}
   if(!engine.Saved)try{engine.Forget();}catch{Warn("临时配置清理未完成。请检查本地 CloudPort 目录。");}
  };
 }
 async Task Connect(){
  if(busy)return;
  bool resume=engine.Saved,keep=C<CheckBox>("Remember").IsChecked==true;
  busy=true;Paint();Status(resume?"正在读取云盘目录…":"请在 rclone 窗口完成登录。请勿分享验证码或截图。");
  try{
   await Task.Run(()=>{engine.Validate();if(resume)engine.Resume();else engine.Login();});
   var entries=await Task.Run(()=>engine.List(""));
   if(!resume&&keep)engine.Save();
   path="";connected=true;viewQueue=false;files.ItemsSource=entries;Status("已连接。仅在你操作时传输文件。");
  }catch(Exception x){
   if(!resume)try{engine.Forget();}catch{}
   Fail(x);
  }finally{busy=false;Paint();}
 }
 void Logout(){
  try{engine.Forget();}catch(Exception x){Fail(x);return;}
  connected=false;path="";files.ItemsSource=null;pending.Clear();rows.Clear();paused=false;viewQueue=false;
  C<CheckBox>("Remember").IsChecked=false;RenderQueue();Status("本机登录已清除。");
 }
 async Task Load(string folder){
  if(listing||running||!connected)return;
  listing=true;Paint();Status("正在读取目录…");
  try{var entries=await Task.Run(()=>engine.List(folder));path=folder;files.ItemsSource=entries;Status("已刷新。双击打开文件夹。");}
  catch(Exception x){Fail(x);}finally{listing=false;Paint();}
 }
 void Upload(string[] names){
  try{
   var items=names.Distinct(StringComparer.OrdinalIgnoreCase).Select(x=>{
    var name=System.IO.Path.GetFileName(x.TrimEnd('\\'));
    return new Item{Name=name,Path=Engine.Join(path,name),Local=x,Up=true,Folder=Directory.Exists(x)};
   }).ToList();
   if(items.Count==0)return;
   if(!Confirm("将 "+items.Count+" 个项目上传至 iCloud 云盘 /"+path+" ？\n\n"+string.Join("\n",items.Take(5).Select(x=>x.Name+(x.Folder?"（含全部子目录）":"")))+(items.Count>5?"\n…":"")+"\n\n保留本地原件。同名文件逐项确认，同名文件夹不合并。"))return;
   Enqueue(items);
  }catch(Exception x){Fail(x);}
 }
 void Enqueue(List<Item> items){
  foreach(var i in items){i.State="等待中";rows.Add(i);pending.Enqueue(i);}
  viewQueue=true;RenderQueue();Pump();
 }
 async void Pump(){
  if(running||paused||pending.Count==0)return;
  running=true;Paint();int bad=0,skipped=0;
  while(pending.Count>0&&!paused){
   Item item=pending.Dequeue();item.State="正在检查…";RenderQueue();tasks.ScrollIntoView(item);Status(item.Direction+"  ·  "+item.Name);
   try{
    await Task.Run(()=>engine.Copy(item,(n,b,r)=>win.Dispatcher.InvokeAsync(()=>{
      item.Report(n,b,r);tasks.Items.Refresh();
    }),()=>win.Dispatcher.InvokeAsync(()=>{item.State="正在核对大小…";tasks.Items.Refresh();}),ConfirmOverwrite));
    item.State="已完成 · 大小匹配";item.Percent=100;
   }catch(OperationCanceledException x){item.State="已跳过 · "+x.Message;skipped++;}
   catch(Exception x){item.State="未完成 · "+x.Message;bad++;if(x.Message.Contains("会话")||x.Message.Contains("连接中断"))paused=pending.Count>0;}
   RenderQueue();
  }
  running=false;
  if(pending.Count==0)paused=false;
  Paint();if(!viewQueue)await Load(path);
  Status(paused?"已暂停，点击“继续队列”处理后续任务。":bad+skipped>0?"本轮 "+bad+" 项未完成，"+skipped+" 项已跳过。请查看传输列表。":"传输完成，大小匹配。");
 }
 string Pick(string message){
  using(var d=new Dialog{Description=message,ShowNewFolderButton=true}){return d.ShowDialog()==System.Windows.Forms.DialogResult.OK?d.SelectedPath:null;}
 }
 string Ask(Entry current=null){
  var input=new TextBox{Background=Inset,Foreground=Light,CaretBrush=Light,BorderBrush=Line,SelectionBrush=Bright,Padding=new Thickness(10),FontSize=15,Text=current==null?"":current.Name};
  var create=ActionButton(current==null?"新建":"重命名",true);create.IsDefault=true;
  var cancel=ActionButton("取消");cancel.IsCancel=true;
  var w=Popup(current==null?"新建云端文件夹":"重命名"+current.Kind,450);
  var error=new TextBlock{Foreground=Ink("#FFADB6"),Margin=new Thickness(0,5,0,2)};
  w.Content=new StackPanel{Margin=new Thickness(20),Children={input,error,new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Children={cancel,create}}}};
  create.Click+=(s,e)=>{if(Engine.SafeName(input.Text))w.DialogResult=true;else error.Text="请使用有效的名称。";};w.Loaded+=(s,e)=>{input.Focus();int dot=input.Text.LastIndexOf('.');input.Select(0,current!=null&&!current.IsDir&&dot>0?dot:input.Text.Length);};
  return w.ShowDialog()==true?input.Text:null;
 }
 void Shot(string dest,Window target=null){
  target=target??win;target.UpdateLayout();var image=new RenderTargetBitmap((int)target.ActualWidth,(int)target.ActualHeight,96,96,PixelFormats.Pbgra32);
  var bg=new DrawingVisual();using(var dc=bg.RenderOpen())dc.DrawRectangle(target.Background??Brushes.White,null,new Rect(0,0,image.Width,image.Height));image.Render(bg);
  image.Render((Visual)target.Content);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));using(var f=File.Create(dest))encoder.Save(f);
 }
 async void CheckDialog(string name){
  if(!engine.LocalTest)return;
  await Task.Delay(300);
  var child=win.OwnedWindows.Cast<Window>().Single();
  while(!child.IsVisible||child.Content==null)await Task.Delay(80);
  var list=((StackPanel)child.Content).Children.OfType<ListBox>().FirstOrDefault();
  if(list!=null){
   while(!list.IsEnabled)await Task.Delay(60);
   if(list.Items.Count<1)throw new Exception("Empty picker");
   list.SelectedIndex=0;
  }
  await Task.Delay(140);Shot(System.IO.Path.Combine(engine.home,name+".png"),child);
  child.DialogResult=false;
 }
 void Open(string preview){
  engine=new Engine(preview);
  using(var x=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))win=Night((Window)XamlReader.Load(x));
  if(preview!=null){
   win.ShowInTaskbar=false;win.ShowActivated=false;win.Left=-10000;win.Top=-10000;win.WindowStartupLocation=WindowStartupLocation.Manual;
   win.ContentRendered+=async(s,e)=>{
    await Task.Delay(300);
    Shot(System.IO.Path.Combine(preview,"welcome.png"));connected=true;
    files.ItemsSource=new[]{new Entry{Name="照片备份",IsDir=true},new Entry{Name="行程资料",IsDir=true,ModTime="2026-12-30T07:00:00Z"},new Entry{Name="大文件测试.bin",Size=1074790400,ModTime="2026-12-31T18:15:35Z"}};files.SelectedIndex=0;
    Status("界面检查 · 示例文件");Paint();await Task.Delay(350);Shot(System.IO.Path.Combine(preview,"drive.png"));
    Directory.CreateDirectory(System.IO.Path.Combine(preview,"remote","收件箱"));
    var sample=new Entry{Name="文件.txt",Size=120};
    CheckDialog("picker");if(PickCloud("",new[]{sample})!=null)throw new Exception("picker cancel");
    CheckDialog("rename");if(Ask(sample)!=null)throw new Exception("rename cancel");
    CheckDialog("upload");if(Confirm("将 1 个项目上传至 iCloud 云盘 / ？\n\n文档.txt\n\n保留本地原件。"))throw new Exception("upload cancel");
    CheckDialog("overwrite");if(ConfirmOverwrite("确认覆盖云端同名文件？\n\n旧文件    /资料/文稿.txt   ·   2 KiB\n替换为    本地文稿.txt   ·   3 KiB\n\n核对新文件大小后将删除旧版，其他设备也会看到更改。无法保证恢复旧版。"))throw new Exception("overwrite cancel");
    CheckDialog("delete");try{engine.Delete("",new[]{sample},m=>Approval(m,true));throw new Exception("delete cancel");}catch(OperationCanceledException){}
    viewQueue=true;
    rows.Add(new Item{Up=true,Name="照片备份",Path="照片备份",State="已完成 · 大小匹配",Percent=100,Folder=true});
    var movie=new Item{Up=true,Name="旅行记录：海边.mp4",Path="旅行记录：海边.mp4"};
    movie.Report(680L<<20,1025L<<20,5L<<20);rows.Add(movie);
    var next=new Item{Up=true,Name="行程资料.zip",Path="行程资料.zip",State="等待中"};
    rows.Add(next);pending.Enqueue(next);running=true;RenderQueue();
    win.UpdateLayout();await win.Dispatcher.InvokeAsync(()=>tasks.UpdateLayout(),System.Windows.Threading.DispatcherPriority.ApplicationIdle);
    await Task.Delay(900);Shot(System.IO.Path.Combine(preview,"queue.png"));running=false;pending.Clear();win.Close();
   };
  }
  ConnectEvents();Paint();if(engine.Saved)Status("已找到此 Windows 用户保存的登录。点击连接后才会读取云盘。");
  new Application().Run(win);
 }
 [STAThread] public static int Main(string[] args){
  string preview=args.Length==1&&args[0]=="--ui-check"?System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"preview-"+Guid.NewGuid().ToString("N")):null;
  try{using(var m=new Mutex(true,"Local\\CloudPort-Application-"+(preview==null?"main":Guid.NewGuid().ToString()),out acquired)){
   if(!acquired){MessageBox.Show("云港已打开，请切换到现有窗口。");return 1;}
   new App().Open(preview);
  }return 0;}catch(Exception ex){
   if(preview!=null)File.WriteAllText(preview+".err",ex.ToString());else MessageBox.Show(ex.Message,"云港 · 启动错误");return 1;
  }
 }
 static bool acquired;
}
}
