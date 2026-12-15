using System;

enum ScreenState { Title, Pick, Tree, Playing, Paused, Cleared, Retry, Champion, Result }
enum Sound { Start, Swing, Hit, Boost, Bell, Hurt, Win, Crown, Jump, Land, Flip, Smash }
enum Arena { Sunset, Bamboo, Rain, Storm, Snow, Dusk, Moon }

static partial class Roster {
    public static readonly string[] Names={"FOX","HARE","PANDA","CAT","DOG","TIGER","EAGLE","COBRA","BEAR","WOLF","FROG","BOAR","BULL","TURTLE","ROO","LION"};
    public static readonly int[] Colors={0xff8734,0xffa8dc,0x88ccff,0xfb73da,0xa7ee54,0xffc33e,0xc0fbff,0x64ffad,0xffbb75,0xacc7ff,0xa6ff58,0xff8784,0xff7357,0x87edb1,0xffcf96,0xffe569};
    public static readonly int[] Buttons={0x6df5af,0xff6863,0x61caff,0xffd24b};
}

sealed class Fighter {
    public int Health=Round.MaxHealth, Damage;
    public int Kind, Facing, Active=-1, Hits, Next=-1, Strikes, ImpactMove;
    public double X, MoveTime, Impact, SparkX, SparkY, Hurt, Dust;
    public bool Boosted, Walking, Ready, Finisher;
    public const int JumpDuration=84;
    public int JumpTicks;
    public double JumpLift {
        get {
            double t=(double)JumpTicks/JumpDuration;
            return 72*4*t*(1-t);
        }
    }
    public string Name { get {return Roster.Names[Kind];} }
    public Combo Move { get {return Roster.Moves[Kind,Active];} }
    public void Attack(int move) {
        if (Active>=0) {Next=move; return;}
        Active=move;
        MoveTime=0;
        Animate();
        Hits=Strikes=0;
        Next=-1;
    }
    Combo.Frame frame;
    public void Animate() {frame=Move.Sample(MoveTime);}
    public double Lift {get {return Math.Max(JumpLift,Active<0?0:frame.Lift);}}
    public double Turn {get {return Active<0?0:frame.Turn;}}
    public int Pose(double time) {
        if (JumpTicks>0 && (Active<0 || frame.Lift==0)) {
            if (Active>=0) {
                int beat=(int)Math.Round(MoveTime/Move.Spacing);
                if (beat>0 && beat<=Move.Beats.Length && Math.Abs(MoveTime-beat*Move.Spacing)<.08) {
                    int hit=Move.Beats[beat-1].Cell;
                    return hit==12 || hit==13 || hit==35 || hit==36 || hit==48 ? 32 : 33;
                }
            }
            return JumpTicks<9 || JumpTicks>JumpDuration-9 ? 11 : 31;
        }
        if (Active<0) return Hurt>.10 ? 14 : (Walking?4:0)+(int)(time*(Walking?11:3.8))%4;
        return frame.Cell;
    }
}

