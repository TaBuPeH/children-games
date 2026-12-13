using System;
using System.Runtime.InteropServices;

sealed class Controller {
    // Bits 0-3 are upper left, lower left, upper right, lower right.
    public const int Start = 16, Mute = 32, Up = 64, Down = 128, Left = 256, Right = 512;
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
    public bool Connected { get; private set; }

    public int Poll(double now) {
        State pad;
        if (Connected) {
            if (XInputGetState(slot, out pad) == 0) return Edges(pad);
            Connected = false;
            previous = 0;
        }
        // Probing empty wireless slots every frame can cause stutter.
        if (now >= rescan) {
            rescan = now + .7;
            for (slot = 0; slot < 4; slot++) {
                if (XInputGetState(slot, out pad) != 0) continue;
                Connected = true;
                return Edges(pad);
            }
        }
        return 0;
    }

    public int Edges(State pad) {
        int b = pad.Buttons, bits = b & (Start | Mute);
        if ((b & 0x100) != 0) bits |= 1; // LB
        if ((b & 0x200) != 0) bits |= 4; // RB
        if (pad.LT > ((previous & 2) != 0 ? 26 : 70)) bits |= 2;
        if (pad.RT > ((previous & 8) != 0 ? 26 : 70)) bits |= 8;
        if ((b & 1) != 0 || pad.LY > 16000) bits |= Up;
        if ((b & 2) != 0 || pad.LY < -16000) bits |= Down;
        if ((b & 4) != 0 || pad.LX < -16000) bits |= Left;
        if ((b & 8) != 0 || pad.LX > 16000) bits |= Right;
        int pressed = bits & ~previous;
        previous = bits;
        return pressed;
    }

    public static int Select(int lane, int keys) {
        for (int i = 0; i < 4; i++) if ((keys & (1 << i)) != 0) return i;
        if ((keys & Up) != 0) lane &= ~1;
        if ((keys & Down) != 0) lane |= 1;
        if ((keys & Left) != 0) lane &= ~2;
        if ((keys & Right) != 0) lane |= 2;
        return lane;
    }
}
