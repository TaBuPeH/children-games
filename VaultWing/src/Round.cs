using System;
using System.Collections.Generic;

enum ScreenState { Title, Playing, Paused, End }
enum Sound { Start, Catch, Bonus, Miss, End, Select, Pulse, Blast }
enum Species { Beetle, Mite, Spider, Centipede, Orb }
enum Power { None, Rapid, Spread, Rocket }

sealed class Alien {
    public Species Kind;
    public Power Gift;
    public int Lane, Target;
    public double Progress, Phase, Age, FireAt, SwitchAt, Shift;
    public readonly double[] Trail;
    public bool Moving;
    public double Track {
        get { return Lane+(Target-Lane)*Shift*Shift*(3-2*Shift); }
    }
    public double Jump {
        get { return Kind==Species.Spider && Moving ? Math.Sin(Math.PI*Shift) : 0; }
    }
    public bool Covers(int lane) {
        return Lane==lane || (Moving && Target==lane);
    }
    public Alien(int lane,Species kind,double distance) {
        Lane=Target=lane; Kind=kind; Progress=distance;
        SwitchAt=kind==Species.Spider ? .04 : .22;
        if(kind==Species.Centipede) Trail=new double[]{lane,lane,lane,lane};
    }
}

sealed class Pulse {
    public int Lane;
    public double Progress=1;
}
sealed class Burst {
    public double Lane, Progress, Life;
    public Power Gift;
    public bool Hurt, Clash;
}

