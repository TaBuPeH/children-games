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
    readonly Round round = new Round(new Random());
    readonly Controller controller = new Controller();
    readonly Audio audio = new Audio();
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly Timer timer = new Timer { Interval = 15 };
    readonly HashSet<Keys> held = new HashSet<Keys>();
    static readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VaultWing");
    double previous, pending;
    Rectangle window;
    FormWindowState beforeFull;
    bool full, active, mouseFiring;

    public Game() {
        Text = "Vault Wing";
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
            mouseFiring = false;
            controller.ReleaseSdl();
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
        bool hadPad = controller.Connected;
        int keys = controller.Poll(now);
        if (hadPad && !controller.Connected && round.State==ScreenState.Playing)
            round.StartOrPause();
        if ((keys & Controller.Start)!=0) round.StartOrPause();
        if ((keys & Controller.Mute)!=0) audio.Muted = !audio.Muted;
        round.Aim(Controller.Select(round.Lane,keys));
        bool firing = (keys & Controller.Fire)!=0 || held.Contains(Keys.Space) || mouseFiring;
        const double step = 1.0/120;
        pending+=dt;
        while(pending>=step) {
            if(firing) round.Shoot();
            round.Step(step);
            pending-=step;
        }
        Invalidate();
    }

    Rectangle Viewport() {
        double scale = Math.Min(ClientSize.Width/640.0,ClientSize.Height/360.0);
        int w = (int)(640*scale), h=(int)(360*scale);
        return new Rectangle((ClientSize.Width-w)/2,(ClientSize.Height-h)/2,w,h);
    }
    protected override void OnPaint(PaintEventArgs e) {
        scene.Draw(round,controller.Bluetooth?"8BITDO BT":controller.Steam?"STEAM":controller.UsingSdl?"GAMEPAD":controller.Connected?"XINPUT":"KEYBOARD",audio.Muted);
        e.Graphics.Clear(BackColor);
        e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
        e.Graphics.DrawImage(scene.Canvas,Viewport());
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
        bool title=round.State==ScreenState.Title;
        if(y<27 && x>=589 && x<616) audio.Muted=!audio.Muted;
        else if((y<27 && x>=616 && title) || (y>=335 && x>540 && !title)) ToggleScreen();
        else if((!title && ((y<27 && x>=616) || (y>=335 && x>411))) ||
                (title && y>=96 && y<=131 && x>=200 && x<=440) ||
                round.State==ScreenState.Paused || round.State==ScreenState.End) round.StartOrPause();
        else if(y>=27 && y<335) {
            round.Aim(Scene.MouseLane(x,y,title));
            mouseFiring=true;
            round.Shoot();
        }
    }
    protected override void OnMouseMove(MouseEventArgs e) {
        if(!mouseFiring) return;
        var v=Viewport();
        if(!v.Contains(e.Location)) return;
        int x=(e.X-v.X)*640/v.Width, y=(e.Y-v.Y)*360/v.Height;
        if(y>=27 && y<335) round.Aim(Scene.MouseLane(x,y,round.State==ScreenState.Title));
    }
    protected override void OnMouseUp(MouseEventArgs e) {
        if(e.Button==MouseButtons.Left) mouseFiring=false;
    }
    protected override void OnMouseCaptureChanged(EventArgs e) {
        if(!Capture) mouseFiring=false;
        base.OnMouseCaptureChanged(e);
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
            case Keys.D1: case Keys.D2: case Keys.D3: case Keys.D4: case Keys.D5:
                round.Aim(e.KeyCode-Keys.D1); break;
            case Keys.Up: case Keys.W: round.Aim(2); break;
            case Keys.Left: case Keys.A: round.Aim(round.Lane-1); break;
            case Keys.Right: case Keys.D: round.Aim(round.Lane+1); break;
            case Keys.Enter: round.StartOrPause(); break;
            case Keys.Space: round.Shoot(); break;
            case Keys.F11: ToggleScreen(); break;
            case Keys.M: audio.Muted = !audio.Muted; break;
            case Keys.Escape:
                if (full) ToggleScreen();
                else if (round.State==ScreenState.Playing) round.StartOrPause();
                else if (round.State!=ScreenState.Title) round.Practice();
                else {
                    Log("Exit requested with Escape");
                    Close();
                }
                break;
        }
    }
    protected override void Dispose(bool disposing) {
        if (disposing) { timer.Dispose(); controller.Dispose(); scene.Dispose(); }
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
