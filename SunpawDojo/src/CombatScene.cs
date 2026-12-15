using System;
using System.Drawing;

sealed partial class Scene {
    // Narrow the tail of each stroke so the sweep reads in the direction of travel.
    readonly PointF[] sweep=new PointF[42];
    void Crescent(int x,int y,int face,double start,double span,double radius,double width,int color,int alpha) {
        for(int i=0;i<=20;i++) {
            double t=i/20.0,a=start+t*span;
            double dx=face*Math.Cos(a),dy=Math.Sin(a);
            double inside=radius-width*Math.Sin(t*Math.PI)*t*1.6;
            sweep[i]=new PointF((float)(x+dx*radius),(float)(y+dy*radius));
            sweep[41-i]=new PointF((float)(x+dx*inside),(float)(y+dy*inside));
        }
        brush.Color=Tint(color,alpha);
        g.FillPolygon(brush,sweep);
    }

    void Trail(Fighter f) {
        if (f.Dust>0) {
            double t=1-f.Dust/.18;
            for(int j=-4;j<=4;j++) {
                int u=I(f.X+j*(8+10*t)),v=265-I(38*t*(1-t)*(1+j%2*.5));
                Disc(u,v,I(8*(1-t)),I(5*(1-t)),White,I(185*(1-t)));
            }
        }
        if (f.Active<0) return;
        int x=I(f.X),y=208-I(f.Lift),c=Roster.Buttons[f.Active],face=f.Facing;
        for(int j=0;j<(f.Boosted?11:4);j++) {
            int h=y+42-(j*23)%74,dx=I((time*230+j*41)%40);
            int tail=x-face*(24+dx);
            Line(tail,h,tail-face*(f.Boosted?34:14),h,c,165,1+j%2);
        }
        if (Math.Abs(f.Turn)>25) {
            double angle=f.Turn*Math.PI/180,sign=Math.Sign(f.Turn);
            int a=I(Math.Min(1,f.Lift/28)*210);
            for(int j=0;j<2;j++) {
                double start=angle+j*Math.PI-sign*2.7;
                Crescent(x,y,face,start,sign*2.9,74,14,c,a);
                Crescent(x,y,face,start+.38*sign,sign*2.5,72,5,0xffffff,a);
                Crescent(x,y,face,start+.85*sign,sign*1.6,80,3,c,a);
            }
        }
    }

    void Signature(Effect effect,int x,int y,int face,double t,int alpha) {
        int reach=I(30+54*t);
        switch(effect) {
            case Effect.Fire:
                for(int j=-3;j<=3;j++) {
                    int u=x+face*I(j*(5+6*t)),v=y-I(t*(76-12*Math.Abs(j))+6*Math.Sin(j*12+t*8));
                    Line(u,v,u-face*6,v+15,0xff5425,alpha,6);
                    Line(u,v+5,u-face*6,v+17,Gold,alpha,3);
                }
                break;
            case Effect.Claw:
                for(int j=-1;j<=1;j++) {
                    int u=x+face*(j*12+I(16*t));
                    Line(u-face*23,y+36,u+face*22,y-45,0xf8346d,alpha,6);
                    Line(u-face*18,y+28,u+face*22,y-45,0xffffff,alpha,2);
                }
                break;
            case Effect.Quake:
                for(int j=-4;j<=4;j++) {
                    int u=x+I(j*reach*.33),h=I((22+9*Math.Cos(j*5))*Math.Sin(Math.PI*t));
                    Line(u,264,u+j*4,264-h,0xff8e43,alpha,7);
                    Line(u,264,u+j*4,264-h,White,alpha,2);
                    Box(u+j*5,256-h,5,4,Gold,alpha);
                }
                break;
            case Effect.Roar:
                for(int j=0;j<3;j++)
                    Crescent(x-face*46,y,face,-1.05,2.1,reach+j*18,9-j*2,Gold,alpha);
                break;
            case Effect.Flash:
                Line(x-face*reach,y+12,x+face*reach,y-12,0xffb3f3,alpha,7);
                Line(x-face*reach,y+12,x+face*reach,y-12,0xffffff,alpha,3);
                break;
            case Effect.Gust:
            case Effect.Arc:
                for(int j=0;j<3;j++)
                    Crescent(x-face*42,y,face,(effect==Effect.Arc?-2.8:-1.6)+t*2,2.6,
                        reach+12*j,10-j*2,effect==Effect.Arc?Gold:0xacffef,alpha);
                break;
            case Effect.Bolt:
                for(int j=-1;j<=1;j++) {
                    int u=x,v=y;
                    for(int i=1;i<=5;i++) {
                        int a=x+face*I(i*reach*.23),b=y+i*j*10+(i%2==0?6:-7);
                        Line(u,v,a,b,0x6bbaff,alpha,5);
                        Line(u,v,a,b,0xffffff,alpha,2);
                        u=a; v=b;
                    }
                }
                break;
            default:
                for(int j=0;j<8;j++) {
                    double angle=j*Math.PI/4+t;
                    int u=x+I(reach*Math.Cos(angle)),v=y+I(reach*Math.Sin(angle));
                    if (effect==Effect.Ripple) {
                        pen.Color=Tint(0x75edff,alpha); pen.Width=2;
                        g.DrawEllipse(pen,u-6,v-6,12,12);
                        Disc(u+2,v-2,2,2,White,alpha);
                    } else if (effect==Effect.Petal) {
                        Disc(u,v,6,3,0xff7cba,alpha);
                        Disc(u-3,v-3,3,5,0xffc7e9,alpha);
                    } else if (effect==Effect.Frost) {
                        for(int k=-1;k<=1;k++) Line(u-k*6,v-6+3*Math.Abs(k),u+k*6,v+6-3*Math.Abs(k),0x92faff,alpha,2);
                    } else Flash(u,v,12,Gold,alpha);
                }
                break;
        }
    }

