using System.Drawing.Drawing2D;

sealed class Dashboard : Form
{
    readonly MonitorPads monitor;
    readonly System.Windows.Forms.Timer timer=new() { Interval=16 };
    static readonly int[] Accent=[0xff7979,0x66aaff,0x57dfbb,0xf7ce62,0xc799ff,0xffa776];
    static Color C(int rgb)=>Color.FromArgb(unchecked((int)0xff000000)|rgb);
    readonly Font title=new("Segoe UI",22,FontStyle.Bold,GraphicsUnit.Pixel),
        medium=new("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel),
        normal=new("Segoe UI",14,FontStyle.Regular,GraphicsUnit.Pixel),
        small=new("Segoe UI",12,FontStyle.Regular,GraphicsUnit.Pixel);
    string status="";
    long until;
    public Dashboard(MonitorPads m)
    {
        monitor=m;
        Text="SixPad   /   Controller test";
        ClientSize=new(990,620);
        MinimumSize=new(850,580);
        StartPosition=FormStartPosition.CenterScreen;
        DoubleBuffered=true;
        BackColor=C(0x0c1422);
        timer.Tick+=(_,_)=>{
            try { monitor.Sample(); Invalidate(); }
            catch(Exception ex) { timer.Stop(); MessageBox.Show(ex.Message,"Input error"); Close(); }
        };
        Shown+=(_,_)=>timer.Start();
        KeyDown+=(_,e)=>{
            if(e.KeyCode==Keys.Escape) Close();
            if(e.KeyCode==Keys.R) {
                monitor.Reset();
            }
            if(e.KeyCode==Keys.S) {
                try {
                    Program.SaveSnapshot(monitor);
                    status="Saved snapshot.txt beside SixPad.exe";
                } catch(Exception ex) { status=ex.Message; }
                until=Environment.TickCount64+3500;
            }
        };
    }
    protected override void Dispose(bool disposing)
    {
        if(disposing) { timer.Dispose(); title.Dispose(); medium.Dispose(); normal.Dispose(); small.Dispose(); }
        base.Dispose(disposing);
    }
    protected override void OnPaint(PaintEventArgs e)=>Render(e.Graphics);
    public void Render(Graphics g)
    {
        int w=ClientSize.Width,h=ClientSize.Height;
        g.Clear(BackColor);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        void Box(int x,int y,int width,int height,int color) {
            using var b=new SolidBrush(C(color)); g.FillRectangle(b,x,y,width,height);
        }
        void Label(string value,Font font,int x,int y,int width,int color=0xf0f4fb) {
            TextRenderer.DrawText(g,value,font,new Rectangle(x,y,width,font.Height+4),C(color),
              TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
        }
        void Dot(int x,int y,int radius,int color) {
            using var b=new SolidBrush(C(color)); g.FillEllipse(b,x-radius,y-radius,radius*2,radius*2);
        }
        const int dim=0xa6b6cf, mint=0x6fe7c5;
        Label("SixPad   /   Controller test",title,26,19,420);
        Label($"{monitor.Count} connected     {monitor.Active} active     {monitor.Peak} peak",medium,w-305,26,290,mint);
        Label("Press a button on each pad, then hold all six together. Use the D-pad to try a side.",normal,26,57,w-50,dim);
        int row=(h-175)/6;
        int sticks=w/2-32;
        for(int i=0;i<6;i++) {
            int y=92+i*row, mid=y+(row-6)/2;
            var p=monitor.Seats[i];
            Box(24,y,w-48,row-6,p?.Active==true ? 0x1d3645 : 0x152339);
            Box(24,y,5,row-6,Accent[i]);
            Label($"P{i+1}",medium,45,mid-11,37);
            if(p==null) {
                Label("Waiting for controller",normal,95,mid-10,300,dim);
                continue;
            }
            Label(p.Name,medium,95,mid-23,sticks-126);
            Label(p.Kind,small,95,mid+3,sticks-125,dim);
            for(int j=0;j<2;j++) {
                int x=sticks+48*j;
                Dot(x,mid,18,0x344a63); Dot(x,mid,16,0x0e1828);
                Dot(x+p.Axes[2*j]*12/32768,mid+p.Axes[2*j+1]*12/32768,5,mint);
                int bx=sticks+78,by=mid-14+j*20;
                Label(p.Mapped?(j==0?"LT":"RT"):$"{5+j}",small,bx,by-4,24,dim);
                Box(bx+23,by,58,7,0x344a63);
                Box(bx+23,by,Math.Clamp(p.Axes[j+4]*58/32767,0,58),7,mint);
            }
            int tx=sticks+180;
            Label(p.Keys() is {Length:>0} keys?keys:"No buttons held",normal,tx,mid-21,w-tx-120,p.Buttons==0?dim:mint);
            Label($"{System.Numerics.BitOperations.PopCount(p.Seen)} buttons tested",small,tx,mid+3,w-tx-120,dim);
            Label(p.Mapped?new[]{"Home","Centre","Away"}[p.Side+1]:"Raw",medium,w-102,mid-11,74,p.Side==0?dim:mint);
        }
        string info=monitor.Warning!=""?monitor.Warning:monitor.Extra>0?$"{monitor.Extra} additional devices outside this test":
            "Standalone SDL test   /   Check that each pad lights up just one row.";
        Label(Environment.TickCount64<until?status:info,normal,26,h-69,w-52,mint);
        Label("S   Save report          R   Reset test          Esc   Close",small,26,h-36,w-52,dim);
    }
}
