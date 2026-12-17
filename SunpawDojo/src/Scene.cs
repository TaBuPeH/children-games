using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Threading.Tasks;

sealed partial class Scene : IDisposable {
    public readonly Bitmap Canvas = new Bitmap(1280,720,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
    readonly Graphics g;
    readonly Dictionary<string,Bitmap> art = new Dictionary<string,Bitmap>();
    readonly SolidBrush brush = new SolidBrush(Color.White);
    readonly Pen pen = new Pen(Color.White);
    const int White=0xfff1cf, Gold=0xffcf56, Ink=0x1c152e, Red=0xf44844, Mint=0x6df5cf;
    public const int ButtonTop=310;
    Round r;
    double time;
    public Scene() {
        g=Graphics.FromImage(Canvas);
        g.ScaleTransform(2,2);
        g.InterpolationMode=InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        foreach(string name in new[]{"fighters","logo","tree","treeSky","waiting"}) art.Add(name,Read(name));
        foreach(string name in backgrounds) art.Add(name,Read(name));
    }
    static Bitmap Read(string name) {
        using(var file=Assembly.GetExecutingAssembly().GetManifestResourceStream(name+".png"))
        using(var temp=new Bitmap(file)) {
            var bmp=new Bitmap(temp.Width,temp.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using(var target=Graphics.FromImage(bmp)) target.DrawImageUnscaled(temp,0,0);
            return bmp;
        }
    }
    // Decode at most one large animation sheet per player at a time. While the
    // cursor moves, skip stale selections and use the resident idle sprites.
    sealed class FighterArt : IDisposable {
        int kind=-1;
        Task<Bitmap> loading;
        public Bitmap Get(int who,bool preview) {
            if (loading!=null && !loading.IsCompleted && preview) return null;
            if (kind!=who) {
                if (loading!=null) loading.GetAwaiter().GetResult().Dispose();
                kind=who;
                loading=Task.Run(()=>Read("animal"+who));
            }
            if (preview && !loading.IsCompleted) return null;
            return loading.GetAwaiter().GetResult();
        }
        public void Dispose() {
            if (loading!=null) loading.GetAwaiter().GetResult().Dispose();
        }
    }
    readonly FighterArt firstArt=new FighterArt(),secondArt=new FighterArt();
    public void Dispose() {
        firstArt.Dispose(); secondArt.Dispose();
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

    void Disc(int x,int y,int rx,int ry,int c,int a=255) {
        brush.Color=Tint(c,a);
        g.FillEllipse(brush,x-rx,y-ry,rx*2+1,ry*2+1);
    }
    void Plaque(int x,int y,int w,int h,int color) {
        Box(x+3,y,w-6,h,color);
        Box(x,y+3,w,h-6,color);
    }
    void Label(string s,int x,int y,int color,int size=1) {
        Text(s,x+1,y+2,Ink,size);
        Text(s,x,y,color,size);
    }
    void Star(int x,int y,int c) {
        for(int j=0;j<5;j++) {
            double a=2*Math.PI*j/5;
            Line(x,y,x+I(7*Math.Sin(a)),y-I(7*Math.Cos(a)),c,255,3);
        }
        Disc(x,y,4,4,c);
    }
    static readonly string[] backgrounds={"terrace","bamboo","rain","storm","snow","dusk","moon"};
    void Terrace(bool festive) {
        Arena arena=r.State==ScreenState.Title?Arena.Sunset:r.Background;
        g.DrawImage(art[backgrounds[(int)arena]],0,0,640,360);
        if (arena==Arena.Rain || arena==Arena.Storm) {
            bool storm=arena==Arena.Storm;
            if (storm) Lightning();
            for(int j=0;j<(storm?205:140);j++) {
                int speed=235+j%6*41,wind=storm?172:52;
                int x=I(((j*139+j*j*7)%680-time*wind)%680+680)%680-20;
                int y=I((j*47+j*j*13+time*speed)%326)-15;
                Line(x,y,x-wind/24,y+speed/24,0xb7eaff,70+j%4*22);
            }
            for(int j=0;j<24;j++) {
                double phase=time*2.6+j*.413,t=phase%1;
                int x=(j*103+(int)phase*73)%640,y=236+(j*27)%68;
                pen.Color=Tint(0xb7eaff,I(155*(1-t))); pen.Width=1;
                g.DrawEllipse(pen,x-I(9*t),y,I(18*t)+1,I(4*t)+1);
            }
        } else if (arena==Arena.Snow || arena==Arena.Bamboo) {
            bool snow=arena==Arena.Snow;
            for(int j=0;j<(snow?114:28);j++) {
                int x=I((j*131+time*17+10*Math.Cos(j+time*2))%680)-20;
                int y=I((j*43+time*(22+j%5*7))%308);
                if (snow) Disc(x,y,j%3,j%3,0xf5ffff,130+j%5*30);
                else Line(x,y,x+5,y+I(4*Math.Sin(time*4+j)),j%2==0?0xc2fa43:0x42c951,220,2);
            }
        }
        if (!festive && arena>=Arena.Bamboo && arena<=Arena.Snow) return;
        // Drifting petals and birds over the pass.
        for(int i=0;i<5;i++) {
            int x=I(((time*10+i*12+251)%860)-110),y=I(115+6*Math.Sin(i*2)+7*Math.Cos(.9*time+i*.35));
            int wing=I(2*Math.Sin(6*time+i));
            Line(x-4,y-wing,x,y+1,0x793850);
            Line(x,y+1,x+4,y-wing,0x793850);
        }
        for(int i=0;i<(festive?134:29);i++) {
            int x=I((i*177+time*(11+i%6)+19*Math.Sin(i+time*.9))%680)-20;
            int y=I((i*29+time*(17+i%8))%276);
            int c=festive ? Roster.Buttons[i%4] : i%2==0?0xffa3ac:0xf06479;
            Box(x,y,3,2,c);
            Box(x+2,y+I(Math.Sin(time*4+i)),2,1,White);
        }
    }
    void Lightning() {
        double pulse=(time+.12)%3.6;
        if (pulse>.65) return;
        int x=(int)((time+.12)/3.6)%2==0?416:223;
        int a=I(245*(1-pulse/.65));
        for(int j=0;j<12;j++) Disc(x,96,125-j*9,108-j*8,0xcacaff,a/48);
        for(int j=0;j<12;j++) {
            int u=x+(j%3==0?17:-11)+I(9*Math.Sin(j*12.23)),y=j*12;
            Line(x,y,u,y+12,0xafabff,a/2,8);
            Line(x,y,u,y+12,0xffffff,a,2);
            if (j==6 || j==9) {
                Line(x,y,x-28,y+11,White,a,1);
                Line(x-28,y+11,x-38,y+28,White,a,1);
            }
            x=u;
        }
    }
    void Sprite(int who,int pose,int direction,double position,int ground,double scale,bool airborne=false,double turn=0) {
        int x=I(position);
        if (!airborne) {
            Disc(x,ground-1,I(50*scale),I(7*scale),Ink,125);
            Disc(x,ground-1,I(37*scale),I(4*scale),Ink,135);
        }
        int lift=pose==18 ? 8 : pose==28 ? 5 : pose==27 ? 2 : 0;
        var state=g.Save();
        g.TranslateTransform(x,ground-lift);
        g.ScaleTransform((float)(direction*scale),(float)scale);
        if (turn!=0) {
            g.TranslateTransform(0,-58);
            g.RotateTransform((float)turn);
            g.TranslateTransform(0,58);
        }
        bool preview=r.State==ScreenState.Title || r.State==ScreenState.Pick;
        bool cycling=r.State==ScreenState.Pick && !r.Versus && direction<0 && pose<4;
        var slot=(preview?direction>0:who==r.One.Kind)?firstArt:secondArt;
        Bitmap sheet=cycling?null:slot.Get(who,preview);
        if (sheet==null)
            g.DrawImage(art["waiting"],new Rectangle(-89,-142,192,152),192*(pose%4),152*who,192,152,GraphicsUnit.Pixel);
        else g.DrawImage(sheet,new Rectangle(-89,-142,192,152),384*(pose%35),304*(pose/35),384,304,GraphicsUnit.Pixel);
        g.Restore(state);
    }
    void Controls(int player,bool keyboard) {
        Fighter fighter=player==0?r.One:r.Two;
        int w=r.Versus?80:160;
        string letters=keyboard?(player==0?"ZXCV":"HJKL"):"ABXY";
        for(int i=0;i<4;i++) {
            int kind=r.State==ScreenState.Title?(player==0?0:9):fighter.Kind;
            Combo move=Roster.Moves[kind,i];
            int x=player*320+i*w,c=Roster.Buttons[i];
            bool live=fighter.Active==i;
            if (live) {
                Box(x+2,311,w-4,47,c,48);
                Box(x+2,310,w-4,2,c);
                Box(x+2,358,w-4,2,c);
            }
            if (i>0) Box(x,318,1,33,0x503047);
            int px=x+(r.Versus?23:25),py=r.Versus?325:334;
            int size=r.Versus?12:15;
            Disc(px,py,size,size,c);
            Disc(px,py,size-2,size-2,live?c:Ink);
            Text(letters[i].ToString(),px,py-7,live?Ink:c,2);
            int n=move.Beats.Length;
            if (r.Versus) {
                Text(move.Name,x+40,344,live?c:White);
                Text(n+"X",x+56,320,c);
            } else {
                Text(move.Name,x+47,322,live?c:White,2,false);
                Text(n+" HIT "+move.Label,x+81,343,c,1,false);
            }
            for(int j=0;j<n;j++) {
                int u=x+(r.Versus?45:50)+j*8,y=r.Versus?331:345;
                Box(u,y,5,3,c); Box(u+1,y-1,3,5,c);
            }
        }
    }
    void SoundIcon(bool mute) {
        Plaque(610,6,24,20,Ink);
        Box(615,14,3,5,White);
        for(int i=0;i<4;i++) Box(618+i,14-i,1,5+2*i,White);
        if(mute) {
            Line(624,13,629,19,Red); Line(629,13,624,19,Red);
        } else {
            Box(624,14,1,5,Gold); Box(627,12,1,9,Gold);
        }
    }
    void Health(Fighter f,int ground) {
        // Narrower than the minimum gap, even when both fighters land together.
        int x=I(f.X),y=ground-161;
        bool first=f==r.One;
        int c=first?Mint:Gold;
        Plaque(x-41,y,82,24,Ink);
        Text((first?"P1 ":r.Versus?"P2 ":"CPU ")+f.Name,x-37,y+4,c,1,false);
        string hp=f.Health.ToString();
        Text(hp,x+38-hp.Length*6,y+4,White,1,false);
        int width=I(f.Health*74.0/Round.MaxHealth);
        Box(x-37,y+14,74,7,0x602540);
        Box(x-37,y+14,width,7,0xb91d40);
        Box(x-37,y+14,width,5,Red);
        Box(x-37,y+14,width,2,0xff9173);
        if (f.Hurt>0 && r.State==ScreenState.Playing) {
            int u=x-f.Facing*60,v=y+I(10*f.Hurt/.26)-6;
            Box(x-37+width,y+14,I(f.Damage*.74),7,White,I(255*f.Hurt/.26));
            Plaque(u-15,v,30,20,Ink);
            Text("-"+f.Damage,u,v+3,0xff867b,2);
        }
    }
    void Header() {
        Plaque(245,4,150,24,Ink);
        int sec=r.Remaining;
        Text((sec/60)+":"+(sec%60).ToString("00"),279,9,sec<=10?Red:Gold,2);
        Text(r.Versus?"VERSUS":"DUEL "+(r.Stage+1)+"/15",344,13,White);
        if (!r.Versus) Star(384,16,r.Star?Gold:0x68465b);
    }
    void Opening(string device) {
        Plaque(7,6,12+6*device.Length,19,Ink);
        Text(device,13,12,Mint,1,false);
        if(r.Best>0) {
            Plaque(512,6,93,20,Ink);
            Star(524,16,Gold);
            Text("BEST "+r.Best+"/15",536,13,White,1,false);
        }
        Sprite(0,(int)(time*3)%4,1,112,276,1.42);
        Sprite(9,(int)(time*3+2)%4,-1,528,276,1.42);
        g.DrawImage(art["logo"],136,13+I(2*Math.Sin(time*2)),368,130);
        for(int j=0;j<3;j++) {
            int x=j==0?157:j==1?475:418,y=j==0?40:j==1?76:105;
            int size=I(4+3*Math.Sin(time*4+j*2));
            Line(x-size,y,x+size,y,White,255,2);
            Line(x,y-size-2,x,y+size+2,White,255,2);
        }
        for(int i=0;i<2;i++) {
            int x=193+i*130;
            bool selected=r.Versus==(i==1);
            int top=201+(selected?I(2*Math.Sin(time*3))-4:0);
            Plaque(x,top,124,39,Ink);
            Plaque(x+3,top+3,118,30,selected?0xe34132:0x4b2945);
            Box(x+7,top+3,110,2,selected?Gold:0x81505c);
            Label(i==0?"1 PLAYER":"2 PLAYERS",x+62,top+11,selected?White:0xd9a7a4,2);
            if(selected) {
                int u=x+62;
                for(int j=0;j<7;j++) Box(u-6+j,top-11+j,13-j*2,1,Gold);
            }
        }
        Plaque(216,249,208,23,Ink);
        Text(device=="KEYBOARD"?"<  >  CHOOSE    ENTER TO START":"<  >  CHOOSE    PRESS START",320,257,White);
        Plaque(162,283,316,19,Ink);
        Text("16 FIGHTERS   /   64 COMBOS   /   7 ARENAS",320,289,Gold);
    }
    public const int ArenaTop=307;
    const int GridX=168, GridY=52, CellW=76, CellH=51;
    public static int PickIndex(int x,int y) {
        if (x<GridX || x>=GridX+4*CellW || y<GridY || y>=GridY+4*CellH) return -1;
        return (x-GridX)/CellW+4*((y-GridY)/CellH);
    }
    void Selection(string first,string second) {
        Plaque(153,8,334,35,Ink);
        Label("PICK YOUR FIGHTER",320,14,Gold,3);
        for(int i=0;i<Roster.Names.Length;i++) {
            int x=GridX+i%4*CellW,y=GridY+i/4*CellH;
            bool a=r.One.Kind==i,b=r.Two.Kind==i;
            int accent=Roster.Colors[i];
            Plaque(x,y,73,48,a?Mint:b?Gold:Ink);
            if (a && b) Box(x+37,y,36,48,Gold);
            Plaque(x+3,y+3,67,42,Ink);
            Box(x+3,y+3,67,42,a?Mint:b?Gold:accent,a||b?87:38);
            g.DrawImage(art["fighters"],new Rectangle(x+17,y,39,39),0,140*i,140,140,GraphicsUnit.Pixel);
            Label(Roster.Names[i],x+36,y+37,a?Mint:b?Gold:White);
            if (a) {
                Box(x,y,18,13,Mint);
                Text("P1",x+9,y+3,Ink);
            }
            if (b) {
                Box(x+51,y,22,13,Gold);
                Text(r.Versus?"P2":"CPU",x+62,y+3,Ink);
            }
        }
        for(int p=0;p<2;p++) {
            Fighter f=p==0?r.One:r.Two;
            bool cpu=p==1 && !r.Versus;
            int x=p==0?83:557,c=p==0?Mint:Gold;
            string device=p==0?first:second;
            string tag=p==0?"P1":cpu?"CPU":"P2";
            Plaque(x-66,56,132,27,Ink);
            Text(tag+" "+f.Name,x,62,c,2);
            Sprite(f.Kind,f.Ready?16:(int)(time*3)%4,p==0?1:-1,x,242,f.Kind==6 || f.Kind==7?1:1.14);
            Plaque(x-62,250,124,39,Ink);
            bool taken=r.Taken(p);
            Text(taken?"TAKEN":f.Ready?"READY":cpu?"PICKING":"CHOOSE",x,256,taken?Red:f.Ready?Mint:c,2);
            Text(cpu?"RIVAL 1":device,x,276,White);
        }
        string p1=first=="KEYBOARD"?(r.Versus?"WASD / Z":"ARROWS / ENTER"):"STICK / A";
        string p2=second=="KEYBOARD"?"ARROWS / H":"STICK / A";
        Plaque(170,266,300,24,Ink);
        if (r.Taken(0) || r.Taken(1)) {
            Text((r.Taken(0)?"P1":"P2")+" PICK ANOTHER FIGHTER",320,271,Gold,2);
        } else if (r.Versus) {
            Text("P1 "+p1,246,274,Mint);
            Text("P2 "+p2,394,274,Gold);
        } else Text(r.One.Ready?(r.Two.Ready?"READY!":"CPU PICKING..."):p1,320,271,White,2);
        Box(0,ArenaTop,640,53,Ink);
        Box(0,ArenaTop,640,2,Gold);
        Text(first=="KEYBOARD"?"Q  <":"LB  <",90,325,Mint,2);
        Text(first=="KEYBOARD"?">  E":">  RB",550,325,Mint,2);
        Text("ARENA  /  "+Round.Arenas[(int)r.Background],320,318,White,2);
        for(int i=0;i<Round.Arenas.Length;i++) {
            int x=320+(i-3)*18;
            Box(x-7,342,14,4,(int)r.Background==i?Gold:0x67445f);
        }
    }
    void ComboCounter(Fighter f) {
        if (f.Active<0 || f.Hits==0) return;
        int x=f.Facing==1?52:557;
        Plaque(x-39,5,78,22,Ink);
        Text(f.Hits+(f.Hits>1?" HITS":" HIT"),x,9,Roster.Buttons[f.Active],2);
    }
    void Hint(Fighter f,int x,bool keyboard) {
        bool wasd=keyboard && f==r.One && r.Versus;
        int c=f.Boosted?Gold:f.Walking?Mint:White;
        Plaque(x-138,276,276,25,Ink);
        int u=x-122+I(2*Math.Sin(time*6));
        Line(u-7,288,u+7,288,c,255,2);
        for(int d=-1;d<=1;d+=2) {
            Line(u+3*d,283,u+8*d,288,c,255,2);
            Line(u+3*d,293,u+8*d,288,c,255,2);
        }
        Text(f.Boosted?"2X SPEED":wasd?"A D MOVE":keyboard?"MOVE":"STICK",x-57,281,c,2);
        Box(x-5,280,1,16,0x68465b);
        c=f.JumpTicks>0?Gold:Mint;
        Line(x+12,282,x+12,294,c,255,2);
        Line(x+6,288,x+12,282,c,255,2);
        Line(x+18,288,x+12,282,c,255,2);
        Text(wasd?"W JUMP":"UP JUMP",x+72,281,c,2);
    }
    void Banner(string heading,string note) {
        Plaque(111,34,418,65,Ink);
        Box(117,37,406,2,Gold);
        Label(heading,320,46,Gold,3);
        Text(note,320,76,White,2);
    }
    void Fight(bool keys1,bool keys2) {
        bool ko=r.Knockout && r.ResultTime<Round.KnockoutHold;
        bool play=r.State==ScreenState.Playing || r.State==ScreenState.Paused || ko;
        int lead=r.One.Health.CompareTo(r.Two.Health);
        int a=play?r.One.Pose(time):lead>0?16:lead<0?15:0;
        int b=play?(r.Warning>0 && r.Two.JumpTicks==0?17:r.Two.Pose(time)):lead<0?16:lead>0?15:0;
        int ground1=266,ground2=266;
        if (play) {
            Trail(r.One); Trail(r.Two);
            ground2=Combatant(r.Two,r.One,b);
            ground1=Combatant(r.One,r.Two,a);
            Impact(r.One,ko?r.ResultTime:0);
            Impact(r.Two,ko?r.ResultTime:0);
            ComboCounter(r.One); ComboCounter(r.Two);
        } else {
            Sprite(r.Two.Kind,b,r.Two.Facing,r.Two.X,266,1);
            Sprite(r.One.Kind,a,r.One.Facing,r.One.X,266,1);
        }
        Health(r.One,ground1);
        Health(r.Two,ground2);
        if (ko) {
            int half=lead==0?118:51;
            Plaque(320-half,2,half*2,29,Ink);
            Label(lead==0?"DOUBLE KO":"KO!",320,6,Gold,3);
            return;
        }
        if(play && r.Warning>0) {
            int x=I(r.Two.X),y=ground2-186+I(3*Math.Sin(time*21));
            if (y<48) {x-=r.Two.Facing*61; y=ground2-116;}
            Disc(x,y,16,16,Ink); Disc(x,y,14,14,Red);
            Text("!",x,y-10,White,3);
        }
        switch(r.State) {
            case ScreenState.Playing:
                Hint(r.One,r.Versus?160:320,keys1);
                if (r.Versus) Hint(r.Two,480,keys2);
                break;
            case ScreenState.Cleared: Banner("WELL DONE!",r.Star?"SPEED STAR WON":"NEXT DUEL..."); break;
            case ScreenState.Paused:
                Box(0,0,640,310,Ink,105);
                Banner("PAUSED",keys1?"ENTER TO RESUME":"START RESUMES / BACK FOR MENU"); break;
            case ScreenState.Retry: Banner(lead==0?"DRAW":"TRY AGAIN",keys1?"ENTER TO RETRY":"START TO RETRY"); break;
            case ScreenState.Result:
                Banner(lead==0?"DRAW":lead>0?"PLAYER 1 WINS":"PLAYER 2 WINS",
                    keys1?"ENTER REMATCH / V NEW FIGHTERS":"START REMATCH / Y NEW FIGHTERS"); break;

        }
        Header();
    }
    public void Draw(Round round,string device,bool mute,string second="KEYBOARD") {
        r=round;
        time=r.Time;
        if (r.State==ScreenState.Tree || r.State==ScreenState.Champion) {
            if (r.State==ScreenState.Tree) secondArt.Get(r.RivalAt(r.Stage),true);
            DrawTree(device=="KEYBOARD");
            SoundIcon(mute);
            return;
        }
        Terrace(r.State==ScreenState.Result);
        if (r.State==ScreenState.Title) Opening(device);
        else if(r.State==ScreenState.Pick) {
            Selection(device,second);
            SoundIcon(mute);
            return;
        }
        else Fight(device=="KEYBOARD",second=="KEYBOARD");
        SoundIcon(mute);
        Box(0,ButtonTop-2,640,52,Ink);
        Box(0,ButtonTop-2,640,1,0xe68c55);
        Controls(0,device=="KEYBOARD");
        if (r.Versus) {
            Controls(1,second=="KEYBOARD");
            Box(319,310,2,50,Gold);
        }
    }
}
