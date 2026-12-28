using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation only: medieval-fantasy trap sounds, synthesized once in code (original work, no
/// audio assets) and seeded so they never change:
///   Toxic gas: a vent bursting open with a low, bubbling hiss.
///   Paralytic gas: a softer, higher vent with a shimmering hiss.
///   Fire: a spark catches, then a roar slowly builds into crackling flames.
///   Poison dart: a blowpipe puff, a dart whistling past and a wooden thunk.
///   Alarm: a war horn, a short call and a long one.
///   Lightning: crackling electric shocks, growing from small to medium.
///   Gripping: a bear trap's iron jaws snapping shut, then the chain rattling.
///   Summoning: a rising magical whoosh with chiming bells and a pop as something appears.
/// The gases and electricity also have looping sounds that PrototypeBlobSounds fades with the blob.
/// Every clip is normalized to the music's loudness (the dungeon track's RMS) and played at the
/// music's volume, so traps sit level with the music.
/// </summary>
public static class PrototypeTrapSounds
{
    public enum Loop { ToxicGas, ParalyticGas, Electricity }

    private const int SampleRate = 44100;
    /// <summary>The music source's volume (PrototypeMusic.musicVolume).</summary>
    public const float MusicVolume = 0.55f;
    /// <summary>The dungeon music track's RMS loudness; every clip is scaled to it.</summary>
    private const float MusicRms = 0.14f;
    /// <summary>Trap sounds (and the gas and electricity loops) play at half the music's volume.</summary>
    public const float TrapVolume = MusicVolume * 0.5f;

    private static readonly Dictionary<PrototypeTrapType, AudioClip> Clips = new();
    private static readonly Dictionary<Loop, AudioClip> Loops = new();

    public static void Play(PrototypeTrapType type)
    {
        if (!Clips.TryGetValue(type, out var clip) || clip == null) Clips[type] = clip = Build(type);
        PrototypeSfx.Play(clip, TrapVolume);
    }

    private static AudioClip mimicClip;

    /// <summary>A mimic springs: the lid creaks, it snarls, and its jaws snap shut.</summary>
    public static void PlayMimic()
    {
        if (mimicClip == null)
        {
            var s = new Synth(9300);
            mimicClip = s.Finish("Mimic Snarl", 1.2f, t => Mimic(s, t));
        }
        PrototypeSfx.Play(mimicClip, MusicVolume);
    }

    private static float Mimic(Synth s, float t)
    {
        // Wooden creak: a rough, wavering saw squeezed through a band-pass.
        var creak = 0f;
        if (t < 0.4f)
        {
            var f = 170f + 60f * Mathf.Sin(t * 31f) + 40f * t;
            var saw = (t * f % 1f) * 2f - 1f;
            creak = s.Band(0, saw * (0.6f + 0.4f * s.Noise()), 900f, 2.5f) * Fade(t, 0.03f, 0.4f) * 1.4f;
        }
        // Snarl: a low growl rattling about 28 times a second.
        var snarl = 0f;
        if (t > 0.25f && t < 0.95f)
        {
            var local = t - 0.25f;
            var growl = (t * 82f % 1f) * 2f - 1f + s.Noise() * 0.6f;
            snarl = s.Band(1, growl, 420f, 0.9f) * (0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 28f * t)) * Fade(local, 0.08f, 0.7f) * 1.6f;
        }
        // Jaws slamming: a wooden clack over a heavy thud.
        var snap = 0f;
        if (t > 0.92f)
        {
            var local = t - 0.92f;
            snap = s.Band(2, s.Noise(), 1700f, 1.2f) * Mathf.Exp(-local / 0.025f) * 2.5f
                 + Mathf.Sin(2f * Mathf.PI * 75f * local) * Mathf.Exp(-local / 0.09f) * 0.9f;
        }
        return creak + snarl + snap;
    }

    public static AudioClip LoopClip(Loop loop)
    {
        if (!Loops.TryGetValue(loop, out var clip) || clip == null) Loops[loop] = clip = BuildLoop(loop);
        return clip;
    }

    // ---------------- One-shots ----------------

    private static AudioClip Build(PrototypeTrapType type)
    {
        var s = new Synth(9100 + (int)type);
        switch (type)
        {
            case PrototypeTrapType.ToxicGas: return s.Finish("Trap Toxic Gas", 1.4f, t => GasVent(s, t, 0.08f, true));
            case PrototypeTrapType.ParalyticGas: return s.Finish("Trap Paralytic Gas", 1.4f, t => GasVent(s, t, 0.2f, false));
            case PrototypeTrapType.Fire: return s.Finish("Trap Fire", 2.6f, t => Fire(s, t));
            case PrototypeTrapType.PoisonDart: return s.Finish("Trap Poison Dart", 0.6f, t => Dart(s, t));
            case PrototypeTrapType.Alarm: return s.Finish("Trap Alarm Horn", 2.7f, Horn);
            case PrototypeTrapType.Lightning: return s.Finish("Trap Lightning", 1.5f, t => Shocks(s, t, 1f));
            case PrototypeTrapType.Gripping: return s.Finish("Trap Bear Trap", 1.1f, t => BearTrap(s, t));
            default: return s.Finish("Trap Summoning", 2.4f, t => Summon(s, t));
        }
    }

    /// <summary>A vent bursting open: a sharp hiss that settles into the cloud's softer hiss.</summary>
    private static float GasVent(Synth s, float t, float brightness, bool bubbles)
    {
        var burst = Mathf.Exp(-t / 0.18f);
        var hiss = (s.Noise() - s.Low(0, s.Noise(), brightness)) * (0.25f + burst) * Fade(t, 0.005f, 1.4f);
        var body = s.Low(1, s.Noise(), 0.05f) * 2.5f * burst;
        var wobble = bubbles ? 0f : Mathf.Sin(t * 2f * Mathf.PI * 7f) * 0.15f * hiss;
        var bubble = bubbles ? s.Bubbles(t, 12f, 160f, 360f) * 0.6f : 0f;
        return hiss + body + wobble + bubble;
    }

    /// <summary>A spark catches, flames build to a roar over about a second, then crackle away.</summary>
    private static float Fire(Synth s, float t)
    {
        var spark = t < 0.05f ? s.Noise() * (1f - t / 0.05f) * 0.6f : 0f;
        var catchUp = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 1.3f, t));
        var dying = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.6f, 2.6f, t));
        var roar = s.Low(0, s.Noise(), Mathf.Lerp(0.01f, 0.12f, catchUp)) * 4f * catchUp * dying;
        var whump = t > 0.9f && t < 1.4f ? Mathf.Sin(2f * Mathf.PI * 70f * t) * Mathf.Sin(Mathf.PI * (t - 0.9f) / 0.5f) * 0.35f : 0f;
        var crackles = s.Crackle(0.0004f + 0.003f * catchUp, 0.004f) * (0.3f + 0.7f * catchUp) * Mathf.Max(dying, 0.35f) * Fade(t, 0f, 2.6f);
        return spark + roar + whump + crackles;
    }

    /// <summary>A blowpipe puff, the dart whistling through the air, and a thunk as it strikes.</summary>
    private static float Dart(Synth s, float t)
    {
        var puff = t < 0.07f ? s.Band(0, s.Noise(), 1200f, 1.5f) * Mathf.Sin(Mathf.PI * t / 0.07f) * 1.5f : 0f;
        var flight = Mathf.InverseLerp(0.05f, 0.3f, t);
        var whoosh = t > 0.05f && t < 0.32f ? s.Band(1, s.Noise(), Mathf.Lerp(3200f, 1400f, flight), 4f) * Mathf.Sin(Mathf.PI * flight) * 2f : 0f;
        var hit = t - 0.31f;
        var thunk = hit > 0f ? (Mathf.Sin(2f * Mathf.PI * 150f * hit) * Mathf.Exp(-hit / 0.05f) +
                                s.Band(2, s.Noise(), 700f, 3f) * Mathf.Exp(-hit / 0.015f) * 2f) : 0f;
        return puff + whoosh + thunk;
    }

    /// <summary>A war horn: rich brassy harmonics, a breathy start, a slight rise into pitch, vibrato.</summary>
    private static float Horn(float t)
    {
        var blast = HornBlast(t, 0f, 0.8f, 1f) + HornBlast(t, 1.05f, 1.5f, 1.12f);
        return blast;
    }

    private static float HornBlast(float t, float start, float length, float pitchScale)
    {
        var local = t - start;
        if (local < 0f || local > length) return 0f;
        var envelope = Mathf.Clamp01(local / 0.08f) * Mathf.Clamp01((length - local) / 0.15f);
        var bend = Mathf.Lerp(0.93f, 1f, Mathf.Clamp01(local / 0.12f));
        var vibrato = 1f + 0.006f * Mathf.Sin(2f * Mathf.PI * 5f * local);
        var frequency = 146.8f * pitchScale * bend * vibrato; // D3
        var phase = 2f * Mathf.PI * frequency * local;
        // Brightness opens with loudness, like a real horn.
        var sum = 0f;
        for (var n = 1; n <= 12; n++)
            sum += Mathf.Sin(phase * n) / Mathf.Pow(n, 1.6f - 0.5f * envelope);
        return sum * envelope * 0.5f;
    }

    /// <summary>A run of electric shocks, small at first, growing to medium ones.</summary>
    private static float Shocks(Synth s, float t, float length)
    {
        var sum = 0f;
        for (var z = 0; z < 9; z++)
        {
            var start = z * 0.15f + (z % 3) * 0.02f;
            var local = t - start;
            var duration = 0.03f + 0.01f * z;
            if (local < 0f || local > duration) continue;
            var size = Mathf.Lerp(0.3f, 1f, z / 8f);
            var buzz = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * (90f + 15f * z) * local));
            sum += (buzz * 0.5f + s.Noise()) * size * Mathf.Exp(-local / (duration * 0.4f));
        }
        return s.Band(0, sum, 2400f, 0.7f) * 2f + sum * 0.3f;
    }

    /// <summary>A bear trap: the trigger clicks, iron jaws snap shut with a ring, bounce, and the chain rattles.</summary>
    private static float BearTrap(Synth s, float t)
    {
        var click = t < 0.006f ? s.Noise() * 0.5f : 0f;
        var snapAt = t - 0.04f;
        var snap = snapAt > 0f ? s.Noise() * Mathf.Exp(-snapAt / 0.006f) * 1.5f : 0f;
        var ring = snapAt > 0f ? Metal(snapAt, 1870f, 0.25f) : 0f;
        var thump = snapAt > 0f ? Mathf.Sin(2f * Mathf.PI * 120f * snapAt) * Mathf.Exp(-snapAt / 0.05f) : 0f;
        var bounceAt = t - 0.13f;
        var bounce = bounceAt > 0f ? Metal(bounceAt, 2300f, 0.08f) * 0.4f : 0f;
        var rattle = 0f;
        for (var r = 0; r < 9; r++)
        {
            var local = t - (0.25f + r * 0.065f + (r % 2) * 0.02f);
            if (local > 0f) rattle += Metal(local, 3300f + 400f * (r % 3), 0.02f) * (1f - r / 10f) * 0.35f;
        }
        return click + snap + ring + thump + bounce + rattle;
    }

    /// <summary>Inharmonic metal partials ringing from `hit` (seconds since the strike).</summary>
    private static float Metal(float hit, float baseFrequency, float decay) =>
        (Mathf.Sin(2f * Mathf.PI * baseFrequency * hit) + 0.6f * Mathf.Sin(2f * Mathf.PI * baseFrequency * 1.57f * hit) +
         0.4f * Mathf.Sin(2f * Mathf.PI * baseFrequency * 2.36f * hit)) * Mathf.Exp(-hit / decay) * 0.5f;

    /// <summary>Teleport magic: a rising whoosh with chiming bells, then a soft pop as the creature appears.</summary>
    /// <summary>
    /// Summoning: a quick rising rush into a deep boom and a dissonant growling stab right as the
    /// creatures appear, then a low drone beating against a tritone and ghostly whispers that
    /// linger and die away.
    /// </summary>
    private static float Summon(Synth s, float t)
    {
        const float arrive = 0.3f; // the creatures appear almost at once
        var swell = Mathf.Clamp01(t / arrive);
        swell *= swell;
        var hit = t - arrive;
        var afterHit = hit > 0f ? Mathf.Exp(-hit / 1.1f) : 1f;
        var drone = (hit < 0f ? 0.3f : 1f) * (Mathf.Sin(2f * Mathf.PI * 55f * t) + 0.8f * Mathf.Sin(2f * Mathf.PI * 58.3f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 77.8f * t))
                    * Mathf.Max(swell, hit > 0f ? 1f : 0f) * afterHit * 0.45f;
        var rush = hit < 0f ? s.Band(0, s.Noise(), Mathf.Lerp(250f, 1800f, swell), 1.5f) * swell * 1.3f : 0f;
        var whisperFrequency = 900f + 400f * Mathf.Sin(2f * Mathf.PI * 3.1f * t) + 250f * Mathf.Sin(2f * Mathf.PI * 7.3f * t);
        var whisper = s.Band(1, s.Noise(), whisperFrequency, 6f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 2.4f)) * 1.1f;
        var boom = 0f;
        var stab = 0f;
        if (hit > 0f)
        {
            boom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(90f, 35f, Mathf.Clamp01(hit / 0.4f)) * hit) * Mathf.Exp(-hit / 0.4f) * 1.8f
                 + s.Low(2, s.Noise(), 0.05f) * Mathf.Exp(-hit / 0.25f) * 3f;
            var saws = Saw(110f * hit) + Saw(116.5f * hit) + Saw(155.6f * hit) + 0.5f * s.Noise();
            stab = s.Low(3, saws, 0.12f) * Mathf.Exp(-hit / 0.55f) * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 22f * hit)) * 0.9f;
        }
        return drone + rush + whisper + boom + stab;
    }

    private static float Saw(float phase) => phase % 1f * 2f - 1f;

    // ---------------- Loops (seamless) ----------------

    private static AudioClip BuildLoop(Loop loop)
    {
        var s = new Synth(9200 + (int)loop);
        const float seconds = 2f;
        return loop switch
        {
            Loop.ToxicGas => s.FinishLoop("Loop Toxic Gas", seconds, t =>
                (s.Noise() - s.Low(0, s.Noise(), 0.07f)) * (0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * t)) + s.Bubbles(t, 6f, 140f, 320f) * 0.5f),
            Loop.ParalyticGas => s.FinishLoop("Loop Paralytic Gas", seconds, t =>
                (s.Noise() - s.Low(0, s.Noise(), 0.2f)) * (0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 3f * t))),
            _ => s.FinishLoop("Loop Electricity", seconds, t =>
                Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.15f + s.Band(0, s.Crackle(0.002f, 0.006f), 2600f, 0.8f) * 2.5f)
        };
    }

    private static float Fade(float t, float attack, float length) =>
        (attack > 0f ? Mathf.Clamp01(t / attack) : 1f) * Mathf.Clamp01((length - t) / (length * 0.3f));

    /// <summary>A small seeded synthesizer: noise, filters with independent state, and clip building.</summary>
    internal sealed class Synth
    {
        private readonly System.Random random;
        private readonly float[] lowState = new float[4];
        private readonly float[,] bandState = new float[4, 4];
        private float crackleLeft;
        private float crackleDecay;

        public Synth(int seed) => random = new System.Random(seed);

        public float Noise() => (float)random.NextDouble() * 2f - 1f;

        /// <summary>One-pole low-pass (state `slot`); `amount` 0..1, higher is brighter.</summary>
        public float Low(int slot, float x, float amount) => lowState[slot] += (x - lowState[slot]) * amount;

        /// <summary>Band-pass biquad (state `slot`) around `frequency`.</summary>
        public float Band(int slot, float x, float frequency, float q)
        {
            var w = 2f * Mathf.PI * Mathf.Clamp(frequency, 20f, SampleRate * 0.45f) / SampleRate;
            var alpha = Mathf.Sin(w) / (2f * q);
            var a0 = 1f + alpha;
            float b0 = alpha / a0, b2 = -alpha / a0, a1 = -2f * Mathf.Cos(w) / a0, a2 = (1f - alpha) / a0;
            var y = b0 * x + b2 * bandState[slot, 1] - a1 * bandState[slot, 2] - a2 * bandState[slot, 3];
            bandState[slot, 1] = bandState[slot, 0];
            bandState[slot, 0] = x;
            bandState[slot, 3] = bandState[slot, 2];
            bandState[slot, 2] = y;
            return y;
        }

        /// <summary>Random crackling pops: `chance` per sample to start one, each decaying over `decay` seconds.</summary>
        public float Crackle(float chance, float decay)
        {
            if (random.NextDouble() < chance) { crackleLeft = 0.5f + (float)random.NextDouble() * 0.5f; crackleDecay = decay; }
            if (crackleLeft <= 0.001f) return 0f;
            var value = Noise() * crackleLeft;
            crackleLeft *= Mathf.Exp(-1f / (SampleRate * crackleDecay));
            return value;
        }

        private float bubbleTime = -1f;
        private float bubblePitch;

        /// <summary>Gas bubbling up: short rising blips at random, about `perSecond` of them a second.</summary>
        public float Bubbles(float t, float perSecond, float low, float high)
        {
            if (random.NextDouble() < perSecond / SampleRate)
            {
                bubbleTime = t;
                bubblePitch = Mathf.Lerp(low, high, (float)random.NextDouble());
            }
            var local = t - bubbleTime;
            if (bubbleTime < 0f || local > 0.06f) return 0f;
            return Mathf.Sin(2f * Mathf.PI * bubblePitch * (1f + local * 8f) * local) * Mathf.Exp(-local / 0.02f);
        }

        public AudioClip Finish(string name, float seconds, System.Func<float, float> sample)
        {
            var data = Render(seconds, sample);
            return MakeClip(name, Normalize(data));
        }

        /// <summary>Renders a little extra and crossfades it over the start, so the clip loops without a click.</summary>
        public AudioClip FinishLoop(string name, float seconds, System.Func<float, float> sample)
        {
            const float overlap = 0.1f;
            var length = (int)(SampleRate * seconds);
            var extra = (int)(SampleRate * overlap);
            var raw = Render(seconds + overlap, sample);
            // Float rounding can leave the render a sample or two short of length + extra.
            extra = Mathf.Min(extra, raw.Length - length);
            var data = new float[length];
            System.Array.Copy(raw, data, length);
            for (var i = 0; i < extra; i++)
            {
                var mix = (float)i / extra;
                data[i] = raw[length + i] * (1f - mix) + raw[i] * mix;
            }
            return MakeClip(name, Normalize(data));
        }

        private static float[] Render(float seconds, System.Func<float, float> sample)
        {
            var data = new float[(int)(SampleRate * seconds)];
            for (var i = 0; i < data.Length; i++)
            {
                var value = sample((float)i / SampleRate);
                data[i] = float.IsNaN(value) ? 0f : value;
            }
            return data;
        }

        /// <summary>Scales to the music's RMS loudness, never past a 0.95 peak.</summary>
        private static float[] Normalize(float[] data)
        {
            double squares = 0;
            var peak = 0.0001f;
            foreach (var value in data)
            {
                squares += value * value;
                peak = Mathf.Max(peak, Mathf.Abs(value));
            }
            var rms = (float)System.Math.Sqrt(squares / Mathf.Max(1, data.Length));
            var scale = Mathf.Min(MusicRms / Mathf.Max(rms, 0.0001f), 0.95f / peak);
            for (var i = 0; i < data.Length; i++) data[i] *= scale;
            return data;
        }

        private static AudioClip MakeClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
