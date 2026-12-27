using System;
using System.Collections.Generic;
using UnityEngine;

public enum NamiCue
{
    Tap, Arrival, Paper, Accept, Decline, StartSpring, StartTidal, SpringReady, TidalReady,
    Collect, Delivered, Retry, Timeout, LowWater, Critical, Summary, FootLeft, FootRight
}

/// <summary>Short, non-musical pixel effects. Build PCM once per game, never on the audio thread.</summary>
internal static class NamiSoundBank
{
    const int Hz = 24000;
    const double Tau = 2 * Math.PI;

    // A decaying pitched transient, with optional glide and a filtered mechanical attack.
    readonly struct Hit
    {
        public readonly float time, length, from, to, gain, noise;
        public Hit(float time, float length, float from, float to, float gain, float noise = 0f)
        {
            this.time = time; this.length = length; this.from = from; this.to = to;
            this.gain = gain; this.noise = noise;
        }
    }

    static AudioClip Clip(string name, float[] samples)
    {
        var clip = AudioClip.Create("NAMI " + name, samples.Length, 1, Hz, false);
        clip.SetData(samples, 0);
        return clip;
    }

    static AudioClip Effect(NamiCue cue, params Hit[] hits)
    {
        var random = new System.Random(127 + (int)cue);
        float duration = 0;
        foreach (Hit h in hits) duration = Mathf.Max(duration, h.time + h.length);
        float[] pcm = new float[Mathf.CeilToInt(Hz * duration) + 2];
        foreach (Hit h in hits)
        {
            int start = (int)(h.time * Hz), count = (int)(h.length * Hz);
            double filtered = 0, phase = 0;
            for (int i = 0; i < count; i++)
            {
                double x = (double)i / count;
                double envelope = Math.Min(1, i / 55.0) * (1 - x) * (1 - x) * (1 - x);
                double pitch = h.to + (h.from - h.to) * Math.Exp(-6 * x);
                phase += Tau * pitch / Hz;
                filtered += .36 * (random.NextDouble() * 2 - 1 - filtered);
                double tone = Math.Sin(phase) + .16 * Math.Sin(phase * 2.01);
                pcm[start + i] += (float)(h.gain * envelope * ((1 - h.noise) * tone + h.noise * filtered));
            }
        }
        return Clip(cue.ToString(), pcm);
    }

    public static Dictionary<NamiCue, AudioClip> Effects()
    {
        var clips = new Dictionary<NamiCue, AudioClip>();
        void Add(NamiCue cue, params Hit[] hits) => clips.Add(cue, Effect(cue, hits));
        Add(NamiCue.Tap, new Hit(0, .072f, 1130, 510, .29f, .36f));
        Add(NamiCue.Arrival, new Hit(0, .35f, 940, 920, .21f), new Hit(.085f, .48f, 1360, 1380, .15f));
        Add(NamiCue.Paper, new Hit(0, .18f, 540, 140, .26f, .97f), new Hit(.048f, .1f, 330, 200, .19f, .75f));
        Add(NamiCue.Accept, new Hit(0, .12f, 410, 865, .24f), new Hit(.045f, .09f, 180, 90, .27f, .46f));
        Add(NamiCue.Decline, new Hit(0, .14f, 390, 170, .24f, .5f), new Hit(.064f, .13f, 250, 90, .25f, .7f));
        Add(NamiCue.StartSpring, new Hit(0, .12f, 340, 120, .29f, .52f), new Hit(.034f, .32f, 165, 610, .17f));
        Add(NamiCue.StartTidal, new Hit(0, .23f, 180, 75, .4f, .38f), new Hit(.05f, .5f, 92, 320, .19f, .15f));
        Add(NamiCue.SpringReady, new Hit(0, .56f, 1180, 1160, .24f), new Hit(0, .25f, 2600, 2540, .048f));
        Add(NamiCue.TidalReady, new Hit(0, .26f, 605, 580, .24f), new Hit(.135f, .58f, 885, 870, .25f));
        Add(NamiCue.Collect, new Hit(0, .09f, 260, 180, .34f, .5f), new Hit(.042f, .19f, 645, 1020, .18f));
        Add(NamiCue.Delivered, new Hit(0, .22f, 480, 715, .24f), new Hit(.08f, .38f, 845, 1070, .21f));
        Add(NamiCue.Retry, new Hit(0, .21f, 510, 370, .22f), new Hit(.12f, .26f, 365, 220, .21f));
        Add(NamiCue.Timeout, new Hit(0, .53f, 550, 130, .25f, .15f));
        Add(NamiCue.LowWater, new Hit(0, .33f, 730, 480, .21f), new Hit(.25f, .29f, 730, 480, .19f));
        Add(NamiCue.Critical, new Hit(0, .28f, 380, 300, .3f), new Hit(.18f, .28f, 380, 300, .3f),
            new Hit(.36f, .52f, 380, 150, .27f));
        Add(NamiCue.Summary, new Hit(0, .15f, 560, 175, .22f, .76f), new Hit(.12f, .68f, 805, 800, .22f),
            new Hit(.125f, .6f, 1207, 1200, .12f));
        Add(NamiCue.FootLeft, new Hit(0, .108f, 180, 88, .135f, .52f), new Hit(.018f, .09f, 480, 300, .095f, .97f));
        Add(NamiCue.FootRight, new Hit(0, .116f, 160, 84, .13f, .48f), new Hit(.021f, .1f, 440, 230, .09f, .96f));
        return clips;
    }

    // Integer cycles over the loop, with a crossfade for the non-periodic fan noise.
    public static AudioClip Motor(string name, int rpmHz, float pulseHz, int seed)
    {
        const int count = 2 * Hz, overlap = Hz / 10;
        var pcm = new float[count];
        var random = new System.Random(seed);
        double air = 0, low = 0;
        for (int i = 0; i < count + overlap; i++)
        {
            double t = Tau * i / Hz;
            air += .135 * (random.NextDouble() * 2 - 1 - air);
            low += .024 * (air - low);
            double rotor = t * rpmHz + .35 * Math.Sin(t);
            double wave = .16 * Math.Sin(rotor) + .08 * Math.Sin(2 * rotor) + .039 * Math.Sin(5 * rotor);
            double pulse = .72 + .28 * Math.Sin(t * pulseHz);
            float sample = (float)((wave + .65 * (air - low)) * pulse);
            if (i < count) pcm[i] = sample;
            else pcm[i - count] = Mathf.Lerp(sample, pcm[i - count], (float)(i - count) / overlap);
        }
        return Clip(name, pcm);
    }
}
