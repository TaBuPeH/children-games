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

    static void TwoPads() {
        using (var left=new SdlPad())
        using (var right=new SdlPad())
        using (var one=new Controller())
        using (var two=new Controller()) {
            Check(left.Initialize() && right.Initialize(),"two SDL sessions");
            var desc=new VirtualPad { Size=(uint)Marshal.SizeOf(typeof(VirtualPad)), Type=1, Axes=6, Buttons=15 };
            uint a=SDL_AttachVirtualJoystick(ref desc), b=SDL_AttachVirtualJoystick(ref desc);
            IntPtr pa=SDL_OpenJoystick(a), pb=SDL_OpenJoystick(b);
            try {
                Check(pa!=IntPtr.Zero && pb!=IntPtr.Zero,"virtual pair");
                // Exercise full discovery too when no real pad has priority on the host.
                one.Poll(0,two); two.Poll(0,one);
                if (one.UsingSdl && two.UsingSdl && one.DeviceId==a && two.DeviceId==b) {
                    SDL_SetJoystickVirtualButton(pa,2,1);
                    SDL_SetJoystickVirtualButton(pb,1,1);
                    Check(one.Poll(.1,two)==Controller.X && two.Poll(.1,one)==Controller.B,"game discovery separates players");
                    SDL_SetJoystickVirtualButton(pa,2,0);
                    SDL_SetJoystickVirtualButton(pb,1,0);
                    Console.WriteLine("Two virtual pads automatically assigned to P1 and P2.");
                }
                one.Release(); two.Release();
                Check(left.OpenDevice(a) && right.OpenDevice(b) && left.Id!=right.Id,"distinct gamepads");
                SDL_SetJoystickVirtualButton(pa,0,1);
                SDL_SetJoystickVirtualButton(pb,3,1);
                SDL_SetJoystickVirtualAxis(pa,0,24576);
                SDL_SetJoystickVirtualAxis(pb,0,-24576);
                Controller.State l,r;
                Check(left.Read(out l) && one.Edges(l)==Controller.A && one.Direction==1,"player one");
                Check(right.Read(out r) && two.Edges(r)==Controller.Y && two.Direction==-1,"player two");
                SDL_SetJoystickVirtualAxis(pb,1,32000);
                Check(right.Read(out r) && two.Edges(r)==0 && two.MenuDirection==4,"grid down");
                SDL_SetJoystickVirtualAxis(pb,1,-24000);
                Check(right.Read(out r) && two.Edges(r)==Controller.Jump && two.Direction==-1,"diagonal jump");
                Check(right.Read(out r) && two.Edges(r)==0,"holding up cannot repeat jumps");
                left.Dispose();
                Check(right.Read(out r) && two.Edges(r)==0,"second controller survives release");
            } finally {
                SDL_CloseJoystick(pa); SDL_CloseJoystick(pb);
                SDL_DetachVirtualJoystick(a); SDL_DetachVirtualJoystick(b);
            }
        }
        Console.WriteLine("Simultaneous controls on two virtual gamepads passed.");
    }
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
                    foreach (short x in new short[]{-25000,0,25000,0}) {
                        SDL_SetJoystickVirtualAxis(stick,0,x);
                        Check(sdl.Read(out state) && controller.Edges(state)==0 && controller.Direction==Math.Sign(x),"SDL stick");
                    }
                    int[] buttons = {6,4,0,1,2,3,9,10,11};
                    int[] keys = {Controller.Start,Controller.Mute,Controller.A,Controller.B,Controller.X,Controller.Y,Controller.LB,Controller.RB,Controller.Jump};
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

    static void Snapshot(Scene scene, Round round, string name, string device="8BITDO BT",string second="KEYBOARD") {
        scene.Draw(round,device,false,second);
        using (var frame = new Bitmap(1280,720))
        using (var g = Graphics.FromImage(frame)) {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(scene.Canvas,0,0,1280,720);
            frame.Save("checks/"+name+".png",ImageFormat.Png);
        }
    }


    static Round Duel(bool versus,int a,int b) {
        var r=new Round {Versus=versus};
        r.StartOrPause();
        r.One.Kind=a;
        r.Two.Kind=b;
        r.StartOrPause(0);
        if(versus) {
            Check(r.State==ScreenState.Pick,"both players confirm");
            r.StartOrPause(1);
        }
        if (!versus) {
            Sim(r,151);
            Check(r.State==ScreenState.Tree && r.Branch==0,"solo preview");
            r.StartOrPause();
            Check(r.Two.Kind==r.RivalAt(0),"first opponent");
        }
        Check(r.State==ScreenState.Playing,"duel starts");
        return r;
    }
    static void Sim(Round r,int ticks,int a=0,int b=0) {
        for(int i=0;i<ticks;i++) r.Step(a,b);
    }
    static void Screens() {
        using(var scene=new Scene()) {
            var r=new Round();
            Snapshot(scene,r,"Title");
            r.Versus=true;
            r.StartOrPause();
            r.One.Kind=6;
            r.Two.Kind=7;
            Snapshot(scene,r,"Pick","KEYBOARD");
            r.StartOrPause();
            r.Navigate(1,-1);
            r.StartOrPause(1);
            Snapshot(scene,r,"Taken","KEYBOARD");
            r.Navigate(1,1);
            r.StartOrPause(1);
            Snapshot(scene,r,"Versus","8BITDO BT","XINPUT");
            for(int i=0;i<680;i++) {
                if(i%185==0) r.Press(0,i/185%4);
                if(i%208==0) r.Press(1,i/208%4);
                r.Step(1,-1);
            }
            Snapshot(scene,r,"Mid","KEYBOARD");
            r.StartOrPause();
            Snapshot(scene,r,"Pause");
            r.StartOrPause();
            Sim(r,14400);
            Snapshot(scene,r,"Result");
            r=Duel(false,1,0);
            Sim(r,140);
            Check(r.Warning>0,"CPU signals before the first attack");
            Snapshot(scene,r,"Warning");
            r.Jump(0);
            Sim(r,42,1);
            Snapshot(scene,r,"JumpIn");
            for(int i=0;i<Round.Arenas.Length;i++) {
                r=new Round();
                r.StartOrPause();
                r.ChangeArena(i);
                r.StartOrPause();
                Sim(r,54);
                if (i==1) Snapshot(scene,r,"CpuPick","KEYBOARD");
                Sim(r,98);
                r.StartOrPause();
                Sim(r,160);
                Snapshot(scene,r,r.Background.ToString());
                if (r.Background==Arena.Storm) {
                    Sim(r,108);
                    Snapshot(scene,r,"Lightning");
                }
            }
            r=Duel(true,0,1);
            r.Press(0,1);
            Sim(r,26,1);
            Snapshot(scene,r,"Roll");
            Sim(r,28,1);
            Snapshot(scene,r,"Kick");
            r=Duel(true,0,1);
            r.Press(0,3);
            Sim(r,82,1);
            Snapshot(scene,r,"Backflip");
            Sim(r,46,1);
            Snapshot(scene,r,"Finisher");
            r=Duel(true,6,7);
            r.Two.Health=2;
            r.Press(0,2);
            Sim(r,43,1);
            Snapshot(scene,r,"Knockout");
            r=new Round();
            r.StartOrPause(); r.StartOrPause();
            Sim(r,151);
            Snapshot(scene,r,"Tree");
            Sim(r,320);
            for(int stage=0;stage<Round.Duels;stage++) {
                for(int tick=0;tick<14400 && r.State==ScreenState.Playing;tick++) {
                    if(r.Ticks%144==0) r.Press(0,3);
                    r.Step(r.One.Facing);
                }
                Check(r.State==ScreenState.Cleared,"victory before climb");
                Sim(r,140);
                Check(r.Branch==stage+1,"next branch");
                Sim(r,104);
                if (stage==0) Snapshot(scene,r,"Jump");
                Sim(r,135);
                if (stage==0) Snapshot(scene,r,"Landed");
                if (stage==8) Snapshot(scene,r,"UpperTree");
                if (stage==13) Snapshot(scene,r,"FinalRival");
                if (stage==14) {
                    Snapshot(scene,r,"Crowning");
                    Sim(r,95);
                    Snapshot(scene,r,"Summit");
                }
                if (stage<14) r.StartOrPause();
            }
        }
    }
    static void Moves() {
        var animations=new System.Collections.Generic.HashSet<string>();
        for(int k=0;k<16;k++) for(int m=0;m<4;m++) {
            var move=Roster.Moves[k,m];
            int hits=move.Beats.Length;
            Check(hits==2 || hits==3,"combo length");
            string signature="";
            for(int j=0;j<hits;j++) {
                var contact=move.Sample(move.Spacing*(j+1));
                Check(contact.Cell==move.Beats[j].Cell,"contact pose matches the strike");
                signature+=contact.Cell+",";
            }
            Check(animations.Add(signature),"duplicate contact sequence "+move.Name);
            for(int player=0;player<2;player++) {
                int opponent=(k+1)%Roster.Names.Length;
                var r=player==0?Duel(true,k,opponent):Duel(true,opponent,k);
                Fighter f=player==0?r.One:r.Two;
                Fighter other=player==0?r.Two:r.One;
                r.Press(player,m);
                double start=f.X;
                Sim(r,6);
                Check(f.X==start,"no automatic advance");
                start=f.X;
                Sim(r,6,1,-1);
                double forward=(f.X-start)*f.Facing;
                Check(forward>0 && f.Boosted,"steer into attack");
                start=f.X;
                Sim(r,6,-1,1);
                Check(Math.Abs((f.X-start)*f.Facing+forward/2)<1e-6 && !f.Boosted,"steer back during attack");
                r.One.X=270; r.Two.X=358;
                int changes=0;
                double peak=0,turn=0;
                for(int i=18;i<144;i++) {
                    int old=other.Health;
                    r.Step(0);
                    if(other.Health<old) {
                        changes++;
                        int expected=hits==2?(changes==1?5:6):4;
                        Check(old-other.Health==expected && other.Damage==expected,"per-strike damage");
                        Check(f.Pose(r.Time)==move.Beats[changes-1].Cell,"visible strike matches damage timing");
                        Check(f.Impact>0 && f.ImpactMove==m,"impact follows the move");
                    }
                    peak=Math.Max(peak,f.Lift);
                    turn=Math.Max(turn,Math.Abs(f.Turn));
                }
                Check(peak<=72 && f.Lift==0 && f.Turn==0,"land and recover");
                if (move.Name=="FIRE PAW") Check(peak==0 && turn==0,"grounded claw combo");
                if (move.Name=="SUN KICK") Check(turn>359 && peak>40,"rolling kick");
                if (move.Name=="BLAZE") Check(turn>350 && peak>=69,"inverted finisher");
                Check(f.Active<0 && f.Hits==hits && changes==hits && other.Health==Round.MaxHealth-(hits==2?11:12),"hits, damage and duration");
            }
        }
        Console.WriteLine("All 64 combos passed on both sides, including live direction changes.");
    }
    static void Movement() {
        var r=Duel(true,0,1);
        for(int move=0;move<4;move++) {
            r.Press(0,move);
            r.Press(1,move);
            Sim(r,144);
            Check(r.One.X==209 && r.Two.X==431 && r.One.Health==100 && r.Two.Health==100,"buttons alone cannot close distance");
        }
        r.Jump(0); r.Jump(1);
        Sim(r,42,1,-1);
        Check(r.One.Lift==72 && r.Two.Lift==72 && r.One.X>209 && r.Two.X<431,"both players steer in the air");
        r.StartOrPause();
        Sim(r,60);
        Check(r.One.Lift==72,"pause freezes jump");
        r.StartOrPause();
        r.Jump(0);
        Sim(r,42);
        Check(r.One.Lift==0 && r.Two.Lift==0,"no midair jump reset");
        r.One.X=270; r.Two.X=358;
        r.Press(0,0); r.Jump(1);
        Sim(r,50);
        Check(r.One.Strikes==1 && r.Two.Health==100,"jump clears a jab");
        Sim(r,50);
        Check(r.Two.Health==94,"landing exposes fighter to follow-up");
        r=Duel(true,0,1);
        r.Jump(0); r.Press(0,0);
        Sim(r,47,1);
        Check(r.One.JumpLift>0 && r.Two.Health==95,"jumping attack connects");
        Console.WriteLine("Manual movement, jump dodges and airborne strikes passed.");
    }
    static void CpuAttacks() {
        var r=Duel(false,0,0);
        Sim(r,120);
        Check(r.Warning>0 && r.One.Health==100,"idle player gets a warning");
        Sim(r,155);
        Check(r.One.Health==95,"CPU reaches an idle player within the opening seconds");

        r=Duel(false,0,0);
        Sim(r,120);
        Sim(r,220,-r.One.Facing);
        Check(r.Two.Strikes==2 && r.One.Health==100,"backing away can dodge both strikes");

        for(int move=0;move<4;move++) for(int boost=0;boost<=1;boost++) {
            r=Duel(false,0,0);
            bool hitDuringWarning=false;
            // A stationary finisher can knock the CPU out of range on the first pass.
            int seconds=boost==1?3:7;
            for(int i=0;i<seconds*Round.TicksPerSecond;i++) {
                if(i%72==0) r.Press(0,move);
                int before=r.Two.Health;
                r.Step(boost);
                if(r.Two.Health<before && r.Warning>0) hitDuringWarning=true;
                Check(r.One.Active>=0,"player keeps chaining combos");
            }
            if (boost==1) Check(hitDuringWarning,"a hit does not cancel the CPU warning");
            Check(r.One.Health<100,"CPU hits through continuous combos");
        }
        Console.WriteLine("CPU attacks, counterattacks and dodges passed.");
    }
    static void Balance() {
        var r=Duel(true,4,6);
        Check(r.One.Health==100 && r.Two.Health==100,"starting health");
        Sim(r,250);
        r.StartOrPause();
        Sim(r,700);
        Check(r.Ticks==250 && r.Remaining==118,"pause time");
        r.StartOrPause();
        for(int i=250;i<14400 && r.State==ScreenState.Playing;i++) {
            if(i%45==0) {r.Press(0,2);r.Press(1,2);}
            r.Step(1,-1);
            Check(r.One.Health==r.Two.Health && r.Gap>=86.999,"symmetric clash");
        }
        Check(r.State==ScreenState.Result && r.Remaining>=107 && r.One.Health==0 && r.Two.Health==0,"simultaneous knockout");
        Console.WriteLine("Simultaneous knockout in {0:F2} seconds",r.Ticks*Round.Dt);
        Sim(r,40);
        r.StartOrPause();
        Check(r.One.Health==Round.MaxHealth && r.Ticks==0 && r.Background==Arena.Bamboo,"rematch");
        Sim(r,14400);
        Check(r.State==ScreenState.Result && r.Remaining==0 && r.One.Health==r.Two.Health,"timed draw");
        r.StartOrPause();
        r.Press(0,3);
        Sim(r,14400,1);
        Check(!r.Knockout && r.Remaining==0 && r.One.Health>r.Two.Health,"decision at time limit");
        r=Duel(true,2,7);
        r.One.Health=1;
        r.Press(1,1);
        Sim(r,60,0,-1);
        Check(r.State==ScreenState.Result && r.One.Health==0 && r.Two.Health==100,"P2 wins on first lethal strike");
        r=Duel(false,0,0);
        double previousWarning=2;
        int previousLoss=14400;
        for(int stage=0;stage<15;stage++) {
            Check(r.Stage==stage && r.One.Facing==(stage%2==0?1:-1),"stage orientation");
            int rival=r.Two.Kind;
            while(r.Warning==0 && r.Ticks<240) r.Step(0);
            Check(r.Warning>0 && r.Warning<previousWarning,"shorter warning on each branch");
            previousWarning=r.Warning;
            Sim(r,14400);
            Check(r.State==ScreenState.Retry && r.One.Health==0 && r.Ticks<previousLoss,"each rival beats idle player sooner");
            previousLoss=r.Ticks;
            r.StartOrPause();
            Check(r.Stage==stage && r.Two.Kind==rival && r.State==ScreenState.Playing,"same branch on retry");
            bool dodged=false;
            for(int i=0;i<14400 && r.State==ScreenState.Playing;i++) {
                if(i%144==0) r.Press(0,i/144%4);
                r.Step(r.One.Facing);
                dodged|=r.Two.JumpTicks>0;
                Check(r.Gap>=86.999 && r.One.X>=80 && r.Two.X<=560,"collision bounds");
            }
            Console.WriteLine("Duel {0} health {1} / {2}",stage+1,r.One.Health,r.Two.Health);
            Check(dodged==(stage>=3),"rivals learn to jump defensively");
            Check(r.State==ScreenState.Cleared,"victory");
            int duelTicks=r.Ticks;
            Check(r.Two.Health==0 && duelTicks<14400,"knockout before timeout");
            Sim(r,140);
            Check(r.Branch==stage+1 && r.JumpProgress==0,"jump starts at previous branch");
            Sim(r,105);
            r.Press(0,2); r.StartOrPause();
            Check(r.JumpProgress>0 && r.JumpProgress<1 && r.State!=ScreenState.Playing,"cannot skip jump");
            Sim(r,106);
            Check(r.JumpProgress==1 && r.Ticks==duelTicks,"no duel time spent during climb");
            if(stage<14) {
                int next=r.RivalAt(r.Branch);
                if(stage%2==0) r.StartOrPause();
                else for(int i=0;i<200 && r.State==ScreenState.Tree;i++) r.Step(0);
                Check(r.State==ScreenState.Playing && r.Two.Kind==next,"landed at predicted opponent");
                Check(r.Ticks==0 && r.Remaining==120,"fresh clock");
            }
        }
        Check(r.State==ScreenState.Champion && r.Stars==15,"campaign complete");
        r.StartOrPause();
        Check(r.State==ScreenState.Champion,"cannot skip crowning");
        Sim(r,120);
        r.StartOrPause();
        Check(r.State==ScreenState.Title && r.Stage==0,"return from summit");
        r=Duel(false,0,1);
        for(int i=0;i<14400 && r.State==ScreenState.Playing;i++) {
            if(i%90==0) r.Press(0,i/90%4);
            r.Step(r.One.Facing);
        }
        Check(r.State==ScreenState.Cleared && r.Knockout && r.Ticks<=12*Round.TicksPerSecond,"quick boosted win");
        Console.WriteLine("Boosted solo knockout in {0:F2} seconds",r.Ticks*Round.Dt);
    }
    static void Selection() {
        for(int firstPlayer=0;firstPlayer<2;firstPlayer++) {
            var selection=new Round {Versus=true};
            selection.StartOrPause();
            selection.Navigate(0,2);
            selection.Press(firstPlayer,0);
            selection.Press(1-firstPlayer,0);
            Check(selection.State==ScreenState.Pick && selection.Taken(1-firstPlayer),"first confirmation reserves fighter");
            selection.Navigate(1-firstPlayer,1);
            selection.Press(1-firstPlayer,0);
            Check(selection.State==ScreenState.Playing && selection.One.Kind!=selection.Two.Kind,"distinct fighters required");
        }
        var r=new Round();
        r.StartOrPause();
        r.Navigate(0,4);
        int first=r.Two.Kind;
        Sim(r,44);
        Check(r.Two.Kind!=first && !r.Two.Ready,"CPU moves its cursor");
        r.ChangeArena(-1);
        Check(r.Background==Arena.Moon,"wrap arenas");
        r.ChangeArena(4);
        r.Press(0,0);
        r.Navigate(0,4);
        Sim(r,110);
        Check(r.One.Kind==4 && r.Two.Ready && r.Two.Kind==r.RivalAt(0),"CPU locks in the first rival");
        bool[] used=new bool[16];
        used[r.One.Kind]=true;
        for(int i=0;i<Round.Duels;i++) {
            int rival=r.RivalAt(i);
            Check(!used[rival],"each rival picked once");
            used[rival]=true;
        }
        Sim(r,50);
        r.StartOrPause();
        Check(r.Background==Arena.Storm && r.State==ScreenState.Playing && r.Two.Kind==r.RivalAt(0),"play selection");
        for(int i=0;i<16;i++) Check(Scene.PickIndex(205+76*(i%4),77+51*(i/4))==i,"mouse grid");
    }
    static void Bluetooth() {
        using(var c=new Controller()) {
            int[] face={0,1,3,4};
            Check(c.Edges(Ultimate2.Decode(0,65535,60000,0,32768,32768))==Controller.Jump && c.Direction==1,"8BitDo diagonal jump");
            c.Edges(new Controller.State());
            Check(Ultimate2.Decode(1<<6,65535,0,0,0,0).Buttons==Controller.LB,"8BitDo LB");
            Check(Ultimate2.Decode(1<<7,65535,0,0,0,0).Buttons==Controller.RB,"8BitDo RB");
            for(int i=0;i<4;i++) {
                var state=Ultimate2.Decode((uint)(1<<face[i]),65535,60000,32768,32768,32768);
                Check(c.Edges(state)==(Controller.A<<i) && c.Direction==1,"8BitDo face "+i);
                Check(c.Edges(state)==0 && c.Direction==1,"one tap per press");
                c.Edges(new Controller.State());
            }
        }
    }
    static void Main() {
        Check(IntPtr.Size==8,"x64 build");
        Selection();
        Screens();
        Bluetooth();
        VirtualGamepad();
        TwoPads();
        uint slot;
        Controller.State state;
        Console.WriteLine("8BitDo Bluetooth read: "+Ultimate2.Find(uint.MaxValue,out slot,out state));
        Moves();
        Movement();
        CpuAttacks();
        Balance();
        Console.WriteLine("All Sunpaw Dojo checks passed.");
    }
}
