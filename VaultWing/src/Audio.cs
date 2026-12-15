using System;
using System.IO;
using System.Media;
using System.Collections.Generic;

sealed class Audio {
    readonly Dictionary<Sound,SoundPlayer> notes = new Dictionary<Sound,SoundPlayer>();
    public bool Muted;
    public Audio() {
        Add(Sound.Start, .08, 440, 554, 660, 880);
        Add(Sound.Catch, .052, 740, 988);
        Add(Sound.Bonus, .062, 660, 830, 988, 1320);
        Add(Sound.Miss, .09, 294, 185);
        Add(Sound.End, .18, 330, 294, 247, 165);
        Add(Sound.Select, .024, 392);
        Add(Sound.Pulse,.017, 510, 420, 345, 290);
        Add(Sound.Homing,.024, 320, 420, 540, 690, 850);
        Add(Sound.Blast,.064, 330, 220, 147, 110, 82);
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
        foreach (int pitch in pitches) for (int i = 0; i < length; i++) {
            double phase = i * (2 * Math.PI * pitch / rate);
            double volume = Math.Min(1, i / 30.0) * (1.0 - (double)i / length);
            w.Write((short)((Math.Sin(phase) + .25 * Math.Sin(phase*3)) * volume * (sound==Sound.Pulse ? 1350 : 3800)));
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
