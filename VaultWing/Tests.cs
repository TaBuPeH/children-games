using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;

static class Tests {
    static void Check(bool ok,string what) {
        if (!ok) throw new Exception(what);
    }
    // SDL_VirtualJoystickDesc has a fixed header followed by 12 optional
    // pointers. This virtual device exists only inside this test process.
    [StructLayout(LayoutKind.Sequential)]
    struct VirtualPad {
        public uint Size;
        public ushort Type, Padding, Vendor, Product, Axes, Buttons, Balls, Hats, Touchpads, Sensors;
        public uint Reserved, ButtonMask, AxisMask;
        public IntPtr Name, TouchpadInfo, SensorInfo, Data, Update, Player, Rumble, Triggers, Led, Effect, Enable, Cleanup;
    }
    const CallingConvention Cdecl = CallingConvention.Cdecl;
    [DllImport("SDL3.dll", CallingConvention=Cdecl)] static extern uint SDL_AttachVirtualJoystick(ref VirtualPad pad);
    [DllImport("SDL3.dll", CallingConvention=Cdecl)] static extern byte SDL_DetachVirtualJoystick(uint id);
    [DllImport("SDL3.dll", CallingConvention=Cdecl)] static extern IntPtr SDL_OpenJoystick(uint id);
    [DllImport("SDL3.dll", CallingConvention=Cdecl)] static extern void SDL_CloseJoystick(IntPtr joystick);
    [DllImport("SDL3.dll", CallingConvention=Cdecl)] static extern byte SDL_SetJoystickVirtualButton(IntPtr joystick,int index,byte down);
    [DllImport("SDL3.dll", CallingConvention=Cdecl)] static extern byte SDL_SetJoystickVirtualAxis(IntPtr joystick,int axis,short value);
    [DllImport("SDL3.dll", CallingConvention=Cdecl)] static extern byte SDL_GetHintBoolean(string name,byte fallback);

    static void VirtualGamepad() {
        using (var sdl = new SdlPad())
        using (var controller = new Controller()) {
            Check(sdl.Initialize(),"SDL runtime and gamepad subsystem");
            Check(SDL_GetHintBoolean("SDL_JOYSTICK_HIDAPI_STEAM",0)!=0,"Steam HID driver enabled");
            var desc = new VirtualPad { Size=(uint)Marshal.SizeOf(typeof(VirtualPad)), Type=1, Axes=6, Buttons=15 };
            foreach (ushort product in new ushort[]{0x1102,0x1302,0x0ce6}) {
                desc.Vendor = product==0x0ce6 ? (ushort)0x054c : (ushort)0x28de;
                desc.Product = product;
                uint id = SDL_AttachVirtualJoystick(ref desc);
                Check(id!=0,"attach virtual joystick");
                var stick = SDL_OpenJoystick(id);
                try {
                    Check(stick!=IntPtr.Zero && sdl.OpenDevice(id),"open virtual gamepad");
                    Check(sdl.Steam==(desc.Vendor==0x28de),"identify Steam model "+product.ToString("X4"));
                    Controller.State state;
                    Check(sdl.Read(out state) && controller.Edges(state)==0,"neutral virtual gamepad");
                    for(int i=0;i<5;i++) {
                        SDL_SetJoystickVirtualAxis(stick,0,AxisX(i));
                        SDL_SetJoystickVirtualAxis(stick,1,(short)-AxisY(i));
                        Check(sdl.Read(out state) && Controller.Select(-1,controller.Edges(state))==i,"SDL lane "+i);
                        SDL_SetJoystickVirtualAxis(stick,0,0);
                        SDL_SetJoystickVirtualAxis(stick,1,0);
                        Check(sdl.Read(out state) && controller.Edges(state)==0,"SDL stick return");
                    }
                    int[] buttons = {6,4,9,10,11,13,14};
                    int[] keys = {Controller.Start,Controller.Mute,4,8,1,4,8};
                    for(int i=0;i<buttons.Length;i++) {
                        SDL_SetJoystickVirtualButton(stick,buttons[i],1);
                        Check(sdl.Read(out state) && controller.Edges(state)==keys[i],"SDL button "+buttons[i]);
                        Check(sdl.Read(out state) && controller.Edges(state)==0,"SDL held");
                        SDL_SetJoystickVirtualButton(stick,buttons[i],0);
                        Check(sdl.Read(out state) && controller.Edges(state)==0,"SDL release");
                    }
                } finally {
                    SDL_CloseJoystick(stick);
                    SDL_DetachVirtualJoystick(id);
                }
                Controller.State disconnected;
                Check(!sdl.Read(out disconnected) && !sdl.Connected,"SDL unplug");
            }
        }
        Console.WriteLine("SDL virtual gamepad movement, controls and reconnect passed.");
    }

