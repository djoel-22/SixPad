using System.Runtime.InteropServices;
using static Sdl;

static class Sdl
{
    // SDL 3.4 x64. Leave callbacks, strings and optional fields zeroed.
    [StructLayout(LayoutKind.Explicit, Size=136)]
    public struct VirtualDesc
    {
        [FieldOffset(0)] public uint Version;
        [FieldOffset(4)] public ushort Type;
        [FieldOffset(12)] public ushort Axes;
        [FieldOffset(14)] public ushort Buttons;
    }

    [DllImport("SDL3",EntryPoint="SDL_Init")] public static extern byte Init(uint flags);
    [DllImport("SDL3",EntryPoint="SDL_Quit")] public static extern void Quit();
    [DllImport("SDL3",EntryPoint="SDL_GetError")] public static extern nint GetError();
    [DllImport("SDL3",EntryPoint="SDL_GetVersion")] public static extern int GetVersion();
    [DllImport("SDL3",EntryPoint="SDL_PumpEvents")] public static extern void PumpEvents();
    [DllImport("SDL3",EntryPoint="SDL_FlushEvents")] public static extern void FlushEvents(uint first, uint last);
    [DllImport("SDL3",EntryPoint="SDL_GetJoysticks")] public static extern nint GetJoysticks(out int count);
    [DllImport("SDL3",EntryPoint="SDL_free")] public static extern void free(nint ptr);
    [DllImport("SDL3",EntryPoint="SDL_IsGamepad")] public static extern byte IsGamepad(uint id);
    [DllImport("SDL3",EntryPoint="SDL_OpenGamepad")] public static extern nint OpenGamepad(uint id);
    [DllImport("SDL3",EntryPoint="SDL_OpenJoystick")] public static extern nint OpenJoystick(uint id);
    [DllImport("SDL3",EntryPoint="SDL_GetGamepadJoystick")] public static extern nint GetGamepadJoystick(nint pad);
    [DllImport("SDL3",EntryPoint="SDL_GetJoystickName")] public static extern nint GetJoystickName(nint stick);
    [DllImport("SDL3",EntryPoint="SDL_GetJoystickSerial")] public static extern nint GetJoystickSerial(nint stick);
    [DllImport("SDL3",EntryPoint="SDL_GetJoystickVendor")] public static extern ushort GetJoystickVendor(nint stick);
    [DllImport("SDL3",EntryPoint="SDL_GetJoystickProduct")] public static extern ushort GetJoystickProduct(nint stick);
    [DllImport("SDL3",EntryPoint="SDL_GetNumJoystickButtons")] public static extern int GetNumJoystickButtons(nint stick);
    [DllImport("SDL3",EntryPoint="SDL_GetNumJoystickAxes")] public static extern int GetNumJoystickAxes(nint stick);
    [DllImport("SDL3",EntryPoint="SDL_GetJoystickButton")] public static extern byte GetJoystickButton(nint stick,int index);
    [DllImport("SDL3",EntryPoint="SDL_GetJoystickAxis")] public static extern short GetJoystickAxis(nint stick,int index);
    [DllImport("SDL3",EntryPoint="SDL_GetGamepadButton")] public static extern byte GetGamepadButton(nint pad,int index);
    [DllImport("SDL3",EntryPoint="SDL_GetGamepadAxis")] public static extern short GetGamepadAxis(nint pad,int index);
    [DllImport("SDL3",EntryPoint="SDL_GetGamepadType")] public static extern int GetGamepadType(nint pad);
    [DllImport("SDL3",EntryPoint="SDL_CloseGamepad")] public static extern void CloseGamepad(nint pad);
    [DllImport("SDL3",EntryPoint="SDL_CloseJoystick")] public static extern void CloseJoystick(nint stick);
    [DllImport("SDL3",EntryPoint="SDL_AddGamepadMappingsFromFile")] public static extern int AddGamepadMappingsFromFile([MarshalAs(UnmanagedType.LPUTF8Str)] string path);
    [DllImport("SDL3",EntryPoint="SDL_AttachVirtualJoystick")] public static extern uint AttachVirtualJoystick(ref VirtualDesc desc);
    [DllImport("SDL3",EntryPoint="SDL_DetachVirtualJoystick")] public static extern byte DetachVirtualJoystick(uint id);
    [DllImport("SDL3",EntryPoint="SDL_SetJoystickVirtualButton")] public static extern byte SetJoystickVirtualButton(nint stick,int button,byte state);
    [DllImport("SDL3",EntryPoint="SDL_SetJoystickVirtualAxis")] public static extern byte SetJoystickVirtualAxis(nint stick,int axis,short value);

    public static string Error => Marshal.PtrToStringUTF8(GetError()) ?? "SDL error";
    public static uint[] Devices()
    {
        PumpEvents();
        FlushEvents(0, 0xffff);
        nint p=GetJoysticks(out int count);
        if(p==0) throw new InvalidOperationException(Error);
        try {
            var ids=new uint[count];
            for(int i=0;i<count;i++) ids[i]=(uint)Marshal.ReadInt32(p,i*4);
            return ids;
        } finally { free(p); }
    }
}

