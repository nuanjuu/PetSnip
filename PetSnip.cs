// 桌宠截图助手 / PetSnip. Windows 11 · .NET Framework 4.8
// Only bare Print Screen is remapped. No synthetic input, clipboard access, capture or logging.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("桌宠截图助手")]
[assembly: AssemblyProduct("PetSnip")]
[assembly: AssemblyDescription("使用系统截图工具时暂时收起 Bongo Cat 和小黑桌宠")]
[assembly: AssemblyVersion("1.1.1.0")]

namespace PetSnip {
internal static class Win {
    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect {
        public int x,y,r,b;
        public int W { get {return r-x;} }
        public int H { get {return b-y;} }
        public override string ToString(){return x+","+y+" "+W+"x"+H;}
    }
    [StructLayout(LayoutKind.Sequential)]
    struct MonitorInfo { public int cb; public Rect bounds, work; public uint flags; }
    delegate bool Walk(IntPtr h,IntPtr lparam);
    [DllImport("user32.dll")] static extern bool EnumWindows(Walk cb,IntPtr data);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll")] static extern uint GetWindowLongW(IntPtr h,int index);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect r);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h,uint flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfoW(IntPtr h,ref MonitorInfo info);
    [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern bool SetProp(IntPtr h,string name,IntPtr value);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr GetProp(IntPtr h,string name);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr RemoveProp(IntPtr h,string name);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access,bool inherit,uint pid);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr p,int flags,StringBuilder path,ref int n);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("dwmapi.dll", EntryPoint="DwmGetWindowAttribute")] static extern int Frame(IntPtr h,int key,out Rect rect,int n);
    [DllImport("dwmapi.dll", EntryPoint="DwmGetWindowAttribute")] static extern int Cloak(IntPtr h,int key,out int state,int n);

    const string Tag="PetSnip.Avoiding.2D9E4A73";
    // SWP_NOSIZE | NOMOVE | NOZORDER | NOACTIVATE | NOOWNERZORDER | ASYNCWINDOWPOS
    const uint Keep=0x0001|0x0002|0x0004|0x0010|0x0200|0x4000;
    internal static bool Combo(out bool mods) {
        mods=(GetAsyncKeyState(0x5B)<0 || GetAsyncKeyState(0x5C)<0) && GetAsyncKeyState(0x10)<0;
        return mods && GetAsyncKeyState(0x53)<0;
    }
    internal static uint Owner(IntPtr h){uint pid;GetWindowThreadProcessId(h,out pid);return pid;}
    static string ImageName(uint pid){
        IntPtr p=OpenProcess(0x1000,false,pid); // PROCESS_QUERY_LIMITED_INFORMATION
        if(p==IntPtr.Zero)return "";
        try{
            int n=1024;var name=new StringBuilder(n);
            return QueryFullProcessImageName(p,0,name,ref n)?Path.GetFileName(name.ToString()).ToLowerInvariant():"";
        } finally{ CloseHandle(p); }
    }
    internal static bool IsPet(string name){return name=="bongocat.exe" || name=="xiaohei-pet.exe";}
    internal static bool IsClip(string name){
        return name=="snippingtool.exe" || name=="screenclippinghost.exe" ||
               name=="screensketch.exe" || name=="snippingtoolhost.exe" || name=="screenclipping.exe";
    }
    internal static bool Shown(IntPtr h){
        if(!IsWindowVisible(h)||IsIconic(h))return false;
        int state;return Cloak(h,14,out state,4)!=0 || state==0;
    }
    internal static Rect Bounds(IntPtr h){
        Rect b;if(Frame(h,9,out b,16)!=0) GetWindowRect(h,out b);return b;
    }
    internal static bool Covers(Rect b,Rect m,int percent){
        int w=Math.Min(b.r,m.r)-Math.Max(m.x,b.x),ht=Math.Min(b.b,m.b)-Math.Max(m.y,b.y);
        return m.W>0 && m.H>0 && 100L*w>=percent*(long)m.W && 100L*ht>=percent*(long)m.H;
    }
    internal sealed class Pet {
        internal readonly IntPtr H;internal readonly uint Pid;internal readonly string Name;
        internal Pet(IntPtr h,uint pid,string name){H=h;Pid=pid;Name=name;}
        internal bool Same {get{return Owner(H)==Pid && Pid!=0 && ImageName(Pid)==Name;}}
        internal bool Marked {get{return GetProp(H,Tag)==new IntPtr((long)Pid);}}
        internal bool Hide(){
            if(!Same || !Shown(H))return false;
            // A per-window marker lets a later launch recover after a forced stop.
            if(!SetProp(H,Tag,new IntPtr((long)Pid)))return false;
            if(SetWindowPos(H,IntPtr.Zero,0,0,0,0,Keep|0x80))return true;
            RemoveProp(H,Tag);return false;
        }
        internal bool Restore(){
            if(!Marked || !Same)return true;
            // Queue SHOW even if the preceding asynchronous HIDE has not run yet.
            return SetWindowPos(H,IntPtr.Zero,0,0,0,0,Keep|0x40);
        }
        internal bool Restored(){
            if(!Marked || !Same)return true;
            if(!IsWindowVisible(H))return false;
            RemoveProp(H,Tag);return true;
        }
        public override string ToString(){return Name+" pid="+Pid+" "+Bounds(H);}
    }
    // Enumerate only large, layered pet surfaces or screen-size snipping surfaces.
    // Never fetch text, document data or pixels from any window.
    internal static List<Pet> FindPets(bool markedOnly){
        var found=new List<Pet>();
        EnumWindows(delegate(IntPtr h,IntPtr ignored){
            if(markedOnly) {
                if(GetProp(h,Tag)==IntPtr.Zero)return true;
            } else {
                if(!Shown(h))return true;
                uint ex=GetWindowLongW(h,-20);
                if((ex & (0x80000u|0x20u))==0 || !Large(h,75))return true;
            }
            uint id=Owner(h);string name=ImageName(id);
            if(IsPet(name)){
                var pet=new Pet(h,id,name); if(!markedOnly || pet.Marked)found.Add(pet);
            }
            return true;
        },IntPtr.Zero);
        return found;
    }
    static bool Large(IntPtr h,int percent){
        var mon=new MonitorInfo();mon.cb=Marshal.SizeOf(typeof(MonitorInfo));
        return GetMonitorInfoW(MonitorFromWindow(h,0),ref mon) && Covers(Bounds(h),mon.bounds,percent);
    }
    internal static bool Clipping(){
        bool found=false;
        EnumWindows(delegate(IntPtr h,IntPtr ignored){
            if(!Shown(h)||!Large(h,91))return true;
            // Exclude ordinary maximized Snipping Tool editor windows.
            if((GetWindowLongW(h,-20)&8u)==0 && !Large(h,99))return true;
            if(!IsClip(ImageName(Owner(h))))return true;
            found=true;return false;
        },IntPtr.Zero);
        return found;
    }
}

