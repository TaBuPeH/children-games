using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed class Game : Form {
    readonly Scene scene = new Scene();
    readonly Round round = new Round();
    readonly Controller[] pads={new Controller(),new Controller()};
    readonly int[] lastDirection=new int[2];
    readonly Audio audio = new Audio();
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly Timer timer = new Timer { Interval = 15 };
    readonly HashSet<Keys> held = new HashSet<Keys>();
    static readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SunpawDojo");
    double previous, pending;
    Rectangle window;
    FormWindowState beforeFull;
    bool full, active;

    public Game() {
        Text = "Sunpaw Dojo";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        var area = Screen.PrimaryScreen.WorkingArea;
        int scale = Math.Max(1, Math.Min(2,Math.Min((area.Width-40)/640,(area.Height-70)/360)));
        ClientSize = new Size(640*scale,360*scale);
        MinimumSize = new Size(656,399);
        BackColor = Color.FromArgb(22,18,42);
        DoubleBuffered = true;
        ResizeRedraw = true;
        SetStyle(ControlStyles.Opaque, true);
        string file = Path.Combine(folder,"best.txt");
        try {
            int best;
            if (File.Exists(file) && int.TryParse(File.ReadAllText(file),out best))
                round.Best = Math.Max(0,best);
        } catch (IOException) {} catch (UnauthorizedAccessException) {}
        round.Store = delegate(int score) {
            try {
                Directory.CreateDirectory(folder);
                File.WriteAllText(file,score.ToString());
            } catch (IOException) {} catch (UnauthorizedAccessException) {}
        };
        round.Play = audio.Play;
        timer.Tick += Tick;
        Activated += delegate { active = true; previous = clock.Elapsed.TotalSeconds; };
        Deactivate += delegate {
            active = false;
            held.Clear();
            foreach(var pad in pads) pad.Release();
            if (round.State == ScreenState.Playing) round.StartOrPause();
            Invalidate();
        };
        timer.Start();
    }

    void Tick(object source, EventArgs e) {
        double now = clock.Elapsed.TotalSeconds;
        double dt = Math.Max(0, Math.Min(.10,now-previous));
        previous = now;
        if (!active) return;
        bool versus=round.Versus;
        bool lost=false, start=false;
        for(int p=0;p<2;p++) {
            Controller pad=pads[p];
            if (p==1 && !versus) {
                if (pad.Connected) pad.Release();
                lastDirection[p]=0;
                continue;
            }
            bool connected=pad.Connected;
            int keys=pad.Poll(now,pads[1-p]);
            if (connected && !pad.Connected) lost=true;
            if (pad.MenuDirection!=0 && lastDirection[p]==0)
                round.Navigate(p,pad.MenuDirection);
            lastDirection[p]=pad.MenuDirection;
            if ((keys & Controller.LB)!=0) round.ChangeArena(-1);
            if ((keys & Controller.RB)!=0) round.ChangeArena(1);
            if ((keys & Controller.Mute)!=0) {
                if (round.State==ScreenState.Pick || round.State==ScreenState.Paused || round.State==ScreenState.Result) round.Title();
                else audio.Muted=!audio.Muted;
            }
            if ((keys & Controller.Start)!=0) {
                if (!start || round.State==ScreenState.Pick) round.StartOrPause(p);
                start=true;
            } else {
                if ((keys & Controller.Jump)!=0) round.Jump(p);
                for(int i=0;i<4;i++) if ((keys & (Controller.A<<i))!=0) round.Press(p,i);
            }
        }
        if (lost && round.State==ScreenState.Playing) round.StartOrPause();
        int a=Direction(Keys.A,Keys.D,pads[0].Direction);
        int b=Direction(Keys.Left,Keys.Right,pads[1].Direction);
        if (!round.Versus) a=Direction(Keys.Left,Keys.Right,a);
        pending+=dt;
        while(pending>=Round.Dt) { round.Step(a,b); pending-=Round.Dt; }
        Invalidate();
    }
    int Direction(Keys left,Keys right,int fallback) {
        if (held.Contains(left)) return -1;
        if (held.Contains(right)) return 1;
        return fallback;
    }

    Rectangle Viewport() {
        double scale = Math.Min(ClientSize.Width/640.0,ClientSize.Height/360.0);
        int w = (int)(640*scale), h=(int)(360*scale);
        return new Rectangle((ClientSize.Width-w)/2,(ClientSize.Height-h)/2,w,h);
    }
    protected override void OnPaint(PaintEventArgs e) {
        scene.Draw(round,pads[0].Label,audio.Muted,pads[1].Label);
        var viewport=Viewport();
        if (viewport!=ClientRectangle) e.Graphics.Clear(BackColor);
        // The canvas is opaque. Copy pixels directly and keep the arcade art crisp
        // without running the GDI+ bilinear filter over the full display.
        e.Graphics.CompositingMode = CompositingMode.SourceCopy;
        e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
        e.Graphics.DrawImage(scene.Canvas,viewport);
    }

    void ToggleScreen() {
        if (!full) {
            beforeFull = WindowState;
            WindowState = FormWindowState.Normal;
            window = Bounds;
            Rectangle screen = Screen.FromControl(this).Bounds;
            FormBorderStyle = FormBorderStyle.None;
            Bounds = screen;
        } else {
            FormBorderStyle = FormBorderStyle.Sizable;
            Bounds = window;
            WindowState = beforeFull;
        }
        full = !full;
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        var v = Viewport();
        if (!v.Contains(e.Location) || e.Button!=MouseButtons.Left) return;
        int x = (e.X-v.X)*640/v.Width, y = (e.Y-v.Y)*360/v.Height;
        if (y<28 && x>=610) audio.Muted=!audio.Muted;
        else if (round.State==ScreenState.Title) {
            round.Versus=x>=320;
            round.StartOrPause();
        } else if (round.State==ScreenState.Pick) {
            if (y>=Scene.ArenaTop) {round.ChangeArena(x<320?-1:1); return;}
            if (!round.Versus && round.One.Ready) return;
            int id=Scene.PickIndex(x,y);
            if (id<0) return;
            int player=round.Versus && round.One.Ready?1:0;
            (player==0?round.One:round.Two).Kind=id;
            round.StartOrPause(player);
        } else if (y>=Scene.ButtonTop && round.State!=ScreenState.Paused)
            round.Press(round.Versus?x/320:0,round.Versus?(x%320)/80:x/160);
        else round.StartOrPause();
    }
    protected override bool IsInputKey(Keys keyData) {
        switch (keyData & Keys.KeyCode) {
            case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down:
            case Keys.Enter: case Keys.Escape: return true;
            default: return base.IsInputKey(keyData);
        }
    }
    protected override void OnKeyUp(KeyEventArgs e) { held.Remove(e.KeyCode); }
    protected override void OnKeyDown(KeyEventArgs e) {
        if (!held.Add(e.KeyCode)) return;
        switch (e.KeyCode) {
            case Keys.Q: round.ChangeArena(-1); break;
            case Keys.E: round.ChangeArena(1); break;
            case Keys.W: case Keys.Up:
                int player=e.KeyCode==Keys.Up && round.Versus?1:0;
                if (round.State==ScreenState.Playing) round.Jump(player);
                else round.Navigate(player,-4);
                break;
            case Keys.S: round.Navigate(0,4); break;
            case Keys.Down: round.Navigate(round.Versus?1:0,4); break;
            case Keys.A: round.Navigate(0,-1); break;
            case Keys.D: round.Navigate(0,1); break;
            case Keys.Left: round.Navigate(round.Versus?1:0,-1); break;
            case Keys.Right: round.Navigate(round.Versus?1:0,1); break;
            case Keys.H: round.Press(1,0); break;
            case Keys.J: round.Press(1,1); break;
            case Keys.K: round.Press(1,2); break;
            case Keys.L: round.Press(1,3); break;
            case Keys.Z: case Keys.D1: round.Press(0,0); break;
            case Keys.X: case Keys.D2: round.Press(0,1); break;
            case Keys.C: case Keys.D3: round.Press(0,2); break;
            case Keys.V: case Keys.D4: round.Press(0,3); break;
            case Keys.Enter:
            case Keys.Space: round.StartOrPause(round.State==ScreenState.Pick && round.One.Ready ? 1:0); break;
            case Keys.F11: ToggleScreen(); break;
            case Keys.M: audio.Muted = !audio.Muted; break;
            case Keys.Escape:
                if (full) ToggleScreen();
                else if (round.State==ScreenState.Playing) round.StartOrPause();
                else if (round.State!=ScreenState.Title) round.Title();
                else {
                    Log("Exit requested with Escape");
                    Close();
                }
                break;
        }
    }
    protected override void Dispose(bool disposing) {
        if (disposing) { timer.Dispose(); foreach(var pad in pads) pad.Dispose(); scene.Dispose(); }
        base.Dispose(disposing);
    }

    // Keep diagnostics with the save file. A missing close entry after startup
    // helps distinguish external termination from an ordinary window close.
    internal static void Log(string message) {
        try {
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder,"session.log");
            if (File.Exists(path) && new FileInfo(path).Length > 256*1024)
                File.WriteAllText(path,"");
            File.AppendAllText(path,DateTimeOffset.Now.ToString("o")+"  "+message+Environment.NewLine);
        } catch (IOException) {} catch (UnauthorizedAccessException) {}
    }

    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [STAThread] static void Main() {
        using (var process = Process.GetCurrentProcess()) Log("Started PID "+process.Id);
        AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e) {
            Log("Unhandled exception: "+e.ExceptionObject);
        };
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        using (var game = new Game()) {
            game.FormClosed += delegate(object sender, FormClosedEventArgs e) {
                Log("Window closed: "+e.CloseReason+" during "+game.round.State);
            };
            Application.Run(game);
        }
        Log("Exited normally");
    }
}
