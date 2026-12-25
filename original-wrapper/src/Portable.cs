using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

// Single-file launcher. In normal use it keeps a stable per-user runtime folder
// so the inner executable path (and therefore the Windows tray-icon identity and
// WebView2 profile) stays the same across launches. Test runs use a disposable
// folder and clean it up afterwards.
static class Portable {
 static string TryRoot(string path){
  if(string.IsNullOrEmpty(path))return null;
  try{
   Directory.CreateDirectory(path);
   string probe=Path.Combine(path,"probe-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(probe);
   Directory.Delete(probe,true);
   return path;
  }
  catch(Exception){return null;}
 }

 [STAThread]
 static int Main(string[] args){
  string dir=null;
  bool test=Array.IndexOf(args,"--test")>=0;
  bool keepDir=false;
  Mutex launcher=null;
  bool ownsLauncher=false;
  try{
   // Explicit override first, then LocalAppData, TEMP, and finally a folder
   // beside this EXE. This keeps the app usable even when TEMP is restricted.
   string root=TryRoot(Environment.GetEnvironmentVariable("CATCURSOR_RUNDIR"));
   if(root==null)root=TryRoot(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CatCursorXiWin","run"));
   if(root==null)root=TryRoot(Path.Combine(Path.GetTempPath(),"CatCursorXiWin","run"));
   if(root==null)root=TryRoot(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"CatCursorRun"));
   if(root==null)throw new IOException("找不到可写的运行目录。请把环境变量 CATCURSOR_RUNDIR 指向一个可写文件夹后重试。");

   if(!test){
    launcher=new Mutex(false,"Local\\CatCursorXiLauncher");
    try{ownsLauncher=launcher.WaitOne(0);}
    catch(AbandonedMutexException){ownsLauncher=true;}
    if(!ownsLauncher){
     MessageBox.Show("小猫已经在运行了。\n右键任务栏通知区域的猫头可以操作；如果找不到猫头，按 Ctrl+Alt+C 打开菜单。","Cat Cursor 原版小猫",MessageBoxButtons.OK,MessageBoxIcon.Information);
     return 0;
    }
    dir=Path.Combine(root,"current");
    keepDir=true;
   }else{
    dir=Path.Combine(root,"test-"+Guid.NewGuid().ToString("N"));
   }
   Directory.CreateDirectory(dir);
   foreach(string item in new[]{"CatCursor.exe","Microsoft.Web.WebView2.Core.dll","WebView2Loader.dll","LICENSE.txt","NOTICE.txt"}){
    using(var data=typeof(Portable).Assembly.GetManifestResourceStream(item))
    using(var dest=File.Open(Path.Combine(dir,item),FileMode.Create,FileAccess.Write,FileShare.None))
     data.CopyTo(dest);
   }
   var info=new ProcessStartInfo(Path.Combine(dir,"CatCursor.exe"),test?"--test":"");
   info.UseShellExecute=false;
   info.WorkingDirectory=test?Environment.CurrentDirectory:dir;
   info.EnvironmentVariables["CATCURSOR_SETTINGS"]=Path.Combine(test?dir:AppDomain.CurrentDomain.BaseDirectory,"CatCursor.ini");
   info.EnvironmentVariables["CATCURSOR_RUNDIR"]=root;
   // Optional unpacked Microsoft Fixed Version Runtime for PCs without Evergreen.
   string runtime=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"WebView2");
   if(File.Exists(Path.Combine(runtime,"msedgewebview2.exe")))
    info.EnvironmentVariables["WEBVIEW2_BROWSER_EXECUTABLE_FOLDER"]=runtime;
   using(var child=Process.Start(info)){
    child.WaitForExit();
    return child.ExitCode;
   }
  }catch(Exception e){
   try{
    string logs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CatCursorXiWin");
    Directory.CreateDirectory(logs);
    File.AppendAllText(Path.Combine(logs,"portable-error.log"),DateTime.Now.ToString("s")+" "+e.ToString()+Environment.NewLine);
   }catch(Exception){}
   if(!test)MessageBox.Show(e.Message,"Cat Cursor 原版小猫",MessageBoxButtons.OK,MessageBoxIcon.Error);
   return 1;
  }finally{
   if(launcher!=null){
    if(ownsLauncher){try{launcher.ReleaseMutex();}catch(Exception){}}
    launcher.Dispose();
   }
   if(dir!=null&&!keepDir){
    // The browser may keep its profile open briefly after the window closes.
    for(int i=0;i<50 && Directory.Exists(dir);i++){
     try{Directory.Delete(dir,true);break;}
     catch(IOException){}
     catch(UnauthorizedAccessException){}
     Thread.Sleep(150);
    }
   }
  }
 }
}
