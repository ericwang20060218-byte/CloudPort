using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
namespace CloudPort {
partial class App {
 Button ActionButton(string text,bool primary=false){
  var b=new Button{Content=text,Style=(Style)win.FindResource(primary?(object)"Primary":typeof(Button)),MinWidth=82,Padding=new Thickness(15,8,15,8)};
  return b;
 }
 Window Popup(string caption,int width){
  return Night(new Window{Owner=win,Title=caption,Background=Panel,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=width,FontFamily=win.FontFamily,FontSize=14,Foreground=win.Foreground,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize});
 }
 bool Approval(string msg,bool deletion){
  if(!win.Dispatcher.CheckAccess())return win.Dispatcher.Invoke(()=>Approval(msg,deletion));
  var w=Popup(deletion?"确认删除":"确认覆盖",530);
  var cancel=ActionButton(deletion?"取消":"跳过");cancel.IsCancel=true;cancel.IsDefault=true;
  var action=ActionButton(deletion?"确认删除":"确认覆盖",true);
  action.Background=action.BorderBrush=new SolidColorBrush(Color.FromRgb(188,47,63));
  var parts=msg.Split(new[]{"\n\n"},StringSplitOptions.None);
  var body=new StackPanel{Margin=new Thickness(24)};
  body.Children.Add(new TextBlock{Text=parts[0],TextWrapping=TextWrapping.Wrap,FontSize=19,FontWeight=FontWeights.SemiBold});
  var detail=new TextBlock{Text=parts.Length>1?parts[1]:"",TextWrapping=TextWrapping.Wrap,LineHeight=24};
  body.Children.Add(new Border{Background=Inset,Padding=new Thickness(12),Margin=new Thickness(0,16,0,14),CornerRadius=new CornerRadius(8),Child=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=185,Content=detail}});
  body.Children.Add(new TextBlock{Text=String.Join("\n",parts.Skip(2)),TextWrapping=TextWrapping.Wrap,LineHeight=22});
  body.Children.Add(new StackPanel{Margin=new Thickness(0,22,0,0),Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Children={cancel,action}});
  action.Click+=(s,e)=>w.DialogResult=true;
  cancel.Click+=(s,e)=>w.DialogResult=false;
  w.Loaded+=(s,e)=>cancel.Focus();w.Content=body;return w.ShowDialog()==true;
 }
 bool ConfirmOverwrite(string msg){return Approval(msg,false);}
 async Task Manage(string op){
  if(!B(op).IsEnabled||busy||running||listing||!connected||viewQueue)return;
  var selected=files.SelectedItems.Cast<Entry>().ToArray();
  if(selected.Length==0)return;
  string parent=path,destination=path,rename=null;
  if(op=="Rename"){
   rename=Ask(selected[0]);if(rename==null||rename==selected[0].Name)return;
  }
  if(op=="Move"){
   destination=PickCloud(parent,selected);if(destination==null)return;
  }
  int done=0,skip=0;
  string outcome="";
  busy=true;Paint();
  try{
   if(op=="Delete"){
    Status("正在核对待删除项目…");
    await Task.Run(()=>engine.Delete(parent,selected,m=>Approval(m,true)));
    outcome="已删除 "+selected.Length+" 项。";
   }else{
    foreach(var entry in selected){
     Status((op=="Move"?"正在移动  ":"正在重命名  ")+entry.Name);
     try{await Task.Run(()=>engine.Relocate(parent,entry,destination,rename??entry.Name,ConfirmOverwrite));done++;}
     catch(OperationCanceledException){skip++;}
    }
    outcome=(op=="Move"?"已移动 "+done+" 项至 /"+destination:"已重命名 "+done+" 项")+(skip>0?"，跳过 "+skip+" 项。":"。");
   }
  }catch(OperationCanceledException ex){outcome=ex.Message;}
  catch(Exception ex){outcome=(op=="Move"?"已移动 "+done+" 项，其余操作已停止。\n":"")+ex.Message;Warn(outcome);}
  try{await Load(parent);Status(outcome.Replace("\n","  "));}
  finally{busy=false;Paint();}
 }
 string PickCloud(string source,Entry[] selected){
  var w=Popup("移动到云盘文件夹",540);
  var title=new TextBlock{FontSize=18,FontWeight=FontWeights.SemiBold,Text=selected.Length==1?"移动「"+selected[0].Name+"」":"移动 "+selected.Length+" 个项目",TextTrimming=TextTrimming.CharacterEllipsis};
  var back=ActionButton("上一级");var top=ActionButton("根目录");var cancel=ActionButton("取消");cancel.IsCancel=true;
  var accept=ActionButton("移到这里",true);
  var list=new ListBox{Height=230,Padding=new Thickness(4),Background=Inset,Foreground=Light,ItemContainerStyle=(Style)win.FindResource("Destination"),BorderBrush=Line};
  var label=new TextBlock{VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,FontWeight=FontWeights.SemiBold};
  var bar=new DockPanel{Margin=new Thickness(0,16,0,12),Children={back,top,label}};
  var note=new TextBlock{Margin=new Thickness(0,10,0,12),Foreground=Muted,TextWrapping=TextWrapping.Wrap};
  var bottom=new StackPanel{HorizontalAlignment=HorizontalAlignment.Right,Orientation=Orientation.Horizontal,Children={cancel,accept}};
  w.Content=new StackPanel{Margin=new Thickness(22),Children={title,bar,list,note,bottom}};
  string at=source;bool loading=false;
  string chosen=null;
  list.SelectionChanged+=(s,e)=>{
   if(loading)return;
   var row=list.SelectedItem as ListBoxItem;
   chosen=row!=null&&row.IsEnabled?(string)row.Tag:at;
   accept.IsEnabled=chosen!=source;
   note.Text=chosen==source?"请选择其他位置。双击进入文件夹。":"将移到  /"+chosen+"   ·   双击进入子目录";
  };
  Func<string,Task> enter=async dir=>{
   if(loading)return;
   loading=true;accept.IsEnabled=back.IsEnabled=top.IsEnabled=list.IsEnabled=false;
   note.Text="正在读取目录…";list.Items.Clear();
   bool success=false;
   try{
    var children=await Task.Run(()=>engine.List(dir));
    at=dir;chosen=dir;label.Text="iCloud 云盘 /"+dir;label.ToolTip=label.Text;
    foreach(var f in children.Where(x=>x.IsDir)){
     if(!Engine.SafeName(f.Name))continue;
     string child=Engine.Join(dir,f.Name);
     bool forbidden=selected.Any(x=>x.IsDir&&Engine.Within(Engine.Join(source,x.Name),child));
     var row=new ListBoxItem{Content="▸   "+f.Name,Tag=child,IsEnabled=!forbidden,Padding=new Thickness(10,8,10,8),ToolTip=forbidden?"不能移入自身或其子目录":"/"+child};
     list.Items.Add(row);
    }
    success=true;
    note.Text=dir==source?"单击选中目标文件夹，双击进入。也可以返回上一级。":"将移到  /"+dir+"   ·   单击选择其他文件夹，双击进入。";
   }catch(Exception ex){note.Text=ex.Message;}
   finally{
    accept.IsEnabled=success&&at!=source;back.IsEnabled=at!="";top.IsEnabled=at!=""||!success;
    list.IsEnabled=true;loading=false;
   }
  };
  w.Loaded+=async(s,e)=>await enter(source);
  w.Closing+=(s,e)=>{if(loading)e.Cancel=true;};
  top.Click+=async(s,e)=>await enter("");
  back.Click+=async(s,e)=>await enter(at.Contains("/")?at.Substring(0,at.LastIndexOf('/')):"");
  list.MouseDoubleClick+=async(s,e)=>{
   var row=ItemsControl.ContainerFromElement(list,e.OriginalSource as DependencyObject) as ListBoxItem;
   if(row!=null&&row.IsEnabled)await enter((string)row.Tag);
  };
  list.KeyDown+=async(s,e)=>{if(e.Key==Key.Enter&&list.SelectedItem!=null){e.Handled=true;await enter((string)((ListBoxItem)list.SelectedItem).Tag);}};
  accept.Click+=(s,e)=>{if(!loading&&chosen!=null&&chosen!=source)w.DialogResult=true;};
  return w.ShowDialog()==true?chosen:null;
 }
 void ManagementEvents(){
  var menu=new ContextMenu{Style=(Style)win.FindResource("DarkMenu"),FontFamily=win.FontFamily,FontSize=14};
  foreach(string op in new[]{"Rename","Move","Delete"}){
   var b=B(op);
   b.Click+=async(s,e)=>await Manage(op);
   var item=new MenuItem{Style=(Style)win.FindResource("CloudAction"),Header=b.Content,InputGestureText=op=="Rename"?"F2":op=="Delete"?"Del":""};
   if(op=="Delete")item.Foreground=Ink("#FFABB2");
   item.Click+=async(s,e)=>await Manage(op);
   menu.Opened+=(s,e)=>item.IsEnabled=b.IsEnabled;
   menu.Items.Add(item);
  }
  files.ContextMenu=menu;
  files.PreviewMouseRightButtonDown+=(s,e)=>{
   var row=ItemsControl.ContainerFromElement(files,e.OriginalSource as DependencyObject) as DataGridRow;
   if(row==null){files.UnselectAll();return;}
   if(!row.IsSelected){files.UnselectAll();row.IsSelected=true;}
   row.Focus();e.Handled=true;
  };
  files.PreviewKeyDown+=async(s,e)=>{
   if(e.Key==Key.Delete||e.Key==Key.F2){
    e.Handled=true;if(!e.IsRepeat)await Manage(e.Key==Key.Delete?"Delete":"Rename");
   }
  };
 }
}
}
