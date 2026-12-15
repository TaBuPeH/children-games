using System;

// Each beat specifies a wind-up, contact pose and path to that pose.
// Lift is the height at impact. Vault is extra height between strikes.
sealed class Technique {
    public readonly int Wind, Cell, Height, Lift, Vault, Spin, Tilt;
    public Technique(int wind,int cell,int height,int lift=0,int vault=0,int spin=0,int tilt=0) {
        Wind=wind; Cell=cell; Height=height; Lift=lift; Vault=vault; Spin=spin; Tilt=tilt;
    }
    public int Transition {
        get {
            if (Cell>=35) return Cell+15;
            switch(Cell) {
                case 9:return 20;
                case 10:return 22;
                case 12:return 24;
                case 13:return 26;
                case 18:return 28;
                default:return 31;
            }
        }
    }
}

enum Effect { Fire, Arc, Claw, Gust, Quake, Flash, Ripple, Frost, Roar, Bolt, Petal, Star }

sealed class Combo {
    public readonly string Name, Label;
    public readonly Effect Effect;
    public readonly Technique[] Beats;
    public readonly double Spacing;
    public const double Duration=1.20;
    public Combo(string name,string label,Effect effect,double spacing,params Technique[] beats) {
        Name=name; Label=label; Effect=effect; Spacing=spacing; Beats=beats;
    }
    public int Damage(bool last) {return Beats.Length==2?(last?6:5):4;}
    public struct Frame {
        public int Cell;
        public double Lift,Turn;
    }
    // Keep each contact pose still for a few frames. Interpolate between
    // strikes independently, including spins that finish in an inverted pose.
    public Frame Sample(double time) {
        int i=Math.Max(0,(int)((time-.055)/Spacing));
        Technique from=i>0?Beats[i-1]:null;
        Technique to=i<Beats.Length?Beats[i]:null;
        double start=i==0?0:i*Spacing+.055;
        double end=to==null?Math.Min(Duration,start+.18):(i+1)*Spacing-.022;
        double t=Math.Max(0,Math.Min(1,(time-start)/(end-start)));
        double ease=t*t*(3-2*t);
        double lift=(from==null?0:from.Lift)*(1-ease)+(to==null?0:to.Lift)*ease;
        double vault=to==null?0:to.Vault;
        lift+=(1-lift/72)*vault*4*t*(1-t);
        int a=from==null?0:from.Tilt,b=to==null?0:to.Tilt;
        int spin=a==-180?-360:to==null?0:to.Spin;
        double turn=a+(b+spin-a)*ease;
        int cell;
        if (to==null) {
            if(t<.35) cell=from.Transition;
            else if(t<.75) cell=from.Lift>0?31:from.Wind;
            else cell=t<1 && from.Lift>0?29:0;
        } else if (t>=1) cell=to.Cell;
        else if (t>.79) cell=to.Transition;
        else if (spin!=0 || b==-180) cell=30;
        else if (lift>22) cell=31;
        else if (from!=null && t<.2) cell=from.Transition;
        else if (t<.22 && from==null) cell=0;
        else cell=to.Wind;
        return new Frame { Cell=cell, Lift=lift, Turn=turn };
    }
}

