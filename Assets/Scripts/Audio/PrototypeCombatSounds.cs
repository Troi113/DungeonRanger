using System.Collections.Generic;
using UnityEngine;
using Synth = PrototypeTrapSounds.Synth;

/// <summary>
/// Presentation only: combat and interaction sounds, all synthesized in code (original, no audio
/// assets) and cached on first use, a few variants each. Melee swings and hits, the Spirit Bow's
/// twang and arrow hits, enemy attacks (per mob), tumbling, doors, chests, drinking potions, and
/// gibberish spoken incantations for zapping wands and reading scrolls.
/// </summary>
public static class PrototypeCombatSounds
{
    private const int SampleRate = 44100;
    private const int Variants = 3;

    /// <summary>Frequent combat sounds sit well under the trap sounds.</summary>
    public const float CombatVolume = PrototypeTrapSounds.TrapVolume * 0.55f;
    public const float EnemyVolume = PrototypeTrapSounds.TrapVolume * 0.6f;
    public const float InteractVolume = PrototypeTrapSounds.TrapVolume * 0.7f;
    public const float VoiceVolume = PrototypeTrapSounds.TrapVolume * 0.85f;
    public const float DoorVolume = PrototypeTrapSounds.TrapVolume * 0.45f;

    private static readonly Dictionary<string, AudioClip[]> Cache = new();

    public static void Swing() => Play("swing", CombatVolume, 0.28f, Swing);
    public static void MeleeHit() => Play("melee hit", CombatVolume, 0.22f, MeleeHit);
    public static void BowShot() => Play("bow", CombatVolume, 0.45f, BowShot);
    public static void ArrowHit() => Play("arrow hit", CombatVolume, 0.18f, ArrowHit);
    public static void Tumble() => Play("tumble", CombatVolume, 0.45f, Tumble);
    /// <summary>A creature lands heavily (summoned enemies leaping in).</summary>
    public static void Land() => Play("land", CombatVolume, 0.3f, Land);
    /// <summary>A latch click, then a short wooden hinge creak (stick-slip friction ringing the door's wood).</summary>
    public static void Door()
    {
        var clip = Variant("door", out var index);
        if (clip == null)
        {
            var s = new Synth(7300 + index);
            var creak = new HingeCreak(7350 + index, 0.08f, 0.5f + 0.06f * index, 0.9f + 0.12f * index);
            clip = Store("door", index, s.Finish("Door Open", 0.75f, t => Latch(s, t) + creak.Sample(s, t)));
        }
        PrototypeSfx.Play(clip, DoorVolume);
    }

    /// <summary>A flask smashing: a sharp crack, glass tinkles and a small splash.</summary>
    public static void PotionShatter() => Play("shatter", InteractVolume, 0.6f, Shatter);
    public static void ChestOpen() => Play("chest", InteractVolume, 1.05f, Chest);
    /// <summary>A few coins chinking (gold picked up, bought or sold).</summary>
    public static void Coins() => Play("coins", InteractVolume, 0.35f, Coins);
    public static void Potion() => Play("potion", InteractVolume, 1.25f, Potion);

    /// <summary>A short muttered spell with a magic shimmer, for zapping a wand.</summary>
    public static void WandIncantation()
    {
        var clip = Variant("wand", out var index);
        if (clip == null)
        {
            var s = new Synth(7100 + index);
            var chant = new Chant(7150 + index, 4 + index % 2, 135f + 12f * index, 0.15f, false, 0.09f);
            clip = Store("wand", index, s.Finish("Wand Incantation", chant.Length, t => chant.Sample(s, t) + Shimmer(s, t)));
        }
        PrototypeSfx.Play(clip, VoiceVolume);
    }