sealed class Pad : IDisposable
{
    public readonly uint Id;
    public readonly nint Stick, Gamepad;
    public readonly string Name, Kind;
    // Only used in memory for reconnects. Never include serial numbers in reports.
    public readonly string? Identity;
    public readonly int AxisCount, ButtonCount;
    public readonly short[] Axes=new short[6];
    public uint Buttons, Pressed, Seen;
    public bool Mapped => Gamepad!=0;
    public bool Active => Buttons!=0 || (Mapped && (Axes.Take(4).Any(a=>Math.Abs((int)a)>9000) || Axes[4]>5000 || Axes[5]>5000));
    public int Side;
    public Pad(uint id)
    {
        Id=id;
        if(IsGamepad(id)!=0) Gamepad=OpenGamepad(id);
        Stick=Mapped ? GetGamepadJoystick(Gamepad) : OpenJoystick(id);
        if(Stick==0) throw new InvalidOperationException(Error);
        Name=Marshal.PtrToStringUTF8(GetJoystickName(Stick)) ?? "Controller";
        var serial=Marshal.PtrToStringUTF8(GetJoystickSerial(Stick));
        if(!string.IsNullOrWhiteSpace(serial)) Identity=$"{GetJoystickVendor(Stick)}:{GetJoystickProduct(Stick)}:{serial}";
        Kind=(Mapped ? GetGamepadType(Gamepad) switch {
            2 or 3 => "Xbox", 4 or 5 or 6 => "PlayStation", _ => "Mapped"
        } : "Raw input") + $"  �E  {GetJoystickVendor(Stick):X4}:{GetJoystickProduct(Stick):X4}";
        ButtonCount=Mapped? 15 : Math.Clamp(GetNumJoystickButtons(Stick),0,32);
        AxisCount=Mapped? 6 : Math.Clamp(GetNumJoystickAxes(Stick),0,6);
    }
    public void Poll(bool selectingSides)
    {
        uint next=0;
        for(int i=0;i<ButtonCount;i++)
            if((Mapped ? GetGamepadButton(Gamepad,i) : GetJoystickButton(Stick,i))!=0) next|=1u<<i;
        Pressed=next & ~Buttons;
        Buttons=next;
        Seen|=next;
        for(int i=0;i<AxisCount;i++) Axes[i]=Mapped? GetGamepadAxis(Gamepad,i) : GetJoystickAxis(Stick,i);
        if(Mapped && selectingSides) {
            var horizontal=Buttons & (3u<<13);
            if(horizontal==(1u<<13) && (Pressed & horizontal)!=0) Side=Math.Max(-1,Side-1);
            if(horizontal==(1u<<14) && (Pressed & horizontal)!=0) Side=Math.Min(1,Side+1);
        }
    }
    public string Keys()
    {
        string[] labels=Kind.StartsWith("PlayStation") ?
           ["Cross","Circle","Square","Triangle","Share","PS","Options","L3","R3","L1","R1","Up","Down","Left","Right"] :
           ["A","B","X","Y","Back","Guide","Start","LS","RS","LB","RB","Up","Down","Left","Right"];
        return string.Join("  ",Enumerable.Range(0,ButtonCount).Where(i=>(Buttons & (1u<<i))!=0)
            .Select(i=>Mapped?labels[i]:$"B{i+1}"));
    }
    public void Dispose() { if(Mapped) CloseGamepad(Gamepad); else CloseJoystick(Stick); }
}

sealed class MonitorPads : IDisposable
{
    public readonly Pad?[] Seats=new Pad?[6];
    // An already-connected seventh device must never inherit a participant
    // when another pad drops. Unplug and reconnect it to offer it as a replacement.
    readonly HashSet<uint> overflow=new();
    readonly (string? Identity,int Side)?[] reserved=new (string?,int)?[6];
    public void Reset()
    {
        Peak=0;
        Array.Clear(reserved);
        foreach(var pad in Seats) if(pad!=null) { pad.Seen=0; pad.Side=0; }
    }
    public int Peak, Extra;
    public string Warning="";
    public int Count=>Seats.Count(p=>p!=null);
    public int Active=>Seats.Count(p=>p?.Active==true);
    public void Sample(HashSet<uint>? only=null, bool selectingSides=true)
    {
        var ids=Devices().Where(id=>only==null || only.Contains(id)).ToArray();
        overflow.RemoveWhere(id=>!ids.Contains(id));
        Warning="";
        for(int i=0;i<Seats.Length;i++)
            if(Seats[i] is Pad pad && !ids.Contains(pad.Id)) {
                reserved[i]=(pad.Identity,pad.Side);
                pad.Dispose(); Seats[i]=null;
            }
        var joining=new List<Pad>();
        foreach(var id in ids) {
            if(Seats.Any(p=>p?.Id==id) || overflow.Contains(id)) continue;
            if(Count+joining.Count>=6) { overflow.Add(id); continue; }
            try { joining.Add(new Pad(id)); }
            catch(InvalidOperationException ex) { Warning=ex.Message; }
        }
        // Match uniquely identified returning devices before assigning replacements.
        foreach(var pad in joining.ToArray()) {
            if(pad.Identity==null || joining.Count(p=>p.Identity==pad.Identity)!=1 ||
                Seats.Any(p=>p?.Identity==pad.Identity)) continue;
            var matches=Enumerable.Range(0,6).Where(i=>reserved[i]?.Identity==pad.Identity).ToArray();
            if(matches.Length!=1) continue;
            int slot=matches[0];
            pad.Side=reserved[slot]!.Value.Side;
            Seats[slot]=pad;
            reserved[slot]=null;
            joining.Remove(pad);
        }
        bool replacement=joining.Count==1 && Count==5;
        foreach(var pad in joining) {
            int slot=Array.FindIndex(Seats,p=>p==null);
            if(replacement && reserved[slot] is { } old) pad.Side=old.Side;
            // With ambiguous identities leave the new controller in the centre.
            Seats[slot]=pad;
            reserved[slot]=null;
        }
        Extra=ids.Length-Count;
        foreach(var p in Seats) p?.Poll(selectingSides);
        Peak=Math.Max(Peak,Active);
    }
    public void Dispose() { foreach(var p in Seats) p?.Dispose(); Array.Clear(Seats); overflow.Clear(); }
}
