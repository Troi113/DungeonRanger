// Singing, chanting, shouting and whispering: a buzzing source (or plain breath) through moving formants.
#pragma once
#include "Dsp.h"

struct Syl { double t, dur, midi; std::string text; };
struct Singer {
    int count = 1; double size = 1; // 1 man, 1.17 woman, .85 giant
    double glide = .05, vibrato = .25, breath = .05, effort = 2500, scoop = 0, fall = 0, rough = 0, spread = .02, detune = 12, attack = .03, release = .12, width = .8;
    bool whisper = false;
};
struct Vowel { double f[4], a[4]; };
inline Vowel vowel(char c) {
    switch (c) {
        case 'a': return {{730, 1090, 2440, 3400}, {0, -4, -13, -18}};
        case 'o': return {{450, 800, 2500, 3400}, {0, -6, -20, -24}};
        case 'u': return {{325, 700, 2400, 3400}, {0, -11, -26, -30}};
        case 'e': return {{480, 1750, 2500, 3400}, {0, -8, -13, -17}};
        case 'i': return {{290, 2100, 2850, 3500}, {0, -13, -15, -18}};
        default: return {{540, 1400, 2450, 3400}, {0, -8, -16, -20}};
    }
}
inline bool isVowel(char c) { return std::string("aeioux").find(c) != std::string::npos; }