    /// <summary>A paper rustle, then a longer, deeper doubled chant, for reading a scroll.</summary>
    public static void ScrollIncantation()
    {
        var clip = Variant("scroll", out var index);
        if (clip == null)
        {
            const float voiceStart = 0.35f;
            var s = new Synth(7200 + index);
            var chant = new Chant(7250 + index, 6 + index, 100f + 8f * index, 0.19f, true, 0.13f);
            clip = Store("scroll", index, s.Finish("Scroll Incantation", voiceStart + chant.Length, t =>
                Rustle(s, t) + (t >= voiceStart ? chant.Sample(s, t - voiceStart) : 0f)));
        }
        PrototypeSfx.Play(clip, VoiceVolume);
    }

    /// <summary>An enemy lunges: a sound per mob (rat squeak, gnoll snarl, crab claw snap, goo squelch, mimic chomp).</summary>
    public static void EnemyAttack(string mobId)
    {
        switch (mobId)
        {
            case "rat" or "albino_rat" or "fetid_rat" or "bat" or "swarm" or "swarm_half" or "larva": Play("rat", EnemyVolume, 0.25f, RatBite); break;
            case "crab" or "spinner" or "scorpio" or "acidic_scorpio" or "skeleton": Play("crab", EnemyVolume, 0.28f, CrabSnap); break;
            case "goo" or "eye" or "yog" or "rotting_fist": Play("goo", EnemyVolume, 0.5f, GooSquelch); break;
            case "mimic" or "piranha" or "golem" or "statue" or "dm300": Play("mimic", EnemyVolume, 0.35f, MimicChomp); break;
            default: Play("gnoll", EnemyVolume, 0.42f, GnollSnarl); break;
        }
    }

    // ---------------- Caching ----------------

    private static void Play(string key, float volume, float seconds, System.Func<Synth, float, int, float> sound)
    {
        var clip = Variant(key, out var index);
        if (clip == null)
        {
            var seed = 0;
            foreach (var c in key) seed = seed * 31 + c;
            var s = new Synth((seed & 0xffff) ^ (index * 7919));
            clip = Store(key, index, s.Finish(key, seconds, t => sound(s, t, index)));
        }
        PrototypeSfx.Play(clip, volume);
    }

    private static AudioClip Variant(string key, out int index)
    {
        if (!Cache.TryGetValue(key, out var clips)) Cache[key] = clips = new AudioClip[Variants];
        index = Random.Range(0, Variants);
        return clips[index];
    }

    private static AudioClip Store(string key, int index, AudioClip clip) => Cache[key][index] = clip;

    // ---------------- Hero ----------------

    private static float Swing(Synth s, float t, int v)
    {
        var x = Mathf.Clamp01(t / 0.28f);
        var env = Mathf.Sin(Mathf.PI * x);
        return s.Band(0, s.Noise(), (300f + 1400f * env) * (0.85f + 0.12f * v), 1.2f) * env * env;
    }

