using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
#if CLOUDPORT_CORE
namespace CloudPort.Core {
#else
namespace CloudPort {
#endif
internal partial class Engine {
 static string Leaf(string p){return p.Substring(p.LastIndexOf('/')+1);}
 static string Temporary(string dir,string tag){return Join(dir,"CloudPort-"+tag+"-"+Guid.NewGuid().ToString("N")+".tmp");}
 static bool Unchanged(Entry a,Entry b){
  return a!=null&&b!=null&&a.Name==b.Name&&a.IsDir==b.IsDir&&a.ID==b.ID&&a.Size==b.Size&&a.ModTime==b.ModTime;
 }
 Entry Find(string dir,string name){
  Join(dir,name);
  var hits=List(dir).Where(x=>Same(x.Name,name)).ToArray();
  if(hits.Length>1)throw new Exception("存在多个同名项目，请在 iCloud 中确认。");
  return hits.SingleOrDefault();
 }
 void ValidateSelection(string parent,Entry expected){
  if(!Unchanged(expected,Find(parent,expected.Name)))throw new Exception("项目已发生变化，请刷新并重新选择。");
 }
 void VerifySize(string remote,long bytes){
  for(int i=0;i<4;i++){
   if(i>0)Thread.Sleep(1500*i);
   try{if(Stat(remote)==bytes)return;}catch{if(i==3)throw;}
  }
  throw new Exception("云端大小未确认，请刷新检查。");
 }
 static void AskReplace(Func<string,bool> confirm,string target,long oldBytes,string source,long bytes){
  if(confirm==null||!confirm("确认覆盖云端同名文件？\n\n旧文件    /"+target+"   ·   "+Format(oldBytes)+"\n替换为    "+source+"   ·   "+Format(bytes)+"\n\n核对新文件大小后将删除旧版，其他设备也会看到更改。无法保证恢复旧版。"))
   throw new OperationCanceledException("同名文件未覆盖。");
 }
 public static bool Within(string src,string dir){
  return Same(src,dir)||dir.Normalize().StartsWith(src.Normalize()+"/",StringComparison.OrdinalIgnoreCase);
 }
 // A move must never implicitly replace another item. Confirmed replacement first
 // takes the old file out of the destination path and verifies the new one.
 Entry MoveVacant(string parent,Entry source,string dest,string name){
  string from=Join(parent,source.Name),to=Join(dest,name);
  if(source.IsDir&&Within(from,dest))throw new Exception("不能将文件夹移入自身或子目录。");
  ValidateSelection(parent,source);
  if(Find(dest,name)!=null)throw new Exception("目标位置已出现同名项目，未执行移动。");
  Run((source.IsDir?"move --create-empty-src-dirs --delete-empty-src-dirs ":"moveto ")+Q(Remote(from))+" "+Q(Remote(to))+" --immutable --ignore-existing"+options);
  for(int i=0;i<3;i++){
   if(i>0)Thread.Sleep(1200*i);
   var found=Find(dest,name);
   if(found!=null&&source.IsDir==found.IsDir&&(found.IsDir||source.Size==found.Size)&&Find(parent,source.Name)==null)return found;
  }
  throw new Exception("移动结果未确认，请刷新源目录和目标目录。");
 }
 void DeleteOne(string parent,Entry entry){
  string path=Join(parent,entry.Name);
  ValidateSelection(parent,entry);
  if(entry.IsDir){
   // A non-empty, separately quoted relative path keeps the root out of scope.
   if(String.IsNullOrWhiteSpace(path)||path.StartsWith("/")||path.StartsWith("\\"))throw new Exception("不能删除根目录。");
   Run("rc --loopback operations/purge "+Q("fs="+Remote(""))+" "+Q("remote="+path)+options);
  }else Run("deletefile "+Q(Remote(path))+options);
  for(int i=0;i<3;i++){
   if(i>0)Thread.Sleep(1200*i);
   if(Find(parent,entry.Name)==null)return;
  }
  throw new Exception("删除结果未确认，请刷新查看。");
 }
 public void Delete(string dir,IList<Entry> selection,Func<string,bool> confirm){
  if(selection==null||selection.Count==0)throw new Exception("请先选择要删除的项目。");
  var snapshot=selection.ToArray();
  var lines=snapshot.Select(x=>(x.IsDir?"文件夹    ":"文件        ")+"/"+Join(dir,x.Name)).ToArray();
  var prompt="确认从 iCloud 删除以下 "+lines.Length+" 项？\n\n"+String.Join("\n",lines)+"\n\n"+
   (snapshot.Any(x=>x.IsDir)?"所选文件夹内的所有内容也会被删除。\n":"")+"此操作会影响使用 iCloud 的其他设备。请先确认已有备份，无法保证恢复。";
  if(confirm==null||!confirm(prompt))throw new OperationCanceledException("已取消删除。");
  int done=0;
  foreach(var e in snapshot){
   try{DeleteOne(dir,e);done++;}
   catch(Exception x){throw new Exception("已确认删除 "+done+" 项，在「"+e.Name+"」停止。\n"+x.Message);}
  }
 }
 void ReplaceConfirmed(string srcDir,Entry src,string destDir,Entry previous){
  if(src.IsDir||previous.IsDir)throw new Exception("不允许覆盖文件夹。");
  ValidateSelection(srcDir,src);
  var oldPath=Temporary(destDir,"old");
  Entry backup;
  try{backup=MoveVacant(destDir,previous,destDir,Leaf(oldPath));}
  catch(Exception ex){throw new Exception(ex.Message+" 请检查原文件及 /"+oldPath+"。");}
  try{
   MoveVacant(srcDir,src,destDir,previous.Name);
   VerifySize(Remote(Join(destDir,previous.Name)),src.Size);
  }catch(Exception ex){
   bool restored=false;
   try{
    if(Find(destDir,previous.Name)==null){MoveVacant(destDir,backup,destDir,previous.Name);restored=true;}
   }catch{}
   throw new Exception(ex.Message+(restored?" 已恢复旧文件。":" 请保留并检查旧版 /"+oldPath+"。"));
  }
  try{DeleteOne(destDir,backup);}
  catch{throw new Exception("新版已就位。旧版清理未确认，请检查 /"+oldPath+"。");}
 }
 public void Relocate(string parent,Entry entry,string dest,string name,Func<string,bool> confirm){
  var from=Join(parent,entry.Name);var to=Join(dest,name);
  Remote(from);Remote(to);
  if(entry.IsDir&&Within(from,dest))throw new Exception("不能将文件夹移入自身或子目录。");
  if(from==to)throw new OperationCanceledException("目标位置与原位置相同。");
  if(Same(from,to)){
   if(parent!=dest)throw new Exception("请选择不同的目标位置。");
   var temporary=Temporary(parent,"rename");
   var intermediate=MoveVacant(parent,entry,parent,Leaf(temporary));
   try{MoveVacant(parent,intermediate,parent,name);}catch(Exception ex){
    try{MoveVacant(parent,intermediate,parent,entry.Name);}catch{}
    throw new Exception(ex.Message+" 请检查 /"+temporary+"。");
   }
   return;
  }
  var other=Find(dest,name);
  if(other==null){MoveVacant(parent,entry,dest,name);return;}
  if(entry.IsDir||other.IsDir)throw new Exception("目标已有同名文件夹或类型冲突，不会合并或覆盖。");
  AskReplace(confirm,Join(dest,other.Name),other.Size,"/"+from,entry.Size);
  ReplaceConfirmed(parent,entry,dest,other);
 }
}
}