    static short AxisX(int i) {return (short)Math.Round(Math.Sin((i-2)*Math.PI/4)*30000);}
    static short AxisY(int i) {return (short)Math.Round(Math.Cos((i-2)*Math.PI/4)*30000);}
    static void Snapshot(Scene scene, Round round, string name, string device="8BITDO BT") {
        scene.Draw(round,device,false);
        using (var frame = new Bitmap(1280,720))
        using (var g = Graphics.FromImage(frame)) {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(scene.Canvas,0,0,1280,720);
            frame.Save("checks/"+name+".png",ImageFormat.Png);
        }
    }
    const double Dt=1.0/120;
    static void Sim(Round r,double seconds) {
        for(int i=0;i<(int)Math.Round(seconds/Dt);i++) r.Step(Dt);
    }
    static void Screens() {
        var r=new Round(new Random(34));
        using(var scene=new Scene()) {
            PlaneAngles(scene);
            var opening=new Round(new Random(7));
            opening.StartOrPause();
            Sim(opening,.70); Snapshot(scene,opening,"Incoming");
            Sim(opening,.15); Snapshot(scene,opening,"Clash");
            Snapshot(scene,r,"Title");
            Sim(r,8); Snapshot(scene,r,"Practice","KEYBOARD");
            r.StartOrPause(); Sim(r,11); Snapshot(scene,r,"Early","KEYBOARD");
            r.Aliens.Clear(); r.Shots.Clear(); r.Width=2; r.Aim(1);
            r.Aliens.Add(new Alien(0,Species.Centipede,.34){SwitchAt=.45});
            r.Aliens.Add(new Alien(1,Species.Mite,.18){Gift=Power.Rapid});
            r.Aliens.Add(new Alien(2,Species.Beetle,.52));
            r.Aliens.Add(new Alien(3,Species.Spider,.28){SwitchAt=.55});
            r.Aliens.Add(new Alien(4,Species.Beetle,.16){Gift=Power.Rocket});
            r.Aliens.Add(new Alien(4,Species.Mite,.54));
            r.Aliens.Add(new Alien(2,Species.Orb,.70));
            r.Shots.Add(new Pulse{Lane=1,Progress=.54}); r.Shots.Add(new Pulse{Lane=2,Progress=.84});
            Snapshot(scene,r,"Flight");
            r.StartOrPause(); Snapshot(scene,r,"Pause","KEYBOARD");
            r.StartOrPause();
            r.Shots.Add(new Pulse{Lane=4,Progress=.17});
            Sim(r,.48); Snapshot(scene,r,"Rocket");
            Sim(r,.45); Snapshot(scene,r,"Blast");
            Sim(r,120); Snapshot(scene,r,"End");
        }
    }

    static void PlaneAngles(Scene scene) {
        var r=new Round(new Random(22));
        using(var sheet=new Bitmap(5*180,2*156))
        using(var g=Graphics.FromImage(sheet)) {
            g.InterpolationMode=InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            for(int mode=0;mode<2;mode++) {
                if(mode==1) r.StartOrPause();
                for(int lane=0;lane<5;lane++) {
                    r.Aim(lane);
                    scene.Draw(r,"KEYBOARD",false);
                    g.DrawImage(scene.Canvas,new Rectangle(lane*180,mode*156,180,156),
                                new Rectangle(275,257,90,78),GraphicsUnit.Pixel);
                    double angle=Math.Atan2((lane-2)*106,301-(mode==0?172:76));
                    // Track the nose, orange wingtip stripes and both engine flames.
                    foreach(var offset in new[]{new Point(0,-29),new Point(-28,3),new Point(28,3),
                                                new Point(-12,20),new Point(12,20)}) {
                        int x=320+(int)Math.Round(offset.X*Math.Cos(angle)-offset.Y*Math.Sin(angle));
                        int y=301+(int)Math.Round(offset.Y*Math.Cos(angle)+offset.X*Math.Sin(angle));
                        Color pixel=scene.Canvas.GetPixel(x,y);
                        bool match=offset.Y==3 ? pixel.R>235 && pixel.G<150 && pixel.B<70 :
                                   pixel.B>225 && pixel.G>170 && (offset.Y==20 || pixel.R>225);
                        Check(match,"plane orientation "+mode+"/"+lane+" at "+offset+" "+pixel);
                    }
                }
            }
            sheet.Save("checks/PlaneAngles.png",ImageFormat.Png);
        }
    }