static partial class Roster {
    // Frame numbers refer to the rig and extension frames in art.py.
    static readonly Technique
        Jab=new Technique(8,9,66), Cross=new Technique(17,10,70),
        Kick=new Technique(11,12,34), High=new Technique(11,13,85),
        Sweep=new Technique(29,35,12), Axe=new Technique(11,36,108),
        Push=new Technique(8,37,57), Bash=new Technique(29,38,53),
        Rake=new Technique(45,39,76), Hook=new Technique(29,40,107),
        Smash=new Technique(45,41,20), Guard=new Technique(17,47,63),
        Slide=new Technique(29,48,31), Shout=new Technique(8,45,92),
        Star=new Technique(17,49,74,16), Rise=new Technique(29,18,104,27),
        Hop=new Technique(11,32,39,42,19), Knee=new Technique(29,44,55,37,9),
        Split=new Technique(11,42,67,35,25), Twins=new Technique(30,43,51,48,12),
        Fly=new Technique(31,46,48,48,13,0,-12), Dive=new Technique(31,33,42,16,51,0,20),
        Pounce=new Technique(29,39,71,12,43,0,12), Drop=new Technique(31,41,20,0,66),
        Glider=new Technique(31,44,54,60,8,0,-16), Spring=new Technique(29,49,75,52,10),
        Roll=new Technique(30,32,39,33,49,360), Tumble=new Technique(30,38,53,0,48,360),
        Spiral=new Technique(30,46,48,32,53,-360), Pinwheel=new Technique(30,42,67,18,57,360),
        Flip=new Technique(30,34,30,69,12,0,-180), Somersault=new Technique(30,41,20,0,70,-360),
        Cartwheel=new Technique(30,36,108,0,41,360), BackKick=new Technique(30,43,51,29,44,-360);

