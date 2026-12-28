// Every instrument, made from maths: no samples. Each returns one mono note.
#pragma once
#include "Dsp.h"

// ---- Plucked strings (Karplus-Strong) ----
struct String { double decay = 3, bright = .7, pick = .15, noise = .5; };

inline Sig string_(double f, double seconds, String o, Rng& r) {
    double damp = .5 * (1 - o.bright), delay = SR / f - damp / (1 - damp), keep = pow(10, -3 / (f * o.decay));
    int n = delay - .3; double frac = delay - n, ap = (1 - frac) / (1 + frac);
    Sig ring(n), ex(n); double lp = 0;
    for (int i = 0; i < n; i++) { double x = (double)i / n, tri = x < o.pick ? x / o.pick : (1 - x) / (1 - o.pick); lp += .75 * (r.noise() - lp); ex[i] = lerp(2 * tri - 1, lp, o.noise); }
    int comb = std::max(1, (int)(n * o.pick)); double mean = 0;
    for (int i = 0; i < n; i++) { ring[i] = ex[i] - .8 * ex[(i + n - comb) % n]; mean += ring[i]; }
    for (auto& x : ring) x -= mean / n;
    Sig out(seconds * SR); double y1 = 0, x1 = 0, ay = 0; int p = 0;
    for (auto& s : out) {
        double x = ring[p]; double a = ap * (x - ay) + x1; x1 = x; ay = a;
        y1 = (1 - damp) * a + damp * y1; ring[p] = y1 * keep; if (++p == n) p = 0; s = x;
    }
    fadeEnds(out, .0005, .006); return out;
}

inline Sig click(double seconds, double f, double q, Rng& r) {
    Sig s(seconds * SR); auto b = Biquad::bp(f, q); for (size_t i = 0; i < s.size(); i++) s[i] = b(r.noise()) * exp(-5.0 * i / s.size()); return s;
}
inline void mixIn(Sig& a, const Sig& b, double g) { if (b.size() > a.size()) a.resize(b.size()); for (size_t i = 0; i < b.size(); i++) a[i] += b[i] * g; }

// Three thin strings over a skin drum: a hard slap of the plectrum, a buzz on the bridge, a short ring.
inline Sig shamisen(double midi, double seconds, Rng& r) {
    Sig s = string_(hz(midi), seconds, {.75, .93, .07, .45}, r); level(s, 1);
    double env = 0; for (auto& x : s) { env = std::max(env * .9997, fabs((double)x)); double y = x + .35 * std::max(0.0, x - .25 * env); x = tanh(2.2 * y); }
    filter(s, {Biquad::hp(180), Biquad::peak(900, 1.2, 5), Biquad::peak(2600, 1, 5), Biquad::lp(8500)});
    mixIn(s, click(.05, 420, 1.5, r), 1.3); mixIn(s, click(.012, 3200, .8, r), .9);
    return level(s, 1);
}
// Long silk strings; the player presses behind the bridge and the note leans up.
inline Sig koto(double midi, double seconds, double lean, Rng& r) {
    Sig s = string_(hz(midi), seconds, {4.5, .8, .11, .3}, r);
    s = bend(s, [&](double t) { double u = clamp01((t - .25) / .25) * clamp01((1.1 - t) / .4); return pow(2, lean * u / 12) * (1 + .0022 * sin(PI2 * 5 * t) * clamp01(t - .4)); });
    filter(s, {Biquad::peak(330, 1, 3), Biquad::peak(2200, 1, 2)}); mixIn(s, click(.02, 1800, 1, r), .25); fadeEnds(s, .0005, .2); return level(s, 1);
}
inline Sig lyre(double midi, double seconds, Rng& r) { Sig s = string_(hz(midi), seconds, {2.6, .62, .3, .35}, r); filter(s, {Biquad::peak(260, 1, 5), Biquad::lp(4200)}); fadeEnds(s, .001, .2); return level(s, 1); }
inline Sig harp(double midi, double seconds, Rng& r) { Sig s = string_(hz(midi), seconds, {3.8, .7, .4, .2}, r); fadeEnds(s, .001, .3); return level(s, 1); }
inline Sig twang(double midi, double seconds, Rng& r) {
    Sig s = string_(hz(midi), seconds, {3, .82, .1, .25}, r);
    s = bend(s, [](double t) { return 1 - .004 * (.5 - .5 * cos(PI2 * 4.5 * t)) * clamp01(t * 2); });
    level(s, 1); for (auto& x : s) x = tanh(1.8 * x); filter(s, {Biquad::hp(120), Biquad::peak(2800, 1, 4), Biquad::lp(5500)}); fadeEnds(s, .0005, .1); return level(s, 1);
}