internal sealed class SnipTimer {
    internal bool Seen {get;private set;}
    long lastSeen;
    public bool Finished(long ms, bool visible){
        if(ms>=90000)return true;
        if(visible){Seen=true;lastSeen=ms;return false;}
        return Seen ? ms-lastSeen>=240 : ms>=6000;
    }
}

internal sealed class HideSession {
    internal readonly List<Win.Pet> Hidden=new List<Win.Pet>();
    internal int Attempts;
    internal int HidCount;
    internal void Take(){
        foreach(var p in Win.FindPets(false)){
            Attempts++;
            if(p.Hide())Hidden.Add(p);
        }
        HidCount=Hidden.Count;
    }
    internal void Maintain(){
        foreach(var p in Hidden) {
            if(p.Marked && Win.IsWindowVisible(p.H) && p.Same)p.Hide();
        }
    }
    internal bool Release(){
        if(Hidden.Count==0)return true;
        foreach(var pet in Hidden)pet.Restore();
        for(int retry=0;retry<10 && Hidden.Count>0;retry++){
            Thread.Sleep(retry==0?24:32);
            for(int i=Hidden.Count-1;i>=0;i--){
                Win.Pet p=Hidden[i];
                if(p.Restored())Hidden.RemoveAt(i);
                else if(retry==3 || retry==7)p.Restore();
            }
        }
        return Hidden.Count==0;
    }
    internal static bool Recover(){
        var old=new HideSession();
        old.Hidden.AddRange(Win.FindPets(true));
        return old.Release();
    }
}