    private static float MeleeHit(Synth s, float t, int v)
    {
        var f = Mathf.Lerp(140f, 55f, Mathf.Clamp01(t / 0.15f)) * (0.9f + 0.1f * v);
        return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t / 0.06f) * 1.5f
             + s.Low(0, s.Noise(), 0.15f) * Mathf.Exp(-t / 0.03f) * 2f
             + s.Band(1, s.Noise(), 1800f, 2f) * Mathf.Exp(-t / 0.015f);
    }

    private static float BowShot(Synth s, float t, int v)
    {
        var f = 170f * (1f + 0.04f * v) * (1f + 0.08f * Mathf.Exp(-t / 0.02f));
        var pluck = s.Low(0, Saw(f * t), 0.25f) * Mathf.Exp(-t / 0.12f) + Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t / 0.2f) * 0.6f;
        var whoosh = s.Band(1, s.Noise(), Mathf.Lerp(2500f, 800f, t / 0.45f), 1.5f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.3f)) * 0.6f;
        var energy = Mathf.Sin(2f * Mathf.PI * 1320f * t) * Mathf.Exp(-t / 0.15f) * 0.15f;
        return pluck + whoosh + energy;
    }

    private static float ArrowHit(Synth s, float t, int v) =>
        Mathf.Sin(2f * Mathf.PI * (200f + 30f * v) * t) * Mathf.Exp(-t / 0.04f)
        + s.Band(0, s.Noise(), 900f, 1.5f) * Mathf.Exp(-t / 0.025f) * 1.5f
        + s.Band(1, s.Noise(), 4000f, 3f) * Mathf.Exp(-t / 0.05f) * 0.5f;

    private static float Tumble(Synth s, float t, int v)
    {
        var whoosh = t < 0.26f ? s.Band(0, s.Noise(), Mathf.Lerp(500f, 1200f, t / 0.26f), 1f) * Mathf.Sin(Mathf.PI * t / 0.26f) : 0f;
        var hit = t - (0.2f + 0.02f * v);
        var thump = hit > 0f ? s.Low(0, s.Noise(), 0.1f) * Mathf.Exp(-hit / 0.05f) * 2f + Mathf.Sin(2f * Mathf.PI * 80f * hit) * Mathf.Exp(-hit / 0.08f) : 0f;
        var scuff = hit > 0.04f ? s.Band(1, s.Noise(), 2500f, 1f) * Mathf.Exp(-(hit - 0.04f) / 0.08f) * 0.3f : 0f;
        return whoosh + thump + scuff;
    }

    private static float Land(Synth s, float t, int v) =>
        s.Low(0, s.Noise(), 0.08f) * Mathf.Exp(-t / 0.06f) * 2.5f
        + Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(90f, 45f, Mathf.Clamp01(t / 0.2f)) * (1f + 0.1f * v) * t) * Mathf.Exp(-t / 0.1f) * 1.3f
        + s.Band(1, s.Noise(), 1800f, 1f) * Mathf.Exp(-t / 0.04f) * 0.4f;

    // ---------------- Interactions ----------------

    private static float Creak(Synth s, float t, float length, float pitch)
    {
        if (t >= length) return 0f;
        var f = pitch + 0.3f * pitch * Mathf.Sin(t * 9f) + 0.2f * pitch * Mathf.Sin(t * 23f);
        var saw = Saw(t * f);
        // Stick-slip: the creak catches and releases in little pulses.
        var grain = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 14f * t);
        return (s.Band(0, saw, 900f, 2f) + s.Band(1, saw, 2200f, 3f) * 0.5f) * grain * Mathf.Sin(Mathf.PI * t / length);
    }

    private static float Latch(Synth s, float t) =>
        t > 0.05f ? 0f : s.Band(3, s.Noise(), 3800f, 6f) * Mathf.Exp(-t / 0.004f) * 2.5f
                        + Mathf.Sin(2f * Mathf.PI * 2600f * t) * Mathf.Exp(-t / 0.02f) * 0.25f;

    private static float Shatter(Synth s, float t, int v)
    {
        var crack = s.Band(0, s.Noise(), 5000f, 1f) * Mathf.Exp(-t / 0.012f) * 2.5f;
        var tinkles = 0f;
        for (var i = 0; i < 8; i++)
        {
            var c = t - (0.01f + 0.045f * i + 0.011f * ((i * 5 + v * 3) % 7));
            if (c <= 0f) continue;
            var f = 3200f + 520f * ((i * 7 + v * 2) % 8);
            tinkles += (Mathf.Sin(2f * Mathf.PI * f * c) + 0.4f * Mathf.Sin(2f * Mathf.PI * f * 1.71f * c)) * Mathf.Exp(-c / 0.025f) * (0.5f - 0.04f * i);
        }
        var splash = t > 0.02f ? s.Low(1, s.Noise(), 0.12f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 0.02f) / 0.25f)) * 0.8f : 0f;
        return crack + tinkles + splash;
    }

    /// <summary>
    /// A hinge creak: friction sticks and slips in a train of tiny impulses whose rate wanders
    /// and rises, each ringing a few wooden resonances (band slots 0-2).
    /// </summary>
    private sealed class HingeCreak
    {
        private readonly System.Random random;
        private readonly float start, length, pitch;
        private float phase;

        public HingeCreak(int seed, float start, float length, float pitch)
        {
            random = new System.Random(seed);
            this.start = start;
            this.length = length;
            this.pitch = pitch;
        }

        public float Sample(Synth s, float t)
        {
            var u = t - start;
            var impulse = 0f;
            var env = 0f;
            if (u > 0f && u < length)
            {
                var x = u / length;
                env = Mathf.Sin(Mathf.PI * Mathf.Pow(x, 0.6f));
                var rate = (40f + 90f * x + 25f * Mathf.Sin(2f * Mathf.PI * 3f * u)) * pitch * (0.85f + 0.3f * (float)random.NextDouble());
                phase += rate / SampleRate;
                if (phase >= 1f)
                {
                    phase -= 1f;
                    impulse = 0.7f + 0.3f * (float)random.NextDouble();
                }
            }
            var wood = s.Band(0, impulse, 620f * pitch, 7f) + s.Band(1, impulse, 1350f * pitch, 9f) * 0.7f + s.Band(2, impulse, 2800f * pitch, 12f) * 0.35f;
            return wood * env;
        }
    }

    private static float Coins(Synth s, float t, int v)
    {
        var sum = 0f;
        for (var i = 0; i < 4; i++)
        {
            var c = t - (0.045f * i + 0.008f * ((i * 5 + v * 3) % 4));
            if (c <= 0f) continue;
            var f = 2600f + 380f * ((i * 3 + v * 2) % 6);
            sum += (Mathf.Sin(2f * Mathf.PI * f * c) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 2.76f * c)) * Mathf.Exp(-c / 0.06f) * 0.35f;
        }
        return sum;
    }

    private static float Chest(Synth s, float t, int v)
    {
        var latch = s.Band(2, s.Noise(), 3200f, 5f) * Mathf.Exp(-t / 0.006f) * 3f + Mathf.Sin(2f * Mathf.PI * 2100f * t) * Mathf.Exp(-t / 0.05f) * 0.3f;
        var creak = t > 0.08f ? Creak(s, t - 0.08f, 0.5f, 210f + 20f * v) : 0f;
        var hit = t - 0.6f;
        var thud = hit > 0f ? s.Low(0, s.Noise(), 0.12f) * Mathf.Exp(-hit / 0.05f) * 2f + Mathf.Sin(2f * Mathf.PI * 110f * hit) * Mathf.Exp(-hit / 0.07f) : 0f;
        // A few coins settle inside.
        var coins = 0f;
        for (var i = 0; i < 5; i++)
        {
            var c = t - (0.63f + 0.07f * i + 0.013f * ((i * 7 + v * 3) % 5));
            if (c <= 0f) continue;
            var f = 2400f + 450f * ((i * 3 + v) % 5);
            coins += (Mathf.Sin(2f * Mathf.PI * f * c) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 2.76f * c)) * Mathf.Exp(-c / 0.05f) * 0.25f;
        }
        return latch + creak + thud + coins;
    }

    private static float Potion(Synth s, float t, int v)
    {
        var pop = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(900f, 400f, Mathf.Clamp01(t / 0.04f)) * t) * Mathf.Exp(-t / 0.03f)
                + s.Band(0, s.Noise(), 2000f, 2f) * Mathf.Exp(-t / 0.01f);
        var gulps = 0f;
        for (var i = 0; i < 3; i++)
        {
            var g = t - (0.35f + 0.3f * i + 0.02f * v);
            if (g <= 0f || g > 0.1f) continue;
            var f = 150f + 250f * g / 0.1f;
            gulps += (Mathf.Sin(2f * Mathf.PI * f * g) + s.Low(1, s.Noise(), 0.05f) * 0.6f) * Mathf.Sin(Mathf.PI * g / 0.1f);
        }
        return pop + gulps;
    }

    private static float Rustle(Synth s, float t)
    {
        if (t > 0.45f) return 0f;
        return s.Band(3, s.Crackle(0.02f, 0.004f) + s.Noise() * 0.15f, 3000f, 0.7f) * Mathf.Sin(Mathf.PI * t / 0.45f) * 1.5f;
    }

    private static float Shimmer(Synth s, float t)
    {
        var env = Mathf.Exp(-t / 0.6f);
        var tremolo = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 9f * t);
        var bells = Mathf.Sin(2f * Mathf.PI * 1500f * t) + Mathf.Sin(2f * Mathf.PI * 2250f * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * 3010f * t) * 0.5f;
        var whoosh = t < 0.3f ? s.Band(3, s.Noise(), Mathf.Lerp(600f, 3000f, t / 0.3f), 1.5f) * Mathf.Sin(Mathf.PI * t / 0.3f) * 0.4f : 0f;
        return bells * env * tremolo * 0.06f + whoosh;
    }

    // ---------------- Enemies ----------------

    private static float RatBite(Synth s, float t, int v)
    {
        var f = (2200f + 300f * v) + 600f * Mathf.Sin(2f * Mathf.PI * 18f * t);
        return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t / 0.08f) * 0.6f + s.Band(0, s.Noise(), 3000f, 3f) * Mathf.Exp(-t / 0.01f) * 2f;
    }

    private static float CrabSnap(Synth s, float t, int v)
    {
        var value = 0f;
        for (var i = 0; i < 2; i++)
        {
            var c = t - i * (0.08f + 0.01f * v);
            if (c <= 0f) continue;
            value += s.Band(i, s.Noise(), 3500f, 4f) * Mathf.Exp(-c / 0.008f) * 3f + Mathf.Sin(2f * Mathf.PI * 900f * c) * Mathf.Exp(-c / 0.02f) * 0.6f;
        }
        return value;
    }

    private static float GooSquelch(Synth s, float t, int v)
    {
        var f = Mathf.Lerp(80f, 180f, t / 0.5f) * (1f + 0.1f * v);
        return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Sin(Mathf.PI * t / 0.5f) * 0.8f
             + s.Low(0, s.Noise(), 0.04f) * 3f * Mathf.Exp(-t / 0.15f)
             + s.Bubbles(t, 40f, 100f, 300f) * 0.6f;
    }

    private static float MimicChomp(Synth s, float t, int v)
    {
        var growl = s.Low(0, Saw((70f + 8f * v) * t) + 0.3f * s.Noise(), 0.1f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.3f)) * 1.2f;
        var c = t - 0.18f;
        var clack = c > 0f ? Mathf.Sin(2f * Mathf.PI * 300f * c) * Mathf.Exp(-c / 0.03f) + s.Band(1, s.Noise(), 1200f, 2f) * Mathf.Exp(-c / 0.015f) * 2f : 0f;
        return growl + clack;
    }

    private static float GnollSnarl(Synth s, float t, int v)
    {
        var f0 = (95f + 10f * v) + 40f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.35f));
        var rough = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 30f * t);
        var voice = Saw(f0 * t) + 0.2f * s.Noise();
        var snarl = (s.Band(0, voice, 600f, 3f) + s.Band(1, voice, 1100f, 4f) * 0.7f) * rough * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.38f));
        var jab = t > 0.15f && t < 0.32f ? s.Band(2, s.Noise(), 1500f, 1.5f) * Mathf.Sin(Mathf.PI * (t - 0.15f) / 0.17f) * 0.6f : 0f;
        return snarl + jab;
    }

    private static float Saw(float phase) => phase % 1f * 2f - 1f;

    /// <summary>
    /// Gibberish speech: a buzzing glottal voice through two formant band-passes that glide between
    /// vowels each syllable, with hissed, plosive or hummed consonants and a little echo.
    /// Uses synth band slots 0-2 and low slots 0-2.
    /// </summary>
    private sealed class Chant
    {
        private static readonly Vector2[] Vowels =
        {
            new(730f, 1090f), new(530f, 1840f), new(270f, 2290f), new(570f, 840f), new(300f, 870f), new(660f, 1700f)
        };

        public readonly float Length;
        private readonly float[] starts;
        private readonly float[] durations;
        private readonly Vector2[] formants;
        private readonly float[] pitches;
        private readonly int[] consonants;
        private readonly float basePitch;
        private readonly bool doubled;
        private readonly float[] echo;
        private int echoIndex;
        private float phase;
        private float lowPhase;

        public Chant(int seed, int syllables, float basePitch, float syllableSeconds, bool doubled, float echoSeconds)
        {
            var random = new System.Random(seed);
            this.basePitch = basePitch;
            this.doubled = doubled;
            starts = new float[syllables];
            durations = new float[syllables];
            formants = new Vector2[syllables];
            pitches = new float[syllables];
            consonants = new int[syllables];
            var time = 0.02f;
            for (var i = 0; i < syllables; i++)
            {
                starts[i] = time;
                durations[i] = syllableSeconds * (0.75f + 0.6f * (float)random.NextDouble());
                if (i == syllables - 1) durations[i] *= 1.6f; // the last word is drawn out
                formants[i] = Vowels[random.Next(Vowels.Length)];
                pitches[i] = 0.9f + 0.35f * (float)random.NextDouble();
                consonants[i] = random.Next(4);
                time += durations[i];
            }
            echo = new float[Mathf.Max(1, (int)(echoSeconds * SampleRate))];
            Length = time + 0.45f;
        }

        public float Sample(Synth s, float t)
        {
            var k = -1;
            for (var i = 0; i < starts.Length; i++)
                if (t >= starts[i]) k = i;
            var dry = 0f;
            if (k >= 0 && t < starts[k] + durations[k])
            {
                var u = t - starts[k];
                var duration = durations[k];
                const float consonant = 0.05f;
                var last = k == starts.Length - 1;
                var target = basePitch * pitches[k] * (last ? Mathf.Lerp(1f, 0.78f, u / duration) : 1f);
                var f0 = s.Low(2, target, 0.004f) * (1f + 0.02f * Mathf.Sin(2f * Mathf.PI * 5.5f * t));
                phase = (phase + f0 / SampleRate) % 1f;
                lowPhase = (lowPhase + f0 * 0.5f / SampleRate) % 1f;
                var source = phase * 2f - 1f + 0.08f * s.Noise();
                if (doubled) source += (lowPhase * 2f - 1f) * 0.45f;

                var type = consonants[k];
                var voiced = type == 0 ? 1f : Mathf.SmoothStep(0f, 1f, (u - consonant) / 0.02f);
                if (type == 3) voiced = Mathf.Max(voiced, 0.35f); // hummed m/n stays voiced
                voiced *= Mathf.Clamp01((duration - u) / 0.03f) * 0.7f + 0.3f * (u < duration - 0.03f ? 1f : 0f);

                var f1 = s.Low(0, formants[k].x, 0.003f);
                var f2 = s.Low(1, formants[k].y, 0.003f);
                if (type == 3 && u < consonant) { f1 = 250f; f2 = 900f; }
                dry = (s.Band(0, source, f1, 6f) + s.Band(1, source, f2, 10f) * 0.6f) * voiced;
                if (type == 1 && u < consonant) dry += s.Band(2, s.Noise(), 4500f, 2f) * Mathf.Sin(Mathf.PI * u / consonant) * 0.5f;
                if (type == 2 && u < consonant) dry += s.Band(2, s.Noise(), 2500f, 1f) * Mathf.Exp(-u / 0.01f) * 1.2f;
            }

            var wet = echo[echoIndex];
            echo[echoIndex] = dry + wet * 0.35f;
            echoIndex = (echoIndex + 1) % echo.Length;
            return dry + wet * 0.4f;
        }
    }
}