// ---- Bells ----
inline Sig bell(double midi, double seconds, double hard) {
    static const double part[7] = {1, 2.756, 5.404, 8.933, .5, 2.02, 3.98}, amp[7] = {1, .5, .3, .15, .15, .12, .1};
    Sig s(seconds * SR); double f = hz(midi);
    for (int k = 0; k < 7; k++) { if (f * part[k] > 15000) continue; double a = amp[k] * (part[k] > 2 ? hard : 1), d = 6.9 / seconds * (1 + part[k] * .35); for (size_t i = 0; i < s.size(); i++) { double t = i / SR; s[i] += a * sin(PI2 * f * part[k] * t + k) * exp(-d * t); } }
    fadeEnds(s, .001, .05); return level(s, 1);
}
inline Sig churchBell(double midi, double seconds) {
    static const double part[9] = {.5, 1, 1.183, 1.506, 2, 2.514, 2.662, 3.011, 4.166}, amp[9] = {.7, .8, .8, .35, 1, .4, .35, .4, .3};
    Sig s(seconds * SR); double f = hz(midi);
    for (int k = 0; k < 9; k++) for (size_t i = 0; i < s.size(); i++) { double t = i / SR; s[i] += amp[k] * sin(PI2 * f * part[k] * (1 + .0006 * sin(k)) * t + k * 2) * exp(-t * (.5 + part[k] * .75)); }
    fadeEnds(s, .002, .3); return level(s, 1);
}
inline Sig anvil(double f, double seconds, Rng& r) {
    static const double part[6] = {1, 1.47, 2.09, 2.56, 3.39, 4.18}; Sig s(seconds * SR);
    for (int k = 0; k < 6; k++) for (size_t i = 0; i < s.size(); i++) { double t = i / SR; s[i] += sin(PI2 * f * part[k] * t + k * 1.7) / (1 + k * .4) * exp(-t * (5 + k * 3) / seconds); }
    mixIn(s, click(.01, 5000, .7, r), 2); fadeEnds(s, .0003, .05); return level(s, 1);
}

