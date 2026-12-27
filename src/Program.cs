using System.Text;
using static Sdl;

static partial class Program
{
    public static readonly string Root=AppContext.BaseDirectory;
    public static int Maps;
    public static string Report(MonitorPads m)
    {
        var text=new StringBuilder();
        text.AppendLine($"SixPad ? {DateTimeOffset.Now:u} ? SDL {GetVersion()} ? mappings added {Maps}");
        text.AppendLine($"Streams {m.Count} ? active {m.Active} ? peak simultaneous {m.Peak} ? outside test {m.Extra}");
        for(int i=0;i<6;i++) {
            Pad? p=m.Seats[i];
            text.AppendLine($"P{i+1}  "+(p==null ? "empty" :
              $"{p.Name} / {p.Kind} / instance {p.Id} / buttons seen {p.Seen:X} / axes {string.Join(", ",p.Axes.Take(p.AxisCount))} / test side {p.Side}"));
        }
        if(m.Warning!="") text.AppendLine(m.Warning);
        text.AppendLine("SDL streams only. A virtual duplicate may represent the same physical pad.");
        return text.ToString();
    }
    static void Require(bool ok,string label)
    {
        if(!ok) throw new InvalidOperationException(label+" ("+Error+")");
    }
    static void Preview(MonitorPads m)
    {
        using var window=new Dashboard(m);
        using var bitmap=new Bitmap(window.ClientSize.Width,window.ClientSize.Height);
        using var g=Graphics.FromImage(bitmap);
        window.Render(g);
        bitmap.Save(Path.Combine(Root,"preview.png"),System.Drawing.Imaging.ImageFormat.Png);
    }
    static void Test(MonitorPads m, StringBuilder results, bool render)
    {
        var ids=new HashSet<uint>();
        uint Add(ushort type=1)
        {
            var d=new VirtualDesc { Version=136, Type=type, Axes=6, Buttons=15 };
            uint id=AttachVirtualJoystick(ref d);
            Require(id!=0 && ids.Add(id),"Attach test controller");
            return id;
        }
        for(int i=0;i<6;i++) Add();
        m.Sample(ids);
        Require(m.Count==6 && m.Seats.All(p=>p!.Mapped),"Six mapped inputs");
        var original=m.Seats.Select(p=>p!.Id).ToArray();
        for(int i=0;i<6;i++) {
            nint s=m.Seats[i]!.Stick;
            Require(SetJoystickVirtualButton(s,i,1)!=0,"Set button");
            Require(SetJoystickVirtualButton(s,i<3?13:14,1)!=0,"Choose side");
            for(int j=0;j<6;j++) Require(SetJoystickVirtualAxis(s,j,(short)(10000+i*1000+j*100))!=0,"Set axis");
        }
        m.Sample(ids);
        Require(m.Active==6,"Six simultaneously active");
        for(int i=0;i<6;i++) {
            Pad p=m.Seats[i]!;
            Require(p.Buttons==((1u<<i)|(1u<<(i<3?13:14))) && p.Side==(i<3?-1:1),"Button isolation and 3v3 grouping");
            for(int j=0;j<6;j++) {
                int value=10000+i*1000+j*100;
                int expected=j<4?value:(value+32768)/2;
                Require(Math.Abs(p.Axes[j]-expected)<=2,$"P{i+1} axis {j} got {p.Axes[j]}, expected {expected}");
            }
        }
        results.AppendLine("PASS  Six simultaneous SDL virtual gamepads, independent buttons, four stick axes and two triggers per pad, 3v3 test grouping.");
        if(render) Preview(m);
        m.Sample(ids);
        Require(m.Seats.All(p=>p!.Pressed==0),"Held buttons repeated");
        Require(DetachVirtualJoystick(original[4])!=0,"Disconnect P5");
        m.Sample(ids);
        Require(m.Count==5 && m.Seats[4]==null,"Retain remaining seats");
        uint replacement=Add();
        m.Sample(ids);
        Require(m.Count==6 && m.Seats[4]?.Id==replacement && m.Seats[4]?.Buttons==0,"Clean replacement");
        foreach(uint id in m.Seats.Select(p=>p!.Id)) Require(DetachVirtualJoystick(id)!=0,"Detach");
        m.Sample(ids);
        Require(m.Count==0,"Release virtual pads");
        results.AppendLine("PASS  Held buttons, disconnect, replacement and cleanup.");
    }
    public static void SaveSnapshot(MonitorPads m) =>
        File.WriteAllText(Path.Combine(Root,"snapshot.txt"),Report(m),Encoding.UTF8);

    [STAThread]
    static int Main(string[] args)
    {
        var log=new StringBuilder();
        bool automated=args.Length>0;
        bool selfTest=args.Contains("--self-test");
        try {
            ApplicationConfiguration.Initialize();
            Require(Init(0x2000)!=0,"SDL gamepad initialization");
            try {
                Maps=AddGamepadMappingsFromFile(Path.Combine(Root,"gamecontrollerdb.txt"));
                Require(Maps>=0,"Load mappings");
                using var m=new MonitorPads();
                if(selfTest) Test(m,log,args.Contains("--render"));
                else {
                    m.Sample();
                    if(args.Contains("--snapshot")) SaveSnapshot(m);
                    else if(args.Contains("--render")) Preview(m);
                    else Application.Run(new Dashboard(m));
                }
            } finally { Quit(); }
            return 0;
        } catch(Exception ex) {
            log.AppendLine(ex.ToString());
            if(!automated) MessageBox.Show(ex.Message,"SixPad");
            return 1;
        } finally {
            if(log.Length>0) File.WriteAllText(Path.Combine(Root,selfTest?"self-test.txt":"snapshot.txt"),log.ToString(),Encoding.UTF8);
        }
    }
}