sealed class Round {
    public const double ShotGap=.9, RocketFlight=.8, BlastTime=.65;
    public const double RateGain=.10, MaxRate=2;
    public const int MaxHearts=5, MaxWidth=3;
    public ScreenState State;
    public readonly List<Alien> Aliens = new List<Alien>();
    public readonly List<Pulse> Shots = new List<Pulse>();
    public readonly List<Burst> Sparks = new List<Burst>();
    public int Score, Best, Lane=2, Hearts=MaxHearts, Width=1;
    public double Elapsed, Grace, Flash, Banner, DamageFlash, FireRate=1;
    public double RocketLeft, BlastLeft;
    public int LaunchLane;
    public Power Prize;
    public Action<int> Store;
    public Action<Sound> Play;
    public int Sector { get {return 1+(int)(Elapsed/45);} }
    static readonly double[] spawnGaps={1.2,.95,.8,.7};
    public double SpawnGap {
        get {
            double stage=State==ScreenState.Title ? 0 : Elapsed/30;
            int i=(int)stage;
            if(i>=spawnGaps.Length-1) return spawnGaps[spawnGaps.Length-1];
            return spawnGaps[i]+(spawnGaps[i+1]-spawnGaps[i])*(stage-i);
        }
    }
    public double Speed { get {return (1+(State==ScreenState.Title ? 0 : Math.Min(2,Elapsed/150)))/14;} }
    public int FirstLane { get {return Math.Max(0,Math.Min(5-Width,Lane-Width/2));} }
    public bool Active(int lane) {return lane>=FirstLane && lane<FirstLane+Width;}
    readonly Random random;
    double spawn, nextShot, soundCooldown, nextRocket;
    int count, sinceShooter, previous=-1;
    public Round(Random random) {
        this.random=random;
        Practice();
    }
    public void Practice() {
        Reset();
        State=ScreenState.Title;
        Aliens.Add(new Alien(0,Species.Spider,.28));
        Aliens.Add(new Alien(1,Species.Mite,.51));
        Aliens.Add(new Alien(3,Species.Centipede,.34));
        Aliens.Add(new Alien(4,Species.Beetle,.48));
        spawn=1;
    }
    void Reset() {
        Shots.Clear(); Aliens.Clear(); Sparks.Clear();
        Hearts=MaxHearts; Width=1; FireRate=1; Score=count=sinceShooter=0;
        spawn=nextShot=Elapsed=Grace=RocketLeft=BlastLeft=Flash=Banner=DamageFlash=soundCooldown=0;
        Prize=Power.None; previous=-1;
    }
    void Cue(Sound s) { if (Play!=null) Play(s); }
    public void StartOrPause() {
        if (State==ScreenState.Playing) { State=ScreenState.Paused; return; }
        if (State!=ScreenState.Paused) {
            Reset();
            ScheduleRocket(0);
            Cue(Sound.Start); soundCooldown=.35;
        }
        State=ScreenState.Playing;
    }
    public void Aim(int lane) {
        if (State==ScreenState.Paused || State==ScreenState.End || lane==Lane) return;
        Lane=Math.Max(0,Math.Min(4,lane));
        if (soundCooldown<=0) Cue(Sound.Select);
    }
    public static Power Reward(int roll) {
        // Mutually exclusive odds out of 120.
        return roll<8 ? Power.Rapid : roll<12 ? Power.Spread : Power.None;
    }
    void ScheduleRocket(double windowStart) {
        // Jitter within each window, leaving enough room for the previous carrier to finish.
        nextRocket=windowStart+8+random.NextDouble()*14;
    }
    void Spawn() {
        int lane=random.Next(5);
        if (lane==previous) lane=(lane+random.Next(1,5))%5;
        if (count==0) lane=Lane;
        previous=lane;
        int roll=random.Next(100);
        Species kind = count>=12 && roll<12 ? Species.Centipede :
                       count>=6 && roll<26 ? Species.Spider :
                       roll<60 ? Species.Mite : Species.Beetle;
        var a=new Alien(lane,kind,0);
        a.Phase=random.NextDouble()*6;
        if (kind==Species.Beetle || kind==Species.Mite) {
            // Demonstrate interception on the first flight and limit long dry spells.
            if (count==0 || sinceShooter>=6 || random.Next(5)==0) {
                a.FireAt=count==0 ? .025 : .02+random.NextDouble()*.02;
                sinceShooter=0;
            } else sinceShooter++;
        }
        if (State==ScreenState.Playing) {
            if(Elapsed>=nextRocket) {
                a.Gift=Power.Rocket;
                ScheduleRocket((Math.Floor(Elapsed/30)+1)*30);
            } else a.Gift=Reward(random.Next(120));
            if((a.Gift==Power.Spread && Width>=MaxWidth) ||
               (a.Gift==Power.Rapid && FireRate>=MaxRate)) a.Gift=Power.None;
        }
        Aliens.Add(a);
        count++;
    }
    void Volley() {
        for(int i=0;i<5;i++) if (Active(i)) Shots.Add(new Pulse{Lane=i});
        Flash=.13;
        if (State==ScreenState.Playing && soundCooldown<=0) Cue(Sound.Pulse);
    }
    void Move(Alien a,double dt) {
        a.Age+=dt;
        a.Progress+=dt*(a.Kind==Species.Orb ? Math.Max(.21,Speed+.07) : Speed*(a.Kind==Species.Centipede ? 2 : 1));
        if (a.FireAt>0 && a.Progress>=a.FireAt) {
            // Emerge in front of the sprite without skipping an incoming pulse.
            double muzzle=a.Progress+.075;
            foreach(var p in Shots)
                if(p.Lane==a.Lane && p.Progress>=a.Progress) muzzle=Math.Min(muzzle,p.Progress);
            Aliens.Add(new Alien(a.Lane,Species.Orb,muzzle));
            a.FireAt=0;
        }
        if(a.Kind!=Species.Centipede && a.Kind!=Species.Spider) return;
        if(a.Trail!=null) {
            double lead=a.Track;
            for(int j=0;j<a.Trail.Length;j++) {
                a.Trail[j]+=(lead-a.Trail[j])*Math.Min(1,dt*11);
                lead=a.Trail[j];
            }
        }
        if(!a.Moving && a.Progress>=a.SwitchAt && a.Progress<.76) {
            int side=a.Lane==0 ? 1 : a.Lane==4 ? -1 : random.Next(2)*2-1;
            a.Target=a.Lane+side;
            a.Moving=true;
            if(a.Kind==Species.Spider) a.SwitchAt=a.SwitchAt<.4 ? .4 : 1;
            else a.SwitchAt+=.29;
        }
        if(a.Moving) {
            a.Shift+=dt/(a.Kind==Species.Spider ? .64 : .55);
            if(a.Shift>=1) {
                a.Lane=a.Target; a.Shift=0; a.Moving=false;
            }
        }
    }
    void SetRate(double rate) {
        // Keep the fraction of the firing interval that's already elapsed.
        nextShot*=FireRate/rate;
        FireRate=rate;
    }
    void Hit(Alien a,bool clash) {
        BurstAt(a,false,clash);
        if(State==ScreenState.Title) return;
        Score+=a.Kind==Species.Orb ? 5 : a.Kind==Species.Centipede ? 30 : a.Kind==Species.Spider ? 20 : 10;
        if(Score>Best) { Best=Score; if(Store!=null) Store(Best); }
        if(a.Gift!=Power.None) {
            Prize=a.Gift; Banner=1.65;
            if(Prize==Power.Rapid) SetRate(Math.Min(MaxRate,FireRate+RateGain));
            if(Prize==Power.Spread) Width=Math.Min(MaxWidth,Width+1);
            if(Prize==Power.Rocket) { RocketLeft=RocketFlight; LaunchLane=Lane; }
            Cue(Sound.Bonus); soundCooldown=.32;
        } else if(soundCooldown<=0) { Cue(Sound.Catch); soundCooldown=.12; }
    }
    void Detonate() {
        BlastLeft=BlastTime;
        Shots.Clear();
        foreach(var alien in Aliens) Hit(alien,false);
        Aliens.Clear();
        Cue(Sound.Blast);
        soundCooldown=.35;
    }
    void BurstAt(Alien a,bool hurt,bool clash=false) {
        Sparks.Add(new Burst{Lane=a.Track,Progress=a.Progress,Gift=a.Gift,Hurt=hurt,Clash=clash,Life=.42});
    }
    void Impact(Alien a) {
        if(State==ScreenState.Title || Grace>0) return;
        BurstAt(a,true);
        if(Width>1) {
            Width--;
            SetRate(FireRate*.9);
        }
        else Hearts--;
        Grace=Sector==1 ? 7 : 3;
        DamageFlash=.35;
        soundCooldown=.3;
        if(Hearts<=0) { State=ScreenState.End; Cue(Sound.End); }
        else Cue(Sound.Miss);
    }
    public void Step(double dt) {
        if(State==ScreenState.Paused || State==ScreenState.End) return;
        int sector=Sector;
        Elapsed+=dt;
        if(Sector!=sector) Hearts=Math.Min(MaxHearts,Hearts+1);
        Grace=Math.Max(0,Grace-dt);
        BlastLeft=Math.Max(0,BlastLeft-dt);
        Flash-=dt; DamageFlash-=dt; Banner-=dt; soundCooldown-=dt;
        for(int i=Sparks.Count-1;i>=0;i--) if((Sparks[i].Life-=dt)<=0) Sparks.RemoveAt(i);
        if((spawn-=dt)<=0) { Spawn(); spawn+=SpawnGap; }
        if((nextShot-=dt)<=0) {
            Volley();
            nextShot+=ShotGap/FireRate;
        }
        for(int i=Shots.Count-1;i>=0;i--) if((Shots[i].Progress-=dt*.94)<-.04) Shots.RemoveAt(i);
        for(int i=Aliens.Count-1;i>=0;i--) Move(Aliens[i],dt);
        if(RocketLeft>0 && (RocketLeft-=dt)<=1e-9) {
            RocketLeft=0;
            Detonate();
        }
        // Resolve incoming fire first, including orbs launched on this tick.
        Resolve(true);
        if(State!=ScreenState.End) Resolve(false);
    }
    void Resolve(bool orbs) {
        double contact=orbs ? .022 : .047;
        for(int i=Aliens.Count-1;i>=0;i--) {
            Alien a=Aliens[i];
            if((a.Kind==Species.Orb)!=orbs) continue;
            bool hit=false;
            for(int j=Shots.Count-1;j>=0 && !hit;j--) {
                Pulse p=Shots[j];
                if(a.Covers(p.Lane) && Math.Abs(p.Progress-a.Progress)<contact) {
                    if(orbs) a.Progress=(a.Progress+p.Progress)/2;
                    Shots.RemoveAt(j); hit=true;
                }
            }
            if(hit) { Aliens.RemoveAt(i); Hit(a,orbs); }
            else if(a.Progress>=1) {
                Aliens.RemoveAt(i); Impact(a);
                if(State==ScreenState.End) return;
            }
        }
    }
}