// ---- Held notes ----
// Several detuned saws through a filter that opens with the note: pads, string sections, horns.
struct Ens { int voices = 5; double detune = 8, attack = 1, release = 1.5, cut = 1200, open = 0, vib = .002, breath = 0, q = .7; };
inline Sig ensemble(double midi, double seconds, Ens o, Rng& r) {
    Sig s((seconds + o.release) * SR); std::vector<Saw> v(o.voices); std::vector<double> d(o.voices), vp(o.voices);
    for (int k = 0; k < o.voices; k++) { v[k].p = r.uni(0, 1); d[k] = pow(2, r.uni(-o.detune, o.detune) / 1200); vp[k] = r.uni(0, 6); }
    double f = hz(midi); Svf a, b;
    for (size_t i = 0; i < s.size(); i++) {
        double t = i / SR, e = clamp01(t / o.attack) * clamp01((seconds + o.release - t) / o.release), y = o.breath * r.noise(); e = e * e * (3 - 2 * e);
        for (int k = 0; k < o.voices; k++) y += v[k](f * d[k] * (1 + o.vib * sin(vp[k] + PI2 * (4.8 + .2 * k) * t)));
        double c = std::max(f, o.cut + o.open * e); a.run(y / sqrt(o.voices), c, o.q); b.run(a.low, c * 1.3, .7); s[i] = b.low * e * .5;
    }
    return s;
}
// Horsehair fiddle: a scratchy bow, a small wooden box.
inline Sig fiddle(double midi, double seconds, double attack, Rng& r) {
    double rel = .12; Sig s((seconds + rel) * SR); Saw a, b; double f = hz(midi), g = 0, w = 0;
    for (size_t i = 0; i < s.size(); i++) {
        double t = i / SR; g += .002 * (r.noise() - g); w += .02 * (r.noise() - w);
        double e = clamp01(t / attack) * clamp01((seconds + rel - t) / rel), sc = 1 - .02 * exp(-t * 14), vib = 1 + .006 * sin(PI2 * 5.6 * t) * clamp01(t * 2 - .4);
        s[i] = (a(f * sc * vib * (1 + g * .05)) + .6 * b(f * 1.0035 * vib) + w * 1.6) * e * (1 + 6 * g);
    }
    filter(s, {Biquad::hp(170), Biquad::peak(420, 2, 7), Biquad::peak(950, 2, 5), Biquad::peak(2300, 1.5, 6), Biquad::lp(5200), Biquad::lp(7000)}); return level(s, .8);
}
// Bamboo flute: nearly a pure tone, a lot of air, a scoop into the note and a late, widening vibrato.
inline Sig bamboo(double midi, double seconds, double air, double scoop, double vibrato, Rng& r) {
    double rel = std::min(.18, seconds * .4); Sig s((seconds + rel) * SR); double p = 0, f0 = hz(midi); Svf n1, n2, chiff;
    for (size_t i = 0; i < s.size(); i++) {
        double t = i / SR, late = clamp01((t - .35) / .8), v = sin(PI2 * (4.2 + .6 * late) * t), f = f0 * pow(2, (-scoop * exp(-t * 16) + vibrato * late * v) / 12);
        p += PI2 * f / SR; double e = clamp01(t / .05) * clamp01((seconds + rel - t) / rel) * (1 + .22 * late * v), n = r.noise();
        n1.run(n, f, 14); n2.run(n, f * 2, 9); chiff.run(n, 2600, 1.2);
        s[i] = e * (sin(p) + .34 * sin(2 * p) + .16 * sin(3 * p) + .05 * sin(4 * p)) * .55 + e * air * (n1.band * 3.2 + n2.band * 1.3) + chiff.band * air * 1.6 * exp(-t * 28);
    }
    fadeEnds(s, .004, .01); return level(s, .8);
}
// Pipe organ: ranks at octaves and fifths, all speaking at once.
inline Sig organ(double midi, double seconds, Rng& r) {
    static const double rank[9] = {.5, 1, 1.5, 2, 3, 4, 5, 6, 8}, amp[9] = {.8, 1, .3, .8, .45, .5, .2, .25, .25};
    double rel = .25; Sig s((seconds + rel) * SR); double f = hz(midi);
    for (int k = 0; k < 9; k++) { double p = r.uni(0, 6), d = f * rank[k] * (1 + r.uni(-.0012, .0012)); if (d > 9000) continue; for (size_t i = 0; i < s.size(); i++) { double x = PI2 * d * i / SR + p; s[i] += amp[k] * (sin(x) + .3 * sin(2 * x) + .15 * sin(3 * x)); } }
    for (size_t i = 0; i < s.size(); i++) { double t = i / SR; s[i] *= clamp01(t / .03) * clamp01((seconds + rel - t) / rel); } return level(s, .8);
}

