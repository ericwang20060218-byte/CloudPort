using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
namespace CloudPort {
class OperationsTests {
 static void Assert(bool b,string msg){if(!b)throw new Exception(msg);Console.WriteLine("PASS  "+msg);}
 static void Fails(Action f){try{f();}catch{return;}throw new Exception("unexpected success");}
 static int Main(){try{Check();return 0;}catch(Exception ex){Console.WriteLine(ex.Message);Console.WriteLine(ex.StackTrace);return 1;}}
 static void Check(){
  string root=Path.Combine(Directory.GetCurrentDirectory(),"work","ops-"+Guid.NewGuid().ToString("N"));var engine=new Engine(root);engine.Validate();engine.Login();
  string cloud=Path.Combine(root,"remote");Func<string,string> disk=s=>Path.Combine(cloud,s.Replace('/','\\'));
  Func<string,string,Entry> get=(d,n)=>engine.List(d).Single(x=>x.Name==n);
  Func<string,bool> ok=s=>true,no=s=>false;
  Assert(new Entry{ModTime=""}.Date=="—"&&new Entry{ModTime="0001-01-01T00:00:00Z"}.Date=="—"&&new Entry{ModTime="2000-01-01T00:00:00Z"}.Date!="—","missing vs real historical timestamp");
  Directory.CreateDirectory(disk("A/子目录"));Directory.CreateDirectory(disk("B"));File.WriteAllText(disk("A/123 & test.txt"),"NEW");File.WriteAllText(disk("A/子目录/in.txt"),"TEXT");
  engine.Relocate("A",get("A","123 & test.txt"),"A","中文.txt",null);
  engine.Relocate("A",get("A","中文.txt"),"B","中文.txt",null);
  Assert(File.ReadAllText(disk("B/中文.txt"))=="NEW"&&!File.Exists(disk("A/中文.txt")),"rename and move file");
  var dir=get("A","子目录");Fails(()=>engine.Relocate("A",dir,"A/子目录","子目录",ok));
  engine.Relocate("A",dir,"A","改名字",null);
  engine.Relocate("A",get("A","改名字"),"B","改名字",null);
  Assert(File.ReadAllText(disk("B/改名字/in.txt"))=="TEXT"&&!Directory.Exists(disk("A/改名字")),"rename and move tree, guard descendant");
  engine.Relocate("",get("","A"),"","empty",null);
  Assert(Directory.Exists(disk("empty")),"move empty folder");
  File.WriteAllText(disk("B/old.txt"),"OLD");
  var src=get("B","中文.txt");
  Fails(()=>engine.Relocate("B",src,"B","old.txt",no));
  Assert(File.ReadAllText(disk("B/old.txt"))=="OLD"&&File.Exists(disk("B/中文.txt")),"cancel rename overwrite");
  engine.Relocate("B",src,"B","old.txt",ok);
  Assert(File.ReadAllText(disk("B/old.txt"))=="NEW","rename replaces same-size target after approval");
  var input=Path.Combine(root,"old.txt");File.WriteAllText(input,"ZZZ");
  var item=new Item{Name="old.txt",Local=input,Path="B/old.txt",Up=true};
  Fails(()=>engine.Copy(item,null,()=>{},no));Assert(File.ReadAllText(disk("B/old.txt"))=="NEW","denied upload");
  engine.Copy(item,null,()=>{},ok);Assert(File.ReadAllText(disk("B/old.txt"))=="ZZZ"&&Directory.GetFiles(disk("B")).Length==1,"staged upload, same byte count, cleanup");
  item.Up=false;File.WriteAllText(input,"123456");
  Fails(()=>engine.Copy(item,null,()=>{},no));Assert(File.ReadAllText(input)=="123456","denied local overwrite");
  engine.Copy(item,null,()=>{},ok);Assert(File.ReadAllText(input)=="ZZZ","confirmed local overwrite");
  var stale=get("B","old.txt");File.WriteAllText(disk("B/old.txt"),"change!");
  Fails(()=>engine.Delete("B",new[]{stale},ok));Assert(File.Exists(disk("B/old.txt")),"stale delete blocked");
  var targets=engine.List("B");Fails(()=>engine.Delete("B",targets,no));Assert(engine.List("B").Count==2,"cancel mixed deletion");
  Fails(()=>engine.Delete("",new[]{new Entry{IsDir=true,Name=".."}},ok));
  engine.Delete("B",targets,ok);Assert(engine.List("B").Count==0&&Directory.Exists(disk("empty"))&&File.Exists(input),"confirmed file and recursive folder deletion, root guard");
  engine.Forget(); Console.WriteLine("PASS ALL");
 }
}

}