// Windows can reserve the native screenshot action even after RegisterHotKey succeeds.
// Keep the Print Screen callback off the UI thread. No other key is queued or stored.
internal sealed class PrintKey : IDisposable {
    delegate IntPtr Callback(int code,IntPtr message,IntPtr data);
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookExW(int type,Callback cb,IntPtr module,uint tid);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr message,IntPtr data);
    [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr h,int msg,IntPtr w,IntPtr l);
    [DllImport("user32.dll")] static extern bool PostThreadMessageW(uint tid,int msg,IntPtr w,IntPtr l);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandleW(IntPtr name);
    internal const int Request=0x8000+44;
    readonly IntPtr target;
    readonly Thread thread;
    uint tid;
    volatile bool enabled;
    bool held,consumed;
    internal PrintKey(IntPtr window){
        target=window;
        thread=new Thread(Run){IsBackground=true,Name="PetSnip.PrintScreen"};
    }
    internal bool Start(){
        using(var ready=new ManualResetEvent(false)){
            thread.Start(ready);
            ready.WaitOne();
            return enabled;
        }
    }
    void Run(object ready){
        tid=GetCurrentThreadId();
        Callback callback=Filter;
        IntPtr hook=SetWindowsHookExW(13,callback,GetModuleHandleW(IntPtr.Zero),0);
        enabled=hook!=IntPtr.Zero;
        ((ManualResetEvent)ready).Set();
        if(hook==IntPtr.Zero)return;
        try{ Application.Run(); }
        finally{ enabled=false; UnhookWindowsHookEx(hook); GC.KeepAlive(callback); }
    }
    static bool Modified(){
        return GetAsyncKeyState(0x10)<0 || GetAsyncKeyState(0x11)<0 || GetAsyncKeyState(0x12)<0 ||
               GetAsyncKeyState(0x5B)<0 || GetAsyncKeyState(0x5C)<0;
    }
    internal bool HandlePrint(bool down,bool modified,Func<bool> post){
        if(!down){
            bool swallow=consumed;
            held=consumed=false;
            return swallow;
        }
        if(!held){
            held=true;
            consumed=!modified && post();
        }
        return consumed;
    }
    bool Queue(){return PostMessageW(target,Request,IntPtr.Zero,IntPtr.Zero);}
    IntPtr Filter(int code,IntPtr message,IntPtr data){
        if(code==0 && enabled && Marshal.ReadInt32(data)==0x2C){
            int msg=message.ToInt32();
            bool down=msg==0x100 || msg==0x104;
            if((down || msg==0x101 || msg==0x105) &&
               HandlePrint(down,down && (msg==0x104 || Modified()),Queue))return new IntPtr(1);
        }
        return CallNextHookEx(IntPtr.Zero,code,message,data);
    }
    public void Dispose(){
        enabled=false;
        if(thread.IsAlive){
            PostThreadMessageW(tid,0x12,IntPtr.Zero,IntPtr.Zero);
            thread.Join(500);
        }
    }
}

internal sealed class SnipKeys : NativeWindow, IDisposable {
    [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
    const int AltS=1, Print=2, WM_HOTKEY=0x0312;
    const uint NoRepeat=0x4000, AltShift=0x0005, S=0x53;
    PrintKey printKey;
    readonly Action launch;
    internal int Active {get;private set;}
    internal SnipKeys(Action callback){
        launch=callback;
        CreateHandle(new CreateParams{Parent=new IntPtr(-3),Caption="PetSnip.Shortcuts"});
    }
    internal void Enable(bool enable){
        if(!enable){
            if((Active&AltS)!=0)UnregisterHotKey(Handle,AltS);
            if(printKey!=null){printKey.Dispose();printKey=null;}
            Active=0;
            return;
        }
        if((Active&AltS)==0 && RegisterHotKey(Handle,AltS,NoRepeat|AltShift,S))Active|=AltS;
        if(printKey==null){
            printKey=new PrintKey(Handle);
            if(printKey.Start())Active|=Print;
        }
    }
    internal static bool Matches(int active,int id,long data){
        uint key=(uint)(data>>16)&0xffff, mods=(uint)data&0xf;
        return (active&AltS)!=0 && id==AltS && mods==AltShift && key==S;
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==PrintKey.Request){
            if((Active&Print)!=0)launch();
            return;
        }
        if(m.Msg==WM_HOTKEY){
            if(Matches(Active,(int)m.WParam.ToInt64(),m.LParam.ToInt64()))launch();
            return;
        }
        base.WndProc(ref m);
    }
    public void Dispose(){Enable(false);DestroyHandle();}
}

