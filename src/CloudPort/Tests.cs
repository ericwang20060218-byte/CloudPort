using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
namespace CloudPort {
class Tests {
 static void Ensure(bool v,string s){if(!v)throw new Exception("failed "+s);Console.WriteLine("PASS "+s);}
 static string Hash(string p){using(var f=File.OpenRead(p))using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(f));}
 static void Main(){
  var progress=new Item();
  progress.Report(680L<<20,1025L<<20,5L<<20);
  Ensure(Math.Abs(progress.Percent-66.34)<0.01&&progress.State.Contains("1 分 9 秒"),"large file progress and ETA");
  progress.Report(10,0,0);Ensure(progress.ProgressLabel=="—"&&!progress.State.Contains("预计"),"unknown total");
  progress.Report(100,100,10);Ensure(progress.Percent<100&&!progress.State.Contains("预计"),"pending verification");
  progress.Folder=true;progress.Report(1,10,2);Ensure(!progress.State.Contains("预计"),"no ETA for changing folder totals");
  var dir=Path.Combine(Directory.GetCurrentDirectory(),"work","verify-"+Guid.NewGuid().ToString("N"));
  var e=new Engine(dir);e.Validate();e.Login();e.Save();Ensure(e.Saved&&!File.ReadAllText(Path.Combine(dir,"cloud.conf")).Contains("type = local"),"encrypted config");
  e=new Engine(dir);e.Resume();Ensure(e.List("").Count==0,"DPAPI reopen");
  e.NewFolder("","记录：2027");Ensure(e.List("").Single().IsDir,"mkdir");
  var local=Path.Combine(dir,"一 份：测试 [01] & 样本.mp4");using(var f=File.Create(local)){f.SetLength(1025L*1024L*1024L);f.Position=f.Length-1;f.WriteByte(97);}
  var s=Hash(local);
  var item=new Item{Name=Path.GetFileName(local),Up=true,Path=Engine.Join("记录：2027",Path.GetFileName(local)),Local=local};
  long transferred=0;
  e.Copy(item,(n,b,r)=>transferred=n,()=>{});
  Ensure(transferred==new FileInfo(local).Length&&s==Hash(local)&&e.List("记录：2027")[0].Size==transferred,"1025 MiB upload and stats");
  Ensure(File.Exists(Path.Combine(dir,"remote","记录：2027",item.Name))&&e.List("记录：2027").Single().Name==item.Name,"literal fullwidth colon in file and folder");
  File.Delete(local);File.WriteAllText(local,"changed");
  bool reject=false;try{e.Copy(item,null,()=>{});}catch(Exception ex){reject=ex.Message.Contains("同名");}
  Ensure(reject,"no overwrite");
  var output=Path.Combine(dir,"取回：样本 [01].mp4");item.Up=false;item.Local=output;e.Copy(item,null,()=>{});Ensure(Hash(output)==s,"download hash");
  reject=false;try{e.Copy(item,null,()=>{});}catch(Exception ex){reject=ex.Message.Contains("同名");}Ensure(reject,"download collision");
  var sub=Path.Combine(dir,"Folder：空格");Directory.CreateDirectory(Path.Combine(sub,"Empty"));File.WriteAllText(Path.Combine(sub,"demo：示例.txt"),"云港");File.WriteAllBytes(Path.Combine(sub,"blank.bin"),new byte[0]);
  e.Copy(new Item{Up=true,Folder=true,Name="测试",Local=sub,Path="测试"},null,()=>{});
  Ensure(e.List("测试").Count==3&&File.Exists(Path.Combine(dir,"remote","测试","demo：示例.txt")),"folder, empty dir, zero length, check --size-only");
  Ensure(Engine.SafeName("示例：视频.mp4")&&!Engine.SafeName("a:b")&&!Engine.SafeName("..")&&!Engine.SafeName("foo\\bar")&&!Engine.SafeName("CON.txt"),"path guard");
  Ensure(!File.Exists(Path.Combine(sub,"取回：样本 [01].mp4")),"no reverse sync");
  var services=Path.Combine(dir,"cache","iclouddrive-photos","probe{vruPt}");Directory.CreateDirectory(services);
  var svc=Path.Combine(services,"webservices.json");File.WriteAllText(svc,"{}");
  e.Forget();Ensure(!e.Saved&&!File.Exists(Path.Combine(dir,"cloud.conf"))&&!File.Exists(svc),"logout and cache cleanup");
  File.Delete(output);File.Delete(Path.Combine(dir,"remote","记录：2027",Path.GetFileName(local)));
 }
}
}
