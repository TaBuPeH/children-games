using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;

sealed class Scene : IDisposable {
    public readonly Bitmap Canvas = new Bitmap(640,360);
    readonly Graphics g;
    readonly Dictionary<string,Bitmap> art = new Dictionary<string,Bitmap>();
    readonly SolidBrush brush = new SolidBrush(Color.White);
    readonly Pen pen = new Pen(Color.White);
    const int White=0xf0ffff, Ice=0x9bd4e4, Cyan=0x4bfaff, Gold=0xffcf47, Ink=0x070f20,
              Sand=0xd4ba81, Pink=0xff527b, Violet=0xe78cff, Mint=0x56ffae, Orange=0xff904d;
    static readonly int[] colors = {White,Mint,Gold,Violet,Orange};
    static readonly string[] glows = {"blue","mint","gold","purple","gold"};
    static readonly string[] species = {"beetle","mite","spider","centipede"};
    static readonly string[] gifts = {"","FIRE RATE +0.10","+1 WING GUN","NOVA ROCKET","HOMING ROCKETS"};
    const int BaseY=Round.BaseY;
    Round r;
    double time;
    bool title;
    int top;

    public Scene() {
        g=Graphics.FromImage(Canvas);
        g.InterpolationMode=InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        var asm=Assembly.GetExecutingAssembly();
        foreach(string name in asm.GetManifestResourceNames()) if(name.EndsWith(".png")) {
            using(var file=asm.GetManifestResourceStream(name))
            using(var bitmap=new Bitmap(file)) art.Add(name.Substring(0,name.Length-4),new Bitmap(bitmap));
        }
    }
    public void Dispose() {
        foreach(var p in art.Values) p.Dispose();
        pen.Dispose(); brush.Dispose(); g.Dispose(); Canvas.Dispose();
    }
    static int I(double x) {return (int)Math.Round(x);}
    static Color Tint(int c,int alpha) {return Color.FromArgb(alpha,(c>>16)&255,(c>>8)&255,c&255);}
    void Box(int x,int y,int w,int h,int c,int a=255) {
        brush.Color=Tint(c,a); g.FillRectangle(brush,x,y,w,h);
    }
    void Line(int x,int y,int u,int v,int c,int alpha=255,int width=1) {
        pen.Color=Tint(c,alpha); pen.Width=width; g.DrawLine(pen,x,y,u,v);
    }
    void Halo(string name,int x,int y,int size) {
        g.DrawImage(art[name],x-size/2,y-size/2,size,size);
    }
    void Sprite(string name,int x,int y) {
        Bitmap b=art[name]; g.DrawImageUnscaled(b,x-b.Width/2,y-b.Height/2);
    }
    // Compact 5 by 7 arcade lettering, stored one column per byte.
    const string letters="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.+-:/!?<> ";
    static readonly string[] alphabet={
        "7E0909097E","7F49494936","3E41414122","7F4141221C","7F49494941","7F09090901",
        "3E4149497A","7F0808087F","41417F4141","2040413F01","7F08142241","7F40404040",
        "7F020C027F","7F0408107F","3E4141413E","7F09090906","3E4151215E","7F09192946",
        "4649494931","01017F0101","3F4040403F","1F2040201F","3F4038403F","6314081463",
        "0304780403","6151494543","3E5149453E","00427F4000","6251494946","2241494936",
        "1814127F10","2745454539","3E49494932","0161110907","3649494936","264949493E",
        "0060600000","08083E0808","0808080808","0036360000","6010080403","00005F0000",
        "0201590906","0814224100","0041221408","0000000000"
    };
    static readonly byte[,] font=MakeFont();
    static byte[,] MakeFont() {
        var f=new byte[128,5];
        for(int n=0;n<letters.Length;n++) for(int i=0;i<5;i++)
            f[letters[n],i]=Convert.ToByte(alphabet[n].Substring(i*2,2),16);
        return f;
    }
    void Text(string s,int x,int y,int c,int scale=1,bool center=true) {
        if(center) x-=(6*s.Length-1)*scale/2;
        brush.Color=Tint(c,255);
        foreach(char ch in s) {
            for(int i=0;i<5;i++) {
                int bits=font[ch,i];
                for(int j=0;bits>0;j++,bits>>=1) {
                    if((bits&1)==0) continue;
                    int first=j;
                    while((bits&2)!=0) { j++; bits>>=1; }
                    g.FillRectangle(brush,x+i*scale,y+first*scale,scale,scale*(1+j-first));
                }
            }
            x+=6*scale;
        }
    }
    void Background() {
        g.DrawImageUnscaled(art["ruins"],0,0);
        // Drifting debris below the ship and two rates of foreground parallax.
        for(int j=0;j<68;j++) {
            double depth=((j*97+time*28)%310)/310;
            int x=320+I(((j*173)%680-340)*(.55+depth)), y=I(31+depth*depth*300);
            Line(x,y,x+I((x-320)*.013),y+I(depth*4),0x6ab8c5,65);
        }
        Scroll("walls",22); Scroll("struts",48);
        for(int j=0;j<48;j++) {
            int x=I(15+j*53%133+6*Math.Sin(j+time)), y=I((j*91+time*(29+j%32))%360);
            if(j%2==0) x=639-x;
            if(j%5==1) Halo("gold",x,y,17);
            Box(x,y,1,1+j%3,0xff983d,110+j*13%144);
        }
    }
    void Scroll(string img,int speed) {
        int y=(int)(time*speed)%384;
        g.DrawImageUnscaled(art[img],0,y-384);
        g.DrawImageUnscaled(art[img],0,y);
    }
    static int X(double lane,double p) {return I(Round.TrackX(lane,p));}
    int Y(double p) {return I(r.TrackY(p));}
    public static int MouseLane(int x,int y,bool title) {
        double spread=106*Math.Max(.16,(BaseY-y)/(double)(BaseY-(title?Round.PracticeTop:Round.PlayTop)));
        return Math.Max(0,Math.Min(4,2+I((x-320)/spread)));
    }
    Point PulsePoint(Pulse shot,double p) {
        // Blend into the lane from the muzzle's position at the instant of firing.
        double weight=Math.Max(0,(p-.55)/.45);
        return new Point(I(Round.TrackX(shot.Lane,p)+(shot.Origin.X-320)*weight),
                         I(r.TrackY(p)+(shot.Origin.Y-BaseY)*weight));
    }
    void Tracks() {
        for(int i=0;i<5;i++) {
            bool on=r.Active(i);
            int edge=X(i,0), c=on?Sand:Ice;
            Line(edge,top,320,BaseY,Ink,140,4);
            Line(edge,top,320,BaseY,c,on?44:36,on?4:2);
            Line(edge,top,320,BaseY,c,on?140:72);
            for(int j=0;j<17;j++) {
                double p=(j+(time*1.6)%1)/17;
                Line(X(i,p),Y(p),X(i,p+.013),Y(p+.013),on?0xdec99d:0x7ad4ed,on?175:144,2);
            }
            int y=title?144:44;
            Line(edge,y+10,edge,top,c,on?138:95,2);

            // Match the five left-stick directions even where the tracks converge.

            double angle=(i-2)*Math.PI/4, dx=Math.Sin(angle), dy=-Math.Cos(angle);
            int tipX=edge+I(7*dx), tipY=y+I(7*dy);
            for(int layer=0;layer<=1;layer++) {
                int ink=layer==0?Ink:c, w=layer==0?7:3;
                Line(edge-I(7*dx),y-I(7*dy),tipX,tipY,ink,255,w);
                for(int sign=-1;sign<=1;sign+=2)
                    Line(tipX,tipY,edge+I(7*sign*dy),y-I(7*sign*dx),ink,255,w);
            }
            if(i==r.Lane) {
                Box(edge-15,y-4,2,8,0xc0ced9); Box(edge+13,y-4,2,8,0xc0ced9);
            }
        }
        foreach(var shot in r.Shots) {
            Point a=PulsePoint(shot,shot.Progress), b=PulsePoint(shot,Math.Min(1,shot.Progress+.048));
            bool wing=shot.Side!=0;
            Halo(wing?"gold":"blue",a.X,a.Y,25);
            Line(a.X,a.Y,b.X,b.Y,wing?0xe18b35:0x148bde,215,5);
            Line(a.X,a.Y,b.X,b.Y,wing?Gold:Cyan,240,3); Line(a.X,a.Y,b.X,b.Y,White,255,2);
        }
    }
    void Badge(Power power,int x,int y) {
        int c=colors[(int)power];
        Box(x-8,y-7,17,15,Ink); Box(x-7,y-8,15,17,Ink);
        if(power==Power.Rapid) {
            for(int j=-3;j<=3;j+=6) {
                Line(x+j-2,y-4,x+j+2,y,c,255,2);
                Line(x+j+2,y,x+j-2,y+4,c,255,2);
            }
        } else if(power==Power.Spread) {
            Box(x-5,y-1,11,3,c); Box(x-1,y-5,3,11,c);
        } else if(power==Power.Homing) {
            pen.Color=Tint(c,255); pen.Width=2;
            g.DrawEllipse(pen,x-5,y-5,10,10);
            Box(x-1,y-7,3,4,c); Box(x-1,y+4,3,4,c);
            Box(x-7,y-1,4,3,c); Box(x+4,y-1,4,3,c);
            Box(x-1,y-1,3,3,White);
        } else {
            Box(x-2,y-4,5,8,c); Box(x-1,y-6,3,2,c); Box(x,y-7,1,1,c);
            Box(x-1,y-2,3,3,White); Box(x-1,y+4,3,3,Gold);
            for(int side=-1;side<=1;side+=2)
                Line(x+2*side,y+1,x+5*side,y+5,c,255,2);
        }
    }
    void Enemy(Alien a) {
        int x=X(a.Track,a.Progress), y=Y(a.Progress)-I(a.Jump*24);
        if(a.Kind==Species.Orb) {
            double tail=Math.Max(0,a.Progress-Math.Min(.07,a.Age*.28));
            Line(X(a.Lane,tail),Y(tail),x,y,0xff2356,145,5);
            Line(X(a.Lane,tail),Y(tail),x,y,0xff9b87,220,2);
            Halo("rose",x,y,40);
            Box(x-6,y-3,13,7,0xff2054); Box(x-3,y-6,7,13,0xff2054);
            Box(x-3,y-3,7,7,0xff9120); Box(x-2,y-2,5,5,White);
            return;
        }
        int frame=(int)((time+a.Phase)*4)%2;
        if(a.Kind==Species.Centipede) {
            int lastX=x,lastY=y;
            for(int k=1;k<=4;k++) {
                double rise=BaseY-top, run=(a.Track-2)*106;
                double p=a.Progress-k*10.0/Math.Sqrt(rise*rise+run*run);
                if(p<0) continue;
                double track=a.Trail[k-1];
                int px=X(track,p)+I(Math.Sin(k+time*8)*3), py=Y(p);
                Line(lastX,lastY,px,py,0xb34125,255,6);
                Sprite("segment",px,py);
                lastX=px; lastY=py;
            }
        }
        if(a.Gift!=Power.None) {
            int c=colors[(int)a.Gift], radius=I(23+2*Math.Sin(time*5));
            Halo(glows[(int)a.Gift],x,y,74);
            for(int j=0;j<12;j++) {
                double t=time*1.8+j*Math.PI/6;
                Box(x+I(radius*Math.Cos(t))-1,y+I(radius*Math.Sin(t))-1,2,2,c,215);
            }
        }
        if(a.Kind==Species.Mite) {
            Halo("purple",x,y,47); y+=I(2*Math.Sin(a.Age*5));
        }
        if(a.Jump>0) {
            Box(x-9,Y(a.Progress),19,4,Ink,160);
            Line(x,y+5,X(a.Target,a.Progress),Y(a.Progress),Pink,100);
        }
        Sprite(species[(int)a.Kind]+frame,x,y);
        if(r.Homing!=null && r.Homing.Target==a) {
            int d=I(16+2*Math.Sin(time*20));
            for(int i=-1;i<=1;i+=2) for(int j=-1;j<=1;j+=2) {
                Line(x+i*d,y+j*d,x+i*(d-6),y+j*d,Orange,255,2);
                Line(x+i*d,y+j*d,x+i*d,y+j*(d-6),Orange,255,2);
            }
        }
        if(a.FireAt>0 && a.FireAt-a.Progress<.05) {
            int u=X(a.Lane,a.Progress+.056), v=Y(a.Progress+.056);
            Halo("rose",u,v,38);
            Box(u-3,v-3,7,7,Pink); Box(u-1,v-1,3,3,White);
        }
        if(a.Gift!=Power.None) Badge(a.Gift,x+16,y-13);
    }
    void Ship() {
        // The entire aircraft pivots where the five tracks meet. Practice has a wider fan.
        double angle=r.Heading(r.Lane);
        GraphicsState world=g.Save();
        g.TranslateTransform(320,BaseY);
        g.RotateTransform((float)(angle*180/Math.PI));
        for(int side=-1;side<=1;side+=2) {
            int x=12*side, flame=I(13+3*Math.Sin(45*time+side));
            Halo("blue",x,18,51);
            for(int i=0;i<flame;i++) {
                int w=I(5.0*(flame-i)/flame);
                Box(x-w,15+i,2*w+1,1,0x1abaef);
                if(w>1) Box(x-w+2,15+i,2*w-3,1,White);
            }
        }
        var wing=art["wing"];
        g.DrawImage(wing,-wing.Width/2,-wing.Height/2,wing.Width,wing.Height);
        Line(0,-19,0,-29,Ink,255,9);
        Line(0,-19,0,-29,0x679cb2,255,6);
        Line(0,-19,0,-29,White,255,2);
        if(r.Flash>0) Halo("blue",0,-29,28);
        Box(-3,-32,7,7,Cyan); Box(-2,-31,5,5,White);
        for(int side=-1;side<=1;side+=2) {
            int x=Round.WingX*side, y=Round.WingY;
            bool firing=r.Flash>0 && r.Shots.Exists(p=>p.Side==side && p.Progress>.87);
            bool armed=r.WingLane(side)>=0 || firing;
            int c=side==1 && r.Ammo>0 ? Orange : side==-1 && r.NovaReady ? Violet : armed ? Gold : 0x679cb2;
            Box(x-4,y+4,9,16,Ink); Box(x-3,y+5,7,13,0x456482);
            Box(x-2,y+7,5,8,c); Box(x-1,y+8,2,6,White);
            Box(x-3,y-1,7,8,Ink); Box(x-2,y,5,6,c); Box(x-1,y,2,6,White);
            if(firing) Halo("gold",x,y,28);
        }
        g.Restore(world);
        if(r.Grace>0) {
            pen.Color=Tint(Cyan,I(130+60*Math.Sin(time*7))); pen.Width=2;
            g.DrawEllipse(pen,282,BaseY-32,76,64);
        }
    }
    void DrawSeeker() {
        var s=r.Homing;
        if(s==null) return;
        GraphicsState world=g.Save();
        g.TranslateTransform((float)s.X,(float)s.Y);
        g.RotateTransform((float)(s.Angle*180/Math.PI));
        Halo("gold",0,6,44);
        int flame=I(10+3*Math.Sin(62*time));
        Box(-2,6,5,flame,0xff5729); Box(-1,6,3,flame-3,Gold); Box(0,6,1,flame-5,White);
        Box(-4,-5,9,12,Ink); Box(-2,-8,5,4,Ink);
        Box(-3,-4,7,10,White); Box(-2,-7,5,4,Orange); Box(-1,-9,3,3,Orange);
        Box(-2,-2,5,3,0x29466b); Box(-1,-2,2,2,Cyan);
        for(int side=-1;side<=1;side+=2) Line(side*2,2,side*5,7,Orange,255,3);
        g.Restore(world);
    }
    void Nova() {
        if(r.RocketLeft>0) {
            double t=1-r.RocketLeft/Round.RocketFlight;
            double heading=r.Heading(r.LaunchLane), u=1-t;
            double x0=r.NovaOrigin.X, y0=r.NovaOrigin.Y;
            double cx=x0+55*Math.Sin(heading), cy=y0-55*Math.Cos(heading);
            double x=u*u*x0+2*u*t*cx+t*t*320, y=u*u*y0+2*u*t*cy+t*t*180;
            double angle=Math.Atan2(u*(cx-x0)+t*(320-cx),u*(y0-cy)+t*(cy-180));
            GraphicsState world=g.Save();
            g.TranslateTransform((float)x,(float)y);
            g.RotateTransform((float)(angle*180/Math.PI));
            Halo("purple",0,4,88);
            int length=I(21+4*Math.Sin(time*47));
            for(int j=0;j<length;j++) {
                int w=I(6.0*(length-j)/length);
                Box(-w,19+j,2*w+1,1,j<length/2?Gold:0xff7c39);
                if(w>1) Box(2-w,19+j,2*w-3,1,White);
            }
            var rocket=art["rocket"];
            g.DrawImage(rocket,-rocket.Width/2,-rocket.Height/2,rocket.Width,rocket.Height);
            g.Restore(world);
        }
        if(r.BlastLeft>0) {
            double t=1-r.BlastLeft/Round.BlastTime;
            int radius=I(12+351*t*(2-t)), alpha=I(220*(1-t));
            Halo("purple",320,180,I(150*(1-t))+4);
            for(int j=0;j<3;j++) {
                int size=I(radius*(1-.12*j));
                pen.Color=Tint(j==1?White:Violet,alpha);
                pen.Width=j==0?5:2;
                g.DrawEllipse(pen,320-size,180-size,2*size,2*size);
            }
            for(int j=0;j<32;j++) {
                double theta=Math.PI*j/16, dx=Math.Cos(theta), dy=Math.Sin(theta);
                double distance=radius*(.37+(j*17%13)*.045);
                Line(320+I(dx*distance),180+I(dy*distance),
                     320+I(dx*(distance+13)),180+I(dy*(distance+13)),j%3==0?Gold:Violet,alpha,3);
            }
        }
    }
    void Effects() {
        foreach(var b in r.Sparks) {
            double t=1-b.Life/.42;
            int x=X(b.Lane,b.Progress), y=Y(b.Progress)-I(b.Jump*24), c=b.Hurt?Pink:b.Gift==Power.None?Gold:colors[(int)b.Gift];
            if(b.Clash) {
                // Keep both colours at the contact point, then scatter them outward.
                double angle=Math.Atan2(X(b.Lane,0)-320,BaseY-top);
                int dx=I(10*Math.Sin(angle)), dy=-I(10*Math.Cos(angle));
                if(t<.32) {
                    Line(x,y,x+dx,y+dy,Pink,255,5);
                    Line(x,y,x-dx,y-dy,Gold,255,5);
                    Box(x-6,y-1,13,3,White); Box(x-1,y-6,3,13,White);
                }
                int radius=I(4+19*t), alpha=I(255*(1-t));
                pen.Color=Tint(White,alpha); pen.Width=1;
                g.DrawEllipse(pen,x-radius,y-radius,radius*2,radius*2);
                for(int k=0;k<10;k++) {
                    double ray=angle+k*Math.PI/5, d=radius+8*t;
                    Box(x+I(d*Math.Sin(ray))-1,y-I(d*Math.Cos(ray))-1,3,3,k%2==0?Pink:Gold,alpha);
                }
                continue;
            }
            if(t<.5) Halo(b.Hurt?"rose":"gold",x,y,I(75-115*t));
            for(int k=0;k<14;k++) {
                double rad=(k%3*9+17)*t;
                int size=t<.4?4:t<.78?2:1;
                Box(x+I(rad*Math.Cos(k*2.7)),y+I(rad*Math.Sin(k*2.7)+t*t*10),size,size,k%3==0?White:c);
            }
        }
    }

