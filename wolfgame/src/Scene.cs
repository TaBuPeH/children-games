using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Collections.Generic;

sealed class Scene : IDisposable {
    public const int SoundX = 170, FullscreenX = 310;
    public readonly Bitmap Canvas = new Bitmap(480, 270);
    readonly Graphics g;
    readonly Dictionary<string,Bitmap> art = new Dictionary<string,Bitmap>();
    readonly Brush ink = new SolidBrush(Color.FromArgb(33,27,60));
    readonly Brush panel = new SolidBrush(Color.FromArgb(54,44,86));
    readonly Brush honey = new SolidBrush(Color.FromArgb(255,195,66));
    readonly Brush white = new SolidBrush(Color.FromArgb(255,246,216));
    readonly Brush red = new SolidBrush(Color.FromArgb(208,65,57));
    readonly Brush fur = new SolidBrush(Color.FromArgb(87,105,152));
    readonly Brush shade = new SolidBrush(Color.FromArgb(59,65,110));
    readonly Brush shadow = new SolidBrush(Color.FromArgb(140,32,28,64));
    readonly string[] keyboard = {"Q","A","P","L"};
    public Scene() {
        g = Graphics.FromImage(Canvas);
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        var asm = Assembly.GetExecutingAssembly();
        foreach (string name in asm.GetManifestResourceNames()) {
            if (!name.EndsWith(".png")) continue;
            using (var stream = asm.GetManifestResourceStream(name))
            using (var image = new Bitmap(stream)) {
                string key = name.Substring(0, name.Length - 4);
                art[key] = new Bitmap(image);
                if (key == "hen" || key == "wolf") {
                    var flip = new Bitmap(image);
                    flip.RotateFlip(RotateFlipType.RotateNoneFlipX);
                    art[key+"R"] = flip;
                }
            }
        }
    }

    void Stamp(string key, int x, int y) { g.DrawImageUnscaled(art[key], x,y); }
    void Box(Brush brush, int x, int y, int w, int h) { g.FillRectangle(brush,x,y,w,h); }
    void Sign(Brush color, int x, int y, int w, int h) {
        Box(ink,x+3,y,w-6,h+2); Box(ink,x,y+3,w,h-4);
        Box(color,x+3,y+2,w-6,h-4); Box(color,x+2,y+3,w-4,h-6);
    }
    void Text(string s, int cx, int y, int scale = 1, string color = "light") {
        int x = cx - (s.Length * 6 - 1) * scale / 2;
        foreach (char c in s) {
            g.DrawImage(art[color],new Rectangle(x,y,5*scale,7*scale),
                        (c-32)*6,0,5,7,GraphicsUnit.Pixel);
            x += 6 * scale;
        }
    }
    void Spark(int x,int y,int r) {
        Box(honey,x-r,y,r*2+1,1); Box(honey,x,y-r,1,r*2+1); Box(white,x,y,1,1);
    }
    void StickArrow(int lane, int x, int y, Brush color) {
        int dx = lane<2 ? -1 : 1, dy = lane%2==0 ? -1 : 1;
        for (int i=-5; i<=5; i++) Box(color,x+dx*i-1,y+dy*i-1,3,3);
        Box(color,x+(dx<0 ? -6 : -3),y+5*dy-1,10,3);
        Box(color,x+5*dx-1,y+(dy<0 ? -6 : -3),3,10);
    }
    static int Side(int lane, int x) { return lane < 2 ? x : 480-x; }
    static int Height(int lane) { return (lane%2)*80; }
    void DrawEgg(int lane, double t, bool gold) {
        double ramp = Math.Min(1, t / .86), fall = Math.Max(0,(t-.86)/.14);
        int x = Side(lane, (int)Math.Round(54 + ramp*110 + fall*15));
        int y = Height(lane) + (int)Math.Round(71 + 34*ramp + 6*fall + 13*fall*fall);
        Stamp(gold ? "gold" : "egg",x-8,y-10);
        if (gold) { Spark(x-10,y-6,3); Spark(x+9,y+3,2); }
    }
    void Wolf(int lane, double time, bool caught) {
        int direction = lane < 2 ? -1 : 1;
        int x = Side(lane,179), y = 128+Height(lane)-(caught ? 3 : 0);
        int bob = (int)Math.Round(Math.Sin(4*time)*1.3);
        g.FillEllipse(shadow,191,221,100,14);
        Stamp(direction<0 ? "wolf" : "wolfR",direction<0 ? 188 : 176,113+bob);
        bool top = lane%2==0;
        int ex = x-direction*(top ? 9 : 19), ey=y+(top ? 26 : 9);
        var arm = new[]{new Point(Side(lane,231),190+bob),
                        new Point(Side(lane,top?200:216),top?184:207),new Point(ex,ey)};
        for (int i=0;i<3;i++) {
            using (var p = new Pen(i==0 ? ink : i==1 ? shade : fur, 18-4*i)) {
                p.StartCap=p.EndCap=LineCap.Round;
                p.LineJoin=LineJoin.Round;
                g.DrawLines(p,arm);
            }
        }
        g.FillEllipse(ink,ex-10,ey-8,21,19);
        g.FillEllipse(white,ex-8,ey-6,17,15);
        Stamp("basket",x-26,y);
    }

