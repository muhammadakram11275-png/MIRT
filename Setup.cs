// Per-user installation of MIRT Desktop. Does not install a node, wallet or service.
using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
[assembly:AssemblyTitle("MIRT Desktop Setup")]
[assembly:AssemblyVersion("1.1.0.0")]
static class Setup {
 const string Title="MIRT Desktop 1.1";
 static readonly string[] Names={"MIRT-Desktop.exe","DESKTOP-BN.txt","WORK-BN.txt","COPYING"};
 static string Hash(Stream s){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(s));}
 static string HashFile(string path){using(var s=File.OpenRead(path))return Hash(s);}
 static Stream Source(string name){return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);}
 static void Copy(string dest){
   if(Directory.Exists(dest))throw new IOException("This installation directory already exists. Use the existing application or choose Remove in Setup first.");
   Directory.CreateDirectory(dest);
   foreach(string name in Names){
     string path=Path.Combine(dest,name);
     using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
     using(var src=Source(name))src.CopyTo(file);
     using(var src=Source(name))if(Hash(src)!=HashFile(path))throw new IOException("Copy verification failed.");
   }
 }
 static string Shortcut(string link,string exe){
   var cls=Type.GetTypeFromProgID("WScript.Shell",true);
   dynamic shell=Activator.CreateInstance(cls);
   dynamic shortcut=shell.CreateShortcut(link);
   try{
     if(exe!=null){shortcut.TargetPath=exe;shortcut.WorkingDirectory=Path.GetDirectoryName(exe);shortcut.IconLocation=exe+",0";shortcut.Save();}
     string target=shortcut.TargetPath;return target;
   }finally{Marshal.FinalReleaseComObject(shortcut);Marshal.FinalReleaseComObject(shell);}
 }
 static void Remove(string dest){
   if(!Directory.Exists(dest))return;
   if((File.GetAttributes(dest)&FileAttributes.ReparsePoint)!=0)throw new IOException("Refusing to edit a linked directory.");
   foreach(string name in Names){
     string path=Path.Combine(dest,name);
     if(!File.Exists(path)||(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)continue;
     using(var src=Source(name))if(Hash(src)==HashFile(path))File.Delete(path);
   }
   if(Directory.GetFileSystemEntries(dest).Length==0)Directory.Delete(dest,false);
 }
 [STAThread] static int Main(string[] args){
   bool check=args.Length==1&&args[0]=="--self-test";
   try{
     if(check){
       string scratch=Path.Combine(Path.GetTempPath(),"mirt-setup-"+Guid.NewGuid().ToString("N"));
       Copy(scratch);
       string marker=Path.Combine(scratch,"keep.txt");File.WriteAllText(marker,"preserve");
       Remove(scratch);if(!File.Exists(marker)||File.Exists(Path.Combine(scratch,Names[0])))return 4;
       File.Delete(marker);Directory.Delete(scratch,false);return 0;
     }
     Application.EnableVisualStyles();
     string baseDir=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
     string start=Environment.GetFolderPath(Environment.SpecialFolder.Programs);
     if(!Path.IsPathRooted(baseDir)||!Path.IsPathRooted(start))throw new IOException("Windows account folders are unavailable.");
     string dest=Path.Combine(baseDir,"Programs",Title);
     string exe=Path.Combine(dest,Names[0]);
     string link=Path.Combine(start,Title+".lnk");
     if(Directory.Exists(dest)){
       if(MessageBox.Show("An installation already exists.\n\nRemove the matching Desktop files and shortcut? Projects, wallets and modified files will stay on disk.",Title+" / Remove",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return 0;
       Remove(dest);
       if(File.Exists(link)&&String.Equals(Shortcut(link,null),exe,StringComparison.OrdinalIgnoreCase))File.Delete(link);
       MessageBox.Show("Removal finished. Any additional or changed files were preserved.",Title);return 0;
     }
     if(MessageBox.Show("Install MIRT Desktop for this user?\n\n"+dest+"\n\nIncludes chat, project creation and file receipts. The C++ Core wallet is separate. No mining or login startup.\n\nRun Setup again to remove.",Title+" / Setup",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return 0;
     Copy(dest);
     string status="Open the application from\n"+exe;
     try{if(!File.Exists(link)){Shortcut(link,exe);status="Open MIRT Desktop 1.1 from your Start menu.";}}catch{}
     MessageBox.Show("Installation complete.\n\n"+status,Title);return 0;
   }catch(Exception e){if(!check)MessageBox.Show(e.Message,Title);return 1;}
 }
}
