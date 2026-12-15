using System;
using System.Drawing;

sealed partial class Scene {
    // Match the platform positions in tree_art.py. The camera follows the
    // jump, easing to a stop with the next two rivals in view.
    const int BranchHeight=96, ShrineY=240;
    static int Side(int level) {return level%2==0?1:-1;}
    static int Platform(int level) {return ShrineY+(Round.Duels-level)*BranchHeight;}
    static int Camera(int level) {
        int foot=level==Round.Duels?145:level==Round.Duels-1?210:274;
        return Platform(level)-foot;
    }
    static double Ease(double t) {
        t=Math.Max(0,Math.Min(1,t));
        return t*t*(3-2*t);
    }

    void WaitingRival(int level,int y) {
        int side=Side(level), x=320+side*153;
        int kind=r.RivalAt(level);
        bool beaten=level<r.Branch;
        bool current=level==r.Branch;
        int pose=beaten?4:(int)(time*3.8+level)%4;
        Disc(x,y-1,24,3,Ink,145);
        var state=g.Save();
        g.TranslateTransform(x,y);
        g.ScaleTransform(-side*.49f,.49f);
        g.DrawImage(art["waiting"],new Rectangle(-89,-142,192,152),pose*192,kind*152,192,152,GraphicsUnit.Pixel);
        g.Restore(state);

        int color=beaten?Mint:current?Gold:White;
        Plaque(x-46,y+6,92,18,Ink);
        if (beaten) {
            Line(x-37,y+15,x-34,y+18,Mint,255,2);
            Line(x-34,y+18,x-28,y+11,Mint,255,2);
            Text("CLEARED",x+5,y+12,Mint);
        } else {
            Text((level+1)+"  "+Roster.Names[kind],x,y+12,color);
            if (current) Box(x-41,y+22,82,1,Gold);
        }
    }

    void TreePlayer(int camera,bool summit) {
        int level=r.Branch;
        int from=Math.Max(0,level-1), side=Side(level);
        double t=r.JumpProgress;
        bool inAir=t>0 && t<1;
        double x=320+78*((1-t)*Side(from)+t*side);
        // Ballistic arc between fixed world coordinates, independent of scrolling.
        double y=(1-t)*Platform(from)+t*Platform(level)-268*t*(1-t)-camera;
        int pose=(int)(time*4)%4;
        if(t==0) pose=r.ResultTime<.26?16:15;
        if(inAir) {
            pose=t<.21?6:t<.76?18:11;
            for(int i=1;i<=9;i++) {
                double prior=t-i*.019;
                if(prior<0) break;
                int u=320+I(78*side*(2*prior-1));
                int v=I(Platform(from)-BranchHeight*prior-268*prior*(1-prior))-camera;
                Disc(u,v-8,4-i/3,4-i/3,i%2==1?Gold:Mint,250-i*22);
            }
        }
        if (level>0 && t==1) {
            double elapsed=r.ResultTime-Round.Landing;
            if (elapsed<.12) pose=15;
            else if (summit) pose=16;
            if (elapsed<.5) {
                for(int j=0;j<14;j++) {
                    double a=Math.PI*j/13;
                    double radius=13+elapsed*90;
                    int u=I(x+radius*Math.Cos(a)),v=I(y-radius*Math.Sin(a));
                    Disc(u,v,2,2,j%2==0?Gold:White,I(255*(1-elapsed*2)));
                }
            }
        }
        Sprite(r.One.Kind,pose,side,x,I(y),.59,inAir);
        if (summit && r.ResultTime>=Round.CrownStart)
            Coronation(I(x),I(y),side);
        if(!inAir && !summit) {
            int u=I(x),v=I(y)-83+I(2*Math.Sin(6*time));
            Plaque(u-16,v-10,32,14,Ink);
            Text("YOU",u,v-7,Mint);
            for (int j=0;j<5;j++) Box(u-4+j,v+5+j,9-2*j,1,Mint);
        }
    }

