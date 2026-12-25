using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.Core;
using System.Diagnostics;
using System.Collections.Generic;
using System.Globalization;


// Only the yarn receives input. The cat stays click-through.
sealed class YarnWindow : Form {
 public Point Center;
 public int Radius;
 public bool Held, Dragging;
 public Action Tap;
 Point anchor;
 public YarnWindow(){
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
  StartPosition=FormStartPosition.Manual;Bounds=new Rectangle(-500,-500,1,1);
  Cursor=Cursors.Hand;
 }
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x8080080;return p;}}
 public bool Hit(Point p){
  long dx=p.X-Center.X,dy=p.Y-Center.Y;
  return Visible&&dx*dx+dy*dy<=Radius*Radius;
 }
 protected override void WndProc(ref Message msg){
  if(msg.Msg==0x84&&!Capture&&!Hit(System.Windows.Forms.Cursor.Position)){
   msg.Result=new IntPtr(-1);return;
  }
  if(msg.Msg==0x21){msg.Result=new IntPtr(3);return;}
  base.WndProc(ref msg);
 }
 public void BeginGrab(Point at){
  if(!Hit(at))return;
  anchor=at;Held=true;Dragging=false;
 }
 public void Track(Point point){
  if(Held&&(Math.Abs(point.X-anchor.X)>5||Math.Abs(point.Y-anchor.Y)>5))Dragging=true;
 }
 public void ReleaseBall(){
  Held=Dragging=false;
  if(Capture)Capture=false;
 }
 protected override void OnMouseDown(MouseEventArgs e){
  base.OnMouseDown(e);
  if(e.Button!=MouseButtons.Left)return;
  BeginGrab(PointToScreen(e.Location));Capture=Held;
 }
 protected override void OnMouseUp(MouseEventArgs e){
  bool tap=Held&&!Dragging&&e.Button==MouseButtons.Left;
  if(e.Button==MouseButtons.Left)ReleaseBall();
  base.OnMouseUp(e);
  if(tap&&Tap!=null)Tap();
 }
 protected override void OnMouseCaptureChanged(EventArgs e){
  if(!Capture)Held=Dragging=false;
  base.OnMouseCaptureChanged(e);
 }
}