    static void Controls() {
        using(var controller=new Controller()) {
            Check(Marshal.SizeOf(typeof(Controller.State))==16,"XInput struct");
            for(int i=0;i<5;i++) {
                var state=new Controller.State{LX=AxisX(i),LY=AxisY(i)};
                Check(Controller.Select(-1,controller.Edges(state))==i,"XInput pointing "+i);
                Check(controller.Edges(state)==0,"held steady");
                Check(controller.Edges(new Controller.State{RX=30000,RY=30000})==0,"ignore right stick");
                var bt=Ultimate2.Decode(0,65535,(uint)(32768+AxisX(i)),(uint)(32767-AxisY(i)),0,65535);
                Check(Controller.Select(-1,controller.Edges(bt))==i,"Bluetooth pointing "+i);
                Check(controller.Edges(new Controller.State{LX=5000,LY=-4000})==0,"rest");
                Check(Scene.MouseLane(320+(i-2)*106,76,false)==i,"click");
            }
            Check(controller.Edges(Ultimate2.Decode(1<<11,65535,32768,32768,0,0))==Controller.Start,"BT start");
            Check(controller.Edges(Ultimate2.Decode(1<<10,65535,32768,32768,0,0))==Controller.Mute,"BT select");
            Check(Controller.Select(3,controller.Edges(new Controller.State{LY=24000}))==2,"centre");
            Check(controller.Edges(new Controller.State{LX=10800,LY=24000})==0,"hysteresis");
            Check(Controller.Select(2,controller.Edges(new Controller.State{LX=24000,LY=24000}))==3,"diagonal");
        }
        Console.WriteLine("XInput, 8BitDo Bluetooth, mouse and stick stability passed.");
    }
    static Round Clean() {
        var r=new Round(new Random(5));
        r.StartOrPause(); r.Step(Dt);
        r.Shots.Clear(); r.Aliens.Clear();
        return r;
    }
    static void Strike(Round r,Power power) {
        r.Aliens.Add(new Alien(0,Species.Beetle,.4){Gift=power});
        r.Shots.Add(new Pulse{Lane=0,Progress=.41});
        r.Step(Dt);
    }
    static void Impact(Round r) {
        r.Aliens.Add(new Alien(4,Species.Beetle,1)); r.Step(Dt);
    }
    static void Gameplay() {
        var r=new Round(new Random(7));
        Sim(r,400);
        Check(r.State==ScreenState.Title && r.Hearts==5 && r.Score==0 && r.Speed==1.0/14,"free practice");
        r.Aim(1); r.StartOrPause(); Sim(r,.6);
        Check(r.Aliens.Count==2 && r.Shots.Count==1 && r.Shots[0].Lane==1,"opening volley");
        var first=r.Aliens[0];
        var orb=r.Aliens[1];
        Check(orb.Kind==Species.Orb && orb.Progress<.2 && orb.Lane==1,"early return fire");
        Sim(r,.25);
        Check(r.Shots.Count==0 && r.Aliens.Count==1 && r.Aliens[0]==first && r.Score==5,
              "one orb absorbs one shot, leaving the shooter alive");
        Check(r.Sparks.Count==1 && r.Sparks[0].Clash && r.Sparks[0].Progress<.25,"visible early collision");
        Sim(r,.08);
        Check(r.Shots.Count==1 && r.Aliens.Count==1,"unchanged second shot timing");
        Sim(r,.30);
        Check(r.Aliens.Count==2 && r.Shots.Count==1,"faster second spawn");
        Sim(r,.70);
        Check(!r.Aliens.Contains(first) && r.Score==15,"next shot clears shooter");
        r=Clean();
        var bug=new Alien(0,Species.Beetle,0);
        var worm=new Alien(0,Species.Centipede,0);
        var spider=new Alien(4,Species.Spider,0);
        r.Aliens.Add(bug); r.Aliens.Add(worm); r.Aliens.Add(spider);
        Sim(r,.86);
        Check(spider.Jump>.9 && spider.Covers(3) && spider.Covers(4),"spider leaps");
        Check(spider.Progress<.075,"early jump");
        Sim(r,.74);
        Check(spider.Lane==3 && bug.Lane==0,"spider landed, beetle stayed");
        Check(worm.Moving && worm.Covers(1) && Math.Abs(worm.Progress-2*bug.Progress)<.00001,"double speed");
        Sim(r,.55);
        Check(worm.Lane==1,"centipede changes lane");
        r=Clean();
        var shooter=new Alien(1,Species.Mite,.3){FireAt=.3};
        r.Aliens.Add(shooter); Sim(r,.5);
        Check(r.Aliens.Count==2 && r.Aliens[1].Kind==Species.Orb,"fires an orb");
        r.Shots.Add(new Pulse{Lane=1,Progress=r.Aliens[1].Progress});
        r.Step(Dt);
        Check(r.Aliens.Count==1 && r.Aliens[0]==shooter && r.Score==5,"intercept orb");
        r=Clean();
        r.Aliens.Add(new Alien(1,Species.Orb,.3));
        r.Aliens.Add(new Alien(1,Species.Beetle,.29));
        r.Shots.Add(new Pulse{Lane=1,Progress=.31});
        r.Shots.Add(new Pulse{Lane=0,Progress=.31});
        r.Step(Dt);
        Check(r.Aliens.Count==1 && r.Aliens[0].Kind==Species.Beetle && r.Shots.Count==1 &&
              r.Shots[0].Lane==0 && r.Sparks[0].Clash,"interception takes priority in its own lane");
        var odds=new int[4];
        for(int i=0;i<120;i++) odds[(int)Round.Reward(i)]++;
        Check(odds[1]==8 && odds[2]==4 && odds[3]==0,"rocket uses a timer, not random loot odds");
        r=Clean();
        int high=0;
        r.Store=delegate(int score) {high=score;};
        Strike(r,Power.Rapid); Strike(r,Power.Rapid);
        Check(Math.Abs(r.FireRate-1.20)<.0001 && high==20,"two +0.10 upgrades and store");
        Strike(r,Power.Spread);
        Check(r.Width==2,"spread");
        for(int i=0;i<5;i++) {
            r.Aim(i); int n=0;
            for(int j=0;j<5;j++) if(r.Active(j)) n++;
            Check(n==2 && r.Active(i),"spread stays in view");
        }
        Impact(r);
        Check(r.Width==1 && r.Hearts==5,"extra lane absorbs hit");
        double reduced=1.20*.9;
        Check(Math.Abs(r.FireRate-reduced)<.0001,"remove ten percent of attack speed");
        Impact(r);
        Check(r.Hearts==5 && Math.Abs(r.FireRate-reduced)<.0001,"recovery shield");
        r.Grace=0; Impact(r);
        Check(r.Hearts==4 && Math.Abs(r.FireRate-reduced)<.0001,"heart loss alone leaves fire rate intact");
        for(int i=0;i<35;i++) Strike(r,Power.Rapid);
        Check(r.FireRate==2,"fire rate cap");
        for(int i=0;i<5;i++) Strike(r,Power.Spread);
        Check(r.Width==3,"regular spread leaves two lanes to aim for");
        r=Clean();
        r.Width=2;
        // Lose the bonus halfway through the 0.9s cycle. The remaining 0.45s becomes 0.5s.
        Sim(r,.45-2*Dt); Impact(r);
        Sim(r,.48);
        Check(r.Shots.Count==0,"penalty delays next shot immediately");
        Sim(r,.05);
        Check(r.Shots.Count==1,"one shot on the reduced schedule");
        r.Grace=0; r.Width=2; Impact(r);
        Check(Math.Abs(r.FireRate-.81)<.0001,"second lane loss removes ten percent of current rate");
        r=Clean();
        Strike(r,Power.Rocket);
        for(int i=0;i<5;i++) r.Aliens.Add(new Alien(i,Species.Beetle,.5));
        r.Aliens.Add(new Alien(1,Species.Orb,.25));
        Sim(r,.4);
        Check(r.Aliens.Count==6 && r.RocketLeft>0 && !r.Active(0),"rocket in flight");
        r.StartOrPause(); double left=r.RocketLeft;
        Sim(r,10);
        Check(r.RocketLeft==left,"pause freezes rocket");
        r.StartOrPause(); Sim(r,.4);
        Check(r.RocketLeft==0 && r.BlastLeft>0 && r.Aliens.Count==0 && r.Score==65,
              "blast scores and clears all five lanes including incoming fire");
        r.Aliens.Add(new Alien(4,Species.Beetle,.1));
        Sim(r,.2);
        Check(r.Aliens.Count==1 && r.BlastLeft>0 && r.Shots.Count==1,"one clear, regular fire continues");
        r=Clean(); r.Hearts=1;
        Impact(r); Check(r.State==ScreenState.End,"end");
        r.StartOrPause(); Check(r.Hearts==5 && r.State==ScreenState.Playing,"restart");
        Sim(r,45);
        Check(r.Speed>1.0/14 && r.State==ScreenState.Playing,"gentle first sector");
        Console.WriteLine("Fire timing, movement, interception, upgrades, damage, practice and restart passed.");
    }

