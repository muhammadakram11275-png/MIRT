// MIRT local Windows build center. MIT license, see COPYING.
// This program only operates on a new extraction of its paired, checksum-pinned source ZIP.
using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Diagnostics;
using System.Drawing;
using System.Text;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Collections.Generic;
[assembly:AssemblyTitle("MIRT Local Build")]
[assembly:AssemblyVersion("1.2.0.0")]

sealed class BuildCenter : Form {
 const string NameZip="MIRT-Core-31.3-Local-Source.zip";
 const string Pipe="--host npipe:////./pipe/dockerDesktopLinuxEngine ";
 static string Local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 static string PF=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
 static string Base=AppDomain.CurrentDomain.BaseDirectory;
 static string Csc=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),@"Microsoft.NET\Framework64\v4.0.30319\csc.exe");
 static string Node=Path.Combine(PF,@"nodejs\node.exe");
 static string Docker=Find(new[]{Path.Combine(PF,@"Docker\Docker\resources\bin\docker.exe"),Path.Combine(Local,@"Programs\DockerDesktop\resources\bin\docker.exe")});
 static string Python=InstalledPython();
 static string InstalledPython(){
   var possible=new List<string>();
   possible.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"py.exe"));
   possible.Add(Path.Combine(Local,@"Programs\Python\Launcher\py.exe"));
   foreach(var version in new[]{"314","313","312","311"}){
      possible.Add(Path.Combine(Local,@"Programs\Python\Python"+version+@"\python.exe"));
      possible.Add(Path.Combine(PF,@"Python"+version+@"\python.exe"));
   }
   // Optional packaged Python on machines with the developer runtime in PATH.
   // Do not execute an arbitrary python.exe from the current working directory.
   string prefix=Path.Combine(PF,@"WindowsApps\OpenAI.CodexPrimaryRuntime.");
   foreach(var candidate in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')){
      try{
        string p=Path.GetFullPath(candidate.Trim().Trim('"'));
        if(!p.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)||!p.EndsWith(@"\dependencies\native\git\cmd",StringComparison.OrdinalIgnoreCase))continue;
        possible.Add(Path.GetFullPath(Path.Combine(p,@"..\..\..\python\python.exe")));
      }catch(ArgumentException){}catch(NotSupportedException){}catch(PathTooLongException){}
   }
   return Find(possible.ToArray());
 }
 static string Find(string[] list){foreach(var e in list)if(File.Exists(e))return e;return null;}
 static Stream Asset(string n){return Assembly.GetExecutingAssembly().GetManifestResourceStream(n);}
 static string GetText(string n){using(var r=new StreamReader(Asset(n)))return r.ReadToEnd().Trim();}
 static string Sum(Stream s){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","");}
 static void Check(Stream raw){
    if(!Sum(raw).Equals(GetText("PinnedSHA256"),StringComparison.OrdinalIgnoreCase))throw new IOException("Wrong or modified source archive. Extract a fresh copy of the kit.");
    raw.Position=0;
 }
 static string Extract(string parent){
   if(!Path.IsPathRooted(parent))throw new IOException("Select an absolute local directory.");
   string folder=Path.Combine(parent,"MIRT-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6));
   if(Directory.Exists(folder))throw new IOException("Pick a new folder.");
   using(var raw=File.OpenRead(Path.Combine(Base,NameZip))){
     Check(raw);
     using(var z=new ZipArchive(raw,ZipArchiveMode.Read)){
       string root=Path.GetFullPath(folder)+Path.DirectorySeparatorChar;
       foreach(var entry in z.Entries){
         string path=Path.GetFullPath(Path.Combine(root,entry.FullName));
         if(!path.StartsWith(root,StringComparison.OrdinalIgnoreCase)||entry.FullName.Contains(":")||entry.Name=="")throw new IOException("Unsafe entry.");
         if(path.Length>=258)throw new IOException("The selected path is too long. Use a shorter local folder.");
         Directory.CreateDirectory(Path.GetDirectoryName(path));
         using(var dst=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))using(var src=entry.Open())src.CopyTo(dst);
       }
     }
   }
   return folder;
 }
 static void Run(string file,string args,string dir,Action<string> log,int timeout=300){
    if(!File.Exists(file))throw new FileNotFoundException("Required executable not found. Check the local requirements.");
    var psi=new ProcessStartInfo(file,args){WorkingDirectory=dir,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true,CreateNoWindow=true};
    psi.EnvironmentVariables.Remove("NODE_OPTIONS");psi.EnvironmentVariables.Remove("NODE_PATH");
    psi.EnvironmentVariables.Remove("PYTHONPATH");psi.EnvironmentVariables.Remove("PYTHONHOME");
    psi.EnvironmentVariables.Remove("DOCKER_HOST");psi.EnvironmentVariables.Remove("DOCKER_CONTEXT");
    using(var p=new Process{StartInfo=psi}){
       DataReceivedEventHandler line=(s,e)=>{if(!String.IsNullOrWhiteSpace(e.Data))log(e.Data);};
       p.OutputDataReceived+=line;p.ErrorDataReceived+=line;p.Start();p.StandardInput.Close();p.BeginOutputReadLine();p.BeginErrorReadLine();
       if(!p.WaitForExit(timeout*1000)){try{p.Kill();}catch{}throw new TimeoutException("Time limit reached. Check any remaining Docker builds separately.");}
       p.WaitForExit();
       if(p.ExitCode!=0)throw new Exception(Path.GetFileName(file)+" returned "+p.ExitCode+". See the preceding output.");
    }
 }
 static void VerifySource(string dir,Action<string> log){
    if(!File.Exists(Node))throw new Exception("Install Node.js 26 in Program Files to run the proof checks. Desktop builds do not need Node.");
    foreach(var args in new[]{"mirt/genesis.cjs --check","mirt/check-chain.cjs","mirt/test-project.cjs"})Run(Node,args,dir,log);
    if(Python!=null){
      foreach(var name in new[]{"verify","test-work","vectors"})Run(Python,(Python.EndsWith("py.exe")?"-3 ":"")+"-B mirt/"+name+".py",dir,log);
    }else log("Python not detected. Extra Python checks skipped. The Node checks ran.");
    log("Offline verification complete. No C++ node was started.");
 }
 static void Desktop(string dir,Action<string> log){
    if(!File.Exists(Csc))throw new Exception(".NET Framework 4.8 x64 C# compiler missing.");
    string desktop=Path.Combine(dir,@"dist\Desktop");
    Directory.CreateDirectory(desktop);
    const string flags=@"/nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /r:System.Windows.Forms.dll /win32icon:src\qt\res\icons\bitcoin.ico ";
    log("Compiling MIRT Desktop and offline Work...");
    Run(Csc,flags+@"/main:Desk /define:MIRT_DESKTOP /r:System.Drawing.dll /r:System.Net.Http.dll /r:System.Web.Extensions.dll /resource:src\qt\res\icons\bitcoin.png,MirtMark /resource:mirt\project.html,Project /out:dist\Desktop\MIRT-Desktop.exe mirt\Work.cs mirt\DeskEngine.cs mirt\Desktop.cs",dir,log);
    string exe=Path.Combine(desktop,"MIRT-Desktop.exe");
    Run(exe,"--self-test",dir,log);Run(exe,"--ui-test",dir,log);
    foreach(var f in new[]{"mirt/DESKTOP-BN.txt","mirt/WORK-BN.txt","COPYING"})File.Copy(Path.Combine(dir,f),Path.Combine(desktop,Path.GetFileName(f)));
    log("Compiling the per-user Desktop installer...");
    string resources="";
    foreach(var n in new[]{"MIRT-Desktop.exe","DESKTOP-BN.txt","WORK-BN.txt","COPYING"})resources+=@" /resource:dist\Desktop\"+n+","+n;
    Run(Csc,flags+@"/r:Microsoft.CSharp.dll /out:dist\Desktop\MIRT-Desktop-1.1-Setup.exe mirt\Setup.cs"+resources,dir,log);
    Run(Path.Combine(desktop,"MIRT-Desktop-1.1-Setup.exe"),"--self-test",dir,log);
    log("Desktop, UI and installer tests passed. Output in dist\\Desktop.");
 }
 static void Wallet(string dir,string target,Action<string> log){
   if(!File.Exists(Docker))throw new Exception("Docker Desktop is not installed in a supported location.");
   
   Run(Docker,Pipe+"info --format {{.ServerVersion}}",dir,log,25);
   var dest="dist/core-"+target;
   Run(Docker,Pipe+"build --file mirt/Core.Dockerfile --target "+target+" --output type=local,dest="+dest+" .",dir,log,28800);
   if(target=="windows"){
      if(!File.Exists(Path.Combine(dir,dest,"MIRT-Core","mirt-qt.exe")))throw new Exception("Windows Qt wallet not produced.");
      if(Python==null)throw new Exception("Compiled, but unverified. Install Python 3.11+ and run the Windows smoke test before using the binaries.");
      Run(Python,(Python.EndsWith("py.exe")?"-3 ":"")+"-B mirt/smoke.py "+dest+"/MIRT-Core",dir,log,900);
   }else if(!File.Exists(Path.Combine(dir,dest,"mirt-qt")))throw new Exception("Linux Qt wallet not produced.");
   log("Build and isolated node checks complete. Output in "+dest+". No release or mainnet activation.");
 }
 readonly Color pink=Color.FromArgb(248,206,225),ice=Color.FromArgb(174,224,246),baseColor=Color.FromArgb(14,15,21);
 TextBox logBox;Label status;Button open;List<Button> actions=new List<Button>();bool busy;string latest;
 Label LabelAt(string text,int x,int y,int w,int h,float size,Color tone,bool bold=false){
   var t=new Label{Text=text,Location=new Point(x,y),Size=new Size(w,h),Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=tone,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
   Controls.Add(t);return t;
 }
 Button Add(string text,int x,int y,int width,Color fill,Action onClick){
   var button=new Button{Text=text,BackColor=fill,ForeColor=fill==ice||fill==pink?baseColor:Color.White,Size=new Size(width,42),Location=new Point(x,y),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,Font=new Font("Segoe UI",9.5f,FontStyle.Bold)};
   button.FlatAppearance.BorderSize=0;button.Click+=(s,e)=>onClick();Controls.Add(button);actions.Add(button);return button;
 }
 void Log(string msg){
   if(InvokeRequired){BeginInvoke(new Action<string>(Log),msg);return;}
   if(logBox.TextLength>110000)logBox.Text=logBox.Text.Substring(65000);
   logBox.AppendText(msg+Environment.NewLine);
 }
 async void Go(string mode){
   if(busy)return;
   bool wallet=mode=="windows"||mode=="linux";
   if(wallet&&MessageBox.Show(this,"Build a "+mode+" Qt wallet on this PC? Docker Desktop will download build dependencies. This can take hours and substantial disk space. No public release or live mining.","Confirm local build",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   using(var picker=new FolderBrowserDialog{Description="Choose a short local folder. A new MIRT subfolder will be created.",ShowNewFolderButton=true}){
     if(picker.ShowDialog(this)!=DialogResult.OK)return;
     var dest=picker.SelectedPath;
     if(dest.StartsWith(@"\\")){MessageBox.Show("Select a local folder.");return;}
     busy=true;latest=null;foreach(var b in actions)b.Enabled=false;
     logBox.Clear();status.ForeColor=ice;status.Text="Working on this PC";
     try{
        await Task.Run(()=>{
          Log("Checking source ZIP and extracting a clean local copy...");
          latest=Extract(dest);Log(latest);
          if(mode=="verify")VerifySource(latest,Log);
          if(mode=="desktop")Desktop(latest,Log);
          if(wallet)Wallet(latest,mode,Log);
        });
        status.Text="Completed locally";Log("Finished. Use Open folder to inspect this copy.");
     }catch(Exception e){status.Text="Incomplete";status.ForeColor=pink;Log(e.Message);}
     finally{busy=false;foreach(var b in actions)b.Enabled=true;open.Enabled=latest!=null;}
   }
 }
 public BuildCenter(){
   Text="MIRT   /   Local Build";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
   AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;ClientSize=new Size(860,568);
   StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;BackColor=baseColor;
   using(var s=Asset("MirtMark"))using(var pic=Image.FromStream(s))Controls.Add(new PictureBox{Location=new Point(26,21),Size=new Size(77,77),Image=new Bitmap(pic),SizeMode=PictureBoxSizeMode.Zoom});
   LabelAt("MIRT Local Build",124,19,470,46,22,Color.White,true);
   LabelAt("Core 31.3    /    Desktop 1.1    /    Windows x64",126,63,520,25,10,pink);
   status=LabelAt("Ready",614,30,216,34,11,ice,true);status.TextAlign=ContentAlignment.MiddleRight;
   LabelAt("Each action creates a new folder. Existing projects and wallets stay untouched.",28,107,804,34,11,Color.Gainsboro);
   var dark=Color.FromArgb(40,42,56);
   Add("Extract only",29,157,137,dark,()=>Go("extract"));Add("Verify chain",177,157,140,ice,()=>Go("verify"));
   Add("Build Desktop",328,157,149,pink,()=>Go("desktop"));Add("Windows wallet",488,157,168,dark,()=>Go("windows"));Add("Linux wallet",667,157,163,dark,()=>Go("linux"));
   logBox=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Location=new Point(29,218),Size=new Size(801,244),BorderStyle=BorderStyle.None,BackColor=Color.FromArgb(23,25,34),ForeColor=Color.FromArgb(225,230,243),Font=new Font("Consolas",10.5f)};Controls.Add(logBox);
   Log("LOCAL REQUIREMENTS\r\n");Log("Desktop compiler   "+(File.Exists(Csc)?"Found":"Missing"));
   Log("Node.js            "+(File.Exists(Node)?"Found. Proof checks require v26.":"Not detected in Program Files"));
   Log("Python             "+(Python==null?"Not detected":"Found"));
   Log("Docker CLI         "+(Docker==null?"Not detected":"Found. The Linux engine must also be running."));
   Log("\r\nBuild Desktop works offline. Wallet builds need Docker and internet for dependencies.\r\nNo GitHub connection, automatic mining or live payments.");
   LabelAt("Unbound development network   /   Test units only",30,489,604,41,10,Color.LightGray);
   open=Add("Open folder",664,489,166,dark,()=>{if(latest!=null)Process.Start("explorer.exe","\""+latest+"\"");});open.Enabled=false;
   FormClosing+=(s,e)=>{if(busy&&MessageBox.Show(this,"A build is still running. Closing this window may leave a child process running. Close anyway?","MIRT",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)e.Cancel=true;};
 }
 [STAThread] public static int Main(string[] args){
   try{
    if(args.Length==2&&args[0]=="--test-local"){
      string root=Extract(Path.GetFullPath(args[1]));
      using(var log=new StreamWriter(Path.Combine(root,"local-tests.txt"),false,Encoding.UTF8)){
        Action<string> output=s=>{lock(log){log.WriteLine(s);log.Flush();}};
        VerifySource(root,output);Desktop(root,output);
      }
      return 0;
    }
    Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
    using(var form=new BuildCenter()){
      if(args.Length==1&&args[0]=="--ui-test"){form.Opacity=0;form.Show();Application.DoEvents();using(var pic=new Bitmap(form.Width,form.Height))form.DrawToBitmap(pic,new Rectangle(Point.Empty,pic.Size));return 0;}
      Application.Run(form);return 0;
    }
   }catch(Exception e){if(args.Length==0)MessageBox.Show(e.Message,"MIRT");else if(args.Length==2&&args[0]=="--test-local")using(var err=new FileStream(Path.Combine(args[1],"build-error.txt"),FileMode.CreateNew))using(var sw=new StreamWriter(err))sw.WriteLine(e.Message);return 1;}
 }
}
