using System;
using System.Runtime.InteropServices;

// SDL owns device discovery and mappings. WinForms owns the message loop.
sealed class SdlPad : IDisposable {
    const string Lib = "SDL3.dll";
    const CallingConvention Cdecl = CallingConvention.Cdecl;
    const uint Gamepad = 0x2000;
    const int SteamType = 12;
    enum Button { South, East, West, North, Back=4, Start=6, LB=9, RB, Up, Down, Left, Right }
    enum Axis { LeftX, LeftY, LT=4, RT }
    // SDL3 bool is one byte, not a Win32 BOOL.
    [DllImport(Lib, CallingConvention=Cdecl)] static extern void SDL_SetMainReady();
    [DllImport(Lib, CallingConvention=Cdecl)] static extern byte SDL_SetHint(string key, string value);
    [DllImport(Lib, CallingConvention=Cdecl)] static extern byte SDL_InitSubSystem(uint flags);
    [DllImport(Lib, CallingConvention=Cdecl)] static extern void SDL_QuitSubSystem(uint flags);
    [DllImport(Lib, CallingConvention=Cdecl)] static extern IntPtr SDL_GetError();
    [DllImport(Lib, CallingConvention=Cdecl)] static extern void SDL_UpdateGamepads();
    [DllImport(Lib, CallingConvention=Cdecl)] static extern void SDL_FlushEvents(uint first, uint last);
    [DllImport(Lib, CallingConvention=Cdecl)] static extern IntPtr SDL_GetGamepads(out int count);
    [DllImport(Lib, CallingConvention=Cdecl)] static extern void SDL_free(IntPtr memory);
    [DllImport(Lib, CallingConvention=Cdecl)] static extern IntPtr SDL_OpenGamepad(uint id);
    [DllImport(Lib, CallingConvention=Cdecl)] static extern void SDL_CloseGamepad(IntPtr pad);
    [DllImport(Lib, CallingConvention=Cdecl)] static extern int SDL_GetGamepadType(IntPtr pad);
    [DllImport(Lib, CallingConvention=Cdecl)] static extern byte SDL_GamepadConnected(IntPtr pad);
    [DllImport(Lib, CallingConvention=Cdecl)] static extern short SDL_GetGamepadAxis(IntPtr pad, Axis axis);
    [DllImport(Lib, CallingConvention=Cdecl)] static extern byte SDL_GetGamepadButton(IntPtr pad, Button button);

    [DllImport(Lib, CallingConvention=Cdecl)] static extern ushort SDL_GetJoystickVendorForID(uint id);
    [DllImport(Lib, CallingConvention=Cdecl)] static extern ushort SDL_GetJoystickProductForID(uint id);
    [DllImport(Lib, CallingConvention=Cdecl)] static extern int SDL_GetGamepadTypeForID(uint id);
    public uint Id {get; private set;}
    IntPtr handle;
    bool initialized, unavailable;
    public bool Connected { get { return handle!=IntPtr.Zero; } }
    public bool Steam { get; private set; }

    internal bool Initialize() {
        if (unavailable) return false;
        if (initialized) return true;
        try {
            SdlRuntime.Load();
            SDL_SetMainReady();
            SDL_SetHint("SDL_JOYSTICK_HIDAPI_STEAM","1");
            initialized = SDL_InitSubSystem(Gamepad)!=0;
            if (!initialized) throw new InvalidOperationException(Marshal.PtrToStringAnsi(SDL_GetError()));
            return true;
        } catch (Exception e) {
            // A missing or blocked native runtime must not disable keyboard and XInput.
            unavailable = true;
            Game.Log("SDL gamepads unavailable: "+e.Message);
            return false;
        }
    }

    static void Update() {
        SDL_UpdateGamepads();
        // We poll state, so don't accumulate joystick events in SDL's queue.
        SDL_FlushEvents(0,0xffff);
    }

    public bool Open(uint exclude,bool skipXbox) {
        if (Connected) return true;
        if (!Initialize()) return false;
        Update();
        int count;
        IntPtr ids = SDL_GetGamepads(out count);
        if (ids==IntPtr.Zero) return false;
        try {
            for (int i=0;i<count;i++) {
                uint id=(uint)Marshal.ReadInt32(ids,i*4);
                if (id==exclude) continue;
                // WinMM owns this Bluetooth model. Don't also assign its SDL view.
                if (SDL_GetJoystickVendorForID(id)==0x2dc8 && SDL_GetJoystickProductForID(id)==0x6012) continue;
                int type=SDL_GetGamepadTypeForID(id);
                if (skipXbox && (type==2 || type==3)) continue;
                if (OpenDevice(id)) return true;
            }
            return false;
        } finally { SDL_free(ids); }
    }

    internal bool OpenDevice(uint id) {
        handle = SDL_OpenGamepad(id);
        Id=Connected?id:0;
        Steam = Connected && SDL_GetGamepadType(handle)==SteamType;
        return Connected;
    }

    bool Down(Button button) { return SDL_GetGamepadButton(handle,button)!=0; }
    byte Trigger(Axis axis) { return (byte)(Math.Max(0,(int)SDL_GetGamepadAxis(handle,axis)) >> 7); }

    public bool Read(out Controller.State state) {
        state = new Controller.State();
        if (!Connected) return false;
        Update();
        if (SDL_GamepadConnected(handle)==0) {
            Close();
            return false;
        }
        state.LX = SDL_GetGamepadAxis(handle,Axis.LeftX);
        // SDL uses positive Y down. Saturate when negating -32768.
        state.LY = (short)Math.Min(32767,-SDL_GetGamepadAxis(handle,Axis.LeftY));
        state.LT = Trigger(Axis.LT);
        state.RT = Trigger(Axis.RT);
        if (Down(Button.South)) state.Buttons |= Controller.A;
        if (Down(Button.East)) state.Buttons |= Controller.B;
        if (Down(Button.West)) state.Buttons |= Controller.X;
        if (Down(Button.North)) state.Buttons |= Controller.Y;
        if (Down(Button.Up)) state.Buttons |= 1;
        if (Down(Button.Down)) state.Buttons |= 2;
        if (Down(Button.Left)) state.Buttons |= 4;
        if (Down(Button.Right)) state.Buttons |= 8;
        if (Down(Button.Start)) state.Buttons |= Controller.Start;
        if (Down(Button.Back)) state.Buttons |= Controller.Mute;
        if (Down(Button.LB)) state.Buttons |= Controller.LB;
        if (Down(Button.RB)) state.Buttons |= Controller.RB;
        return true;
    }

    void Close() {
        if (Connected) SDL_CloseGamepad(handle);
        handle = IntPtr.Zero;
        Id=0;
        Steam = false;
    }

    public void Dispose() {
        Close();
        if (initialized) SDL_QuitSubSystem(Gamepad);
        initialized = false;
    }
}