// ---- Drums ----
inline Sig kick(double low, double snap, double seconds, Rng& r) {
    Sig s(seconds * SR); double p = 0;
    for (size_t i = 0; i < s.size(); i++) { double t = i / SR; p += PI2 * (low + 130 * exp(-t * 55) + 40 * exp(-t * 14)) / SR; s[i] = tanh(1.7 * sin(p) * exp(-t * 4.2 / seconds)); }
    mixIn(s, click(.009, 3600, .8, r), 1.5 * snap); mixIn(s, click(.03, 1500, .8, r), .4 * snap); fadeEnds(s, .0004, .03); return level(s, 1);
}
inline Sig snare(double tune, double seconds, Rng& r) {
    Sig s(seconds * SR); auto hp = Biquad::hp(1300), pk = Biquad::peak(4500, .8, 4); double p = 0, q = 0;
    for (size_t i = 0; i < s.size(); i++) {
        double t = i / SR; p += PI2 * tune * (1 + .5 * exp(-t * 60)) / SR; q += PI2 * tune * 1.78 * (1 + .3 * exp(-t * 60)) / SR;
        s[i] = tanh(1.4 * (.95 * sin(p) * exp(-t * 17) + .45 * sin(q) * exp(-t * 24) + pk(hp(r.noise())) * (.5 * exp(-t * 3.4 / seconds) + .7 * exp(-t * 60))));
    }
    fadeEnds(s, .0003, .03); return level(s, 1);
}
inline Sig tom(double f, double seconds, Rng& r) {
    Sig s(seconds * SR); double p = 0; for (size_t i = 0; i < s.size(); i++) { double t = i / SR; p += PI2 * f * (1 + .55 * exp(-t * 26)) / SR; s[i] = (sin(p) + .3 * sin(p * 1.59) * exp(-t * 12)) * exp(-t * 4.5 / seconds); }
    mixIn(s, click(.02, 2400, .8, r), .8); fadeEnds(s, .0003, .03); return level(s, 1);
}
// Great skin drum: `f` 50 for the big one, 95 for the middle, 260 for the small tight one.
inline Sig taiko(double f, double seconds, Rng& r) {
    static const double part[5] = {1, 1.59, 2.14, 2.65, 3.16}, amp[5] = {1, .5, .32, .2, .14}; Sig s(seconds * SR); double p = 0; auto lp = Biquad::lp(f * 12);
    for (size_t i = 0; i < s.size(); i++) { double t = i / SR, y = 0; p += PI2 * f * (1 + .32 * exp(-t * 20)) / SR; for (int k = 0; k < 5; k++) y += amp[k] * sin(p * part[k] + k) * exp(-t * (3.6 + 4 * k) / seconds); s[i] = tanh(1.3 * y) + lp(r.noise()) * .9 * exp(-t * 55); }
    mixIn(s, click(.008, 2800, .7, r), .9); fadeEnds(s, .0004, .05); return level(s, 1);
}
inline Sig metal(double seconds, double low, double tone, Rng& r) { // hats, crashes, rides
    Sig s(seconds * SR); static const double f[6] = {205.3, 304.4, 369.6, 522.7, 540, 800}; double p[6]; for (auto& x : p) x = r.uni(0, 1);
    auto h1 = Biquad::hp(low), h2 = Biquad::hp(low), pk = Biquad::peak(low * 1.5, 1, 3);
    for (size_t i = 0; i < s.size(); i++) { double t = i / SR, y = 0; for (int k = 0; k < 6; k++) { p[k] += f[k] * 2.7 / SR; p[k] -= floor(p[k]); y += p[k] < .5 ? 1 : -1; } y = lerp(r.noise() * 1.6, y / 3, tone); s[i] = pk(h2(h1(y))) * (exp(-t * 5 / seconds) * .75 + .5 * exp(-t * 45)); }
    fadeEnds(s, .0005, .02); return level(s, 1);
}
inline Sig gong(double f, double seconds, Rng& r) {
    Sig s(seconds * SR); for (int k = 0; k < 26; k++) { double d = f * (1 + k * .41 + r.uni(0, .3)), a = 1 / (1 + k * .16), ph = r.uni(0, 6), late = k * .03; for (size_t i = 0; i < s.size(); i++) { double t = i / SR; s[i] += a * sin(PI2 * d * t + ph) * clamp01(t / (.004 + late)) * exp(-t * (2.5 + k * .28) / seconds * 1.6); } }
    fadeEnds(s, .002, .3); return level(s, 1);
}