class Pet : Form {
 readonly YarnWindow yarn=new YarnWindow();
 bool showYarn=true, muted,settingsDirty,audioReady,audioSignal;
 int resetId,volumePercent=40,sounds=63;
 readonly string settingsFile=Environment.GetEnvironmentVariable("CATCURSOR_SETTINGS");
 readonly ToolStripMenuItem soundMenu=new ToolStripMenuItem("音效");
 readonly ToolStripMenuItem audioStatus=new ToolStripMenuItem("正在加载音效…"){Enabled=false};
 readonly ToolStripMenuItem showItem=new ToolStripMenuItem("显示毛线球"){CheckOnClick=true};
 readonly HashSet<string> soundEvents=new HashSet<string>();
 readonly TypingMonitor typing=new TypingMonitor();
 ActiveInputTracker inputTracker;
 ToolStripMenuItem[] typingMenuItems;
 int typingMode=2;
 double zoomNum=1.16;
 double avoidX=0,avoidY=0;
 int lastCatX,lastCatY;
 bool hasFramePos=false;
 long lastRegionRequestMs=-1000,lastAvoidTickMs=-1000;
 PixelRect activeObstacle;
 bool hasObstacle=false;
  bool typingFxVerified=false,typingSpecialVerified=false,typingKeyboardVerified=false;
 ContextMenuStrip menu;
 const int MenuHotkeyId=0x4A11;
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd,int id,uint modifiers,uint vk);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd,int id);
 bool hotkeyRegistered;
 ToolStripMenuItem hotkeyHint;
 static Icon LoadTrayIcon(){
  try{
   using(var stream=typeof(Pet).Assembly.GetManifestResourceStream("cat.ico")){
    if(stream!=null)return new Icon(stream,SystemInformation.SmallIconSize);
   }
  }catch(Exception){}
  try{var extracted=Icon.ExtractAssociatedIcon(Application.ExecutablePath);if(extracted!=null)return extracted;}catch(Exception){}
  return (Icon)SystemIcons.Application.Clone();
 }
 void RegisterMenuHotkey(){
  if(test)return;
  try{
   hotkeyRegistered=RegisterHotKey(Handle,MenuHotkeyId,0x0003,0x43);
   if(hotkeyHint!=null)hotkeyHint.Text=hotkeyRegistered?"快捷键：Ctrl+Alt+C 打开本菜单":"快捷键 Ctrl+Alt+C 被占用，请用托盘猫头";
  }catch(Exception){}
 }
 void ReadSettings(){
  try{
   if(!File.Exists(settingsFile))return;
   var lines=File.ReadAllLines(settingsFile);
   if(lines.Length<5||lines.Length>7||lines[0]!="[CatCursor]")return;
   int n;
   if(int.TryParse(lines[1],out n)&&n>=0&&n<=100)volumePercent=n;
   if(int.TryParse(lines[2],out n)&&n>=0&&n<=63)sounds=n;
   muted=lines[3]=="muted";showYarn=lines[4]!="hidden";
   if(lines.Length>=6)orange=lines[5]=="orange";
   if(lines.Length>=7){int tm;if(int.TryParse(lines[6],out tm)&&tm>=0&&tm<=2)typingMode=tm;}
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void SaveSettings(){
  if(!settingsDirty||string.IsNullOrEmpty(settingsFile))return;
  try{
   if(File.Exists(settingsFile)){
    using(var reader=File.OpenText(settingsFile))if(reader.ReadLine()!="[CatCursor]")throw new IOException();
   }
   File.WriteAllLines(settingsFile,new[]{"[CatCursor]",volumePercent.ToString(),sounds.ToString(),muted?"muted":"enabled",showYarn?"visible":"hidden",orange?"orange":"black",typingMode.ToString()});
   settingsDirty=false;
   }catch(Exception){if(!test)tray.ShowBalloonTip(3000,"Cat Cursor 原版小猫","无法写入 CatCursor.ini，本次修改只在当前会话生效。",ToolTipIcon.Info);}
 }
 void AddOptions(){
  yarn.Tap=delegate{Act("pawLeft");};
  showItem.Checked=showYarn;
  showItem.CheckedChanged+=delegate{
   showYarn=showItem.Checked;settingsDirty=true;
   if(!showYarn){yarn.ReleaseBall();yarn.Hide();}
  };
  menu.Items.Add(showItem);
   menu.Items.Add("重置毛线球位置",null,delegate{
   yarn.ReleaseBall();showItem.Checked=true;resetId++;yarn.Hide();
  });
  menu.Items.Add(soundMenu);
  soundMenu.DropDownItems.Add(audioStatus);
   var mute=new ToolStripMenuItem("全部静音"){Checked=muted,CheckOnClick=true};
  mute.CheckedChanged+=delegate{muted=mute.Checked;settingsDirty=true;if(web!=null)web.IsMuted=muted||paused||test;};
  soundMenu.DropDownItems.Add(mute);
   var label=new ToolStripMenuItem("音量："+volumePercent+"%"){Enabled=false};
  var slider=new TrackBar{Minimum=0,Maximum=100,Value=volumePercent,TickFrequency=10,Width=190,Height=34,AutoSize=false};
   slider.ValueChanged+=delegate{volumePercent=slider.Value;label.Text="音量："+volumePercent+"%";settingsDirty=true;};
  soundMenu.DropDownItems.Add(label);
  soundMenu.DropDownItems.Add(new ToolStripControlHost(slider));
  soundMenu.DropDownItems.Add(new ToolStripSeparator());
  int index=0;
   foreach(string name in new[]{"喵叫声","呼噜声","拍爪声","毛线球与拉伸","翻滚与摔倒","睡觉声"}){
   int flag=1<<index++;
   var item=new ToolStripMenuItem(name){Checked=(sounds&flag)!=0,CheckOnClick=true};
   item.CheckedChanged+=delegate{if(item.Checked)sounds|=flag;else sounds&=~flag;settingsDirty=true;};
   soundMenu.DropDownItems.Add(item);
  }
  soundMenu.DropDownItems.Add(new ToolStripSeparator());
   soundMenu.DropDownItems.Add("预览喵叫",null,delegate{Act("meow");});
  menu.Closed+=delegate{SaveSettings();};
 }
 void RefreshTypingMenu(){if(typingMenuItems==null)return;for(int i=0;i<typingMenuItems.Length;i++)typingMenuItems[i].Checked=typingMode==i;}
 void ResetTypingRuntime(){typing.Reset();typing.Mode=(TypingMode)typingMode;}
 void SetTypingMode(int mode){if(typingMode==mode)return;typingMode=Math.Max(0,Math.Min(2,mode));ResetTypingRuntime();settingsDirty=true;RefreshTypingMenu();}

 [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr mode);
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr wnd,IntPtr dst,ref Point pos,ref Size size,IntPtr src,ref Point origin,int key,ref int blend,int flags);
 [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
 [StructLayout(LayoutKind.Sequential)] struct Device{public ushort page,usage;public int flags;public IntPtr window;}
  [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterRawInputDevices(ref Device device,int count,int size);
 [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr h,uint command,byte[] buf,ref uint size,uint header);
 readonly byte[] mouse=new byte[64];
 Point pressPoint;
 bool desktopPressed,desktopDrag;
 void StartDesktopPress(Point at){
  desktopPressed=!yarn.Held&&!yarn.Hit(at);
  desktopDrag=false;
  pressPoint=at;
  if(desktopPressed)Act("pawLeft");
 }
 void TrackDesktopPress(Point at,bool leftDown){
  if(!leftDown||yarn.Held||paused||menu.Visible){
   desktopPressed=desktopDrag=false;
   return;
  }
  if(desktopPressed&&(Math.Abs(at.X-pressPoint.X)>5||Math.Abs(at.Y-pressPoint.Y)>5))desktopDrag=true;
 }
 bool TypingAllowedForAct(){
  if(paused||menu.Visible||actions.Count>0||wheel!=0||desktopPressed||yarn.Held)return false;
  string s=state;
  if(s=="pawLeft"||s=="pawRight"||s=="pawBoth"||s=="stretch"||s=="spinFall"||s=="loading"||s=="meow"||s=="wake")return false;
  return true;
 }
 void HandleRawMouse(){
  int f=BitConverter.ToUInt16(mouse,28);
  if((f&1)!=0)StartDesktopPress(Cursor.Position);
  if((f&2)!=0)desktopPressed=desktopDrag=false;
  if((f&4)!=0)Act("pawRight");
  if((f&16)!=0)Act("pawBoth");
  if((f&0xc00)!=0)wheel-=BitConverter.ToInt16(mouse,30);
 }
 void HandleRawKeyboard(){
  ushort flags=BitConverter.ToUInt16(mouse,26);
  ushort vkey=BitConverter.ToUInt16(mouse,30);
  if(vkey==0||vkey==0xFF)return;
  double now=watch.Elapsed.TotalSeconds;
  if((flags&1)!=0){typing.OnKeyUp(vkey,now);return;}
  double before=typing.LastKeyTime;
  TypingResult r=typing.OnKeyDown(vkey,now);
  if(r==null||typing.LastKeyTime==before)return;
  lastRegionRequestMs=-1000;
  if(inputTracker!=null)inputTracker.Request();
  if(r.Wake&&(state=="sleep"||state=="lieDown")&&!paused&&actions.Count==0){Act("wake");r.Action=null;}
  if(!string.IsNullOrEmpty(r.Action)&&TypingAllowedForAct())Act(r.Action);
 }
 [DllImport("user32.dll",SetLastError=true)]
 static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window,uint command);
 static bool IsAbove(IntPtr upper,IntPtr lower){
  // Other windows may sit between these two in the desktop's z-order.
  for(int n=0;n<128&&lower!=IntPtr.Zero;n++){
   lower=GetWindow(lower,3);
   if(lower==upper)return true;
  }
  return false;
 }
 bool? lastFront;
 void ArrangeBall(bool front){
  if(!yarn.Visible||paused){lastFront=null;return;}
  if(lastFront==front&&!yarn.Held)return;
  IntPtr upper=front?yarn.Handle:Handle,lower=front?Handle:yarn.Handle;
  if(!IsAbove(upper,lower)){
   SetWindowPos(lower,upper,0,0,0,0,0x0013);
   if(!IsAbove(upper,lower))SetWindowPos(upper,new IntPtr(-1),0,0,0,0,0x0013);
  }
  bool ordered=IsAbove(upper,lower);
  if(test&&lastFront!=front)Log("Yarn "+(front?"in front":"behind")+" order verified: "+ordered);
  lastFront=ordered?(bool?)front:null;
  if(test&&!ordered)failed=true;
 }
 protected override void WndProc(ref Message msg){
  if(msg.Msg==0x0312&&msg.WParam.ToInt32()==MenuHotkeyId&&menu!=null){
   if(!menu.Visible)menu.Show(Cursor.Position);
   return;
  }
  if(msg.Msg==0xff&&!paused&&!test&&menu!=null&&!menu.Visible){
   uint n=64;
   // RAWINPUTHEADER is 24 bytes on x64; RAWMOUSE is 48 bytes total, RAWKEYBOARD 40.
   uint got=GetRawInputData(msg.LParam,0x10000003,mouse,ref n,24);
   if(got==48&&BitConverter.ToInt32(mouse,0)==0)HandleRawMouse();
   else if(got==40&&BitConverter.ToInt32(mouse,0)==1)HandleRawKeyboard();
   }
  base.WndProc(ref msg);
 }
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x80800A0;return p;}}
 readonly NotifyIcon tray=new NotifyIcon();
 readonly Timer timer=new Timer{Interval=10};
 readonly Queue<string> actions=new Queue<string>();
 readonly Stopwatch watch=Stopwatch.StartNew();
 readonly bool test;
 readonly string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"BrowserData");
 CoreWebView2Controller host;
 CoreWebView2 web;
 bool ready,busy,paused,loading,orange;
 readonly HashSet<string> states=new HashSet<string>();
 bool failed;
 int wheel,frames;

 readonly Volume volume=new Volume();
 long poll,sent;
 string state="";
 ToolStripMenuItem status;
 string zoom="1.16";
 void Log(string message){if(test)File.AppendAllText("test.log",watch.ElapsedMilliseconds+" "+message+Environment.NewLine);}
 static void StartupLog(string message){
  try{
   string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CatCursorXiWin");
   Directory.CreateDirectory(dir);
   File.WriteAllText(Path.Combine(dir,"last-start.txt"),DateTime.Now.ToString("s")+" "+message+Environment.NewLine);
  }catch(Exception){}
 }
 void Act(string action){if(actions.Count<6)actions.Enqueue(action);}
 void UpdateAvoidance(double dt){
  if(test||paused||!hasFramePos){hasObstacle=false;avoidX=avoidY=0;return;}
  double nowSec=watch.Elapsed.TotalSeconds;
  long nowMs=watch.ElapsedMilliseconds;
  double step=Math.Max(.003,Math.Min(.05,dt));
  bool typingActive=typingMode>0&&typing.LastKeyTime>0&&(nowSec-typing.LastKeyTime)<=2.0;
  if(typingActive&&inputTracker!=null){
   if(lastRegionRequestMs<0||nowMs-lastRegionRequestMs>=220){inputTracker.Request();lastRegionRequestMs=nowMs;}
   PixelRect region;IntPtr foreground;long age;string source;
   if(inputTracker.TryGetFresh(out region,out foreground,out age,out source)){activeObstacle=region;hasObstacle=true;}
   else hasObstacle=false;
  }else hasObstacle=false;
  double tx=0,ty=0;
  if(typingActive&&hasObstacle){
   Rectangle work=Screen.FromPoint(new Point(lastCatX,lastCatY)).WorkingArea;
   double z=zoomNum;
   PixelRect padded=activeObstacle.Inflate(14);
   RegionAvoidance.ComputeTarget(lastCatX,lastCatY,
    -88.0*z,-136.0*z,88.0*z,54.0*z,padded,
    work.Left+32,work.Right-32,work.Top+52,work.Bottom-28,
    avoidX,avoidY,out tx,out ty);
  }
  double k=1.0-Math.Exp(-step/(hasObstacle&&typingActive?.11:.22));
  avoidX+=(tx-avoidX)*k;avoidY+=(ty-avoidY)*k;
  if(tx==0&&ty==0&&Math.Abs(avoidX)<.05&&Math.Abs(avoidY)<.05){avoidX=0;avoidY=0;}
 }
 Pet(bool check){
  test=check;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
  StartPosition=FormStartPosition.Manual;Bounds=new Rectangle(-500,-500,256,256);
  ReadSettings();
  typingMode=Math.Max(0,Math.Min(2,typingMode));
  typing.Mode=(TypingMode)typingMode;
  double.TryParse(zoom,NumberStyles.Float,CultureInfo.InvariantCulture,out zoomNum);
  if(!test)inputTracker=new ActiveInputTracker(watch);
  menu=new ContextMenuStrip{ShowCheckMargin=true,ShowImageMargin=false};
   status=new ToolStripMenuItem("启动中…"){Enabled=false};menu.Items.Add(status);
   hotkeyHint=new ToolStripMenuItem("快捷键 Ctrl+Alt+C 打开本菜单"){Enabled=false};menu.Items.Add(hotkeyHint);
   var coatMenu=new ToolStripMenuItem("毛色");
   var blackItem=new ToolStripMenuItem("黑猫");
   var orangeItem=new ToolStripMenuItem("黄猫（橘猫）");
   Action refreshCoat=delegate{blackItem.Checked=!orange;orangeItem.Checked=orange;};
   blackItem.Click+=delegate{orange=false;settingsDirty=true;refreshCoat();};
   orangeItem.Click+=delegate{orange=true;settingsDirty=true;refreshCoat();};
   refreshCoat();
   coatMenu.DropDownItems.Add(blackItem);coatMenu.DropDownItems.Add(orangeItem);
   menu.Items.Add(coatMenu);
   var sizes=new ToolStripMenuItem("大小");
   foreach(string pair in new[]{"小 75%|0.87","标准 100%|1.16","大 125%|1.45","特大 150%|1.74"}){
   string[] p=pair.Split('|');sizes.DropDownItems.Add(p[0],null,delegate{zoom=p[1];zoomNum=double.Parse(p[1],CultureInfo.InvariantCulture);});
  }
  menu.Items.Add(sizes);
   var moves=new ToolStripMenuItem("动画预览");
   foreach(string pair in new[]{"站立|idle","走路|walk","奔跑|run","坐下|sit","加载|loading","趴下|lieDown","睡觉|sleep","醒来|wake","左爪|pawLeft","右爪|pawRight","双爪|pawBoth","转晕摔倒|spinFall","呼噜转圈|purr360","伸懒腰|stretch","喵一声|meow","翻滚|roll"}){
   string[] p=pair.Split('|');moves.DropDownItems.Add(p[0],null,delegate{Act(p[1]);});
  }
  menu.Items.Add(moves);
   var typingMenu=new ToolStripMenuItem("打字互动");
   typingMenuItems=new ToolStripMenuItem[3];
   string[] typingNames={"关闭","轻量","活跃（完全体）"};
   for(int ti=0;ti<3;ti++){
    int modeValue=ti;
    var item=new ToolStripMenuItem(typingNames[ti]);
    item.Click+=delegate{SetTypingMode(modeValue);};
    typingMenuItems[ti]=item;
    typingMenu.DropDownItems.Add(item);
   }
   RefreshTypingMenu();
   menu.Items.Add(typingMenu);
  AddOptions();
   var load=new ToolStripMenuItem("显示加载动画"){CheckOnClick=true};
  load.CheckedChanged+=delegate{loading=load.Checked;};menu.Items.Add(load);
   var pause=new ToolStripMenuItem("隐藏并暂停"){CheckOnClick=true};
   pause.CheckedChanged+=delegate{desktopPressed=desktopDrag=false;yarn.ReleaseBall();paused=pause.Checked;Visible=!paused;ResetTypingRuntime();if(paused){avoidX=avoidY=0;hasObstacle=false;hasFramePos=false;}
   if(paused)yarn.Hide();
   if(web!=null){web.IsMuted=paused||muted||test;if(paused)web.PostWebMessageAsString("pause");}
   if(!paused)resetId++;};menu.Items.Add(pause);
   menu.Items.Add("重新加载",null,delegate{if(web!=null){yarn.ReleaseBall();yarn.Hide();ready=busy=false;ResetTypingRuntime();avoidX=avoidY=0;hasObstacle=false;hasFramePos=false;web.Reload();}});
   menu.Items.Add("原作者 Bitan Paul · Cat Cursor 原版",null,delegate{Process.Start("https://cat-cursor-xi.vercel.app/");});
   menu.Items.Add("原作者 X · @thebitanpaul_",null,delegate{Process.Start("https://x.com/thebitanpaul_");});
   menu.Items.Add("原作者 GitHub · thebitanpaul",null,delegate{Process.Start("https://github.com/thebitanpaul");});
   menu.Items.Add("WebView2 许可信息",null,delegate{
   MessageBox.Show(File.ReadAllText(Path.Combine(Application.StartupPath,"LICENSE.txt")),"WebView2 SDK");
   Process.Start("notepad.exe","\""+Path.Combine(Application.StartupPath,"NOTICE.txt")+"\"");
  });
   menu.Items.Add("退出",null,delegate{Close();});
   tray.ContextMenuStrip=menu;tray.Icon=LoadTrayIcon();tray.Text="Cat Cursor 原版小猫 · 右键或 Ctrl+Alt+C";tray.Visible=!test;
  timer.Tick+=Tick;
  Shown+=Start;
  menu.Opening+=delegate{ResetTypingRuntime();RefreshTypingMenu();};
  menu.Closed+=delegate{ResetTypingRuntime();};
  FormClosing+=delegate{if(hotkeyRegistered){UnregisterHotKey(Handle,MenuHotkeyId);hotkeyRegistered=false;}};
  FormClosed+=delegate{timer.Stop();SaveSettings();if(inputTracker!=null)inputTracker.Dispose();yarn.Dispose();tray.Dispose();if(host!=null)host.Close();};
 }
 async void Start(object sender,EventArgs args){
  try{
   var options=new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required");
   var env=await CoreWebView2Environment.CreateAsync(null,folder,options);
   if(IsDisposed)return;
   host=await env.CreateCoreWebView2ControllerAsync(Handle);
   host.IsVisible=false;host.Bounds=new Rectangle(0,0,320,320);
   web=host.CoreWebView2;web.IsMuted=muted||test||paused;
   web.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
   web.WebResourceRequested+=(s,e)=>{
    var uri=new Uri(e.Request.Uri);
    if(uri.Scheme=="http"||uri.Scheme=="https"){
     Log("Blocked external request: "+uri.Host);
     failed=true;
     e.Response=env.CreateWebResourceResponse(null,403,"Offline","");
    }
   };
   if(test){
    await web.CallDevToolsProtocolMethodAsync("Network.enable","{}");
    await web.CallDevToolsProtocolMethodAsync("Network.emulateNetworkConditions",
      "{\"offline\":true,\"latency\":0,\"downloadThroughput\":0,\"uploadThroughput\":0}");
    Log("WebView2 offline");
   }
   web.Settings.AreHostObjectsAllowed=false;
   web.NewWindowRequested+=(s,e)=>e.Handled=true;
   web.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
   web.NavigationStarting+=(s,e)=>{if(e.Uri!="about:blank"&&!e.Uri.StartsWith("data:text/html"))e.Cancel=true;};
   web.WebMessageReceived+=(s,e)=>Receive(e.TryGetWebMessageAsString());
   using(var reader=new StreamReader(typeof(Pet).Assembly.GetManifestResourceStream("view.html")))
    web.NavigateToString(reader.ReadToEnd());
   if(!test){
    var d=new Device{page=1,usage=2,flags=256,window=Handle};
    var kd=new Device{page=1,usage=6,flags=256,window=Handle};
    int deviceSize=Marshal.SizeOf(typeof(Device));
    bool mouseOk=RegisterRawInputDevices(ref d,1,deviceSize);int mouseErr=Marshal.GetLastWin32Error();
    bool keyOk=RegisterRawInputDevices(ref kd,1,deviceSize);int keyErr=Marshal.GetLastWin32Error();
    if(!mouseOk)MessageBox.Show("无法注册鼠标输入（Raw Input，错误 "+mouseErr+"）。","Cat Cursor 原版小猫",MessageBoxButtons.OK,MessageBoxIcon.Warning);
    if(!keyOk){
     typingMode=0;ResetTypingRuntime();RefreshTypingMenu();
     MessageBox.Show("无法注册键盘输入（Raw Input，错误 "+keyErr+"），打字互动已关闭。","Cat Cursor 原版小猫",MessageBoxButtons.OK,MessageBoxIcon.Warning);
    }
    StartupLog("mouseRaw="+mouseOk+" mouseErr="+mouseErr+" keyboardRaw="+keyOk+" keyboardErr="+keyErr+" typingMode="+typingMode);
   }
   RegisterMenuHotkey();
   timer.Start();
   if(!test)tray.ShowBalloonTip(5000,"Cat Cursor 原版小猫","小猫已启动。右键托盘猫头可换毛色、设置打字互动或退出；找不到图标时按 Ctrl+Alt+C 打开菜单。",ToolTipIcon.Info);
   }catch(Exception ex){Log(ex.ToString());if(!test)MessageBox.Show("请确认已安装 Microsoft Edge WebView2 Runtime。\n"+ex.Message,"Cat Cursor 原版小猫",MessageBoxButtons.OK,MessageBoxIcon.Error);Environment.ExitCode=1;Close();}
 }
 void Tick(object source,EventArgs args){
  if(paused||!ready||busy)return;
  long nowMs=watch.ElapsedMilliseconds;
  double tickDt=Math.Min(.05,Math.Max(.002,(nowMs-lastAvoidTickMs)/1000.0));
  lastAvoidTickMs=nowMs;
  typing.ExpireStale(watch.Elapsed.TotalSeconds);
  UpdateAvoidance(tickDt);
  Point m=Cursor.Position;
  Rectangle v=SystemInformation.VirtualScreen;
  int x=m.X-v.Left+500,y=m.Y-v.Top+500;
  if(!test){
   yarn.Track(m);
   TrackDesktopPress(m,(Control.MouseButtons&MouseButtons.Left)!=0);
  }
  if(watch.ElapsedMilliseconds>=poll){
   poll=watch.ElapsedMilliseconds+250;
   if(volume.Changed()&&!test)Act("meow");
  }
  if(test){
   x=800;y=800;
   if(frames>25)x+=Math.Min(450,(frames-25)*12);
   if(frames==84)Act("pawLeft");
   if(frames==114)Act("meow");
   if(frames==48){
    yarn.BeginGrab(new Point(yarn.Center.X+yarn.Radius+60,yarn.Center.Y));
    yarn.Track(yarn.Center);if(yarn.Dragging)failed=true;
    Log("Drag outside yarn: "+yarn.Dragging);
   }
   if(frames==151){
    yarn.BeginGrab(yarn.Center);yarn.Track(new Point(yarn.Center.X+20,yarn.Center.Y));
    if(!yarn.Dragging)failed=true;Log("Drag from yarn: "+yarn.Dragging);
   }
   if(frames==185)yarn.ReleaseBall();
   if(frames==200&&(!yarn.Visible||yarn.Dragging))failed=true;
   if(frames==205)wheel=360;
   if(frames==260)Act("pawRight");
   if(frames==300)Act("pawBoth");
   if(frames==350)Act("purr360");
   if(frames==510)Act("spinFall");
   loading=frames>=740&&frames<810;
   if(frames==815)Act("sit");
   if(frames==845)Act("lieDown");
   if(frames==880)Act("sleep");
   if(frames==930)Act("wake");
   if(frames>=1020&&frames<1070){
    Point start=new Point(yarn.Center.X+yarn.Radius+80,yarn.Center.Y);
    if(frames==1020)StartDesktopPress(start);
    int delta=Math.Max(0,frames-1024)*4;
    x+=delta;
    TrackDesktopPress(new Point(start.X+delta,start.Y),frames<1060);
   }
   if(frames==1070){
    foreach(string id in "idle walk run sit loading lieDown sleep wake pawLeft pawRight pawBoth spinFall purr360 stretch meow roll".Split(' ')){
     if(!states.Contains(id)){Log("missing "+id);failed=true;}
    }
    Log((orange?"orange":"black")+" states "+states.Count);
   }
   if(frames>=1250){
    if(!typingFxVerified){Log("missing Typing FX verified");failed=true;}
    if(!typingSpecialVerified){Log("missing Typing special verified");failed=true;}
    if(!typingKeyboardVerified){Log("missing Typing keyboard verified");failed=true;}
    Log((orange?"orange":"black")+" typing FX verified: "+(typingFxVerified&&typingSpecialVerified&&typingKeyboardVerified));
    if(!orange){
     orange=true;frames=0;states.Clear();state="";typingFxVerified=false;typingSpecialVerified=false;typingKeyboardVerified=false;
     web.Reload();ready=false;return;
    }
    if(!audioReady||!audioSignal||soundEvents.Count<7)failed=true;
    Log("Audio events: "+string.Join(", ",soundEvents));
    Log("done");Environment.ExitCode=failed?2:0;Close();return;
   }
  }
  string act=actions.Count>0?actions.Dequeue():"";
  int sendPulse=0,sendFlags=0,sendTypeMode=typingMode;
  if(test){
   sendTypeMode=2;
   if(frames>=1074&&frames<1110&&frames%3==0)sendPulse=1;
   if(frames==1112)sendFlags|=1;
   if(frames==1116)sendFlags|=2;
   if(frames==1120)sendFlags|=4;
   if(frames>=1122&&frames<1150&&frames%2==0)sendPulse=1;
   if(frames==1160||frames==1184||frames==1208||frames==1232)sendPulse=1;
  }else{
   sendPulse=typing.TakePulse();sendFlags=typing.TakeFlags();
   if(typingMode==0){sendPulse=0;sendFlags=0;}
  }
  busy=true;sent=watch.ElapsedMilliseconds;
  var area=Screen.FromPoint(yarn.Visible&&!yarn.Dragging?yarn.Center:m).WorkingArea;
  web.PostWebMessageAsString(string.Join("|",x,y,zoom,orange?"orange":"black",act,wheel,loading?1:0,
   yarn.Dragging?1:desktopDrag?2:0,showYarn?1:0,resetId,area.Left-v.Left+500,area.Top-v.Top+500,area.Width,area.Height,
   muted?0:volumePercent,sounds,yarn.Hit(m)||yarn.Held?1:0,test?1:0,sendPulse,sendFlags,sendTypeMode));
  wheel=0;
 }
 void Receive(string value){
  if(value.StartsWith("info|")){
   string message=value.Substring(5);Log(message);
   if(message.StartsWith("Original samples decoded")){
    audioReady=message=="Original samples decoded 14 / running";
    audioStatus.Text=audioReady?"原版音效 · 离线":"音效已暂停";
   }
    if(message.StartsWith("Sound unavailable"))audioStatus.Text="音效不可用";
   if(message.StartsWith("Sound "))soundEvents.Add(message.Substring(6));
   if(message=="Audio signal verified")audioSignal=true;
    if(message=="Typing FX verified")typingFxVerified=true;
    if(message=="Typing special verified")typingSpecialVerified=true;
    if(message=="Typing keyboard verified")typingKeyboardVerified=true;
   return;
  }
  busy=false;
  if(value=="ready"){ready=true;Log(value);return;}
   if(value.StartsWith("error|")){failed=true;Log(value);status.Text="动画错误";if(test){Environment.ExitCode=2;Close();}return;}
  var p=value.Split('|');if(p.Length!=7&&p.Length!=10)return;
  if(test){
   if(frames==168||frames==1040){
    bool ballDrag=frames==168;
    bool valid=p[5]==(ballDrag?"1":"2")&&p[0]=="stretch"&&(!ballDrag||p[4]=="0");
    Log((ballDrag?"Yarn":"Desktop")+" grip verified: "+valid);
    if(!valid)failed=true;
   }
   if((frames==1023||frames==1065)&&p[5]!="0")failed=true;
  }
  if(state!=p[0]){
   state=p[0];Log(state+" "+frames+" "+p[1]+" "+p[2]);
   if(test)states.Add(state);
    status.Text="Cat Cursor · 离线原版";
  }
  frames++;
  int x=int.Parse(p[1])-500+SystemInformation.VirtualScreen.Left;
  int y=int.Parse(p[2])-500+SystemInformation.VirtualScreen.Top;
  var area=Screen.FromPoint(new Point(x,y)).Bounds;
  x=Math.Max(area.Left+32,Math.Min(area.Right-32,x));
  y=Math.Max(area.Top+52,Math.Min(area.Bottom-28,y));
  lastCatX=x;lastCatY=y;hasFramePos=true;
  int drawX=x+(int)Math.Round(avoidX),drawY=y+(int)Math.Round(avoidY);
  using(var stream=new MemoryStream(Convert.FromBase64String(p[3])))
  using(var bitmap=new Bitmap(stream)){
   if(test && (frames%30==0||frames==169||frames==1041||(frames>=1098&&frames<=1146&&frames%4==0)||(frames>=1156&&frames<=1240&&frames%3==0)))bitmap.Save((orange?"orange":"black")+"-frame"+frames+".png",System.Drawing.Imaging.ImageFormat.Png);
   Draw(Handle,bitmap,new Point(drawX-bitmap.Width/2,drawY-bitmap.Height*5/8));
  }
  if(p.Length==10&&showYarn&&!paused){
   var v=SystemInformation.VirtualScreen;
   yarn.Center=new Point(int.Parse(p[6])-500+v.Left+(int)Math.Round(avoidX),int.Parse(p[7])-500+v.Top+(int)Math.Round(avoidY));
   yarn.Radius=int.Parse(p[8]);
   using(var stream=new MemoryStream(Convert.FromBase64String(p[9])))
   using(var ball=new Bitmap(stream)){
    if(test&&frames==1)ball.Save("yarn.png",System.Drawing.Imaging.ImageFormat.Png);
    if(!yarn.Visible){yarn.Show();lastFront=null;}
    Draw(yarn.Handle,ball,new Point(yarn.Center.X-ball.Width/2,yarn.Center.Y-ball.Height/2));
   }
  }
  ArrangeBall(p[4]=="1");
  if(watch.ElapsedMilliseconds-sent>=16)BeginInvoke(new Action(delegate{Tick(null,EventArgs.Empty);}));
 }
 void Draw(IntPtr target,Bitmap bitmap,Point pos){
  var zero=IntPtr.Zero;var dc=CreateCompatibleDC(zero);
  var img=bitmap.GetHbitmap(Color.FromArgb(0));var prev=SelectObject(dc,img);
  var origin=Point.Empty;var size=bitmap.Size;int blend=0x01ff0000;
  if(!UpdateLayeredWindow(target,zero,ref pos,ref size,dc,ref origin,0,ref blend,2))Log("Draw failed "+Marshal.GetLastWin32Error());
  SelectObject(dc,prev);DeleteObject(img);DeleteDC(dc);
 }
 [STAThread] static void Main(string[] args){
  try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{SetProcessDPIAware();}
  Application.EnableVisualStyles();
  bool test=Array.IndexOf(args,"--test")>=0;
  using(var mutex=new System.Threading.Mutex(false,"Local\\CatCursorXiWin"+test)){
   try{
    if(!mutex.WaitOne(0)){if(!test)MessageBox.Show("小猫已经在运行了。\n要切换版本，请先右键任务栏通知区域的猫头，选择“退出”后再启动。","Cat Cursor 原版小猫",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
   }catch(System.Threading.AbandonedMutexException){}
   Application.Run(new Pet(test));
  }
 }
}
