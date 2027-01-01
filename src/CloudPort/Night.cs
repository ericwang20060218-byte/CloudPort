using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
namespace CloudPort {
partial class App {
 static SolidColorBrush Ink(string hex){var brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));brush.Freeze();return brush;}
 static readonly SolidColorBrush Panel=Ink("#161F2E"),Inset=Ink("#101826"),Line=Ink("#33445E"),Muted=Ink("#ACC2DE"),Light=Ink("#EAF3FF"),Bright=Ink("#296AE7"),Resting=Ink("#222D40");
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 static Window Night(Window w){
  w.SourceInitialized+=(s,e)=>{
   try{
    var handle=new WindowInteropHelper(w).Handle;
    int on=1,bg=0x1C120D,fg=0xFFF2EC;
    DwmSetWindowAttribute(handle,20,ref on,4);
    DwmSetWindowAttribute(handle,35,ref bg,4);
    DwmSetWindowAttribute(handle,36,ref fg,4);
   }catch(EntryPointNotFoundException){}catch(DllNotFoundException){}
  };
  return w;
 }
 bool Notice(string message,bool ask){
  var w=Popup(ask?"请确认":"云港",485);
  var ok=ActionButton(ask?"确定":"知道了",true);
  var cancel=ActionButton("取消");cancel.IsCancel=true;cancel.IsDefault=ask;
  ok.IsDefault=!ask;ok.Click+=(s,e)=>w.DialogResult=true;
  var controls=new StackPanel{HorizontalAlignment=HorizontalAlignment.Right,Orientation=Orientation.Horizontal,Margin=new Thickness(0,20,0,0)};
  if(ask)controls.Children.Add(cancel);
  controls.Children.Add(ok);
  w.Content=new StackPanel{Margin=new Thickness(22),Children={new ScrollViewer{MaxHeight=270,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=new TextBlock{Text=message,TextWrapping=TextWrapping.Wrap,LineHeight=24}},controls}};
  return w.ShowDialog()==true;
 }
}
}