    void TreeHeader(bool won) {
        int w=won?278:196;
        Plaque(320-w/2,6,w,35,Ink);
        Box(326-w/2,8,w-12,2,Gold);
        Label(won?"DOJO CHAMPION":"DOJO TREE",320,14,Gold,3);
        Plaque(9,8,66,23,Ink);
        Star(23,19,Gold);
        Text(r.Stars.ToString(),49,13,White,2);
        if (!won) {
            Plaque(513,8,89,23,Ink);
            Text(Math.Min(r.Branch+1,Round.Duels)+"/"+Round.Duels,557,13,White,2);
        }
    }

    void TreeFooter(bool keyboard,bool summit) {
        Box(0,316,640,44,Ink);
        Box(0,316,640,2,Gold);
        bool landed=r.Branch==0 || r.ResultTime>=(summit?Round.ChampionReady:Round.Ready);
        string label=summit?"ALL "+Round.Duels+" CLEARED":r.One.Name+" VS "+Roster.Names[r.RivalAt(r.Stage)];
        Text(label,110,332,White,2);
        for(int i=0;i<Round.Duels;i++) {
            int x=222+i*14;
            bool next=r.Branch==i;
            if(i>0) Box(x-10,338,7,2,i<=r.Branch?Gold:0x5b4558);
            int size=next?6:4;
            Disc(x,339,size,size,i<r.Branch?Gold:next?Mint:0x74516a);
            if(i>=r.Branch) Disc(x,339,size-2,size-2,Ink);
            if(next) Disc(x,339,2,2,Mint);
        }
        string action=keyboard?"ENTER":"START";
        if (!landed) action=summit && r.ResultTime>=Round.Landing?"CROWNING...":"CLIMBING...";
        else action+=summit?" FOR MENU":" TO FIGHT";
        Text(action,535,332,Mint,2);
    }

    void DrawTree(bool keyboard) {
        int level=r.Branch;
        bool summit=r.State==ScreenState.Champion;
        bool won=summit && r.JumpProgress==1;
        int from=Math.Max(0,level-1);
        double pan=Ease((r.ResultTime-Round.Takeoff)/1.08);
        int camera=I(Camera(from)+(Camera(level)-Camera(from))*pan);
        g.DrawImage(art["treeSky"],0,0,640,360);
        g.DrawImage(art["tree"],new Rectangle(0,0,640,360),0,camera*2,1280,720,GraphicsUnit.Pixel);
        for(int i=0;i<Round.Duels;i++) {
            int y=Platform(i)-camera;
            if (y>=0 && y<390) WaitingRival(i,y);
        }
        int shrine=Platform(Round.Duels)-camera;
        if (shrine>0) {
            int x=320+Side(Round.Duels)*151;
            if (!summit || r.ResultTime<Round.CrownStart) {
                int y=shrine-30+I(2*Math.Sin(time*4));
                for (int j=0;j<9;j++) Disc(x,y,29-j*2,29-j*2,Gold,15);
                Disc(x,y,21,21,Ink,235);
                Crown(x,y+9);
            }
            Plaque(x-36,shrine+6,72,18,Ink);
            Text("SUMMIT",x,shrine+12,Gold);
        }
        for (int i=0;i<(won?120:26);i++) {
            int x=I((i*179+time*16+12*Math.Sin(time+i))%658)-9;
            int y=I((i*29+time*(20+i%8))%320);
            if (won || Math.Abs(x-320)<100 || Math.Abs(x-320)>205)
                Box(x,y,3,2,won?Roster.Buttons[i%4]:0xff9bad);
        }
        if (won) {
            double elapsed=r.ResultTime-Round.Landing;
            Box(0,0,640,316,0x151139,I(72*Ease(elapsed/.55)));
            Fireworks(elapsed);
        }
        TreePlayer(camera,summit);
        TreeHeader(won);
        TreeFooter(keyboard,summit);
    }
}
