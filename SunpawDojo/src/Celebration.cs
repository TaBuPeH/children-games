using System;
using System.Drawing;

sealed partial class Scene {
    // Measured from the feet to the brow of each victory sprite at tree scale.
    static readonly int[] brow={65,65,66,65,64,65,64,72,65,65,70,65,65,65,64,66};

    void Crown(int x,int y) {
        var outline=new Point[]{
            new Point(x-14,y-17),new Point(x-6,y-10),new Point(x,y-21),
            new Point(x+6,y-10),new Point(x+14,y-17),new Point(x+11,y),new Point(x-11,y)};
        pen.Width=3; pen.Color=Tint(Ink,255);
        g.DrawPolygon(pen,outline);
        brush.Color=Tint(Gold,255);
        g.FillPolygon(brush,outline);
        Line(x,y-18,x-4,y-10,White,230,2);
        Line(x-11,y-13,x-7,y-9,White,220,2);
        Line(x+11,y-13,x+7,y-9,White,220,2);
        Box(x-11,y-6,23,6,0xe78319);
        Box(x-11,y-6,23,1,White);
        Box(x-11,y-1,23,2,Gold);
        for(int i=-1;i<=1;i++) {
            int u=x+i*14,v=y-(i==0?21:17);
            Disc(u,v,3,3,Ink); Disc(u,v,2,2,Gold);
            Box(u-1,v-1,2,2,0xffffff);
            Disc(x+i*8,y-4,i==0?3:2,i==0?3:2,i==0?Red:Mint);
            Box(x+i*8-1,y-5,2,1,White);
        }
    }

    void Coronation(int playerX,int feet,int side) {
        double t=Ease((r.ResultTime-Round.CrownStart)/(Round.CrownEnd-Round.CrownStart));
        int head=playerX+side*(r.One.Kind==7?1:3);
        int x=I((320+side*151)*(1-t)+head*t);
        int y=feet-I((21-2*Math.Sin(time*4))*(1-t)+brow[r.One.Kind]*t+78*t*(1-t));
        for(int i=0;i<5;i++) Disc(x,y-9,24-3*i,21-3*i,Gold,17);
        Crown(x,y);
        double gleam=(r.ResultTime-Round.CrownEnd+1.6)%1.6;
        if(t==1 && gleam<.45) {
            int u=x-14+I(62*gleam);
            Flash(u,y-7,10*Math.Sin(gleam*Math.PI/.45),0xffffff,255);
        }
    }

    static readonly int[] colors={0xff668a,0x60ffee,0xffd546,0xc585ff,0x8bcfff,0xff9958};
    static readonly int[] launchX={453,86,556,345,126,488};
    static readonly int[] burstY={96,209,127,185,69,166};
    void Fireworks(double seconds) {
        // Stagger the launches. A rocket rises for .4 s before its sparks fan out.
        for(int j=0;j<launchX.Length;j++) {
            double elapsed=seconds-.44*j;
            if (elapsed<0) continue;
            int cycle=(int)(elapsed/2.64);
            double age=elapsed%2.64-.4;
            if (age>=1.15) continue;
            int c=colors[(j+cycle)%colors.Length];
            int x=launchX[j]+I(22*Math.Sin(cycle*2.7+j)),y=burstY[j];
            if (age<0) {
                double t=1+age/.4;
                int v=I(316-(316-y)*t*(2-t));
                for(int k=0;k<9;k++) Disc(x,v+k*3,1,2,c,230-24*k);
                Disc(x,v,2,3,White);
                continue;
            }
            double p=age/1.15,radius=(1-Math.Pow(1-p,3))*(72+10*(j%3));
            int alpha=I(255*(1-p*p));
            if (p<.35) {
                for(int h=1;h<=5;h++) Disc(x,y,h*8,h*8,c,I(38*(1-p/.35)));
                Flash(x,y,33*(1-p/.35),White,alpha);
            }
            for(int k=0;k<42;k++) {
                double angle=k*2.4+j, length=radius*(.52+.48*((k*13)%37)/36.0);
                double dx=Math.Cos(angle)*length,dy=Math.Sin(angle)*length;
                int u=x+I(dx),v=y+I(dy+48*p*p);
                int tailX=x+I(dx*(.12+.84*p)),tailY=y+I(dy*(.12+.84*p)+29*p*p);
                int tint=k%5==0?Gold:c;
                Line(tailX,tailY,u,v,tint,alpha/3,4);
                Line(tailX,tailY,u,v,tint,alpha,1);
                Line((tailX+u*2)/3,(tailY+v*2)/3,u,v,White,alpha,1);
                Disc(u,v,4,4,tint,alpha/3);
                Disc(u,v,2,2,tint,alpha);
                Disc(u,v,1,1,0xffffff,alpha);
                if (k%6==0 && p>.28) Flash(u,v,5+2*Math.Sin(38*age+k),White,alpha);
            }
        }
    }
}