// ---- Dubstep ----
// Growling bass: a filter opened and shut `rate` times a second, talking between two vowels.
inline Sig growl(double midi, double seconds, double rate, double top, double talk, Rng& r) {
    Sig s(seconds * SR); Saw a, b, c; Svf f1, f2, v1, v2; double f = hz(midi), pm = 0; auto dc = Biquad::hp(90);
    for (size_t i = 0; i < s.size(); i++) {
        double t = i / SR, l = .5 - .5 * cos(PI2 * rate * t); l = pow(l, 1.4); pm += PI2 * f * 1.5 / SR;
        double g = f * 2 * (1 + .012 * sin(pm) * talk), y = a(g * .9965) + b(g * 1.0035) + .8 * c(g * .5); double cut = 140 * pow(top / 140, l);
        f1.run(tanh(1.5 * y), cut, 2.6); f2.run(tanh(1.6 * f1.low), cut * 1.5, 1);
        double x = f2.low; v1.run(x, lerp(320, 820, l), 5); v2.run(x, lerp(2300, 1150, l), 6);
        s[i] = dc(tanh(1.6 * (x + talk * (2.2 * v1.band + 2.6 * v2.band)))) * (.25 + .75 * l);
    }
    level(s, 1); filter(s, {Biquad::peak(1300, .8, 7), Biquad::peak(3000, .9, 9)}); for (auto& x : s) x = tanh(2.2 * x); fadeEnds(s, .003, .012); return level(s, 1);
}
inline Sig sub(double midi, double seconds) { Sig s(seconds * SR); double f = hz(midi); for (size_t i = 0; i < s.size(); i++) s[i] = tanh(1.25 * sin(PI2 * f * i / SR)); fadeEnds(s, .006, .03); return level(s, 1); }
inline Sig riser(double seconds, Rng& r) { Sig s(seconds * SR); Svf f; Saw w; for (size_t i = 0; i < s.size(); i++) { double u = i / (double)s.size(); f.run(r.noise() + .7 * w(110 * pow(8, u)), 300 * pow(30, u), 2); s[i] = f.band * u * u; } fadeEnds(s, .01, .01); return level(s, 1); }
inline Sig boom(double seconds, Rng& r) { Sig s(seconds * SR); double p = 0; Svf f; for (size_t i = 0; i < s.size(); i++) { double t = i / SR; p += PI2 * (31 + 60 * exp(-t * 5)) / SR; f.run(r.noise(), 200 + 5000 * exp(-t * 9), .8); s[i] = sin(p) * exp(-t * 4 / seconds) + f.low * .7 * exp(-t * 9 / seconds); } fadeEnds(s, .001, .2); return level(s, 1); }
inline Sig reversed(Sig s) { std::reverse(s.begin(), s.end()); fadeEnds(s, .01, .004); return s; }

// ---- Guitar amp ----
// Tightens the low end, drives two valve stages at four times the sample rate, then a 4x12 cabinet.
inline void amp(Sig& di, double drive, double presence) {
    filterLoop(di, {Biquad::hp(95), Biquad::peak(800, .7, 7)}); double g = drive * .12 / std::max(1e-6, rms(di)), last = 0, dc = tanh(.18);
    auto a = Biquad::lp(9500, .54, SR * 4), b = Biquad::lp(9500, 1.3, SR * 4), mid = Biquad::hp(60, .7, SR * 4);
    for (int pass = 0; pass < 2; pass++) { Sig out(di.size()); for (size_t i = 0; i < di.size(); i++) { double x = di[i], y = 0; for (int k = 1; k <= 4; k++) { double u = lerp(last, x, k / 4.0) * g; double v = mid(tanh(u * 3 + .18) - dc); y = b(a(tanh(v * 2.6))); } last = x; out[i] = y; } if (pass) di = out; }
    filterLoop(di, {Biquad::hp(75), Biquad::peak(115, 1, 3.5), Biquad::peak(420, .9, -5), Biquad::peak(1600, .8, 2), Biquad::peak(3100, 1.1, presence), Biquad::lp(5600, .9), Biquad::lp(6400, .7)});
}
