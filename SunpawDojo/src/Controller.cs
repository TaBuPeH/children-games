using System;
using System.Runtime.InteropServices;

sealed class Controller : IDisposable {
    // Raw gamepad buttons follow the XInput layout.
    public const int Jump = 1, Start = 16, Mute = 32, Left = 4, Right = 8;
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

    internal uint DeviceId {get {return sdl.Id;}}
    bool XInput {get {return Connected && !Bluetooth && !UsingSdl;}}
    public string Label {get {return Bluetooth?"8BITDO BT":Steam?"STEAM":UsingSdl?"GAMEPAD":Connected?"XINPUT":"KEYBOARD";}}
    public int Poll(double now,Controller other) {
        State pad;
        if (Connected) {
            bool read;
            if (Bluetooth) read = Ultimate2.Read(slot,out pad);
            else if (UsingSdl) read = sdl.Read(out pad);
            else read = XInputGetState(slot,out pad)==0;
            if (read) return Edges(pad);
            Connected = Bluetooth = false; Direction = MenuDirection = 0;
            previous = 0;
            // Report the disconnect before another controller can take over.
            rescan = now;
            return 0;
        }
        // Probing empty wireless slots every frame can cause stutter.
        if (now >= rescan) {
            rescan = now + .7;
            if (Ultimate2.Find(other.Bluetooth?other.slot:uint.MaxValue,out slot,out pad)) {
                sdl.Dispose();
                Connected = Bluetooth = true;
                return Edges(pad);
            }
            for (slot = 0; slot < 4; slot++) {
                if (other.XInput && slot==other.slot) continue;
                if (XInputGetState(slot, out pad) != 0) continue;
                sdl.Dispose();
                Connected = true;
                return Edges(pad);
            }
            if (sdl.Open(other.DeviceId,other.XInput) && sdl.Read(out pad)) {
                Connected = true;
                return Edges(pad);
            }
        }
        return 0;
    }

    public void Release() {
        Direction = MenuDirection = previous = 0;
        Connected = Bluetooth = false;
        sdl.Dispose();
        rescan = 0;
    }

    public void Dispose() { Release(); }

    public const int LB=0x100, RB=0x200, A=0x1000, B=0x2000, X=0x4000, Y=0x8000;
    public int Direction { get; private set; }
    public int MenuDirection { get; private set; }

    public int Edges(State pad) {
        // Keep horizontal input live after the initial button edge.
        if ((pad.Buttons & (Left | Right))!=0)
            Direction = ((pad.Buttons & Right)!=0 ? 1 : 0) - ((pad.Buttons & Left)!=0 ? 1 : 0);
        else if (Math.Abs((int)pad.LX) >= 11200) Direction = Math.Sign(pad.LX);
        else if (pad.LX*Direction < 7100) Direction = 0;
        // Use the dominant axis for the four-column fighter grid.
        MenuDirection=Direction;
        if ((pad.Buttons & 3)!=0) MenuDirection=(pad.Buttons & 1)!=0?-4:4;
        else if ((pad.Buttons & (Left|Right))==0 && Math.Abs((int)pad.LY)>Math.Max(11200,Math.Abs((int)pad.LX)))
            MenuDirection=-4*Math.Sign(pad.LY);
        int bits = pad.Buttons & (Start | Mute | LB | RB | A | B | X | Y);
        // Detect a fresh upward flick independently of left/right movement.
        if ((pad.Buttons & Jump)!=0 || pad.LY>=((previous & Jump)!=0?9000:17500)) bits|=Jump;
        int pressed = bits & ~previous;
        previous = bits;
        return pressed;
    }
}
