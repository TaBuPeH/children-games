using System;
using System.IO;
using System.Xml;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;

static class Tests {
    static void Check(bool ok,string what) {
        if (!ok) throw new Exception(what);
    }
    static void Snapshot(Scene scene, Round round, string name, bool pad, bool bluetooth=false) {
        scene.Draw(round, .4, pad, false, bluetooth);
        using (var frame = new Bitmap(960,540))
        using (var g = Graphics.FromImage(frame)) {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(scene.Canvas,0,0,960,540);
            frame.Save("checks/"+name+".png",ImageFormat.Png);
        }
    }
    static void Pad() {
        using (var probe = new Controller()) {
            probe.Poll(0);
            Console.WriteLine("Controller detected: "+(probe.Bluetooth ? "8BitDo Bluetooth" :
                probe.Steam ? "Steam" : probe.UsingSdl ? "SDL" : probe.Connected ? "XInput" : "none"));
        }
        var pad = new Controller();
        Check(Marshal.SizeOf(typeof(Controller.State))==16,"XInput struct");
        var inputs = new[] {new Controller.State{ Buttons=256 },new Controller.State{LT=255},
            new Controller.State{ Buttons=512 },new Controller.State{RT=255},
            new Controller.State{ Buttons=16 },new Controller.State{ Buttons=32 }};
        for (int i=0;i<6;i++) {
            int edge=pad.Edges(inputs[i]);
            Check(edge==(1<<i),"pad button "+i);
            if (i<4) Check(Controller.Select(3-i,edge)==i,"lane mapping");
            Check(pad.Edges(inputs[i])==0,"held");
            pad.Edges(new Controller.State());
        }
        Check(Controller.Select(0,pad.Edges(new Controller.State{Buttons=10}))==3,"D-pad");
        Check(Controller.Select(3,pad.Edges(new Controller.State{LX=-25000,LY=25000}))==0,"stick");
        Check(pad.Edges(new Controller.State{LT=100})==2,"trigger");
        pad.Edges(new Controller.State{LT=45});
        Check(pad.Edges(new Controller.State{LT=75})==0,"trigger noise");
        var xml = new XmlDocument();
        xml.Load("NuPogodi.gamecontroller.amgp");
        string[] paths={"button[@index='10']","trigger[@index='1']/triggerbutton[@index='2']",
            "button[@index='11']","trigger[@index='2']/triggerbutton[@index='2']","button[@index='7']","button[@index='5']"};
        for (int i=0;i<paths.Length;i++) {
            var code=xml.SelectSingleNode("//set[@index='1']/"+paths[i]+"/slots/slot/code");
            Check(Convert.ToInt32(code.InnerText,16)=="QAPL12"[i],"browser profile");
        }
    }
    static void BluetoothAndSticks() {
        const uint center=32767, idle=65535;
        var pad = new Controller();
        var neutral = Ultimate2.Decode(0,idle,center,center,center,center);
        Check(pad.Edges(neutral)==0,"neutral Bluetooth report");
        int[] buttons = {6,8,7,9,11,10};
        int[] expected = {1,2,4,8,Controller.Start,Controller.Mute};
        for (int i=0;i<buttons.Length;i++) {
            var input = Ultimate2.Decode(1u<<buttons[i],idle,center,center,center,center);
            Check(pad.Edges(input)==expected[i],"Bluetooth button "+buttons[i]);
            Check(pad.Edges(input)==0,"Bluetooth held button");
            pad.Edges(neutral);
        }
        Check(Controller.Select(0,pad.Edges(Ultimate2.Decode(0,13500,center,center,center,center)))==3,"Bluetooth D-pad diagonal");
        pad.Edges(neutral);
        Check(pad.Edges(Ultimate2.Decode(0,idle,center,center,65535,0))==0,"ignore both axes of right stick");
        for(int lane=0;lane<4;lane++) {
            uint x=lane<2 ? 0u : 65535u, y=lane%2==0 ? 0u : 65535u;
            var bt=Ultimate2.Decode(0,idle,x,y,65535-x,65535-y);
            Check(Controller.Select(3-lane,pad.Edges(bt))==lane,"left stick Bluetooth corner "+lane);
            Check(pad.Edges(neutral)==0,"centering sticks keeps basket in place");
            var xi=new Controller.State { LX=(short)(lane<2 ? -24000 : 24000), LY=(short)(lane%2==0 ? 24000 : -24000) };
            Check(Controller.Select(3-lane,pad.Edges(xi))==lane,"left stick XInput corner "+lane);
            pad.Edges(neutral);
        }
        var held=new Controller.State { LX=24000 };
        Check(Controller.Select(1,pad.Edges(held))==3,"left stick preserves height");
        held.LY=22000;
        Check(Controller.Select(3,pad.Edges(held))==2,"vertical movement preserves side");
        held.Buttons=Controller.Start;
        Check(Controller.Select(1,pad.Edges(held))==2,"already aiming at round start");
        held.Buttons=0;
        held.LY=14000;
        pad.Edges(held);
        held.LY=17000;
        Check(pad.Edges(held)==0,"stick threshold jitter");
        pad.Edges(neutral);
        Check(pad.Edges(new Controller.State { RY=24000 })==0,"one-stick ignores right stick");
        Check(Controller.Select(3,pad.Edges(Ultimate2.Decode(0,idle,0,0,center,65535)))==0,"one-stick Bluetooth diagonal");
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
                    for (int lane=0;lane<4;lane++) {
                        SDL_SetJoystickVirtualAxis(stick,0,lane<2 ? short.MinValue : short.MaxValue);
                        SDL_SetJoystickVirtualAxis(stick,1,lane%2==0 ? short.MinValue : short.MaxValue);
                        Check(sdl.Read(out state) && Controller.Select(3-lane,controller.Edges(state))==lane,"SDL corner "+lane);
                        SDL_SetJoystickVirtualAxis(stick,0,0);
                        SDL_SetJoystickVirtualAxis(stick,1,0);
                        Check(sdl.Read(out state) && controller.Edges(state)==0,"SDL stick return");
                    }
                    int[] buttons = {6,4,9,10,11,12,13,14};
                    int[] keys = {Controller.Start,Controller.Mute,1,4,Controller.Up,Controller.Down,Controller.Left,Controller.Right};
                    for (int i=0;i<buttons.Length;i++) {
                        SDL_SetJoystickVirtualButton(stick,buttons[i],1);
                        Check(sdl.Read(out state) && controller.Edges(state)==keys[i],"SDL button "+buttons[i]);
                        Check(sdl.Read(out state) && controller.Edges(state)==0,"SDL held button");
                        SDL_SetJoystickVirtualButton(stick,buttons[i],0);
                        Check(sdl.Read(out state) && controller.Edges(state)==0,"SDL release");
                    }
                    SDL_SetJoystickVirtualAxis(stick,4,short.MaxValue);
                    SDL_SetJoystickVirtualAxis(stick,5,short.MaxValue);
                    Check(sdl.Read(out state) && controller.Edges(state)==10,"SDL triggers");
                    controller.Edges(new Controller.State());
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

    [STAThread] static void Main() {
        try {
            Pad();
            BluetoothAndSticks();
            VirtualGamepad();
            var round=new Round(new Random(34));
            int stored=0;
            round.Store = score=>stored=score;
            using (var scene=new Scene()) {
                Snapshot(scene,round,"Title",true);
                Snapshot(scene,round,"Bluetooth",true,true);
                scene.Draw(round,.4,true,false,false,true);
                scene.Canvas.Save("checks/Steam.png",ImageFormat.Png);
                scene.Draw(round,3.8,false,false); scene.Canvas.Save("checks/Lower.png",ImageFormat.Png);
                round.Aim(3);
                round.Step(30);
                Check(round.Practicing && round.Lane==3 && round.Eggs.Count==0 && round.Lives==3,"free practice");
                Snapshot(scene,round,"Practice",true,true);
                round.StartOrPause();
                Check(!round.Practicing && round.Lane==0,"start after practice");
                for(int i=0;i<130;i++) round.Step(1.0/60);
                Snapshot(scene,round,"Playing",false);
                round.StartOrPause();
                double age=round.Eggs[0].Age;
                round.Step(5);
                Check(round.Eggs[0].Age==age,"pause");
                Snapshot(scene,round,"Pause",true);
                Snapshot(scene,round,"BluetoothPause",true,true);
                round.StartOrPause();
                for(int i=0;i<2000 && round.State==ScreenState.Playing;i++) {
                    if(round.Eggs.Count>0) round.Aim(round.Eggs[0].Lane^1);
                    round.Step(1.0/60);
                }
                Check(round.Lives==0 && round.State==ScreenState.GameOver,"game over");
                Snapshot(scene,round,"End",false);
                round.StartOrPause();
                Check(round.Lives==3 && round.Score==0 && round.Eggs.Count==0,"retry");
                double last=0;
                int catches=0;
                for(int i=0;i<120000 && catches<500;i++) {
                    if(round.Eggs.Count>0) round.Aim(round.Eggs[0].Lane);
                    if (catches==1) round.Aim(round.Lane^1);
                    int score = round.Score, lives = round.Lives;
                    Egg first = round.Eggs.Count>0 ? round.Eggs[0] : null;
                    round.Step(1.0/60);
                    if (i==158) Check(Math.Abs(round.Eggs[0].Progress-.5)<.001,"first egg halfway after 2.65s");
                    if (i==345) Check(round.Eggs.Count==0,"gap after the first egg lands");
                    if (i==349) Check(round.Eggs.Count==1 && round.Eggs[0].Age<.06,"second spawn at 5.80s");
                    if (score==round.Score && lives==round.Lives) continue;
                    catches++;
                    Check(round.Elapsed-last>1.59,"spacing");
                    if (catches==1) Check(Math.Abs(round.Elapsed-5.3)<.02,"first arrival at 5.30s");
                    if (catches>90) {
                        Check(Math.Abs(first.Age-2.66)<.02,"fastest egg travel");
                        Check(Math.Abs(round.Elapsed-last-1.64)<.02,"fastest arrival interval");
                    }
                    last = round.Elapsed;
                    if(catches==2) Check(round.Lives==2 && round.Streak==0,"streak reset");
                    if(catches==7) Check(round.Points==3,"streak bonus");
                    if(catches==10) Check(round.Healed && round.Lives==3 && round.Points==5,"gold");
                    if(catches==55) Snapshot(scene,round,"Fast",true,true);
                }
                Check(catches==500 && stored==round.Score && round.Best==stored,"long play + best");
            }
            using (var game=new Game())
            using (var canvas=new Bitmap(game.Width,game.Height)) {
                game.DrawToBitmap(canvas,new Rectangle(0,0,game.Width,game.Height));
            }
            Console.WriteLine("Input, browser mapping, round, high score callback, rendering and window checks passed.");
        } catch(Exception e) { Console.Error.WriteLine(e); Environment.ExitCode=1; }
    }
}
