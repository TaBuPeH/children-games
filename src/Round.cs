using System;
using System.Collections.Generic;

enum ScreenState { Title, Playing, Paused, GameOver }
enum Sound { Start, Catch, Bonus, Miss, End, Select }

sealed class Egg {
    public int Lane;
    public bool Golden;
    public double Age, Travel;
    public double Progress { get { return Age / Travel; } }
}

sealed class Round {
    public const double EggPace = 0.5;
    const double SpawnRate = 0.25;
    public ScreenState State;
    public bool Practicing { get; private set; }
    public int Lane, Lives = 3, Score, Best, Streak;
    public bool NewRecord;
    public readonly List<Egg> Eggs = new List<Egg>();
    public Action<Sound> Play = delegate {};
    public Action<int> Store = delegate {};
    public double Flash;
    public int FlashLane, Points;
    public bool Healed;
    public double Elapsed;
    readonly Random random;
    int count, last;
    double next;

    public Round(Random random) { this.random = random; }

    public void StartOrPause() {
        if (State == ScreenState.Playing) { State = ScreenState.Paused; return; }
        if (State == ScreenState.Paused) { State = ScreenState.Playing; return; }
        NewRecord = Practicing = false;
        Score = Streak = count = Lane = 0;
        Lives = 3;
        last = -1;
        Flash = Elapsed = next = 0;
        Eggs.Clear();
        State = ScreenState.Playing;
        Play(Sound.Start);
    }

    public void Aim(int lane) {
        if (State == ScreenState.Title) Practicing = true;
        else if (State != ScreenState.Playing) return;
        if (lane == Lane) return;
        Lane = lane;
        Play(Sound.Select);
    }

    public void Step(double dt) {
        if (State != ScreenState.Playing) return;
        Elapsed += dt;
        Flash = Math.Max(0, Flash - dt);
        next -= dt;
        if (next <= 0) {
            // No simultaneous arrivals. Travel shortens much more slowly than the spawn gap.
            int lane = count == 0 ? 0 : random.Next(3);
            if (lane >= last && last >= 0) lane++;
            last = lane;
            double difficulty = Math.Min(1, count / 85.0);
            count++;
            Eggs.Add(new Egg { Lane = lane, Travel = (2.65 - 1.32 * difficulty) / EggPace,
                               Golden = count % 10 == 0 });
            next += (1.45 - 1.04 * Math.Pow(difficulty, .55)) / SpawnRate;
        }
        foreach (Egg egg in Eggs) egg.Age += dt;
        if (Eggs.Count == 0 || Eggs[0].Progress < 1) return;
        Egg landed = Eggs[0];
        Eggs.RemoveAt(0);
        FlashLane = landed.Lane;
        Flash = .38;
        Healed = false;
        if (Lane == landed.Lane) {
            Streak++;
            Points = landed.Golden ? 5 : Streak % 5 == 0 ? 3 : 1;
            if (landed.Golden && Lives < 3) { Lives++; Healed = true; }
            Score += Points;
            if (Score > Best) { NewRecord = true; Best = Score; Store(Best); }
            Play(Points > 1 ? Sound.Bonus : Sound.Catch);
        } else {
            Streak = Points = 0;
            if (--Lives == 0) { State = ScreenState.GameOver; Play(Sound.End); }
            else Play(Sound.Miss);
        }
    }
}
