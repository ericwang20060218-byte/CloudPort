using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;
#if CLOUDPORT_CORE
namespace CloudPort.Core {
#else
namespace CloudPort {
#endif
public class Entry {
 public string Name {get;set;} public bool IsDir {get;set;} public long Size {get;set;}
 public string ModTime {get;set;} public string ID {get;set;}
 public string DisplaySize {get{return IsDir||Size<0 ? "—" : Engine.Format(Size);}}
 public string Kind {get{return IsDir?"文件夹":"文件";}}
 public string Icon {get{return IsDir?"\uE8B7":"\uE8A5";}}
 public DateTimeOffset? Timestamp { get{
  DateTimeOffset time;
  if(!DateTimeOffset.TryParse(ModTime,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out time)||time.UtcDateTime==DateTime.MinValue)return null;
  return time;
 }}
 public string Date {get{var t=Timestamp;return t.HasValue?t.Value.ToLocalTime().ToString("yyyy-MM-dd  HH:mm"):"—";}}
 public string DateInfo {get{return Timestamp.HasValue?"修改时间（本地时区）  "+Date:"iCloud 未提供修改时间";}}
}
#if CLOUDPORT_CORE
internal class Item {
#else
public class Item {
#endif
 public bool Up,Folder;public string Local,Path;public string Name{get;set;}
 public string Direction {get{return Up?"上传":"下载";}}
 public string Destination {get{return Up?"/"+Path:Local;}}
 public string State {get;set;} public double Percent {get;set;}
 public string ProgressLabel {get{return Percent>0?Percent.ToString("0.#")+"%":"—";}}
 public void Report(long bytes,long total,double rate){
  // Reserve 100% for the size check and any confirmed replacement.
  Percent=total>0?Math.Min(99.9,100.0*bytes/total):0;
  State=Engine.Format(bytes)+(total>0?" / "+Engine.Format(total):"");
  if(rate<=0||Double.IsInfinity(rate)||Double.IsNaN(rate))return;
  State+="   "+Engine.Format(rate)+"/s";
  if(bytes<=0||total<=bytes||Folder)return;
  double seconds=Math.Ceiling((total-bytes)/rate);
  if(seconds>86400)return;
  int t=(int)seconds;
  State+="\n预计剩余 "+(t>=3600?t/3600+" 小时 "+t%3600/60+" 分":t>=60?t/60+" 分 "+t%60+" 秒":t+" 秒");
 }
}
internal partial class Engine {
 readonly string exe=System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"rclone-cn.exe");
 public readonly string home;
 readonly string config,cache,keyfile;
 string key,offline;
 readonly bool sessionIsolated;
 public bool LocalTest {get{return offline!=null;}}
 public bool Saved{get{return File.Exists(config)&&File.Exists(keyfile);}}
 public bool Remember{get;private set;}
 public static string Format(double x){string[] unit={"B","KiB","MiB","GiB","TiB"};int i=0;while(x>=1024&&i<4){i++;x/=1024;}return x.ToString(i==0?"0":"0.##")+" "+unit[i];}
 public Engine(string sandbox=null):this(sandbox,null){}
 internal Engine(string sandbox,string sessionDirectory){
  sessionIsolated=sessionDirectory!=null;
#if CLOUDPORT_PROJECT_DATA
  home=sandbox??Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..","..","private","CloudPort","cn-v1"));
  if(sandbox==null&&!Directory.Exists(home))throw new IOException("未找到项目的私有数据目录。请从原安装位置启动云港。");
#else
  home=sandbox??sessionDirectory??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CloudPort","cn-v1");
#endif
  Directory.CreateDirectory(home);
  if(sandbox!=null)offline=System.IO.Path.Combine(home,"remote");
  config=System.IO.Path.Combine(home,"cloud.conf");cache=System.IO.Path.Combine(home,"cache");keyfile=config+".key";
 }
 public void Validate(){
  using(var sha=SHA256.Create())using(var f=File.OpenRead(exe))
   if(BitConverter.ToString(sha.ComputeHash(f)).Replace("-","")!="5097229E540A7E6BF26FCDFC0AB1A124F9076575583927C94A226793B7CE8BB2")throw new Exception("传输程序版本不匹配，请使用完整发行目录。");
 }
 public void Forget(){
  key=null;Remember=false;
  foreach(var file in new[]{keyfile,config,config+".old",config+".bak"}) if(File.Exists(file))File.Delete(file);
  foreach(var backend in new[]{"iclouddrive","iclouddrive-photos"}){
   string baseDir=System.IO.Path.Combine(cache,backend);
   if(!Directory.Exists(baseDir)||(File.GetAttributes(baseDir)&FileAttributes.ReparsePoint)!=0)continue;
   foreach(string d in Directory.GetDirectories(baseDir)){
    if(!Regex.IsMatch(System.IO.Path.GetFileName(d),@"^(probe|_config)(\{[a-zA-Z0-9_-]+\})?$")||(File.GetAttributes(d)&FileAttributes.ReparsePoint)!=0)continue;
    var f=System.IO.Path.Combine(d,"webservices.json");if(File.Exists(f))File.Delete(f);
   }
  }
 }
 public void Resume(){
  if(!Saved)throw new Exception("没有已保存的登录。");
  key=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(keyfile),null,DataProtectionScope.CurrentUser));
  Remember=true; Run("config encryption check --ask-password=false");
 }
 public void Save(){
  byte[] data=ProtectedData.Protect(Encoding.UTF8.GetBytes(key),null,DataProtectionScope.CurrentUser);
  File.WriteAllBytes(keyfile,data);Remember=true;
 }
 public void Init(){
  Forget();
  key=Guid.NewGuid().ToString("N")+Guid.NewGuid().ToString("N");
  File.WriteAllText(config,"# CloudPort\r\n",new UTF8Encoding(false));
  Run("config encryption set --password-command \"cmd.exe /d /c echo %RCLONE_CONFIG_PASS%\"");
  Run("config encryption check --ask-password=false");
 }
 public void Login(){
  Init();
  if(LocalTest){Run("config create probe local --no-output");Directory.CreateDirectory(offline);}
  else {
   using(var p=Process.Start(Start("config create probe iclouddrive --all --no-output --ask-password=false region china",true))){
    p.WaitForExit();
    if(p.ExitCode!=0)throw new Exception("登录未完成。请检查账户及网络，遇到苹果安全提示请先停止尝试。");
   }
  }
  Run("config encryption check --ask-password=false");
 }
 static string Q(string s){
  if(string.IsNullOrEmpty(s)||s.IndexOfAny(new[]{'"','\r','\n','\0'})>=0)throw new Exception("路径中有不支持的字符。");
  return "\""+s+new string('\\',s.Length-s.TrimEnd('\\').Length)+"\"";
 }
 ProcessStartInfo Start(string args,bool console=false){
  var info=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=!console,WorkingDirectory=home,RedirectStandardOutput=!console,RedirectStandardError=!console};
  if(!console){info.StandardOutputEncoding=Encoding.UTF8;info.StandardErrorEncoding=Encoding.UTF8;}
  var env=info.EnvironmentVariables;
  foreach(var s in env.Keys.Cast<string>().Where(s=>s.StartsWith("RCLONE_",StringComparison.OrdinalIgnoreCase)).ToList())env.Remove(s);
  foreach(var s in new[]{"HTTP_PROXY","HTTPS_PROXY","ALL_PROXY"})env.Remove(s);
  env["NO_PROXY"]="*";env["RCLONE_CONFIG"]=config;env["RCLONE_CACHE_DIR"]=cache;env["RCLONE_CONFIG_PASS"]=key;
  var temp=System.IO.Path.Combine(home,"temp");
  Directory.CreateDirectory(temp);env["TEMP"]=env["TMP"]=temp;
  // Keep the pinned Windows encoding except Colon so literal U+FF1A survives local path lookup.
  env["RCLONE_LOCAL_ENCODING"]="Slash,LtGt,DoubleQuote,Question,Asterisk,Pipe,BackSlash,Ctl,RightSpace,RightPeriod,InvalidUtf8,Dot";
  env["RCLONE_ICLOUDDRIVE_REGION"]="china";env["RCLONE_ICLOUDDRIVE_SERVICE"]="drive";
  return info;
 }
 static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=Int32.MaxValue};}
 public static string Explain(string raw,int code){
  if(Regex.IsMatch(raw,"-900007|authSRP|2FA|unauthorized|session expired|HTTP 401|invalid cookie",RegexOptions.IgnoreCase))return "会话不可用。请退出登录并稍后重新连接。";
  if(Regex.IsMatch(raw,"quota|insufficient storage|not enough space|no space",RegexOptions.IgnoreCase))return "空间不足，请检查本机与云盘剩余空间。";
  if(Regex.IsMatch(raw,"immutable|already exists",RegexOptions.IgnoreCase))return "存在同名项目，未覆盖。";
  if(Regex.IsMatch(raw,"timeout|no such host|connection|deadline exceeded|EOF",RegexOptions.IgnoreCase))return "连接中断或超时，请检查网络和目标文件。";
  if(Regex.IsMatch(raw,"too large|413",RegexOptions.IgnoreCase))return "服务拒绝了文件大小，请考虑分卷。";
  if(Regex.IsMatch(raw,"access is denied|permission denied|sharing violation",RegexOptions.IgnoreCase))return "文件被占用或没有访问权限。";
  if(code==3||code==4)return "找不到项目，请刷新目录。";
  return "操作未完成（rclone "+code+"），请检查登录、网络和目标位置。";
 }
 string Run(string args,Action<long,long,double> progress=null){
  string error="";
  using(var p=new Process{StartInfo=Start(args)}){
   p.ErrorDataReceived+=(s,e)=>{
    var line=e.Data;if(line==null)return;
    if(progress!=null&&line.Contains("\"stats\"")){
     try{var j=Json().Deserialize<Dictionary<string,object>>(line);
      var a=(Dictionary<string,object>)j["stats"];
      progress(Convert.ToInt64(a["bytes"]),Convert.ToInt64(a["totalBytes"]),Convert.ToDouble(a["speed"]));}catch{}
    }else if(error.Length<12000)error+=line+"\n";
   };
   p.Start();p.BeginErrorReadLine();var result=p.StandardOutput.ReadToEnd();p.WaitForExit();
   if(p.ExitCode!=0)throw new Exception(Explain(error,p.ExitCode));
   return result;
  }
 }
 const string options=" --ask-password=false --retries 1 --low-level-retries 1 --contimeout 20s --timeout 3m --log-level ERROR";
 const string transfer=" --immutable --transfers 1 --retries 1 --low-level-retries 1 --contimeout 20s --timeout 3m --ask-password=false --stats 1s --stats-log-level NOTICE --use-json-log --log-level NOTICE";
 public static string Join(string path,string name){
  if(!SafeName(name))throw new Exception("该文件名无法在 Windows 中安全使用。");
  return path.Length==0?name:path+"/"+name;
 }
 public static bool SafeName(string name){
  return !String.IsNullOrWhiteSpace(name)&&name.IndexOfAny(System.IO.Path.GetInvalidFileNameChars())<0&&name.TrimEnd(' ','.')==name&&!Regex.IsMatch(name,@"^(con|prn|aux|nul|com[0-9]|lpt[0-9])(\.|$)",RegexOptions.IgnoreCase);
 }
 string Remote(string name){
  if(name.Length>0&&name.Split('/').Any(n=>!SafeName(n)))throw new Exception("目录包含 Windows 不支持的名称。");
  return LocalTest?System.IO.Path.Combine(offline,name.Replace('/','\\')):"probe:"+name;
 }
 public List<Entry> List(string path){
  var raw=Run("lsjson "+Q(Remote(path))+" --no-mimetype --default-time 0001-01-01T00:00:00Z"+options);
  return Json().Deserialize<List<Entry>>(raw).OrderByDescending(e=>e.IsDir).ThenBy(e=>e.Name,StringComparer.CurrentCultureIgnoreCase).ToList();
 }
 static bool Same(string a,string b){return string.Equals(a.Normalize(),b.Normalize(),StringComparison.OrdinalIgnoreCase);}
 public void NewFolder(string path,string name){
  string target=Remote(Join(path,name));
  if(List(path).Any(x=>Same(x.Name,name)))throw new Exception("已存在同名项目。");
  Run("mkdir "+Q(target)+options);
 }
 public static void Inspect(string path){
  var root=System.IO.Path.GetFullPath(path).TrimEnd('\\');
  if(root.Length<=2)throw new Exception("请选择具体文件夹，不支持上传整个磁盘。");
  var attributes=File.GetAttributes(path);
  if((attributes&(FileAttributes.ReparsePoint|FileAttributes.Offline))!=0)throw new Exception("为避免自动下载或跟随链接，请先移除选择中的占位文件和链接。");
  if((attributes&FileAttributes.Directory)!=0)foreach(var p in Directory.EnumerateFileSystemEntries(path))Inspect(p);
 }
 public void Copy(Item item,Action<long,long,double> progress,Action verifying,Func<string,bool> confirm=null){
  var cloud=Remote(item.Path);
  var local=item.Local;
  var parent=item.Path.Contains("/")?item.Path.Substring(0,item.Path.LastIndexOf('/')):"";
  Entry conflict=null;
  FileInfo previous=null;
  string input=System.IO.Path.GetFullPath(local).TrimEnd('\\')+"\\";
  if(!LocalTest||sessionIsolated){
   var roots=new List<string>{Directory.GetParent(home).FullName};
   if(sessionIsolated)roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CloudPort"));
   // Protect the legacy private folder when running from a local build tree.
   var output=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
   if(output.Parent!=null&&output.Parent.Parent!=null){
    var legacy=Path.Combine(output.Parent.Parent.FullName,"private");
    if(Directory.Exists(Path.Combine(legacy,"CloudPort","cn-v1")))roots.Add(legacy);
   }
   foreach(var root in roots){
    string privateDir=root.TrimEnd('\\')+"\\";
    if(input.StartsWith(privateDir,StringComparison.OrdinalIgnoreCase)||privateDir.StartsWith(input,StringComparison.OrdinalIgnoreCase))throw new Exception("请勿选择云港私有数据目录或其上级目录。");
   }
  }
  if(item.Up){
   Inspect(local);
   conflict=Find(parent,item.Name);
   if(conflict!=null){
    if(item.Folder||conflict.IsDir)throw new Exception("同名文件夹不会合并或替换，请换名后重试。");
    AskReplace(confirm,Join(parent,conflict.Name),conflict.Size,local,new FileInfo(local).Length);
   }
  }else{
   if(Directory.Exists(local))throw new Exception("目标是文件夹，不能覆盖。");
   if(File.Exists(local)){
    previous=new FileInfo(local);previous.Refresh();
    if((previous.Attributes&FileAttributes.ReparsePoint)!=0)throw new Exception("不能覆盖链接或占位文件。");
    if(confirm==null||!confirm("确认覆盖电脑上的同名文件？\n\n本地      "+local+"\n云端      /"+item.Path+"\n\n将替换本地旧文件，云端文件不变。"))throw new OperationCanceledException("本地同名文件未覆盖。");
   }
  }
  string from=item.Up?local:cloud,to=item.Up?cloud:local;
  if(item.Folder){
   if(!item.Up)throw new Exception("请进入文件夹后选择要下载的文件。");
   Run("copy "+Q(from)+" "+Q(to)+" --create-empty-src-dirs"+transfer,progress);
   verifying();
   Run("check "+Q(from)+" "+Q(to)+" --size-only --one-way"+options);
  }else{
   long bytes;DateTime changed=DateTime.MinValue;
   if(item.Up){var f=new FileInfo(local);bytes=f.Length;changed=f.LastWriteTimeUtc;}
   else{bytes=Stat(cloud);to=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(local),".cloudport-"+Guid.NewGuid().ToString("N")+".tmp");}
   string staged=null;
   if(conflict!=null){staged=Temporary(parent,"new");to=Remote(staged);}
   try {
    Run("copyto "+Q(from)+" "+Q(to)+" --no-traverse"+transfer,progress);
    verifying();
    if(item.Up){
     var f=new FileInfo(local);if(f.Length!=bytes||f.LastWriteTimeUtc!=changed)throw new Exception("上传期间源文件有变动，请检查云端副本。");
     VerifySize(to,bytes);
     if(staged!=null){
      var ready=Find(parent,Leaf(staged));
      if(ready==null||ready.IsDir||ready.Size!=bytes)throw new Exception("暂存文件未确认。");
      ReplaceConfirmed(parent,ready,parent,conflict);
     }
     return;
    }
    if(new FileInfo(to).Length!=bytes)throw new Exception("下载大小不匹配。");
    if(previous==null)File.Move(to,local);
    else{
     var now=new FileInfo(local);
     if(!now.Exists||now.Length!=previous.Length||now.LastWriteTimeUtc!=previous.LastWriteTimeUtc||(now.Attributes&FileAttributes.ReparsePoint)!=0)throw new Exception("本地文件已变化，未覆盖。");
     File.Replace(to,local,null);
    }
   }catch(Exception ex){
    if(staged!=null)throw new Exception(ex.Message+" 请检查 /"+staged+"。");
    throw;
   }finally{if(!item.Up&&File.Exists(to))try{File.Delete(to);}catch{}}
  }
 }
 long Stat(string target){
  var e=Json().Deserialize<Entry>(Run("lsjson "+Q(target)+" --stat --no-mimetype --no-modtime"+options));
  if(e==null||e.IsDir||e.Size<0)throw new Exception("云端文件大小未知。");return e.Size;
 }
}
}