    void Heart(int x,int y,bool full) {
        int c=full?Pink:0x344459;
        Box(x+2,y,4,2,c); Box(x+8,y,4,2,c);
        Box(x,y+2,14,5,c);
        for(int i=1;i<=3;i++) Box(x+2*i,y+5+2*i,14-4*i,2,c);
        if(full) { Box(x+2,y+2,3,2,0xffdbcd); Box(x+5,y+10,4,1,0xc52956); }
    }
    void Prompt(string s,int y) {
        int w=s.Length*12+46, x=320-w/2;
        Box(x-3,y-3,w+6,30,Ink);
        Box(x,y+3,w,23,0xba4b20); Box(x,y,w,23,Gold);
        Box(x,y,w,2,0xfff6af);
        Text(s,320,y+5,Ink,2);
        int n=I(2*Math.Sin(time*5));
        for(int i=-1;i<=1;i+=2) {
            int p=320+i*(w/2+12+n);
            Line(p+i*5,y+5,p,y+11,Gold,255,3);
            Line(p+i*5,y+17,p,y+11,Gold,255,3);
        }
    }
    void Hud(string device,bool muted) {
        bool pad=device!="KEYBOARD";
        string start=pad?"START":"ENTER";
        Box(0,0,640,27,Ink); Box(0,26,640,1,0x325472);
        Box(0,335,640,25,Ink); Box(0,335,640,1,0x325472);
        if(title) {
            Text("BEST",17,10,Ice,1,false); Text(r.Best.ToString("D6"),57,7,White,2,false);
            Text("FREE PRACTICE",320,10,Cyan);
            Sprite("logo",320,62);
            Prompt(start+" TO PLAY",101);
            Text("AIM",144,274,Gold,2);
            Text(pad?"LEFT STICK":"ARROWS / 1-5",144,295,White);
            Text("SHOOT",494,274,Cyan,2);
            Text(pad?"FACE BUTTON / RT":"SPACE / CLICK",494,295,White);
            Text("HOLD FOR RAPID FIRE",494,308,Ice);
            for(int j=1;j<gifts.Length;j++) {
                int x=23+(j-1)*160;
                string label=j==(int)Power.Homing && r.Ammo>0 ? "HOMING X"+r.Ammo : gifts[j];
                Badge((Power)j,x,347); Text(label,x+18,344,colors[j],1,false);
            }
        } else {
            for(int i=0;i<Round.MaxHearts;i++) Heart(14+19*i,7,i<r.Hearts);
            Text("SCORE",146,10,Ice);
            Text(r.Score.ToString("D6"),210,7,White,2);
            Text("SECTOR "+r.Sector.ToString("D2"),320,10,Gold);
            Text("BEST",396,10,Ice); Text(r.Best.ToString("D6"),457,7,White,2);
            Badge(Power.Rapid,23,347);
            Text("X"+r.FireRate.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture),40,344,Mint,1,false);
            Badge(Power.Spread,113,347);
            Text(r.Width+(r.Width==1?" LANE":" LANES"),130,344,Gold,1,false);
            if(r.NovaReady || r.RocketLeft>0 || r.BlastLeft>0) {
                Badge(Power.Rocket,280,347);
                Text(r.NovaReady?"NOVA READY":gifts[(int)Power.Rocket],326,344,Violet);
            } else if(r.Ammo>0 || r.Homing!=null) {
                Badge(Power.Homing,218,347);
                Text("HOMING X"+r.Ammo,266,344,Orange);
                Text(pad?"RT SHOOT":"SPACE SHOOT",354,344,Cyan);
            } else {
                Text(pad?"STICK AIM":"ARROWS AIM",253,344,Ice);
                Text(pad?"RT SHOOT":"SPACE SHOOT",354,344,Cyan);
            }
            Text(start+"  PAUSE",476,344,Ice);
            Text("F11  FULL",593,344,Ice);
            if(r.DamageFlash>0) {
                Box(0,27,640,3,Pink); Box(0,332,640,3,Pink);
                Box(0,27,3,308,Pink); Box(637,27,3,308,Pink);
            }
        }
        if(r.Banner>0) {
            string s=gifts[(int)r.Prize];
            int y=title ? 245 : 297;
            Box(147-s.Length*6-10,y-6,s.Length*12+20,26,Ink,230);
            Text(s,147,y,colors[(int)r.Prize],2);
        }
        Text(device,552,10,pad?Cyan:Ice);
        int sound=muted?Pink:White;
        for(int i=0;i<3;i++) Box(599+4*i,16-(i+1)*3,2,(i+1)*3,sound);
        if(muted) Line(598,6,610,18,Pink,255,2);
        if(title) Text("F11",625,10,Ice);
        else { Box(622,8,3,11,Ice); Box(628,8,3,11,Ice); }
        if(r.State==ScreenState.Paused || r.State==ScreenState.End) {
            bool end=r.State==ScreenState.End;
            Box(0,27,640,308,Ink,157);
            Box(143,99,354,157,Ink,246);
            Box(143,99,354,2,Cyan); Box(143,254,354,2,Cyan);
            Text(end?"NICE FLYING!":"PAUSED",320,119,White,3);
            Text("SCORE "+r.Score+"   BEST "+r.Best,320,157,Cyan,2);
            Prompt(start+(end?" TO RETRY":" TO RESUME"),191);
            Text("ESC  BACK TO PRACTICE",320,232,Ice);
        }
    }
    public void Draw(Round round,string device,bool muted) {
        r=round; time=r.Elapsed; title=r.State==ScreenState.Title; top=r.Top;
        Background();
        g.SetClip(new Rectangle(0,title?130:27,640,title?205:308));
        Tracks();
        foreach(var a in r.Aliens) Enemy(a);
        Ship(); DrawSeeker(); Effects(); Nova();
        g.ResetClip();
        Hud(device,muted);
    }
}
