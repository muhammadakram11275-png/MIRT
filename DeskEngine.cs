// MIRT Desktop 1.1, MIT license. All jobs originate in the local UI.
using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Web.Script.Serialization;
using System.Reflection;

static class Engine {
 public static string Root {
   get {
      string dir=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
      if(!Path.IsPathRooted(dir))dir=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
      if(!Path.IsPathRooted(dir))throw new IOException("Unable to locate a local project directory.");
      return Path.Combine(dir,"MIRT Projects");
   }
 }
 public static string Last;
 public static string Assets(string name){
   using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
   using(var r=new StreamReader(s,Encoding.UTF8))return r.ReadToEnd();
 }
 public static string Intent(string input) {
   string s=Regex.Replace(input.Trim().ToLowerInvariant(),@"\s+"," ");
   if(s.StartsWith("/cmd ") && !input.Trim().StartsWith("/cmd ",StringComparison.OrdinalIgnoreCase))return "unknown";
   if(s.StartsWith("ai ")||s.StartsWith("/ai "))return "ai";
   if(s.StartsWith("/cmd "))return "manual";
   if(s=="help"||s=="?"||s=="সাহায্য"||s=="commands")return "help";
   if(Regex.IsMatch(s,@"^(cmd |cmd te )?(dir|ls|list files|files|file list|ফাইল|ফাইল দেখাও)( dekhao| daw)?$"))return "dir";
   if(Regex.IsMatch(s,@"^(cmd )?(version|ver|windows version|windows|os version|উইন্ডোজ ভার্সন)$"))return "ver";
   if(Regex.IsMatch(s,@"^(cmd )?(pwd|cd|path|folder path)$"))return "cd";
   if(Regex.IsMatch(s,@"^(docker|ডকার)( |$)")){
     if(Regex.IsMatch(s,@"^docker (start|desktop start)$"))return "docker-start";
     if(Regex.IsMatch(s,@"^docker (ps|ps -a|containers|container list|container dekhao)$"))return "docker-ps";
     if(s=="docker images")return "docker-images";
     if(s=="docker version"||s=="docker --version")return "docker-client";
     if(s=="docker compose version")return "compose";
     if(s=="docker build")return "docker-build";
     if(s=="docker run")return "docker-run";
     if(s=="docker stop")return "docker-stop";
     if(Regex.IsMatch(s,@"^(docker|ডকার)( status| check| info| status dekhao| স্ট্যাটাস)?$"))return "docker";
     return "unknown";
   }
   if(Regex.IsMatch(s,@"^(wsl|linux|ubuntu|urbunto|লিনাক্স|উবুন্টু)( |$)")){
     if(Regex.IsMatch(s,@" (kernel|version|uname -a)$"))return "kernel";
     if(s.EndsWith(" ls"))return "ls";
     if(s.EndsWith(" disk"))return "disk";
     if(Regex.IsMatch(s,@"^(wsl|linux|ubuntu|urbunto|লিনাক্স|উবুন্টু)( status| list| স্ট্যাটাস| check)?$"))return "wsl";
     return "unknown";
   }
   if(Regex.IsMatch(s,@"^(cmd )?(mkdir|folder|make folder|create folder|ফোল্ডার) "))return "folder";
   if(Regex.IsMatch(s,@"^(wallet|ওয়ালেট|ওয়ালেট|core|wallet open)$"))return "wallet";
   if(Regex.IsMatch(s,@"^(work|receipt|রসিদ|verify file|ফাইল যাচাই)$"))return "work";
   if(Regex.IsMatch(s,@"^(projects|open folder|project folder)$"))return "projects";
   if(Regex.IsMatch(s,@"^(status|diagnostics|চেক|system status)$"))return "status";
   if(Regex.IsMatch(s,@"(expense|budget|khoroch|khoroc|hisab|খরচ|হিসাব|বাজেট)"))return "EXPENSES";
   if(Regex.IsMatch(s,@"(to[- ]?do|task list|task app|checklist|কাজের তালিকা|টাস্ক)"))return "TASKS";
   if(Regex.IsMatch(s,@"(notes?|notepad|diary|নোট|ডায়েরি)"))return "NOTES";
   return "unknown";
 }
 public static string Generate(string root,string kind) {
   if(kind!="TASKS"&&kind!="NOTES"&&kind!="EXPENSES")throw new ArgumentException("Unsupported project type.");
   string title=kind=="TASKS"?"My tasks":kind=="NOTES"?"My notes":"Expense tracker";
   string id=Guid.NewGuid().ToString("N");
   string folder=Path.Combine(root,kind.ToLowerInvariant()+"-"+id.Substring(0,10));
   Directory.CreateDirectory(folder);
   string html=Assets("Project").Replace("__KIND__",kind).Replace("__TITLE__",title).Replace("__ID__",id);
   using(var f=new FileStream(Path.Combine(folder,"index.html"),FileMode.CreateNew,FileAccess.Write))
   using(var writer=new StreamWriter(f,new UTF8Encoding(false)))writer.Write(html);
   File.WriteAllText(Path.Combine(folder,"Dockerfile"),"FROM nginx:alpine\nCOPY index.html /usr/share/nginx/html/index.html\n",new UTF8Encoding(false));
   File.WriteAllText(Path.Combine(folder,".dockerignore"),"*\n!index.html\n!Dockerfile\n",new UTF8Encoding(false));
   File.WriteAllText(Path.Combine(folder,"README.txt"),"Open index.html in a browser. Entries are stored in this browser only. Export JSON before changing paths or devices. Optional local Docker preview uses port 18088. No API or account required.");
   Last=folder;return folder;
 }
 public static string MakeFolder(string root,string text){
   string n=Regex.Replace(text.Trim(),@"^(cmd )?(mkdir|folder|make folder|create folder|ফোল্ডার)\s+","",RegexOptions.IgnoreCase).Trim();
   if(!Regex.IsMatch(n,@"\A[\p{L}\p{N}][\p{L}\p{N}\p{M} _-]{0,55}\z")||Regex.IsMatch(n,@"^(con|prn|aux|nul|com\d|lpt\d)$",RegexOptions.IgnoreCase))throw new ArgumentException("Use a new simple folder name without paths.");
   string dest=Path.Combine(root,n);
   if(Directory.Exists(dest))throw new IOException("Folder already exists.");
   Directory.CreateDirectory(dest);return dest;
 }
 public static string Docker(){
   foreach(string path in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)+@"\Docker\Docker\resources\bin\docker.exe",Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+@"\Programs\DockerDesktop\resources\bin\docker.exe"})
    if(File.Exists(path))return path;
   return null;
 }
 public static string Core(){
   string core=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\MIRT Core\mirt-qt.exe");
   if(File.Exists(core))return core;
   return null;
 }
 public static string Sys(string name){return Path.Combine(Environment.SystemDirectory,name+".exe");}
 public static string Status(){
   return "Windows   "+Environment.OSVersion.VersionString+"\nCMD   "+(File.Exists(Sys("cmd"))?"Installed":"Missing")+"\nDocker CLI   "+(Docker()==null?"Missing":"Installed. Type docker status to check the engine.")+"\nWSL   "+(File.Exists(Sys("wsl"))?"Launcher installed. Type wsl to check distributions.":"Missing")+"\nMIRT Core   "+(Core()==null?"No installed wallet detected.":"Installation detected.")+"\nAI   Optional. Use ai followed by your prompt.\nProjects   "+Root;
 }
 public static string Manual(string text){
   string command=text.Substring(text.IndexOf(' ')+1).Trim();
   if(command.Length==0||command.Length>2048||Regex.IsMatch(command,@"[\x00-\x1f\u202a-\u202e\u2066-\u2069]"))throw new ArgumentException("Use a single visible line.");
   return command;
 }
 public static string Run(string file,string args,string cwd,int seconds,bool unicode){
   if(String.IsNullOrEmpty(file)||!File.Exists(file))throw new FileNotFoundException("This tool is not installed in a supported location.");
   var info=new ProcessStartInfo(file,args){WorkingDirectory=cwd,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true};
   if(unicode)info.StandardOutputEncoding=Encoding.Unicode;
   var buf=new StringBuilder();
   DataReceivedEventHandler collect=(sender,e)=>{if(e.Data==null)return;lock(buf){if(buf.Length<24000)buf.AppendLine(e.Data.Substring(0,Math.Min(24000-buf.Length,e.Data.Length)).Replace("\0",""));}};
   using(var p=new Process{StartInfo=info}){
    p.OutputDataReceived+=collect;p.ErrorDataReceived+=collect;
    p.Start();p.StandardInput.Close();p.BeginOutputReadLine();p.BeginErrorReadLine();
    if(!p.WaitForExit(seconds*1000)){try{p.Kill();}catch{}return "Timed out. Check the terminal or service for any remaining child processes.";}
    p.WaitForExit(500);
    lock(buf){return "Exit "+p.ExitCode+"\n"+buf.ToString().Trim()+(buf.Length>=24000?"\n[output clipped]":"");}
   }
 }
 public static string Tool(string action,string raw,string cwd) {
    switch(action){
     case "dir":case "ver":case "cd":return Run(Sys("cmd"),"/d /u /c "+action,cwd,12,true);
     case "manual":return Run(Sys("cmd"),"/d /s /c \""+Manual(raw)+"\"",cwd,90,false);
     case "docker-client":return Run(Docker(),"--version",cwd,12,false);
     case "docker":return Run(Docker(),"version",cwd,20,false);
     case "docker-ps":return Run(Docker(),"ps -a",cwd,20,false);
     case "docker-images":return Run(Docker(),"images",cwd,20,false);
     case "docker-start":return Run(Docker(),"desktop start --timeout 60",cwd,70,false);
     case "compose":return Run(Docker(),"compose version",cwd,15,false);
     case "wsl":return Run(Sys("wsl"),"--list --verbose",cwd,20,true);
     case "kernel":case "ls":case "disk":
       string distro=Regex.IsMatch(raw,@"^(ubuntu|urbunto|উবুন্টু)",RegexOptions.IgnoreCase)?"--distribution Ubuntu ":"";
       return Run(Sys("wsl"),distro+"--exec "+(action=="kernel"?"uname -a":action=="disk"?"df -h":"ls -la"),cwd,25,false);
     case "docker-build":case "docker-run":case "docker-stop":
       if(Last==null)throw new Exception("Generate a notes, expense or task app first in this session.");
       string tag="mirt-"+Path.GetFileName(Last);
       if(action=="docker-build"){
         string expected="FROM nginx:alpine\nCOPY index.html /usr/share/nginx/html/index.html\n";
         if(File.ReadAllText(Path.Combine(Last,"Dockerfile"))!=expected || File.ReadAllText(Path.Combine(Last,".dockerignore"))!="*\n!index.html\n!Dockerfile\n")throw new IOException("Docker project files changed. Review and build manually.");
         return Run(Docker(),"build --tag "+tag+" .",Last,360,false);
       }
       if(action=="docker-stop")return Run(Docker(),"stop "+tag,Last,35,false);
       return Run(Docker(),"run --detach --rm --name "+tag+" --publish 127.0.0.1:18088:80 "+tag,Last,45,false)+"\nOn success open http://127.0.0.1:18088";
    }
    throw new ArgumentException("Unknown tool.");
 }
 public static Uri Endpoint(string address){
    Uri u;
    if(!Uri.TryCreate(address.Trim(),UriKind.Absolute,out u)||u.UserInfo!=""||u.Fragment!=""||u.Query!=""||
       !(u.Scheme=="https" || (u.Scheme=="http" && (u.Host=="127.0.0.1"||u.Host=="localhost"||u.Host=="[::1]"))))
       throw new ArgumentException("Choose an HTTPS chat completions URL or a local loopback URL.");
    return u;
 }
 public static string Decode(string json){
   var obj=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
   var choices=(System.Collections.IList)obj["choices"];var first=(Dictionary<string,object>)choices[0];
   var message=(Dictionary<string,object>)first["message"];
   var text=message["content"] as string;
   if(String.IsNullOrWhiteSpace(text))throw new InvalidDataException("Missing text.");
   return text;
 }
 public static async Task<string> Ask(string endpoint,string model,string key,string question){
   Uri u=Endpoint(endpoint);
   if(String.IsNullOrWhiteSpace(question)||String.IsNullOrWhiteSpace(model))throw new ArgumentException("Enter a model name and prompt.");
   string data=new JavaScriptSerializer().Serialize(new{model=model.Trim(),messages=new[]{new{role="user",content=question}},stream=false});
   using(var handler=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false})
   using(var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(110),MaxResponseContentBufferSize=1500000}){
      if(!String.IsNullOrWhiteSpace(key))client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",key.Trim());
      using(var body=new StringContent(data,Encoding.UTF8,"application/json"))
      using(var answer=await client.PostAsync(u,body)){
        if(!answer.IsSuccessStatusCode)return "Provider returned HTTP "+(int)answer.StatusCode+". Check the endpoint, model and credentials.";
        try{return Decode(await answer.Content.ReadAsStringAsync());}catch{return "The provider did not return chat-completions text.";}
      }
   }
 }
 public const string Help="Offline projects\n  make a notes app  •  expense tracker  •  task list\n  নোট অ্যাপ বানাও  •  খরচের হিসাব  •  কাজের তালিকা\n\nLocal tools\n  cmd dir  •  cmd ver  •  mkdir Website  •  projects  •  status\n  docker status  •  docker ps  •  docker images  •  docker start\n  docker build  •  docker run  •  docker stop  (latest project)\n  wsl  •  linux kernel  •  ubuntu ls  •  ubuntu disk\n  /cmd followed by a command opens a separate confirmation.\n\nWork and wallet\n  receipt  •  wallet\n\nAI\n  ai followed by a question. Only that prompt is sent after confirmation. Model replies are never executed.";
}
