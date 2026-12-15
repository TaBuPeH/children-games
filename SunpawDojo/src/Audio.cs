using System;
using System.IO;
using System.Media;
using System.Collections.Generic;

sealed class Audio {
    readonly Dictionary<Sound,SoundPlayer> notes = new Dictionary<Sound,SoundPlayer>();
    public bool Muted;
    public Audio() {
        Add(Sound.Start, .08, 440, 554, 660, 880);
        Add(Sound.Hit, .027, 300, 180, 95, 78);
        Add(Sound.Boost, .035, 380, 240, 150, 88);
        Add(Sound.Hurt, .08, 294, 185);
        Add(Sound.Bell, .11, 740, 988);
        Add(Sound.Win, .11, 523, 659, 784, 1047);
        Add(Sound.Jump, .055, 330, 440, 554, 660, 880);
        Add(Sound.Land, .085, 659, 988, 1319);
        Add(Sound.Crown, .14, 523, 659, 784, 1047, 784, 1047, 1319, 1568);
        Add(Sound.Swing, .021, 245, 180, 155);
        Add(Sound.Flip, .026, 310, 420, 560, 720, 880);
        Add(Sound.Smash, .055, 200, 125, 86, 62);
    }
    void Add(Sound sound, double duration, params int[] pitches) {
        const int rate = 22050;
        int length = (int)(rate * duration), size = 2 * length * pitches.Length;
        var stream = new MemoryStream();
        var w = new BinaryWriter(stream);
        w.Write(0x46464952); w.Write(size + 36); w.Write(0x45564157);
        w.Write(0x20746d66); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(rate); w.Write(rate*2); w.Write((short)2); w.Write((short)16);
        w.Write(0x61746164); w.Write(size);
        var noise=new Random(8);
        foreach (int pitch in pitches) for (int i = 0; i < length; i++) {
            double phase = i * (2 * Math.PI * pitch / rate);
            double volume = Math.Min(1, i / 30.0) * (1.0 - (double)i / length);
            double sample=(Math.Sin(phase) + .25 * Math.Sin(phase*3)) * volume * (sound==Sound.Swing ? 1350 : 3800);
            if (sound==Sound.Smash) {
                double t=(stream.Position-44.0)/size;
                sample=(Math.Sin(2*Math.PI*(36*t-21*t*t))+1.4*(noise.NextDouble()-.5)*Math.Exp(-14*t))*7600*Math.Exp(-3*t);
            }
            w.Write((short)sample);
        }
        stream.Position = 0;
        notes[sound] = new SoundPlayer(stream);
    }
    public void Play(Sound sound) {
        if (!Muted) {
            try { notes[sound].Play(); }
            catch (InvalidOperationException) { Muted=true; }
        }
    }
}
