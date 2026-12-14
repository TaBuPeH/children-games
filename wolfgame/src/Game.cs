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
    static readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EggShift");
    double previous;
    Rectangle window;
    FormWindowState beforeFull;
    bool full, active;

    public Game() {
        Text = "Egg Shift";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        var area = Screen.PrimaryScreen.WorkingArea;
        int scale = Math.Max(1, Math.Min(3,Math.Min((area.Width-40)/480,(area.Height-70)/270)));
        ClientSize = new Size(480*scale,270*scale);
        MinimumSize = new Size(496,309);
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
            controller.ReleaseSdl();
            if (round.State == ScreenState.Playing) round.StartOrPause();
            Invalidate();
        };
        timer.Start();
    }

    void Tick(object source, EventArgs e) {
        double now = clock.Elapsed.TotalSeconds;
        double dt = Math.Min(.07,now-previous);
        previous = now;
        if (!active) return;
        bool hadPad = controller.Connected;
        int keys = controller.Poll(now);
        if (hadPad && !controller.Connected && round.State==ScreenState.Playing)
            round.StartOrPause();
        if ((keys & Controller.Start)!=0) round.StartOrPause();
        if ((keys & Controller.Mute)!=0) audio.Muted = !audio.Muted;
        if ((keys & (15 | Controller.Up | Controller.Down | Controller.Left | Controller.Right))!=0)
            round.Aim(Controller.Select(round.Lane,keys));
        round.Step(dt);
        Invalidate();
    }

    Rectangle Viewport() {
        double scale = Math.Min(ClientSize.Width/480.0,ClientSize.Height/270.0);
        int w = (int)(480*scale), h=(int)(270*scale);
        return new Rectangle((ClientSize.Width-w)/2,(ClientSize.Height-h)/2,w,h);
    }
    protected override void OnPaint(PaintEventArgs e) {
        scene.Draw(round,clock.Elapsed.TotalSeconds,controller.Connected,audio.Muted,controller.Bluetooth,controller.Steam);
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
        int x = (e.X-v.X)*480/v.Width, y = (e.Y-v.Y)*270/v.Height;
        if (y >= 254) {
            if (x>=Scene.FullscreenX) ToggleScreen();
            else if (x>=Scene.SoundX) audio.Muted = !audio.Muted;
            else if (round.State==ScreenState.Playing) round.StartOrPause();
        } else if (round.State!=ScreenState.Playing) round.StartOrPause();
        else round.Aim((x<240 ? 0 : 2) + (y<128 ? 0 : 1));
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
            case Keys.Q: round.Aim(0); break;
            case Keys.A: round.Aim(1); break;
            case Keys.P: round.Aim(2); break;
            case Keys.L: round.Aim(3); break;
            case Keys.Up: round.Aim(round.Lane & ~1); break;
            case Keys.Down: round.Aim(round.Lane | 1); break;
            case Keys.Left: round.Aim(round.Lane & ~2); break;
            case Keys.Right: round.Aim(round.Lane | 2); break;
            case Keys.Enter:
            case Keys.Space: round.StartOrPause(); break;
            case Keys.F11: ToggleScreen(); break;
            case Keys.M: audio.Muted = !audio.Muted; break;
            case Keys.Escape:
                if (full) ToggleScreen();
                else if (round.State==ScreenState.Playing) round.StartOrPause();
                else if (round.State!=ScreenState.Title) round.State=ScreenState.Title;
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