    static void SpawnTiming() {
        var r=new Round(new Random(18));
        Sim(r,180);
        Check(r.SpawnGap==1.2,"practice stays at opening pace");
        r.StartOrPause();
        double last=-1;
        int[] counts=new int[4], carriers=new int[4];
        double[] gaps={1.2,.95,.8,.7,.7};
        for(int tick=0;tick<120*120;tick++) {
            if(tick==45*120) {
                r.StartOrPause();
                double gap=r.SpawnGap;
                Sim(r,30);
                Check(r.SpawnGap==gap,"pause freezes spawn progression");
                r.StartOrPause();
            }
            // Prevent in-flight shots from removing an alien on the tick it spawns.
            r.Shots.Clear();
            r.Step(Dt);
            if(r.Aliens.Count==0) continue;
            counts[tick/(30*120)]++;
            if(r.Aliens[0].Gift==Power.Rocket) carriers[tick/(30*120)]++;
            if(last>=0) {
                int window=(int)(last/30);
                double expected=gaps[window]+(gaps[window+1]-gaps[window])*(last%30)/30;
                Check(Math.Abs(r.Elapsed-last-expected)<Dt*1.1,"spawn interval after "+last+" actual "+(r.Elapsed-last)+" expected "+expected);
            }
            last=tick==0 ? 0 : r.Elapsed;
            r.Aliens.Clear();
        }
        Check(counts[0]<counts[1] && counts[1]<counts[2] && counts[2]<counts[3] &&
              Math.Abs(counts[3]-30/.7)<1 && r.SpawnGap==.7,"spawn ramp and cap");
        foreach(int n in carriers) Check(n==1,"one rocket carrier per 30s");
        Console.WriteLine("Spawns per 30s: "+string.Join(", ",counts));
        r.Practice(); r.StartOrPause();
        Check(r.SpawnGap==1.2,"new flight resets spawn pace");
    }