internal sealed class Tray : ApplicationContext {
    readonly SnipKeys keys;
    readonly ToolStripMenuItem shortcuts=new ToolStripMenuItem{Enabled=false};
    readonly NotifyIcon icon=new NotifyIcon();
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly ToolStripMenuItem header=new ToolStripMenuItem();
    readonly ToolStripMenuItem pause=new ToolStripMenuItem("暂停快捷键检测");
    readonly ToolStripMenuItem early=new ToolStripMenuItem("按住 Win + Shift 时提前收起");
    readonly System.Windows.Forms.Timer tick=new System.Windows.Forms.Timer();
    readonly EventWaitHandle stop=new EventWaitHandle(false,EventResetMode.AutoReset,Program.Prefix+"Stop");
    readonly EventWaitHandle popup=new EventWaitHandle(false,EventResetMode.AutoReset,Program.Prefix+"Menu");
    readonly MemoryMappedFile memory=MemoryMappedFile.CreateNew(Program.Prefix+"Status",32);
    readonly MemoryMappedViewAccessor status;
    readonly Stopwatch clock=Stopwatch.StartNew();
    HideSession session;
    SnipTimer guard;
    bool pressed,prevMods,prepared,stopped,launch;
    long started,nextScan,nextControl;
    int sessions,failed,lastCount,lastMs;
    bool lastSeen;
    string info="已就绪";

    internal Tray(){
        status=memory.CreateViewAccessor(0,32);
        keys=new SnipKeys(PrepareLaunch);
        keys.Enable(true);
        if(!HideSession.Recover())info="请点「立即恢复桌宠」重试";
        header.Enabled=false;
        menu.Items.Add(header);
        menu.Items.Add(shortcuts);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("先收起桌宠，再打开截图工具",null,delegate { PrepareLaunch(); });
        menu.Items.Add("立即恢复桌宠",null,delegate { Restore(); });
        menu.Items.Add(new ToolStripSeparator());
        early.CheckOnClick=true;pause.CheckOnClick=true;
        pause.CheckedChanged+=delegate {keys.Enable(!pause.Checked);Restore();};
        menu.Items.Add(early);menu.Items.Add(pause);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出助手并恢复桌宠",null,delegate {SafeStop();});
        menu.Opening+=delegate {header.Text=info;};
        icon.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
        icon.ContextMenuStrip=menu;
        icon.MouseDoubleClick+=delegate(object s,MouseEventArgs e){if(e.Button==MouseButtons.Left)PrepareLaunch();};
        icon.Visible=true;
        tick.Interval=12;tick.Tick+=OnTick;
        UpdateIcon();tick.Start();
    }
    void UpdateIcon(){
        string available="Win+Shift+S"+((keys.Active&1)!=0?" / Alt+Shift+S":"")+((keys.Active&2)!=0?" / PrtSc":"");
        shortcuts.Text=pause.Checked?"快捷键已暂停":available+
            (keys.Active==3?"":keys.Active==1?"（PrtSc 注册失败）":keys.Active==2?"（Alt+Shift+S 注册失败）":"（两个新快捷键注册失败）");
        icon.Text=Program.Title+" · "+(session!=null?"截图中":pause.Checked?"已暂停":available);
        Publish();
    }
    void Publish(){
        // Session-only counters. No key sequences, timestamps, titles, pixels or clipboard.
        status.Write(4,sessions);status.Write(8,lastCount);
        status.Write(12,(guard==null?lastSeen:guard.Seen)?1:0);
        status.Write(16,failed);status.Write(20,session==null?0:session.Hidden.Count);
        status.Write(24,lastMs);status.Write(28,keys.Active);status.Write(0,session!=null?1:pause.Checked?2:0);
    }
    void StartAvoid(bool prep){
        if(session!=null) return;
        started=clock.ElapsedMilliseconds;
        session=new HideSession();
        guard=new SnipTimer();prepared=prep;
        session.Take();
        sessions++;lastCount=session.HidCount;lastSeen=false;lastMs=0;
        nextScan=started+40;
        info="正在避让   "+lastCount+" 个桌宠窗口";
        UpdateIcon();
    }
    void PrepareLaunch(){
        if(stopped || launch || Win.Clipping())return;
        if(session!=null && !prepared && !guard.Seen)return;
        menu.Close();
        if(session==null)StartAvoid(false);
        else {prepared=false;guard=new SnipTimer();started=clock.ElapsedMilliseconds;}
        launch=true;
    }
    void Restore(){
        launch=false;prepared=false;
        if(session!=null){
            failed=session.Attempts-session.HidCount;
            if(!session.Release())failed+=session.Hidden.Count;
            lastSeen=guard.Seen;
            lastMs=(int)(clock.ElapsedMilliseconds-started);
            session=null;guard=null;
        }
        if(failed>0 || lastCount==0){
            if(HideSession.Recover())failed=0;
        }
        info=failed>0?"部分桌宠未恢复，请再试一次":lastCount==0?"已就绪":
             lastCount+" 个桌宠窗口已恢复";
        UpdateIcon();
    }
    void OnTick(object sender,EventArgs e){
        if(stopped)return;
        long now=clock.ElapsedMilliseconds;
        if(now>=nextControl){
            nextControl=now+180;
            if(stop.WaitOne(0)){SafeStop();return;}
            if(popup.WaitOne(0) && !menu.Visible)menu.Show(Cursor.Position);
        }
        bool mods=false;
        bool chord=!pause.Checked && Win.Combo(out mods);
        if(chord && !pressed){
            launch=false;
            if(session==null)StartAvoid(false);
            else if(prepared){prepared=false;started=now;}
            else if(guard.Seen && !Win.Clipping()){guard=new SnipTimer();started=now;}
        } else if(early.Checked && mods && !prevMods && session==null)StartAvoid(true);
        pressed=chord;prevMods=mods;
        if(session==null || now<nextScan)return;
        nextScan=now+60;
        long ms=now-started;
        if(prepared){
            if(!mods || ms>=3500)Restore();
            return;
        }
        bool open=Win.Clipping();
        if(open)launch=false;
        if(launch && ms>=320){
            launch=false;
            try {using(var p=Process.Start(new ProcessStartInfo("ms-screenclip:"){UseShellExecute=true})){}}
            catch { Restore(); info="请直接按 Win + Shift + S";return; }
        }
        if(guard.Finished(ms,open)){Restore();return;}
        if(ms>130)session.Maintain();
        Publish();
    }
    internal void SafeStop(){
        if(stopped)return;
        stopped=true;tick.Stop();
        try{Restore();}finally{icon.Visible=false;ExitThread();}
    }
    protected override void Dispose(bool disposing){
        if(disposing){
            tick.Stop();if(session!=null)Restore();
            keys.Dispose();tick.Dispose();icon.Visible=false;
            var pic=icon.Icon;icon.Dispose();if(pic!=null)pic.Dispose();
            menu.Dispose();status.Dispose();memory.Dispose();stop.Dispose();popup.Dispose();
        }
        base.Dispose(disposing);
    }
}