    void Hud(Round round) {
        Sign(panel,7,3,111,21);
        Text("SCORE",32,10);
        Text(round.Score.ToString("D5"),80,7,2,"yellow");
        Sign(panel,361,3,111,21);
        Text("LIVES",385,10);
        for (int i=0; i<round.Lives; i++) Stamp("heart",406+20*i,5);
        Sign(panel,170,3,140,21);
        Text("BEST "+round.Best.ToString("D5"),209,10,1,"yellow");
        Text("RUN "+round.Streak,274,10);
    }

    public void Draw(Round round, double time, bool connected, bool mute, bool bluetooth=false, bool steam=false) {
        bool title = round.State == ScreenState.Title;
        bool playing = round.State == ScreenState.Playing;
        bool paused = round.State == ScreenState.Paused;
        double t = title ? time : round.Elapsed;
        Stamp("farm",0,0);
        for (int i=0;i<14;i++) {
            int x = 70 + (i*127)%340, y = 26 + (i*73)%64;
            if (Math.Sin(time*2.7+i*47)>.75) Spark(x,y,1);
        }
        for (int i=0;i<4;i++) {
            int nod = (int)Math.Round(Math.Sin(3*t+i*9));
            Stamp(i<2 ? "hen" : "henR",i<2 ? 11 : 429,44+Height(i)+nod);
        }
        double demoTime = time * Round.EggPace;
        bool demo = title && !round.Practicing;
        int lane = demo ? (int)(demoTime/1.1)%4 : round.Lane;
        if (title) {
            if (demo) for (int i=0;i<4;i++) DrawEgg(i,((demoTime+3.3-i*1.1)%4.4)/4.4,i==2);
        } else {
            foreach (Egg egg in round.Eggs) DrawEgg(egg.Lane,egg.Progress,egg.Golden);
        }
        for (int i=0;i<4;i++) {
            bool active = i==lane;
            int x = Side(i,96), y = 47+Height(i);
            Sign(active ? honey : panel,x-16,y,32,21);
            if (connected) StickArrow(i,x,y+10,active ? ink : white);
            else Text(keyboard[i],x,y+4,2,active?"dark":"light");
        }
        Wolf(lane,t,title ? demo && demoTime%1.1<.15 : round.Points>0 && round.Flash>.23);
        if (playing && round.Flash>0) {
            int x=Side(round.FlashLane,184), y=Height(round.FlashLane)+90+(int)(round.Flash*40);
            Sign(round.Points>0 ? panel : red,x-19,y,38,16);
            Text(round.Points==0 ? "MISS" : "+"+round.Points,x,y+5,1,round.Points==0?"light":"yellow");
            if (round.Healed) Stamp("heart",x-9,y-19);
            if (round.Points>0) { Spark(x-22,y+12,3); Spark(x+24,y+2,2); }
        }
        if (title) {
            Stamp("logo",115,13+(int)Math.Round(Math.Sin(time*2)*2));
            Sign(panel,154,73,172,18);
            Text(round.Practicing ? "PRACTICE" : connected ? "TRY THE LEFT STICK" : "CATCH THE FALLING EGGS",240,79,1,"yellow");
        } else Hud(round);
        if (!playing && !title) {
            Sign(panel,145,48,190,57);
            Text(paused ? "PAUSED" : "SHIFT OVER",240,58,2,"yellow");
            if (paused && connected) Text("LEFT STICK ALL DIRECTIONS",240,83);
            else if (paused) Text("GOLD EGGS RESTORE A HEART",240,83);
            else Text((round.NewRecord ? "NEW BEST  " : "SCORE  ")+round.Score,240,82);
        }
        if (!playing) {
            string key = steam ? "START" : connected ? "+" : "ENTER";
            string action = title ? "PLAY" : paused ? "RESUME" : "RETRY";
            string prompt = key+" TO "+action;
            int width = prompt.Length*12+30;
            Sign(honey,240-width/2,225,width,25);
            Text(prompt,240,231,2,"dark");
        }
        Box(ink,0,254,480,16);
        string hint = connected ? (bluetooth ? "8BITDO BT" : "GAMEPAD") + "   + PAUSE" : "KEYBOARD   SPACE PAUSE";
        if (!playing) hint = connected ? (bluetooth ? "8BITDO BLUETOOTH" : "GAMEPAD CONNECTED") : "Q A / P L    OR ARROWS";
        if (steam) hint = playing ? "STEAM   START PAUSE" : "STEAM CONTROLLER";
        Text(hint,SoundX/2,259);
        Text((steam?"BACK ":connected?"- ":"M ") + (mute?"SOUND OFF":"SOUND ON"),(SoundX+FullscreenX)/2,259,1,"yellow");
        Text("F11 FULLSCREEN",(FullscreenX+480)/2,259);
    }
    public void Dispose() {
        foreach (var b in art.Values) b.Dispose();
        foreach (var b in new[]{ink,panel,honey,white,red,fur,shade,shadow}) b.Dispose();
        g.Dispose(); Canvas.Dispose();
    }
}