sealed class Round {
    public const double Contact=87;
    public const int Seconds=120, TicksPerSecond=120;
    public const int MaxHealth=100;
    public const double Dt=1.0/TicksPerSecond;
    public ScreenState State {get; private set;}
    public int Stage {get; private set;}
    public bool Versus;
    public static int Duels {get {return Roster.Names.Length-1;}}
    readonly int[] rivals=new int[Duels];
    static readonly Random random=new Random();
    public int RivalAt(int level) {return rivals[level];}
    public static readonly string[] Arenas={"SUNSET","BAMBOO GROVE","RAIN","THUNDERSTORM","SNOW","DUSK","MOONLIGHT"};
    int firstArena;
    public Arena Background {get {return (Arena)((firstArena+Stage)%Arenas.Length);}}
    public void ChangeArena(int direction) {
        if (State==ScreenState.Pick)
            firstArena=(firstArena+direction+Arenas.Length)%Arenas.Length;
    }
    void PickRivals() {
        for(int i=0;i<Duels;i++) {
            int j=random.Next(i+1);
            rivals[i]=rivals[j];
            rivals[j]=(One.Kind+i+1)%Roster.Names.Length;
        }
        ResultTime=0;
    }
    void CpuSelect() {
        if (One.Ready && ResultTime>=1.25) {ShowTree(); return;}
        if (One.Ready && ResultTime>=.84) {
            Two.Kind=RivalAt(0);
            if (!Two.Ready) SoundFx(Sound.Land);
            Two.Ready=true;
        } else {
            int step=(int)(ResultTime/(One.Ready?.12:.32));
            Two.Kind=(2+step*5)%Roster.Names.Length;
            if (Two.Kind==One.Kind) Two.Kind=(Two.Kind+1)%Roster.Names.Length;
        }
    }
    // The branch above the last rival holds the championship shrine.
    public int Branch {get {return State==ScreenState.Champion ? Duels : Stage;}}
    public const double Takeoff=.43, Landing=1.32, Ready=1.7;
    public const double CrownStart=Landing+.14, CrownEnd=CrownStart+.70, ChampionReady=CrownEnd+.35;
    public double JumpProgress {
        get {return Branch==0 ? 1 : Math.Max(0,Math.Min(1,(ResultTime-Takeoff)/(Landing-Takeoff)));}
    }
    void ShowTree() {
        ResultTime=0;
        State=ScreenState.Tree;
    }
    public Fighter One=new Fighter(), Two=new Fighter();
    public double Time, Warning, ResultTime;
    public int Stars, Best, Ticks;
    public bool Star;
    public double Gap {get {return (Two.X-One.X)*One.Facing;}}
    public int Remaining {get {return Seconds-Ticks/TicksPerSecond;}}
    public Action<Sound> Play;
    public Action<int> Store;
    double cooldown, recoil, dodgeCooldown;
    int cpuMove;
    public Round() { Title(); }
    void SoundFx(Sound sound) { if (Play!=null) Play(sound); }
    public void Title() {
        Stage=Stars=0;
        One.Ready=Two.Ready=false;
        One.Active=Two.Active=-1;
        if (Two.Kind==One.Kind) Two.Kind=(One.Kind+2)%Roster.Names.Length;
        State=ScreenState.Title;
    }
    public void Navigate(int player,int dir) {
        if (State==ScreenState.Title) Versus=dir>0;
        if (State!=ScreenState.Pick || (player==1 && !Versus)) return;
        if (!Versus && One.Ready) return;
        Fighter f=player==0?One:Two;
        f.Ready=false;
        int n=Roster.Names.Length;
        f.Kind=(f.Kind+dir+n)%n;
    }
    public bool Taken(int player) {
        return Versus && One.Kind==Two.Kind && (player==0?Two:One).Ready;
    }
    void Begin() {
        int f=Versus || Stage%2==0?1:-1;
        One=new Fighter {Kind=One.Kind,X=320-111*f,Facing=f};
        Two=new Fighter {Kind=Versus?Two.Kind:RivalAt(Stage),X=320+111*f,Facing=-f};
        Ticks=cpuMove=0;
        Warning=ResultTime=recoil=dodgeCooldown=0;
        cooldown=.65-Stage*.025;
        Star=false;
        State=ScreenState.Playing;
        SoundFx(Sound.Start);
    }
    public void StartOrPause(int player=0) {
        switch(State) {
            case ScreenState.Title:
                Stage=Stars=0;
                State=ScreenState.Pick;
                ResultTime=0;
                One.Ready=Two.Ready=false;
                if (!Versus) CpuSelect();
                break;
            case ScreenState.Pick:
                if (!Versus) {
                    if (player!=0 || One.Ready) break;
                    One.Ready=true;
                    PickRivals();
                    break;
                }
                if (Taken(player)) break;
                if (player==0) One.Ready=true;
                else Two.Ready=true;
                if (One.Ready && Two.Ready) Begin();
                break;
            case ScreenState.Tree:
                if (Stage==0 || ResultTime>=Ready) Begin();
                break;
            case ScreenState.Playing: State=ScreenState.Paused; break;
            case ScreenState.Paused: State=ScreenState.Playing; break;
            case ScreenState.Cleared:
                // Keep fast button taps from skipping the jump after a win.
                if (ResultTime>=.65) Climb();
                break;
            case ScreenState.Champion:
                if (ResultTime>=ChampionReady) Title();
                break;
            case ScreenState.Result:
                firstArena=(firstArena+1)%Arenas.Length;
                Begin();
                break;
            default: Begin(); break;
        }
    }
    public void Jump(int player) {
        if (State!=ScreenState.Playing || (player==1 && !Versus)) return;
        Leap(player==0?One:Two);
    }
    void Leap(Fighter f) {
        if (f.JumpTicks>0 || f.Lift>0) return;
        f.JumpTicks=Fighter.JumpDuration;
        SoundFx(Sound.Jump);
    }
    public void Press(int player,int move) {
        if (State==ScreenState.Paused || (player==1 && !Versus)) return;
        if (State!=ScreenState.Playing) {
            if (State==ScreenState.Result && move==3) {Title(); StartOrPause(); return;}
            if (State==ScreenState.Title || State==ScreenState.Pick || ResultTime>.65) StartOrPause(player);
            return;
        }
        (player==0 ? One : Two).Attack(move);
    }
    void Climb() {
        if (Stage+1==Duels) {
            State=ScreenState.Champion;
            ResultTime=0;
        } else {
            Stage++;
            ShowTree();
        }
    }
    void End() {
        ResultTime=0;
        if (!Knockout) One.Active=Two.Active=-1;
        One.Boosted=Two.Boosted=One.Walking=Two.Walking=false;
        Warning=0;
        if (Versus) State=ScreenState.Result;
        else if (One.Health<=Two.Health) State=ScreenState.Retry;
        else {
            if (Star) Stars++;
            if (Stars>Best) {
                Best=Stars;
                if (Store!=null) Store(Best);
            }
            State=ScreenState.Cleared;
        }
        if (!Knockout) ResultSound();
    }
    public bool Knockout {get {return One.Health==0 || Two.Health==0;}}
    public const double KnockoutHold=.26;
    void ResultSound() {SoundFx(State==ScreenState.Retry ? Sound.Bell : Sound.Win);}
    // Keep some distance between attacks so players have to steer into range.
    // Higher branches shorten recovery and give the CPU more chances to evade.
    int Computer() {
        dodgeCooldown-=Dt;
        if (Two.Active>=0) return Two.Strikes<Two.Move.Beats.Length ? Two.Facing : -Two.Facing;
        cooldown-=Dt;
        if (Warning>0) {
            Warning=Math.Max(0,Warning-Dt);
            if (Warning==0) {
                int move=cpuMove++%4;
                if (Stage>=5 && Gap<=105 && One.Active>=0) move=2+move%2;
                if (Stage>=9 && One.JumpTicks>0) {
                    for(int i=0;i<4;i++) {
                        Technique opener=Roster.Moves[Two.Kind,i].Beats[0];
                        if (opener.Height+opener.Lift>=85) {move=i; break;}
                    }
                }
                Two.Attack(move);
                cooldown=1.95-Stage*.105;
                return Two.Facing;
            }
        } else if (cooldown<=0 && Gap<=145+Stage) {
            Warning=.86-Stage*.04;
            SoundFx(Sound.Bell);
        } else if (Gap>145+Stage) return Two.Facing;
        else {
            if (Stage>=3 && One.Active>=0 && dodgeCooldown<=0 && Gap<130) {
                double untilHit=(One.Strikes+1)*One.Move.Spacing-One.MoveTime;
                if (One.Strikes<One.Move.Beats.Length && untilHit>0 && untilHit<=.23+Stage*.009) {
                    Leap(Two);
                    dodgeCooldown=5.1-Stage*.25;
                }
            }
            if (Gap<132) return -Two.Facing;
        }
        return 0;
    }
    double Travel(Fighter f,int direction) {
        f.Dust=Math.Max(0,f.Dust-Dt);
        if (f.JumpTicks==1 && f.Lift<5) f.Dust=.18;
        if (f.JumpTicks>0) f.JumpTicks--;
        f.Hurt=Math.Max(0,f.Hurt-Dt);
        f.Impact=Math.Max(0,f.Impact-Dt);
        bool cpu=!Versus && f==Two;
        f.Boosted=!cpu && f.Active>=0 && direction==f.Facing;
        f.Walking=f.Active<0 && f.JumpTicks==0 && direction!=0;
        double speed=f.Boosted?360:180;
        if (cpu) speed=direction!=f.Facing?70+Stage*5:f.Active>=0?198+Stage*7:95+Stage*6;
        return direction*f.Facing*Dt*speed;
    }
    static double Bound(double x) { return Math.Max(81,Math.Min(559,x)); }
    void Motion(int dir1,int dir2) {
        int f=One.Facing;
        if (recoil>0) {
            double amount=Math.Min(recoil,Dt*720);
            // Split the rebound and give the other player any unused space at a boundary.
            double start=Gap;
            One.X=Bound(One.X-f*amount*.5);
            Two.X=Bound(Two.X+f*(amount-(Gap-start)));
            One.X=Bound(One.X-f*(amount-(Gap-start)));
            recoil-=amount;
        }
        double a=Travel(One,dir1),b=Travel(Two,dir2);
        // Share remaining space proportionally on simultaneous approaches.
        a=(Bound(One.X+f*a)-One.X)*f;
        b=(Two.X-Bound(Two.X-f*b))*f;
        if (a+b>Math.Max(0,Gap-Contact)) {
            double scale=(Math.Max(0,Gap-Contact)-Math.Min(0,a)-Math.Min(0,b))/(Math.Max(0,a)+Math.Max(0,b));
            if (a>0) a*=scale;
            if (b>0) b*=scale;
        }
        One.X+=a*f;
        Two.X-=b*f;
        One.Walking &= Math.Abs(a)>.01;
        Two.Walking &= Math.Abs(b)>.01;
    }
    void Strike(Fighter f,Fighter other,Technique beat,bool last) {
        double height=f.JumpTicks>0 && beat.Lift==0?42:beat.Height;
        if (Gap>105 || other.JumpLift>height+f.Lift-8) {SoundFx(Sound.Swing); return;}
        f.Hits++;
        other.Damage=f.Move.Damage(last);
        other.Health=Math.Max(0,other.Health-other.Damage);
        if (f==One && !Versus) Star |= f.Boosted;
        other.Hurt=.26;
        f.Impact=.26;
        f.Finisher=last || other.Health==0;
        f.ImpactMove=f.Active;
        f.SparkX=other.X-f.Facing*23;
        f.SparkY=266-Math.Max(other.Lift+26,Math.Min(other.Lift+101,height+f.Lift));
        recoil=Math.Max(recoil,last ? 152 : 6);
        SoundFx(f.Finisher ? Sound.Smash : !Versus && f==Two ? Sound.Hurt : f.Boosted ? Sound.Boost : Sound.Hit);
    }
    void Advance(Fighter f,Fighter other) {
        if (f.Active<0) return;
        double before=f.Lift;
        f.MoveTime+=Dt;
        f.Animate();
        if (before>0 && f.Lift==0) f.Dust=.18;
        if (before<18 && f.Lift>=18 && f.JumpTicks==0) SoundFx(Sound.Flip);
        if (f.Strikes<f.Move.Beats.Length && f.MoveTime+1e-8>=(f.Strikes+1)*f.Move.Spacing) {
            Technique beat=f.Move.Beats[f.Strikes++];
            Strike(f,other,beat,f.Strikes==f.Move.Beats.Length);
        }
        if (f.MoveTime+1e-8>=Combo.Duration) {
            f.Active=-1;
            f.Boosted=false;
            if (f.Next>=0) f.Attack(f.Next);
        }
    }
    public void Step(int dir1,int dir2=0) {
        if (State==ScreenState.Paused) return;
        Time+=Dt;
        if (State!=ScreenState.Playing) {
            double before=ResultTime;
            ResultTime+=Dt;
            if (State==ScreenState.Pick && !Versus) CpuSelect();
            if (Knockout && (State==ScreenState.Cleared || State==ScreenState.Result || State==ScreenState.Retry)
                && before<KnockoutHold && ResultTime>=KnockoutHold) {
                One.Active=Two.Active=-1;
                ResultSound();
            }
            if (State==ScreenState.Cleared && ResultTime>=1.15) Climb();
            else if (State==ScreenState.Tree || State==ScreenState.Champion) {
                if (Branch>0) {
                    if (before<Takeoff && ResultTime>=Takeoff) SoundFx(Sound.Jump);
                    if (before<Landing && ResultTime>=Landing) SoundFx(Sound.Land);
                    if (State==ScreenState.Champion && before<CrownEnd && ResultTime>=CrownEnd) SoundFx(Sound.Crown);
                }
                if (State==ScreenState.Tree && ResultTime>=(Stage==0?2.6:3.3)) Begin();
            }
            return;
        }
        Motion(dir1,Versus?dir2:Computer());
        // Both score against the same positions. Recoil starts on the next tick.
        Advance(One,Two);
        Advance(Two,One);
        if (++Ticks==Seconds*TicksPerSecond || Knockout) End();
    }
}