internal static class Program {
    internal const string Prefix=@"Local\PetSnip.34576B63.";
    internal const string Title="桌宠截图助手";
    static void Check(bool value,string label){
        if(!value)throw new InvalidOperationException(label);
        Console.WriteLine("PASS "+label);
    }
    static int Test(){
        Check(SnipKeys.Matches(3,1,0x530005) && !SnipKeys.Matches(3,2,0x2C0000),"Alt+Shift+S only via WM_HOTKEY");
        var print=new PrintKey(IntPtr.Zero);
        int sent=0;
        Func<bool> send=delegate {sent++;return true;};
        Check(print.HandlePrint(true,false,send) && print.HandlePrint(true,false,send)
            && print.HandlePrint(false,true,send) && sent==1,"Print Screen once per press and consume release");
        Check(!print.HandlePrint(true,true,send) && !print.HandlePrint(true,false,send)
            && !print.HandlePrint(false,false,send) && sent==1,"pass modified Print Screen through");
        Check(!print.HandlePrint(true,false,delegate{return false;}) && !print.HandlePrint(false,false,send)
            && print.HandlePrint(true,false,send) && print.HandlePrint(false,false,send) && sent==2,"fail open and rearm");
        Check(!SnipKeys.Matches(3,2,0x2C0001) && !SnipKeys.Matches(3,2,0x2C0008)
            && !SnipKeys.Matches(3,1,0x530007) && !SnipKeys.Matches(3,1,0x2C0000),"preserve other shortcuts");
        Check(!SnipKeys.Matches(0,1,0x530005) && !SnipKeys.Matches(0,2,0x2C0000)
            && SnipKeys.Matches(1,1,0x530005) && !SnipKeys.Matches(2,1,0x530005),"paused and partially available shortcuts");
        var normal=new SnipTimer();
        Check(!normal.Finished(100,false) && !normal.Finished(250,true) &&
            !normal.Finished(440,false) && !normal.Finished(510,true) &&
            !normal.Finished(740,false) && normal.Finished(760,false),"snip / Esc / transient overlay gap");
        var missing=new SnipTimer();
        Check(!missing.Finished(5999,false) && missing.Finished(6000,false),"launch timeout");
        var hung=new SnipTimer();
        Check(!hung.Finished(89999,true) && hung.Finished(90000,true),"stalled overlay");
        Check(Win.IsPet("bongocat.exe") && Win.IsPet("xiaohei-pet.exe") && !Win.IsPet("xiaohei-pet-updater.exe")
            && !Win.IsPet("explorer.exe") && !Win.IsPet("snippingtool.exe"),"pet allowlist");
        Check(Win.IsClip("snippingtool.exe") && Win.IsClip("screenclippinghost.exe") && !Win.IsClip("explorer.exe"),"overlay allowlist");
        var mon=new Win.Rect{r=3840,b=2160};
        Check(Win.Covers(new Win.Rect{y=-1,r=3840,b=2159},mon,75)
            && Win.Covers(new Win.Rect{r=3843,b=2079},mon,75)
            && !Win.Covers(new Win.Rect{r=788,b=1269},mon,75)
            && !Win.Covers(new Win.Rect{r=2002,b=1621},mon,75)
            && Win.Covers(new Win.Rect{x=-1920,b=1040},new Win.Rect{x=-1920,b=1080},75),"physical coordinates and different displays");
        return 0;
    }
    static int Probe(){
        if(Win.Clipping()){Console.WriteLine("Capture active; skipped.");return 5;}
        var probe=new HideSession();bool ok=false;
        try {
            probe.Take();Console.WriteLine("Candidates="+probe.Attempts+" accepted="+probe.HidCount);
            Thread.Sleep(220);
            ok=probe.HidCount>0 && probe.Attempts==probe.HidCount;
            foreach(var p in probe.Hidden){
                bool hidden=!Win.IsWindowVisible(p.H) && p.Marked && p.Same;
                Console.WriteLine(p+" hidden="+hidden);ok&=hidden;
            }
            Thread.Sleep(200);
        } finally {
            ok=probe.Release() && ok;
            Thread.Sleep(180);
            foreach(var p in Win.FindPets(false))Console.WriteLine(p+" visible="+Win.Shown(p.H));
        }
        Console.WriteLine(ok?"PASS recovery":"CHECK recovery or no pets");
        return ok?0:2;
    }
    [STAThread] static int Main(string[] args){
        Win.SetProcessDpiAwarenessContext(new IntPtr(-4)); // per-monitor DPI v2
        var arg=args.Length==0?"":args[0];
        try{
            if(arg=="--test")return Test();
            if(arg=="--list"){
                foreach(var p in Win.FindPets(false))Console.WriteLine(p);
                Console.WriteLine("Marked="+Win.FindPets(true).Count+" clipping="+Win.Clipping());
                return 0;
            }
            if(arg=="--status"){
                using(var map=MemoryMappedFile.OpenExisting(Prefix+"Status",MemoryMappedFileRights.Read))
                using(var v=map.CreateViewAccessor(0,32,MemoryMappedFileAccess.Read))
                    Console.WriteLine("State={0} sessions={1} accepted={2} seenOverlay={3} unconfirmed={4} remaining={5} elapsedMs={6} AltShiftS={7} PrtSc={8}",
                        v.ReadInt32(0),v.ReadInt32(4),v.ReadInt32(8),v.ReadInt32(12),v.ReadInt32(16),v.ReadInt32(20),v.ReadInt32(24),
                        (v.ReadInt32(28)&1)!=0,(v.ReadInt32(28)&2)!=0);
                return 0;
            }
            if(arg=="--exit"){
                using(var stop=EventWaitHandle.OpenExisting(Prefix+"Stop"))stop.Set();
                return 0;
            }
            bool first;
            using(var once=new Mutex(true,Prefix+"Mutex",out first)){
                if(!first) {
                    if(arg==""){
                        using(var pop=EventWaitHandle.OpenExisting(Prefix+"Menu"))pop.Set();
                    }
                    return 3;
                }
                try{
                    if(arg=="--probe")return Probe();
                    if(arg!="")return 4;
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                    using(var tray=new Tray()){
                        Application.ThreadException+=delegate { tray.SafeStop(); };
                        Application.Run(tray);
                    }
                } finally { HideSession.Recover();once.ReleaseMutex(); }
            }
            return 0;
        } catch(Exception ex){
            if(arg=="")MessageBox.Show("无法继续运行。请重新打开助手以恢复桌宠。\n"+ex.Message,Title);
            else Console.WriteLine(ex.GetType().Name+" "+ex.Message);
            return 1;
        }
    }
}
}
