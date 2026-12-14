using System;
using System.Runtime.InteropServices;

sealed class Controller : IDisposable {
    // Raw gamepad buttons follow the XInput layout.
    public const int Start = 16, Mute = 32, Left = 4, Right = 8, Up = 1;
    [StructLayout(LayoutKind.Sequential)]
    public struct State {
        public uint Packet;
        public ushort Buttons;
        public byte LT, RT;
        public short LX, LY, RX, RY;
    }
    [DllImport("xinput1_4.dll")]
    static extern uint XInputGetState(uint index, out State state);

    uint slot;
    double rescan;
    int previous;
    readonly SdlPad sdl = new SdlPad();
    public bool Connected { get; private set; }
    public bool Bluetooth { get; private set; }
    public bool Steam { get { return sdl.Steam; } }
    public bool UsingSdl { get { return sdl.Connected; } }

    public int Poll(double now) {
        State pad;
        if (Connected) {
            bool read;
            if (Bluetooth) read = Ultimate2.Read(slot,out pad);
            else if (UsingSdl) read = sdl.Read(out pad);
            else read = XInputGetState(slot,out pad)==0;
            if (read) return Edges(pad);
            Connected = Bluetooth = false; stick = -1;
            previous = 0;
            // Report the disconnect before another controller can take over.
            rescan = now;
            return 0;
        }
        // Probing empty wireless slots every frame can cause stutter.
        if (now >= rescan) {
            rescan = now + .7;
            if (Ultimate2.Find(out slot,out pad)) {
                sdl.Dispose();
                Connected = Bluetooth = true;
                return Edges(pad);
            }
            for (slot = 0; slot < 4; slot++) {
                if (XInputGetState(slot, out pad) != 0) continue;
                sdl.Dispose();
                Connected = true;
                return Edges(pad);
            }
            if (sdl.Open() && sdl.Read(out pad)) {
                Connected = true;
                return Edges(pad);
            }
        }
        return 0;
    }

    public void ReleaseSdl() {
        stick = -1;
        if (UsingSdl) {
            Connected = false;
            previous = 0;
        }
        sdl.Dispose();
        rescan = 0;
    }

    public void Dispose() { ReleaseSdl(); }

    int stick = -1;
    public const int AimBase = 256;
    public int Edges(State pad) {
        int bits = pad.Buttons & (Start | Mute | Left | Right | Up);
        if ((pad.Buttons & 0x100)!=0) bits |= Left;
        if ((pad.Buttons & 0x200)!=0) bits |= Right;
        int pressed = bits & ~previous;
        previous = bits;
        double x = pad.LX, y = pad.LY;
        double magnitude = Math.Sqrt(x*x+y*y);
        if (magnitude < 8500) stick = -1;
        if (magnitude >= 13500 && y > -magnitude*.65) {
            double position = Math.Max(0,Math.Min(4,2 + Math.Atan2(x,y)*4/Math.PI));
            // Leave a margin between sectors to steady a child's hand.
            if (stick < 0 || (pressed & Start)!=0 || Math.Abs(position-stick) > .62) {
                stick = (int)Math.Round(position);
                pressed |= AimBase << stick;
            }
        }
        return pressed;
    }

    public static int Select(int lane,int keys) {
        for (int i=0;i<5;i++) if ((keys & (AimBase << i))!=0) return i;
        if ((keys & Up)!=0) return 2;
        if ((keys & Left)!=0) return Math.Max(0,lane-1);
        if ((keys & Right)!=0) return Math.Min(4,lane+1);
        return lane;
    }
}