    static void LongRun() {
        var r=Clean();
        using(var scene=new Scene()) {
            var clock=Stopwatch.StartNew();
            int frames=0, peak=0;
            for(int i=0;i<120*600;i++) {
                if(i%36==0) {
                    Alien lead=null;
                    foreach(var a in r.Aliens) if(lead==null || a.Progress>lead.Progress) lead=a;
                    if(lead!=null) r.Aim(lead.Lane);
                }
                r.Step(Dt);
                peak=Math.Max(peak,r.Aliens.Count);
                if(i%80==0) {scene.Draw(r,"STEAM",false); frames++;}
                if(i==120*64) Snapshot(scene,r,"Run","STEAM");
                Check(r.Aliens.Count<25 && r.Shots.Count<40 && r.Width>=1 && r.Width<=Round.MaxWidth,"bounded wave");
                Check(r.State==ScreenState.Playing,"player survives");
            }
            Check(r.Score>3000 && r.Speed==3.0/14,"ten minutes at increasing speed");
            Console.WriteLine("600 simulated seconds, score {0}, {1} frames in {2} ms.",r.Score,frames,clock.ElapsedMilliseconds);
            Console.WriteLine("Peak aliens and orbs on screen: "+peak);
        }
        using(var game=new Game())
        using(var b=new Bitmap(game.ClientSize.Width,game.ClientSize.Height))
            game.DrawToBitmap(b,game.ClientRectangle);
    }
    [STAThread] static int Main() {
        try {
            Controls();
            VirtualGamepad();
            Gameplay();
            SpawnTiming();
            Screens();
            LongRun();
            return 0;
        } catch(Exception e) { Console.WriteLine(e); return 1; }
    }
}