// One singer's whole part, `n` samples long.
inline Sig sing(int n, const std::vector<Syl>& part, const Singer& o, Rng& r) {
    constexpr int STEP = 64; int m = n / STEP + 2;
    std::vector<double> pitch(m, 0), voice(m, 0), air(m, 0), hiss(m, 0), hissF(m, 3000), trill(m, 0); std::vector<std::array<double, 8>> form(m); auto rest = vowel('o');
    double size = o.size * (1 + r.uni(-.04, .04)), late = r.uni(-o.spread, o.spread), cents = r.uni(-o.detune, o.detune) / 100; char held = 'o';
    auto put = [&](int i, const Vowel& a, const Vowel& b, double t) { for (int k = 0; k < 4; k++) { form[i][k] = lerp(a.f[k], b.f[k], t); form[i][k + 4] = db(lerp(a.a[k], b.a[k], t)); } };
    int filled = 0;
    for (size_t q = 0; q < part.size(); q++) {
        auto& s = part[q]; std::string lead, vow, tail; bool tied = s.text == "~";
        for (char c : s.text) if (c != '~') { if (isVowel(c)) vow += c; else (vow.empty() ? lead : tail) += c; }
        if (vow.empty()) vow = std::string(1, held); held = vow.back(); if (tied) lead.clear();
        bool nextTied = q + 1 < part.size() && part[q + 1].text == "~";
        int a = std::max(0, (int)((s.t + (tied ? 0 : late)) * SR / STEP)), len = s.dur * SR / STEP, rel = nextTied ? 0 : o.release * SR / STEP, z = std::min(m - 1, a + len + rel);
        double lead_s = 0; for (char c : lead) lead_s += c == 's' ? .11 : c == 'h' ? .06 : c == 'r' ? .09 : c == 'y' || c == 'w' || c == 'l' ? .07 : .045;
        for (int i = filled; i < a && i < m; i++) { put(i, vowel(vow[0]), rest, 0); pitch[i] = filled ? pitch[std::max(0, i - 1)] : s.midi; }
        for (int i = a; i < z; i++) {
            double t = (i - a) * STEP / SR, u = clamp01((t - lead_s) / std::max(.05, s.dur - lead_s)), w = u * (vow.size() - 1); int k = std::min((int)w, (int)vow.size() - 1), k2 = std::min(k + 1, (int)vow.size() - 1);
            put(i, vowel(vow[k]), vowel(vow[k2]), clamp01((w - k) * 1.6)); double e = tied ? 1 : clamp01((t - lead_s) / o.attack);
            double fade = nextTied ? 1 : clamp01((s.dur + o.release - t) / o.release); double at = 0;
            for (char c : lead) {
                double d = c == 's' ? .11 : c == 'h' ? .06 : c == 'r' ? .09 : c == 'y' || c == 'w' || c == 'l' ? .07 : .045, x = (t - at) / d; at += d; if (x < 0 || x >= 1) { if (c == 'y' && x >= 1 && x < 2.2) put(i, vowel('i'), vowel(vow[0]), (x - 1) / 1.2); if (c == 'w' && x >= 1 && x < 2.2) put(i, vowel('u'), vowel(vow[0]), (x - 1) / 1.2); continue; }
                if (c == 'h') air[i] = .8 * x; else if (c == 's') { hiss[i] = .55 * sin(M_PI * x); hissF[i] = 6200; }
                else if (c == 'f' || c == 'v') { hiss[i] = .3; hissF[i] = 3000; e = std::max(e, c == 'v' ? .3 : 0.0); }
                else if (c == 'k' || c == 'g') { if (x > .55) { hiss[i] = .9 * (1 - x) * 2; hissF[i] = 1700; } } else if (c == 't' || c == 'd') { if (x > .55) { hiss[i] = .9 * (1 - x) * 2; hissF[i] = 3900; } }
                else if (c == 'p' || c == 'b') { if (x > .55) { hiss[i] = .7 * (1 - x) * 2; hissF[i] = 800; } }
                else if (c == 'm' || c == 'n') { e = .45; put(i, {{260, 1000, 2200, 3300}, {0, -20, -24, -30}}, rest, 0); }
                else if (c == 'r') { e = .7; trill[i] = 1; put(i, {{420, 1250, 1700, 3300}, {0, -8, -12, -22}}, rest, 0); } else if (c == 'y') { e = .7 * x; put(i, vowel('i'), rest, 0); } else if (c == 'w') { e = .7 * x; put(i, vowel('u'), rest, 0); } else if (c == 'l') { e = .5; put(i, {{350, 1200, 2700, 3400}, {0, -12, -16, -22}}, rest, 0); }
            }
            if (!tail.empty()) { double back = s.dur - t; char c = tail[0]; if (back < .09) { if (c == 's') { hiss[i] = .5 * sin(M_PI * clamp01(1 - (back + o.release) / (.09 + o.release))); hissF[i] = 6200; fade *= clamp01(back / .05); } else if (c == 'r') trill[i] = 1; else if (c == 'n' || c == 'm') { put(i, {{260, 1000, 2200, 3300}, {0, -20, -24, -30}}, rest, 0); } else fade *= clamp01(back / .04); } }
            voice[i] = std::max(e * fade, 0.0); pitch[i] = s.midi + cents - (tied ? 0 : o.scoop * exp(-std::max(0.0, t - lead_s) * 14)) - o.fall * pow(clamp01((t - s.dur * .55) / (s.dur * .45 + o.release)), 2);
            if (air[i] > 0) voice[i] *= .3; filled = i + 1;
        }
    }
    for (int i = filled; i < m; i++) { form[i] = i ? form[i - 1] : form[0]; if (!filled) put(i, rest, rest, 0); pitch[i] = i && filled ? pitch[i - 1] : 50; }
    Sig out(n); Saw saw; std::array<Svf, 4> flt; Svf hs; double p = pitch[0], fs[8], jit = 0, tilt = 0, tilt2 = 0, v = 0, ph = r.uni(0, 6), sp = 0; for (int k = 0; k < 8; k++) fs[k] = form[0][k];
    double kp = 1 - exp(-1 / (SR * std::max(.002, o.glide) / 3)), vr = r.uni(4.6, 5.6);
    for (int i = 0; i < n; i++) {
        int c = i / STEP; double t = i / SR; p += kp * (pitch[c] - p); if (i % 16 == 0) for (int k = 0; k < 8; k++) fs[k] += .025 * (form[c][k] - fs[k]);
        v += .004 * (voice[c] - v); jit += .001 * (r.noise() - jit); double f = hz(p + o.vibrato * sin(ph + PI2 * vr * t) * v + jit * 1.5), nz = r.noise(), x;
        double rough = 1; if (o.rough > 0) { sp += PI2 * f * .5 / SR; rough = 1 - o.rough * (.5 + .5 * sin(sp)) + o.rough * .6 * nz * .4; }
        if (o.whisper) x = nz * .5 * (v + air[c]); else { double g = saw(f) * v * rough; double cut = 1 - exp(-PI2 * o.effort / SR); tilt += cut * (g - tilt); tilt2 += cut * 1.6 * (tilt - tilt2) * .6; x = tilt * .5 + tilt2 * .6 + nz * (o.breath * v + .35 * air[c]); }
        if (trill[c] > 0) x *= .45 + .55 * sin(PI2 * 26 * t); double y = 0; for (int k = 0; k < 4; k++) { double fk = std::max(fs[k] * size, k == 0 && !o.whisper ? f * 1.05 : 0); flt[k].run(x, fk, 5 + k * 2.2); y += (k & 1 ? -1 : 1) * flt[k].band * fs[k + 4] * (1 + k * .15); }
        hs.run(nz, hissF[c], 1.5); out[i] = y * 1.6 + x * .06 + hs.band * hiss[c] * .5;
    }
    fadeEnds(out, .002, .01); return out;
}
inline void choir(Bus& b, const std::vector<Syl>& part, const Singer& o, double gain, uint32_t seed) {
    for (int k = 0; k < o.count; k++) { Rng r(seed * 100 + k); b.add(0, sing(b.l.size(), part, o, r), gain / sqrt(o.count), o.count == 1 ? 0 : o.width * (2.0 * k / (o.count - 1) - 1)); }
}
