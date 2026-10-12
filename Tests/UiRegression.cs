using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows.Forms;
using Zenbeau_Injector;
[assembly:TargetFramework(".NETFramework,Version=v4.8")]
class RegressionForm : Form1 { public void BeginMove(){OnResizeBegin(EventArgs.Empty);} public void EndMove(){OnResizeEnd(EventArgs.Empty);} public void RecreateNativeHandle(){RecreateHandle();} }
class Regression {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr LoadLibrary(string path);
 [DllImport("kernel32.dll")]static extern bool FreeLibrary(IntPtr module);
 [DllImport("user32.dll")]static extern IntPtr SetThreadDpiAwarenessContext(IntPtr value);
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr a,int x,int y,int w,int ht,uint flags);
 [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr h);
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Rect rect);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [StructLayout(LayoutKind.Sequential)]struct Rect{public int Left,Top,Right,Bottom;}
 [StructLayout(LayoutKind.Sequential)]struct ComboInfo{public int Size;public Rect Item,Button;public uint State;public IntPtr Combo,Edit,List;}
 [DllImport("user32.dll")]static extern bool GetComboBoxInfo(IntPtr h,ref ComboInfo info);
 [DllImport("user32.dll",EntryPoint="SendMessageW")]static extern IntPtr GetItemRect(IntPtr h,int msg,IntPtr index,ref Rect rect);
 static BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Field(Form1 f,string n){return typeof(Form1).GetField(n,F).GetValue(f);}
 static Control C(Form1 f,string n){return (Control)Field(f,n);}
 static object Call(Form1 f,string n,params object[] args){return typeof(Form1).GetMethod(n,F).Invoke(f,args);}
 static void Assert(bool ok,string message){if(!ok)throw new Exception(message);}
 static void Pump(){Application.DoEvents();Application.DoEvents();}
 static void Zoom(Form1 f,float value){Call(f,"SetUiZoom",value);Pump();}
 static string[] Items(ComboBox c){return c.Items.Cast<object>().Select(x=>x.ToString()).ToArray();}
 static ComboInfo NativeCombo(ComboBox c){var info=new ComboInfo{Size=Marshal.SizeOf(typeof(ComboInfo))};Assert(GetComboBoxInfo(c.Handle,ref info),"Missing native dropdown");return info;}
 static void Wheel(IntPtr target,int delta){Assert(PostMessage(target,0x020A,new IntPtr(delta<<16),IntPtr.Zero),"Cannot post wheel input");Pump();}
 static IntPtr RowPoint(IntPtr list,int index){var rect=new Rect();Assert(GetItemRect(list,0x0198,new IntPtr(index),ref rect).ToInt64()!=-1,"Missing list row rectangle");return new IntPtr(((rect.Top+(rect.Bottom-rect.Top)/2)<<16)|10);}
 static void CheckProcessWheel(Form1 f){
  var combo=(ComboBox)C(f,"cmbProcesses");
  foreach(string heading in new[]{"", "Foreground Processes:", "Background Processes:",new string('-',50)}){
   typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);combo.DroppedDown=false;combo.SelectedIndex=-1;combo.Text="";typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);
   combo.DroppedDown=true;Pump();
   if(heading.Length>0){typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);combo.SelectedItem=heading;typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);Call(f,"cmbProcesses_SelectionChangeCommitted",combo,EventArgs.Empty);Pump();}
   Assert(combo.Text=="" && !C(f,"selectedProcessPicture").Visible,"Heading did not clear process selection: heading="+heading+", text="+combo.Text+", highlighted="+combo.SelectedItem);int emptyIndex=combo.SelectedIndex;
   // The sandbox may expose very few real processes; guarantee an overflowing list.
   typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);for(int i=0;i<100;i++)combo.Items.Add("WheelRegression"+i+" ("+(400000+i)+")");typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);
   int commits=0;EventHandler committed=(s,e)=>commits++;combo.SelectionChangeCommitted+=committed;
   var info=NativeCombo(combo);SendMessage(combo.Handle,0x015C,IntPtr.Zero,IntPtr.Zero);
   // Native dropdown loops can dispatch wheel messages without the Forms message filter.
   int hoverHeight=SendMessage(info.List,0x01A1,IntPtr.Zero,IntPtr.Zero).ToInt32();
   SendMessage(combo.Handle,0x015C,new IntPtr(combo.Items.Count-1),IntPtr.Zero);
   SendMessage(info.List,0x0200,IntPtr.Zero,new IntPtr(((hoverHeight/2)<<16)|10));
   SendMessage(info.Combo,0x020A,new IntPtr(-120<<16),IntPtr.Zero);Pump();
   Assert(combo.DroppedDown && combo.Text=="" && commits==0,"Direct native wheel committed hovered process: index="+combo.SelectedIndex+", text="+combo.Text+", commits="+commits);
   typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);combo.SelectedIndex=emptyIndex;typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);
   SendMessage(combo.Handle,0x015C,IntPtr.Zero,IntPtr.Zero);
   foreach(IntPtr target in new[]{info.Combo,info.Edit,info.List}){
    for(int i=0;i<3;i++)Wheel(target,-120);
    Assert(combo.DroppedDown,"Wheel closed process dropdown");Assert(combo.SelectedIndex==emptyIndex && combo.Text=="","Wheel selected a process from "+heading);Assert(commits==0,"Wheel committed a process");
   }
   int top=SendMessage(combo.Handle,0x015B,IntPtr.Zero,IntPtr.Zero).ToInt32();Assert(top>0,"Wheel did not scroll the process list: items="+combo.Items.Count+", lines="+SystemInformation.MouseWheelScrollLines+", remainder="+Field(f,"processWheelDelta"));Wheel(info.List,120);Assert(SendMessage(combo.Handle,0x015B,IntPtr.Zero,IntPtr.Zero).ToInt32()<top,"Wheel-up did not scroll back");
   Wheel(info.List,-60);Assert(combo.SelectedIndex==emptyIndex,"Partial wheel selected process");Wheel(info.List,-60);Assert(combo.SelectedIndex==emptyIndex,"Accumulated wheel selected process");
   combo.SelectionChangeCommitted-=committed;combo.DroppedDown=false;
  }
  // A native click after scrolling still commits the visible process row.
  typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);combo.DroppedDown=true;typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);Pump();
  var clickInfo=NativeCombo(combo);SendMessage(combo.Handle,0x015C,new IntPtr(combo.Items.Count-1),IntPtr.Zero);int clickIndex=SendMessage(combo.Handle,0x015B,IntPtr.Zero,IntPtr.Zero).ToInt32();string clicked=combo.Items[clickIndex].ToString();
  IntPtr point=RowPoint(clickInfo.List,clickIndex);PostMessage(clickInfo.List,0x0201,new IntPtr(1),point);PostMessage(clickInfo.List,0x0202,IntPtr.Zero,point);Pump();Assert(combo.SelectedItem!=null && combo.SelectedItem.ToString()==clicked && !combo.DroppedDown,"Click after wheel did not commit visible process");
  // Scrolling also preserves an existing process, including when the list is closed.
  string entry=combo.Items.Cast<object>().Select(x=>x.ToString()).First(x=>(bool)typeof(Form1).GetMethod("IsProcessEntry",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{x}));
  typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);combo.SelectedItem=entry;typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);
  combo.DroppedDown=true;Pump();Wheel(NativeCombo(combo).List,-120);Assert(combo.SelectedItem.ToString()==entry && combo.DroppedDown,"Wheel changed existing process");combo.DroppedDown=false;Wheel(combo.Handle,-120);Assert(combo.SelectedItem.ToString()==entry,"Closed dropdown wheel changed process");
  // Keyboard selection still works after wheel scrolling.
  typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);combo.SelectedIndex=-1;combo.Text="";typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);
  Call(f,"cmbProcesses_KeyDown",combo,new KeyEventArgs(Keys.Down));Assert(combo.SelectedIndex>=0,"Keyboard navigation broken");combo.DroppedDown=false;
 }
 static void CheckClearedProcess(Form1 f){
  var combo=(ComboBox)C(f,"cmbProcesses");f.Activate();combo.Focus();
  typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);combo.SelectedItem=combo.Items.Cast<object>().First(x=>x.ToString().Contains(" ("));combo.DroppedDown=false;typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);
  var info=NativeCombo(combo);SendMessage(info.Edit,0x00B1,IntPtr.Zero,new IntPtr(-1));SendMessage(info.Edit,0x0102,new IntPtr(8),IntPtr.Zero);Pump();Assert(combo.Text=="","Native backspace did not clear field");combo.DroppedDown=true;Pump();
  typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);for(int i=0;i<100;i++)combo.Items.Add("ClearRegression"+i+" ("+(400000+i)+")");typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);
  info=NativeCombo(combo);int height=SendMessage(info.List,0x01A1,IntPtr.Zero,IntPtr.Zero).ToInt32();int commits=0;EventHandler committed=(s,e)=>commits++;combo.SelectionChangeCommitted+=committed;
  // Hovering changes native SelectedItem without accepting it into the edit field.
  // Reproduce the three-second timer while a real, running process is highlighted.
  string runningEntry=Process.GetCurrentProcess().ProcessName+" ("+Process.GetCurrentProcess().Id+")";
  if(!combo.Items.Contains(runningEntry))combo.Items.Add(runningEntry);
  int runningIndex=combo.Items.IndexOf(runningEntry);SendMessage(combo.Handle,0x015C,new IntPtr(runningIndex),IntPtr.Zero);int topIndex=SendMessage(combo.Handle,0x015B,IntPtr.Zero,IntPtr.Zero).ToInt32();
  SendMessage(info.List,0x0200,IntPtr.Zero,RowPoint(info.List,runningIndex));
  Assert(combo.SelectedItem!=null && combo.SelectedItem.ToString()==runningEntry && combo.Text=="","Failed to reproduce uncommitted hover");
  Call(f,"runtimeStatusTimer_Tick",null,EventArgs.Empty);Pump();
  Assert(combo.Text=="" && combo.DroppedDown,"Status timer accepted hovered process without a click");
  object oldFavorite=Field(f,"favoriteProcessName"),oldWatch=Field(f,"watchFavoriteProcess");
  typeof(Form1).GetField("favoriteProcessName",F).SetValue(f,Process.GetCurrentProcess().ProcessName);typeof(Form1).GetField("watchFavoriteProcess",F).SetValue(f,true);
  Call(f,"processWatchTimer_Tick",null,EventArgs.Empty);Assert(combo.Text=="" && combo.DroppedDown,"Favorite timer interrupted dropdown browsing");
  typeof(Form1).GetField("favoriteProcessName",F).SetValue(f,oldFavorite);typeof(Form1).GetField("watchFavoriteProcess",F).SetValue(f,oldWatch);
  foreach(IntPtr target in new[]{info.List,info.Edit,info.Combo}){
   SendMessage(combo.Handle,0x015C,new IntPtr(combo.Items.Count-1),IntPtr.Zero);SendMessage(info.List,0x0200,IntPtr.Zero,new IntPtr(((height/2)<<16)|10));
   SendMessage(target,0x020A,new IntPtr(-120<<16),IntPtr.Zero);Pump();
   Assert(combo.DroppedDown && combo.Text=="" && commits==0,"Cleared field + hovered native wheel selected process: text="+combo.Text+", open="+combo.DroppedDown+", commits="+commits);
  }
  combo.SelectionChangeCommitted-=committed;combo.DroppedDown=false;
 }
 static void CheckArchitecture(Form1 f,int x86Pid,int x64Pid){
  var combo=(ComboBox)C(f,"cmbProcesses");int matching=Environment.Is64BitProcess?x64Pid:x86Pid,excluded=Environment.Is64BitProcess?x86Pid:x64Pid;
  Func<int,int> count=pid=>combo.Items.Cast<object>().Count(x=>x.ToString().EndsWith(" ("+pid+")",StringComparison.Ordinal));
  Assert(count(matching)>0,"Matching architecture probe missing");Assert(count(excluded)==0,"Wrong architecture probe listed");
  MethodInfo query=typeof(Form1).GetMethod("IsMatchingProcessArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
  Assert((bool)query.Invoke(null,new object[]{matching}),"Matching process architecture rejected");Assert(!(bool)query.Invoke(null,new object[]{excluded}),"Opposite process architecture accepted");Assert(!(bool)query.Invoke(null,new object[]{0}),"Unknown architecture accepted");
  Call(f,"FilterProcessList",".architecture-probe");Pump();Assert(count(matching)>0 && count(excluded)==0,"Search bypassed architecture filtering");combo.DroppedDown=false;
  object favorite=Field(f,"favoriteProcessName"),watch=Field(f,"watchFavoriteProcess");
  try{
   using(Process p=Process.GetProcessById(matching))typeof(Form1).GetField("favoriteProcessName",F).SetValue(f,p.ProcessName);
   Call(f,"PopulateProcessList");Assert(count(matching)==2 && count(excluded)==0,"Favorite section bypassed architecture filtering");
   string excludedName;using(Process p=Process.GetProcessById(excluded))excludedName=p.ProcessName;
   typeof(Form1).GetField("favoriteProcessName",F).SetValue(f,excludedName);Call(f,"PopulateProcessList");Assert(count(excluded)==0,"Incompatible favorite listed");
   Assert(!(bool)Call(f,"TrySelectRestartedProcess",excludedName),"Restart selected wrong architecture");Assert(!(bool)Call(f,"UpdateUnselectedProcessStatus",excludedName),"Incompatible favorite reported compatible");
   typeof(Form1).GetField("watchFavoriteProcess",F).SetValue(f,true);string text=combo.Text;Call(f,"processWatchTimer_Tick",null,EventArgs.Empty);Assert(combo.Text==text,"Watcher selected incompatible favorite");
  }finally{typeof(Form1).GetField("favoriteProcessName",F).SetValue(f,favorite);typeof(Form1).GetField("watchFavoriteProcess",F).SetValue(f,watch);Call(f,"PopulateProcessList");}
 }
 static void CheckProcessIcons(Form1 f){
  var combo=(ComboBox)C(f,"cmbProcesses");string entry=Process.GetCurrentProcess().ProcessName+" ("+Process.GetCurrentProcess().Id+")";
  var windows=(Dictionary<string,IntPtr>)Field(f,"foregroundProcessWindows");var icons=(Dictionary<string,Icon>)Field(f,"foregroundProcessIcons");
  Assert(windows.ContainsKey(entry),"Visible test process not classified foreground");var timeout=Stopwatch.StartNew();
  while(!icons.ContainsKey(entry) && timeout.ElapsedMilliseconds<3000){System.Threading.Thread.Sleep(10);Pump();}
  Assert(icons.ContainsKey(entry) && icons[entry]!=null,"Foreground icon did not load");Assert(icons[entry].Width>=64,"Executable icon not extracted at high resolution");
  Assert(icons.Keys.All(windows.ContainsKey),"Background process received icon cache entry");
  int index=combo.Items.IndexOf(entry),height=(int)Call(f,"ProcessItemHeight",index),size=(int)Field(f,"processIconSize"),padding=(int)Field(f,"processRowPadding");
  using(var bitmap=new Bitmap(500,height))using(var graphics=Graphics.FromImage(bitmap)){
   graphics.Clear(Color.White);Call(f,"DrawProcessItem",combo,new DrawItemEventArgs(graphics,combo.Font,new Rectangle(0,0,500,height),index,DrawItemState.None,Color.Black,Color.White));
   int colored=0;for(int y=(height-size)/2;y<(height+size)/2;y++)for(int x=padding;x<padding+size;x++){Color p=bitmap.GetPixel(x,y);if(Math.Max(p.R,Math.Max(p.G,p.B))-Math.Min(p.R,Math.Min(p.G,p.B))>20)colored++;}
   Assert(colored>5,"Foreground icon was not painted beside text");
  }
  var retained=icons[entry];Call(f,"PopulateProcessList");Pump();Assert(ReferenceEquals(retained,icons[entry]),"Unchanged process icon was reloaded");
 }
 static void Validate(Form1 f){
  Panel viewport=(Panel)C(f,"layoutViewport"),content=(Panel)C(f,"responsiveLayout");
  Assert(content.Width<=viewport.ClientSize.Width+1,"Horizontal overflow");
  foreach(Control c in content.Controls){if(!c.Visible)continue;Assert(c.Left>=0 && c.Right<=content.Width+1,"Clipped width: "+c.Name);Assert(c.Top>=0 && c.Bottom<=content.Height+1,"Clipped height: "+c.Name);}
  foreach(string name in new[]{"lblWatchStatus","lblProcessStatus","lblDllStatus","processPreview"}){Control c=C(f,name);if(!c.Visible)continue;int h=(int)c.GetType().GetMethod("WrappedHeight",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{c.Text,c.Font,c.Width-2});Assert(c.Height>=h,"Clipped wrapped text: "+name);}
  float baseline=12f,initial=(int)Field(f,"initialLayoutDpi"),zoom=(float)Field(f,"uiZoom");
  float expected=baseline*GetDpiForWindow(f.Handle)/initial*zoom;
  Assert(Math.Abs(C(f,"txtFilePath").Font.SizeInPoints-expected)<0.02,"DPI/zoom font drift");
  Assert(Math.Abs(C(f,"zoomIndicator").Font.SizeInPoints-expected)<0.02,"Footer font mismatch");
  Assert((GetWindowLong(f.Handle,-16)&0x10000000)!=0,"Top-level window hidden during DPI change");
  Assert((GetWindowLong(f.Handle,-16)&0x40000)!=0,"Resize border missing");
  Assert((GetWindowLong(f.Handle,-16)&0x10000)==0,"Snap/maximize style enabled");
  var combo=(ComboBox)C(f,"cmbProcesses");Assert(combo.DrawMode==DrawMode.OwnerDrawVariable,"Icon row drawing disabled");
  Rect native;Assert(GetWindowRect(combo.Handle,out native),"Missing process field bounds");
  Rectangle expectedBounds=combo.RectangleToScreen(combo.ClientRectangle);
  var comboInfo=NativeCombo(combo);Rect edit=new Rect();
  Assert(IsWindowVisible(comboInfo.Edit) && GetWindowRect(comboInfo.Edit,out edit),"Process edit field is hidden");
  Assert(edit.Left>=native.Left && edit.Right<=native.Right && edit.Top>=native.Top && edit.Bottom<=native.Bottom,"Process edit field displaced outside its dropdown");
  Assert(IsWindowVisible(combo.Handle),"Native process field is hidden: managed="+combo.Bounds+", native="+native.Left+","+native.Top+","+native.Right+","+native.Bottom+", styles combo="+GetWindowLong(combo.Handle,-16).ToString("X")+", content="+GetWindowLong(content.Handle,-16).ToString("X")+", viewport="+GetWindowLong(viewport.Handle,-16).ToString("X")+", suspended="+Field(f,"dpiLayoutSuspended")+","+Field(f,"dpiRedrawSuspended"));
  Assert(Math.Abs(native.Left-expectedBounds.Left)<4 && Math.Abs(native.Top-expectedBounds.Top)<4 && Math.Abs(native.Bottom-expectedBounds.Bottom)<4,"Native process field displaced: managed="+expectedBounds+", native="+native.Left+","+native.Top+","+native.Right+","+native.Bottom);
  int iconSize=(int)Field(f,"processIconSize");Assert(iconSize==(int)Math.Round(24*GetDpiForWindow(f.Handle)/96f*zoom),"Icon DPI/zoom mismatch");
  Control picture=C(f,"selectedProcessPicture");
  if(picture.Visible){Assert(picture.Width==iconSize && picture.Height==iconSize,"Selected icon DPI/zoom mismatch");Assert(picture.Right<=combo.Left,"Selected icon overlaps process text");}
  var foreground=(Dictionary<string,IntPtr>)Field(f,"foregroundProcessWindows");
  foreach(string entry in foreground.Keys.Take(1).Concat(((List<string>)Field(f,"backgroundProcessEntries")).Take(1))){int index=combo.Items.IndexOf(entry);if(index<0)continue;int actual=SendMessage(combo.Handle,0x0154,new IntPtr(index),IntPtr.Zero).ToInt32();int required=Math.Max(combo.Font.Height,foreground.ContainsKey(entry)?iconSize:0)+2*(int)Field(f,"processRowPadding");Assert(actual==required,"Incorrect foreground/background row height");}
 }
 static void CheckSelectedProcessIcon(Form1 f,int matchingPid){
  var combo=(ComboBox)C(f,"cmbProcesses");Control picture=C(f,"selectedProcessPicture");
  Action<string> select=entry=>{typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);combo.SelectedIndex=-1;combo.Text=entry;typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);Call(f,"UpdateRuntimeStatus");Pump();};
  string self=Process.GetCurrentProcess().ProcessName+" ("+Process.GetCurrentProcess().Id+")";
  select(self);Assert(picture.Visible && Field(f,"selectedProcessIcon")!=null,"Running selected foreground process has no icon");Validate(f);
  using(var bitmap=new Bitmap(picture.Width,picture.Height)){picture.DrawToBitmap(bitmap,picture.ClientRectangle);int colored=0;for(int y=0;y<bitmap.Height;y++)for(int x=0;x<bitmap.Width;x++){Color p=bitmap.GetPixel(x,y);if(Math.Max(p.R,Math.Max(p.G,p.B))-Math.Min(p.R,Math.Min(p.G,p.B))>20)colored++;}Assert(colored>5,"Selected foreground icon was not painted");}
  combo.SelectedIndex=-1;combo.Text="";Pump();Assert(!picture.Visible,"Clearing process left its icon visible");
  select("MissingIconRegression (2147483647)");Assert(!picture.Visible && Field(f,"selectedProcessIconEntry")==null,"Missing process retained selected icon");
  string background;using(Process probe=Process.GetProcessById(matchingPid))background=probe.ProcessName+" ("+probe.Id+")";
  Assert(!((Dictionary<string,IntPtr>)Field(f,"foregroundProcessWindows")).ContainsKey(background),"Probe must be a background process");
  select(background);Assert(picture.Visible,"Running selected background process has no icon");Validate(f);
  select("MissingIconRegression (2147483647)");Assert(!picture.Visible,"Missing process did not clear previous background icon");
  select("");
 }
 static void CheckInjectHotkey(RegressionForm f){
  Assert((bool)Field(f,"injectHotkeyRegistered"),"Alt+Insert global registration failed: Windows error "+Field(f,"injectHotkeyError"));
  var button=(Button)C(f,"btnInject");var combo=(ComboBox)C(f,"cmbProcesses");
  var original=(EventHandler)Delegate.CreateDelegate(typeof(EventHandler),f,typeof(Form1).GetMethod("btnInject_Click",F));
  string originalPath=(string)Field(f,"dllPath"),accepted=Process.GetCurrentProcess().ProcessName+" ("+Process.GetCurrentProcess().Id+")";
  int clicks=0;string usedProcess=null,usedPath=null;const int id=0x5A49;
  EventHandler observed=(s,e)=>{clicks++;usedProcess=combo.Text;usedPath=(string)Field(f,"dllPath");SendMessage(f.Handle,0x0312,new IntPtr(id),new IntPtr(((int)Keys.Insert<<16)|1));};
  button.Click-=original;button.Click+=observed;
  ((Timer)Field(f,"runtimeStatusTimer")).Stop();((Timer)Field(f,"processWatchTimer")).Stop();
  ((Timer)Field(f,"injectHotkeyTimer")).Stop();Call(f,"UpdateInjectHotkeyState",false);
  try{
   typeof(Form1).GetField("dllPath",F).SetValue(f,@"C:\HotkeyRegression\selected.dll");
   typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);combo.SelectedItem=accepted;combo.Text=accepted;typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);
   using(var other=new Form{Text="Hotkey regression focus",Size=new Size(120,80),ShowInTaskbar=false}){
    other.Show();other.Activate();Pump();Assert(!f.ContainsFocus,"Failed to move focus away from injector");
    PostMessage(f.Handle,0x0312,new IntPtr(id),new IntPtr(((int)Keys.Insert<<16)|1));Pump();
    Assert(clicks==1 && usedProcess==accepted && usedPath==@"C:\HotkeyRegression\selected.dll","Global shortcut did not use current process/path, or re-entered Inject");
    f.WindowState=FormWindowState.Minimized;Pump();Call(f,"UpdateInjectHotkeyState",false);SendMessage(f.Handle,0x0312,new IntPtr(id),IntPtr.Zero);Assert(clicks==2,"Minimized injector shortcut did not work");f.WindowState=FormWindowState.Normal;Pump();
   }
   Call(f,"UpdateInjectHotkeyState",false);f.Enabled=false;SendMessage(f.Handle,0x0312,new IntPtr(id),IntPtr.Zero);f.Enabled=true;Call(f,"UpdateInjectHotkeyState",false);button.Enabled=false;SendMessage(f.Handle,0x0312,new IntPtr(id),IntPtr.Zero);button.Enabled=true;Assert(clicks==2,"Shortcut bypassed disabled/modal state");
   f.Activate();combo.DroppedDown=true;Pump();
   string hovered=combo.Items.Cast<object>().Select(x=>x.ToString()).First(x=>x.Contains(" (") && x!=accepted);int index=combo.Items.IndexOf(hovered);
   SendMessage(combo.Handle,0x015C,new IntPtr(index),IntPtr.Zero);var info=NativeCombo(combo);SendMessage(info.List,0x0200,IntPtr.Zero,RowPoint(info.List,index));
   Assert(combo.Text==accepted && combo.SelectedItem.ToString()==hovered,"Failed to reproduce uncommitted process hover");
   Call(f,"UpdateInjectHotkeyState",false);SendMessage(f.Handle,0x0312,new IntPtr(id),IntPtr.Zero);Pump();Assert(clicks==3 && usedProcess==accepted && !combo.DroppedDown,"Shortcut accepted hovered process instead of committed selection");
   // Simulate a fullscreen application suppressing WM_HOTKEY entirely.
   f.WindowState=FormWindowState.Minimized;Pump();Call(f,"UpdateInjectHotkeyState",false);Call(f,"UpdateInjectHotkeyState",true);
   Assert(clicks==4 && usedProcess==accepted,"Key-state fallback failed while minimized");
   for(int held=0;held<20;held++)Call(f,"UpdateInjectHotkeyState",true);
   SendMessage(f.Handle,0x0312,new IntPtr(id),IntPtr.Zero);Assert(clicks==4,"Held shortcut or duplicate WM_HOTKEY injected twice");
   Call(f,"UpdateInjectHotkeyState",false);SendMessage(f.Handle,0x0312,new IntPtr(id),IntPtr.Zero);Call(f,"UpdateInjectHotkeyState",true);
   Assert(clicks==5,"Notification-first fallback injected twice");
   Call(f,"UpdateInjectHotkeyState",false);f.Enabled=false;Call(f,"UpdateInjectHotkeyState",true);f.Enabled=true;Call(f,"UpdateInjectHotkeyState",true);
   Assert(clicks==5,"Held shortcut activated after modal state ended");
   Call(f,"UpdateInjectHotkeyState",false);Call(f,"UpdateInjectHotkeyState",true);Assert(clicks==6,"Shortcut did not re-arm on release");f.WindowState=FormWindowState.Normal;Pump();
   using(var competing=new RegressionForm()){Assert(!(bool)Field(competing,"injectHotkeyRegistered"),"Two injectors registered the same global shortcut");Call(competing,"UpdateInjectHotkeyState",true);Assert(!((Timer)Field(competing,"injectHotkeyTimer")).Enabled,"Conflicting injector started polling");Assert(((ToolTip)Field(competing,"injectHotkeyTooltip")).GetToolTip(C(competing,"btnInject")).Contains("unavailable"),"Shortcut conflict not reported in tooltip");}
  }finally{
   button.Click-=observed;button.Click+=original;typeof(Form1).GetField("dllPath",F).SetValue(f,originalPath);f.Enabled=true;button.Enabled=true;
   typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);combo.DroppedDown=false;combo.SelectedIndex=-1;combo.Text="";typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);
   ((Timer)Field(f,"runtimeStatusTimer")).Start();
   Call(f,"UpdateInjectHotkeyState",false);((Timer)Field(f,"injectHotkeyTimer")).Start();
  }
 }
 static void CheckInjectedButton(Form1 f){
  var button=(Button)C(f,"btnInject");var combo=(ComboBox)C(f,"cmbProcesses");string oldPath=(string)Field(f,"dllPath");
  string unloaded=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"button-test-not-loaded.dll");File.WriteAllBytes(unloaded,new byte[]{0});
  Action<string> select=entry=>{typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);combo.SelectedIndex=-1;combo.Text=entry;typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);};
  try{
   string loaded;using(var self=Process.GetCurrentProcess())loaded=self.Modules.Cast<ProcessModule>().First(m=>m.ModuleName.Equals("kernel32.dll",StringComparison.OrdinalIgnoreCase)).FileName;
   select(Process.GetCurrentProcess().ProcessName+" ("+Process.GetCurrentProcess().Id+")");typeof(Form1).GetField("dllPath",F).SetValue(f,loaded);Call(f,"UpdateRuntimeStatus");
   Assert(!button.Enabled && C(f,"lblDllStatus").Text.Contains("is injected"),"Loaded DLL did not disable Inject");
   Color disabledPixel;using(var bitmap=new Bitmap(button.Width,button.Height)){button.DrawToBitmap(bitmap,button.ClientRectangle);disabledPixel=bitmap.GetPixel(8,8);}
   Color disabledAccent=C(f,"pnlInjectAccent").BackColor;Assert(disabledAccent.R==disabledAccent.G && disabledAccent.G==disabledAccent.B,"Disabled accent still looks active");
   Assert((bool)Field(f,"injectHotkeyRegistered"),"Shortcut not registered for disabled-button test");
   int clicks=0;EventHandler observed=(s,e)=>clicks++;button.Click+=observed;
   try{Call(f,"UpdateInjectHotkeyState",false);Call(f,"UpdateInjectHotkeyState",true);Assert(clicks==0,"Hotkey activated disabled Inject");}finally{button.Click-=observed;}
   typeof(Form1).GetField("dllPath",F).SetValue(f,unloaded);Call(f,"UpdateRuntimeStatus");Assert(button.Enabled,"Choosing unloaded DLL did not re-enable Inject");
   using(var bitmap=new Bitmap(button.Width,button.Height)){button.DrawToBitmap(bitmap,button.ClientRectangle);Color activePixel=bitmap.GetPixel(8,8);Assert(Math.Abs(activePixel.R-disabledPixel.R)+Math.Abs(activePixel.G-disabledPixel.G)+Math.Abs(activePixel.B-disabledPixel.B)>60,"Disabled button has no visible background contrast");}
   Assert(C(f,"pnlInjectAccent").BackColor!=disabledAccent,"Re-enabled accent stayed grey");
   typeof(Form1).GetField("dllPath",F).SetValue(f,loaded);Call(f,"UpdateRuntimeStatus");Assert(!button.Enabled,"Reselecting loaded DLL did not disable Inject");
   select("");Call(f,"UpdateRuntimeStatus");Assert(button.Enabled,"Clearing process left Inject disabled");
   select("MissingInjectionButtonTest (2147483647)");Call(f,"UpdateRuntimeStatus");Assert(button.Enabled,"Missing process left Inject disabled");
   Console.WriteLine("PASS Inject button: loaded/unloaded DLL, selection changes, missing process, hotkey disabled guard");
  }finally{typeof(Form1).GetField("dllPath",F).SetValue(f,oldPath);select("");Call(f,"UpdateInjectHotkeyState",false);File.Delete(unloaded);}
 }
 static void CheckModuleDetection(Form1 f){
  var button=(Button)C(f,"btnInject");var combo=(ComboBox)C(f,"cmbProcesses");string oldPath=(string)Field(f,"dllPath");
  string oldSelection=combo.Text;object oldItem=combo.SelectedItem;
  string stem=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"module-test-"+Guid.NewGuid().ToString("N"));
  string dll=stem+".dll",asi=stem+".asi",other=stem+".exe",different=stem+"-different.dll";
  Action<string> check=path=>{typeof(Form1).GetField("dllPath",F).SetValue(f,path);Call(f,"UpdateRuntimeStatus");};
  try{
   File.Copy(Path.Combine(Environment.SystemDirectory,"version.dll"),dll);File.Copy(dll,asi);File.WriteAllBytes(other,new byte[]{0});File.WriteAllBytes(different,new byte[]{0});
   typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);combo.SelectedIndex=-1;combo.Text=Process.GetCurrentProcess().ProcessName+" ("+Process.GetCurrentProcess().Id+")";typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);
   foreach(string loaded in new[]{asi,dll}){
    IntPtr module=LoadLibrary(loaded);Assert(module!=IntPtr.Zero,"Test module failed to load: "+Marshal.GetLastWin32Error());
    try{
     foreach(string selected in new[]{dll,asi}){
      check(selected);Assert(!button.Enabled,"Loaded "+loaded+" did not disable Inject for "+selected);
      Assert(C(f,"lblDllStatus").Text.Contains(Path.GetFileName(loaded)+" is injected"),"Status did not identify actual loaded extension");
      Color accent=C(f,"pnlInjectAccent").BackColor;Assert(accent.R==accent.G && accent.G==accent.B,"Loaded module accent is not grey");
     }
     using(var self=Process.GetCurrentProcess())Assert((string)Call(f,"FindLoadedModule",self,Path.GetFileName(dll).ToUpperInvariant())==Path.GetFileName(loaded),"Case-insensitive alias detection failed");
     check(other);Assert(button.Enabled,"Unrelated extension matched plugin stem");check(different);Assert(button.Enabled,"Different plugin stem matched");
    }finally{FreeLibrary(module);}
    check(dll);Assert(button.Enabled,"Unload did not re-enable Inject");
   }
   using(var self=Process.GetCurrentProcess())Assert(string.Equals((string)Call(f,"FindLoadedModule",self,"kernel32.dll"),"kernel32.dll",StringComparison.OrdinalIgnoreCase),"Existing DLL detection regressed");
   Console.WriteLine("PASS module detection: native DLL/ASI loads, both selected extensions, actual loaded name, disabled grey button, case-insensitive aliases, unrelated names/extensions, unload and existing DLL detection");
  }finally{typeof(Form1).GetField("dllPath",F).SetValue(f,oldPath);typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);combo.SelectedItem=oldItem;combo.Text=oldSelection;typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);Call(f,"UpdateRuntimeStatus");foreach(string path in new[]{dll,asi,other,different})if(File.Exists(path))File.Delete(path);}
 }
 [STAThread]static void Main(string[] args){
  Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
  SetThreadDpiAwarenessContext(new IntPtr(-4));Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  if(args.Length>2 && args[2]=="module-detection"){using(var f=new RegressionForm()){f.Show();CheckModuleDetection(f);}return;}
  if(args.Length>2 && args[2]=="inject-button"){using(var f=new RegressionForm()){f.Show();CheckInjectedButton(f);}return;}
  foreach(Screen start in Screen.AllScreens)foreach(float startupZoom in new[]{1f,1.5f}){
   string placement=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"window-placement.txt");
   File.WriteAllLines(placement,new[]{(start.WorkingArea.Left+150).ToString(),(start.WorkingArea.Top+150).ToString(),"1000","800","False",startupZoom.ToString(System.Globalization.CultureInfo.InvariantCulture)});
   File.WriteAllLines("config.txt",new[]{@"C:\long\"+new string('X',200)+".dll","","False"});
   using(RegressionForm f=new RegressionForm()){
   // Native hover tests must not leave tooltip timers targeting disposed test windows.
   foreach(ToolTip tip in ((System.ComponentModel.IContainer)Field(f,"components")).Components.OfType<ToolTip>())tip.Active=false;
   f.ShowInTaskbar=true;
   Assert(f.Size==new Size(1000,800),"Saved size changed at startup: "+f.Size+", minimum="+f.MinimumSize);f.Show();Pump();Validate(f);
   Assert(Math.Abs((float)Field(f,"uiZoom")-startupZoom)<0.005,"Saved startup zoom not restored");
   ComboBox combo=(ComboBox)C(f,"cmbProcesses");
   CheckArchitecture(f,int.Parse(args[0]),int.Parse(args[1]));
   CheckModuleDetection(f);
   CheckProcessIcons(f);
   CheckSelectedProcessIcon(f,int.Parse(args[Environment.Is64BitProcess?1:0]));
   CheckClearedProcess(f);
   CheckProcessWheel(f);
   CheckInjectHotkey(f);
   Zoom(f,1);
   typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);
   string entry=Process.GetCurrentProcess().ProcessName+" ("+Process.GetCurrentProcess().Id+")";
   if(!combo.Items.Contains(entry))combo.Items.Add(entry);combo.SelectedItem=entry;
   typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);
   Call(f,"UpdateRuntimeStatus");Pump();
   string[] original=Items(combo);int selection=combo.SelectedIndex;
   f.BeginMove();
   for(int round=0;round<3;round++)foreach(Screen target in Screen.AllScreens){
    SetWindowPos(f.Handle,IntPtr.Zero,target.WorkingArea.Left+150,target.WorkingArea.Top+150,0,0,0x15);Pump();Validate(f);
    Assert(combo.SelectedItem!=null && combo.SelectedItem.ToString()==entry,"Selected process changed during drag");
    float old=C(f,"txtFilePath").Font.SizeInPoints;Zoom(f,1.1f);Assert(Math.Abs(C(f,"txtFilePath").Font.SizeInPoints/old-1.1f)<0.005,"Zoom jump after DPI transition");Zoom(f,1);
   }
   f.EndMove();Pump();Assert(Items(combo).SequenceEqual(original),"Full process list changed after drag");Assert(combo.SelectedIndex==selection,"Selected index changed after drag");Validate(f);
   var wheel=Message.Create(combo.Handle,0x020A,new IntPtr((120<<16)|8),IntPtr.Zero);Assert(((IMessageFilter)f).PreFilterMessage(ref wheel),"Ctrl+wheel not consumed");Pump();Assert(Math.Abs((float)Field(f,"uiZoom")-1.1f)<0.005,"Ctrl+wheel zoom wrong");Zoom(f,1);
   C(f,"txtFilePath").Text=@"C:\long\"+new string('X',200)+".dll";C(f,"lblDllStatus").Text="DLL status: "+new string('X',160)+".dll is not injected (process not found)";
   foreach(Screen target in Screen.AllScreens){SetWindowPos(f.Handle,IntPtr.Zero,target.WorkingArea.Left+150,target.WorkingArea.Top+150,0,0,0x15);Pump();foreach(float zoom in new[]{0.5f,1f,1.5f,2.5f}){Zoom(f,zoom);f.Size=f.MinimumSize;Pump();Validate(f);}}
   Zoom(f,1.5f);Call(f,"SaveWindowPlacement");Assert(File.ReadAllLines(placement)[5]=="1.5","Zoom persistence wrong");Zoom(f,1);Call(f,"RestoreWindowPlacement");Pump();Assert(Math.Abs((float)Field(f,"uiZoom")-1.5f)<0.005,"Zoom restore wrong");Validate(f);
   typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,true);combo.SelectedIndex=-1;combo.Text=".ui-regression";typeof(Form1).GetField("isUpdatingProcessSelection",F).SetValue(f,false);Call(f,"FilterProcessList",".ui-regression");Pump();Assert(combo.Items.Cast<object>().Where(x=>x.ToString().Contains(" (" )).All(x=>x.ToString().IndexOf(".ui-regression",StringComparison.OrdinalIgnoreCase)>=0),"Process filter reset by dropdown refresh");combo.DroppedDown=false;
   f.RecreateNativeHandle();Pump();Assert((bool)Field(f,"injectHotkeyRegistered"),"Shortcut not restored after handle recreation");
   Console.WriteLine("PASS "+(Environment.Is64BitProcess?"x64":"x86")+" startup="+start.DeviceName+", saved zoom="+startupZoom+": global injection shortcut dispatch (unfocused/minimized, modal/reentry guards, committed selection, conflicts, handle recreation), native field visibility/position, icons, architecture filtering, clear/hover/scroll during timers, keyboard navigation, transitions, fonts, Ctrl+wheel, zoom, wrapping, resizing, persistence");

   File.Delete(placement);
   }
  }
 }
}