    int Combatant(Fighter f,Fighter attacker,int pose) {
        int x=I(f.X);
        double height=f.Lift,angle=f.Turn;
        if (f.Hurt>0 && f.Active<0 && f.JumpTicks==0) {
            double t=1-f.Hurt/.26;
            height+=(attacker.Finisher?23:7)*4*t*(1-t);
            angle-=(attacker.Finisher?17:8)*Math.Sin(Math.PI*t);
        }
        Disc(x,265,50-I(height*.23),7,Ink,125-I(height));
        Disc(x,265,37-I(height*.2),4,Ink,135-I(height));
        int ground=266-I(height);
        Sprite(f.Kind,pose,f.Facing,x,ground,1,true,angle);
        return ground;
    }

    readonly PointF[] burst=new PointF[20];
    void Flash(int x,int y,double size,int color,int alpha) {
        for(int j=0;j<burst.Length;j++) {
            double a=j*Math.PI/10,rad=size*(j%2!=0?.33:j%4==0?1:.72);
            burst[j]=new PointF((float)(x+Math.Cos(a)*rad),(float)(y+Math.Sin(a)*rad));
        }
        brush.Color=Tint(color,alpha);
        g.FillPolygon(brush,burst);
    }
    void Impact(Fighter f,double elapsed) {
        double t=1-(f.Impact-elapsed)/.26;
        if (t>=1) return;
        int x=I(f.SparkX),y=I(f.SparkY),c=Roster.Buttons[f.ImpactMove],face=f.Facing;
        double power=f.Finisher?1.35:1,fade=1-t;
        int alpha=I(255*fade);
        Signature(Roster.Moves[f.Kind,f.ImpactMove].Effect,x,y,face,t,alpha);
        double radius=(10+43*(1-fade*fade))*power;
        Disc(x,y,I(35*power),I(35*power),c,I(85*fade));
        Crescent(x,y,face,t*4,5.9,radius,7*fade,c,alpha);
        Crescent(x,y,face,t*4+3.1,5.6,radius+2,3*fade,0xffffff,alpha);
        if (f.Finisher) {
            Crescent(x,y,face,-2.3+t*2,3.8,radius*1.34,8*fade,Gold,alpha);
            Crescent(x,y,face,.6-t*2,3.1,radius*1.21,6*fade,White,alpha);
        }
        for(int j=0;j<(f.Finisher?21:13);j++) {
            double a=j*2.4+f.ImpactMove*.41,dx=Math.Cos(a)*face,dy=Math.Sin(a);
            double speed=power*(36+j*23%54),dist=(.22+.78*t)*speed;
            int u=x+I(dx*dist+face*16*t),v=y+I(dy*dist+24*t*t);
            int color=j%3==0?0xffffff:j%3==1?c:Gold;
            Line(u,v,u+I(dx*18*fade),v+I(dy*18*fade),color,alpha,2+j%2);
            if (j%3==0) {
                int b=I(5*fade);
                Line(u-b,v,u+b,v,White,alpha,2);
                Line(u,v-b-1,u,v+b+1,White,alpha,2);
            }
        }
        Flash(x,y,39*power*fade,c,alpha);
        Flash(x,y,28*power*fade,0xffffff,Math.Min(255,alpha*2));
    }
}
