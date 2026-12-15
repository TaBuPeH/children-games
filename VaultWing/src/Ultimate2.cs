using System;
using System.Runtime.InteropServices;

// The Ultimate 2 Wireless in Bluetooth mode exposes a Windows joystick
// instead of an XInput slot. This mapping is specific to its Bluetooth ID.
static class Ultimate2 {
    [StructLayout(LayoutKind.Explicit, Size=728)]
    struct JoyCapsW {
        [FieldOffset(0)] public ushort Vendor;
        [FieldOffset(2)] public ushort Product;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct JoyInfoEx {
        public uint Size, Flags, X, Y, Z, R, U, V, Buttons, ButtonNumber, Pov, Reserved1, Reserved2;
    }

    [DllImport("winmm.dll")] static extern uint joyGetNumDevs();
    [DllImport("winmm.dll")] static extern uint joyGetDevCapsW(UIntPtr id, out JoyCapsW caps, uint size);
    [DllImport("winmm.dll")] static extern uint joyGetPosEx(uint id, ref JoyInfoEx info);

    public static bool Find(out uint slot, out Controller.State state) {
        uint count = joyGetNumDevs();
        for (slot=0; slot<count; slot++) {
            JoyCapsW caps;
            if (joyGetDevCapsW((UIntPtr)slot,out caps,(uint)Marshal.SizeOf(typeof(JoyCapsW)))==0
                && caps.Vendor==0x2dc8 && caps.Product==0x6012 && Read(slot,out state))
                return true;
        }
        state = new Controller.State();
        return false;
    }

    public static bool Read(uint slot, out Controller.State state) {
        // JOY_RETURNX/Y/Z/R, JOY_RETURNPOV and JOY_RETURNBUTTONS.
        var info = new JoyInfoEx { Size=(uint)Marshal.SizeOf(typeof(JoyInfoEx)), Flags=0xcf };
        if (joyGetPosEx(slot,ref info)!=0) {
            state = new Controller.State();
            return false;
        }
        state = Decode(info.Buttons,info.Pov,info.X,info.Y,info.Z,info.R);
        return true;
    }

    // Clockwise from north, in 45-degree increments. WinMM reports hundredths of a degree.
    static readonly ushort[] hat = {1,9,8,10,2,6,4,5};
    public static Controller.State Decode(uint buttons, uint pov, uint x, uint y, uint z, uint r) {
        ushort b = pov<36000 ? hat[pov/4500] : (ushort)0;
        if ((buttons & 0x3f)!=0) b |= Controller.ButtonA; // Face buttons before LB/RB
        if ((buttons & (1<<6))!=0) b |= 0x100;  // LB
        if ((buttons & (1<<7))!=0) b |= 0x200;  // RB
        if ((buttons & (1<<10))!=0) b |= Controller.Mute;
        if ((buttons & (1<<11))!=0) b |= Controller.Start;
        return new Controller.State {
            Buttons=b,
            LT=(byte)((buttons & (1<<8))!=0 ? 255 : 0),
            RT=(byte)((buttons & (1<<9))!=0 ? 255 : 0),
            LX=(short)((int)x-32768), LY=(short)(32767-(int)y),
            RX=(short)((int)z-32768), RY=(short)(32767-(int)r)
        };
    }
}