    // Independent choreography in A/B/X/Y order. Button position only determines
    // the number of hits. Each named move has a different sequence of strikes.
    public static readonly Combo[,] Moves={
        { // Fox
            new Combo("FIRE PAW","CLAWS",Effect.Fire,.39,Jab,Rake),
            new Combo("SUN KICK","ROLL",Effect.Arc,.43,Roll,Axe),
            new Combo("FLURRY","SWEEP",Effect.Gust,.30,Cross,Sweep,Hook),
            new Combo("BLAZE","FLIP",Effect.Fire,.34,Rise,Flip,Smash)
        },{ // Hare
            new Combo("HOP KICK","HOPS",Effect.Petal,.42,Knee,Twins),
            new Combo("MOON RISE","HEEL",Effect.Arc,.41,Slide,Cartwheel),
            new Combo("SKIP","BOUND",Effect.Star,.31,Hop,Slide,Spring),
            new Combo("COMET","DIVE",Effect.Flash,.33,High,BackKick,Dive)
        },{ // Panda
            new Combo("BOULDER","ROLL",Effect.Quake,.43,Tumble,Push),
            new Combo("BAMBOO","PALM",Effect.Petal,.40,Guard,Hook),
            new Combo("TREMOR","SLAM",Effect.Quake,.32,Smash,Shout,Drop),
            new Combo("ROCKFALL","FLIP",Effect.Gust,.34,Knee,Flip,Bash)
        },{ // Cat
            new Combo("POUNCE","LEAP",Effect.Star,.39,Pounce,Split),
            new Combo("CLAW","RAKE",Effect.Claw,.40,Rake,Sweep),
            new Combo("WHISKER","SPIN",Effect.Petal,.30,Jab,Pinwheel,Kick),
            new Combo("STAR CUT","FLIP",Effect.Star,.32,Star,Flip,Dive)
        },{ // Dog
            new Combo("HOWL","ROAR",Effect.Roar,.41,Shout,Push),
            new Combo("DASH","BASH",Effect.Flash,.42,Slide,Bash),
            new Combo("FETCH","LEAP",Effect.Arc,.31,Hop,Spiral,Smash),
            new Combo("ECHO","WAVE",Effect.Ripple,.33,Guard,Spring,Shout)
        },{ // Tiger
            new Combo("ROAR","CLAW",Effect.Claw,.43,Shout,Rake),
            new Combo("THUNDER","SLAM",Effect.Bolt,.41,Hook,Somersault),
            new Combo("STORM","DIVE",Effect.Gust,.33,Pounce,Glider,Dive),
            new Combo("BOLT","SPIN",Effect.Bolt,.32,Slide,Roll,Rise)
        },{ // Eagle
            new Combo("TALON","GRAB",Effect.Claw,.42,Glider,Rake),
            new Combo("DIVE","SWOOP",Effect.Flash,.40,Fly,Drop),
            new Combo("GUST","WINGS",Effect.Gust,.31,Shout,Split,Spiral),
            new Combo("CYCLONE","TWIST",Effect.Arc,.34,Spring,Flip,Pinwheel)
        },{ // Cobra
            new Combo("FANG","BITE",Effect.Flash,.39,Sweep,Cross),
            new Combo("COIL","TAIL",Effect.Ripple,.41,Slide,Twins),
            new Combo("VIPER","RISE",Effect.Bolt,.30,Push,Axe,Shout),
            new Combo("SPIRAL","TWIST",Effect.Gust,.33,Tumble,Flip,Spiral)
        },{ // Bear
            new Combo("CRUSH","CLAP",Effect.Roar,.43,Guard,Push),
            new Combo("QUAKE","SLAM",Effect.Quake,.42,Shout,Drop),
            new Combo("RUMBLE","ROLL",Effect.Claw,.34,Rake,Tumble,Hook),
            new Combo("AVALANCHE","FALL",Effect.Frost,.33,Bash,Rise,Somersault)
        },{ // Wolf
            new Combo("FROST","SLIDE",Effect.Frost,.40,Slide,High),
            new Combo("HUNT","LEAP",Effect.Claw,.39,Pounce,Bash),
            new Combo("BLIZZARD","SPIN",Effect.Frost,.31,Shout,BackKick,Pinwheel),
            new Combo("ICE FANG","DIVE",Effect.Flash,.32,Hook,Fly,Dive)
        },{ // Frog
            new Combo("SPLASH","SPLIT",Effect.Ripple,.41,Split,Smash),
            new Combo("SPRING","VAULT",Effect.Petal,.42,Sweep,Spring),
            new Combo("RIPPLE","HOPS",Effect.Ripple,.32,Knee,Hop,Drop),
            new Combo("BUBBLE","ROLL",Effect.Star,.31,Roll,Flip,Twins)
        },{ // Boar
            new Combo("TUSK","HOOK",Effect.Arc,.42,Bash,Hook),
            new Combo("RUSH","SLIDE",Effect.Flash,.39,Cross,Slide),
            new Combo("RAM","ROLL",Effect.Quake,.33,Push,Tumble,Knee),
            new Combo("STAMPEDE","STOMP",Effect.Roar,.34,Hop,Somersault,Bash)
        },{ // Bull
            new Combo("CHARGE","RAM",Effect.Quake,.41,Guard,Bash),
            new Combo("HORNS","LIFT",Effect.Bolt,.43,Sweep,Rise),
            new Combo("TORNADO","SPIN",Effect.Gust,.31,Cartwheel,Tumble,Push),
            new Combo("RED SKY","SLAM",Effect.Fire,.33,Shout,Knee,Somersault)
        },{ // Turtle
            new Combo("SHELL","ROLL",Effect.Quake,.43,Tumble,BackKick),
            new Combo("TIDE","PALM",Effect.Ripple,.41,Push,Sweep),
            new Combo("CURRENT","SLIDE",Effect.Gust,.34,Kick,Slide,Pinwheel),
            new Combo("WAVE","DIVE",Effect.Ripple,.33,Shout,Spiral,Drop)
        },{ // Roo
            new Combo("BOUNCE","KICK",Effect.Star,.40,Spring,Twins),
            new Combo("BOXER","HOOK",Effect.Flash,.39,Cross,Hook),
            new Combo("POGO","HOPS",Effect.Quake,.31,Knee,Drop,Hop),
            new Combo("OUTBACK","FLIP",Effect.Arc,.32,Slide,Flip,Split)
        },{ // Lion
            new Combo("PRIDE","ROAR",Effect.Roar,.42,Rake,Shout),
            new Combo("SOLAR","SPIN",Effect.Fire,.43,Pinwheel,Push),
            new Combo("SUNBURST","STAR",Effect.Star,.33,Star,Glider,Drop),
            new Combo("INFERNO","FLIP",Effect.Fire,.34,Pounce,Spiral,Somersault)
        }
    };
}
