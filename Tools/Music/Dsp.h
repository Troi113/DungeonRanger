// Building blocks shared by every instrument: random numbers, filters, reverb, looping buses.
// Everything is written into buffers that wrap around, and every effect runs over the loop twice
// and keeps the second pass, so each song joins its own start without a seam.
#pragma once
#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <functional>
#include <map>
#include <sstream>
#include <string>
#include <vector>
#include <cstring>
#include <cstdlib>

constexpr double SR = 44100, PI2 = 6.283185307179586;
using Sig = std::vector<float>;

struct Rng {
    uint32_t s;
    explicit Rng(uint32_t seed = 1) : s(seed * 2654435761u + 12345u) { next(); next(); }
    uint32_t next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s ? s : (s = 77); }
    double uni(double a, double b) { return a + (b - a) * (next() / 4294967296.0); }
    double noise() { return uni(-1, 1); }
};

inline double hz(double midi) { return 440 * std::pow(2, (midi - 69) / 12); }
inline double db(double d) { return std::pow(10, d / 20); }
inline double clamp01(double x) { return x < 0 ? 0 : x > 1 ? 1 : x; }
inline double lerp(double a, double b, double t) { return a + (b - a) * t; }

struct Biquad {
    double b0 = 1, b1 = 0, b2 = 0, a1 = 0, a2 = 0, z1 = 0, z2 = 0;
    static Biquad make(double B0, double B1, double B2, double A0, double A1, double A2) {
        Biquad q; q.b0 = B0 / A0; q.b1 = B1 / A0; q.b2 = B2 / A0; q.a1 = A1 / A0; q.a2 = A2 / A0; return q;
    }
    static Biquad lp(double f, double Q = .707, double sr = SR) { double w = PI2 * f / sr, c = cos(w), a = sin(w) / (2 * Q); return make((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + a, -2 * c, 1 - a); }
    static Biquad hp(double f, double Q = .707, double sr = SR) { double w = PI2 * f / sr, c = cos(w), a = sin(w) / (2 * Q); return make((1 + c) / 2, -1 - c, (1 + c) / 2, 1 + a, -2 * c, 1 - a); }
    static Biquad bp(double f, double Q) { double w = PI2 * f / SR, c = cos(w), a = sin(w) / (2 * Q); return make(a, 0, -a, 1 + a, -2 * c, 1 - a); }
    static Biquad peak(double f, double Q, double gainDb) { double A = pow(10, gainDb / 40), w = PI2 * f / SR, c = cos(w), a = sin(w) / (2 * Q); return make(1 + a * A, -2 * c, 1 - a * A, 1 + a / A, -2 * c, 1 - a / A); }
    static Biquad shelf(double f, double gainDb, bool high) {
        double A = pow(10, gainDb / 40), w = PI2 * f / SR, c = cos(w) * (high ? -1 : 1), s = sin(w), k = sqrt(A) * s * 1.4142;
        double sg = high ? -1 : 1;
        return make(A * ((A + 1) - (A - 1) * c + k), sg * 2 * A * ((A - 1) - (A + 1) * c), A * ((A + 1) - (A - 1) * c - k),
                    (A + 1) + (A - 1) * c + k, sg * -2 * ((A - 1) + (A + 1) * c), (A + 1) + (A - 1) * c - k);
    }
    double operator()(double x) { double y = b0 * x + z1; z1 = b1 * x - a1 * y + z2; z2 = b2 * x - a2 * y; return y; }
};

// State-variable filter: safe to sweep while it runs.
struct Svf {
    double i1 = 0, i2 = 0, low = 0, band = 0, high = 0;
    void run(double x, double f, double Q) {
        double g = tan(M_PI * std::min(f, SR * .45) / SR), k = 1 / Q, a = 1 / (1 + g * (g + k));
        double v3 = x - i2, v1 = a * i1 + g * a * v3, v2 = i2 + g * v1;
        i1 = 2 * v1 - i1; i2 = 2 * v2 - i2; low = v2; band = v1 * k; high = x - k * v1 - v2;
    }
};

// Band-limited saw.
struct Saw {
    double p = 0;
    double operator()(double f) {
        double d = f / SR; p += d; if (p >= 1) p -= 1;
        double y = 2 * p - 1;
        if (p < d) { double t = p / d; y -= t + t - t * t - 1; }
        else if (p > 1 - d) { double t = (p - 1) / d; y -= t * t + t + t + 1; }
        return y;
    }
};

inline void fadeEnds(Sig& s, double in, double out) {
    int a = in * SR, b = out * SR, n = s.size();
    for (int i = 0; i < a && i < n; i++) s[i] *= (float)i / a;
    for (int i = 0; i < b && i < n; i++) s[n - 1 - i] *= (float)i / b;
}
inline void filter(Sig& s, std::vector<Biquad> f) { for (auto& x : s) { double v = x; for (auto& q : f) v = q(v); x = v; } }
inline void filterLoop(Sig& s, std::vector<Biquad> f) { for (float x : s) { double v = x; for (auto& q : f) v = q(v); } for (auto& x : s) { double v = x; for (auto& q : f) v = q(v); x = v; } }
inline double rms(const Sig& s) { double t = 0; for (float x : s) t += x * x; return sqrt(t / std::max<size_t>(1, s.size())); }
inline double peakOf(const Sig& s) { double t = 0; for (float x : s) t = std::max(t, (double)fabs(x)); return t; }
inline Sig& level(Sig& s, double peak) { double p = peakOf(s); if (p > 0) for (auto& x : s) x *= peak / p; return s; }

// Replays a sound with a changing pitch: ratio(seconds) 1 = as it is.
template <class F> Sig bend(const Sig& s, F ratio) {
    Sig o; o.reserve(s.size()); double p = 0;
    while (p + 1 < s.size()) { int i = p; double f = p - i; o.push_back(s[i] * (1 - f) + s[i + 1] * f); p += ratio(o.size() / SR); }
    return o;
}

// A texture of `n` samples whose end melts into its start.
template <class F> Sig looped(int n, double blend, F render) {
    int b = blend * SR; Sig x = render(n + b);
    for (int i = 0; i < b; i++) { double t = (double)i / b; x[i] = x[i] * sqrt(t) + x[n + i] * sqrt(1 - t); }
    x.resize(n); return x;
}

struct Bus {
    Sig l, r; double gain = 1, room = 0, hall = 0, echo = 0;
    void add(double at, const Sig& s, double g, double pan = 0) {
        double a = (pan + 1) * M_PI / 4, gl = g * cos(a), gr = g * sin(a);
        long n = l.size(), p = ((long)llround(at * SR) % n + n) % n;
        for (float x : s) { l[p] += x * gl; r[p] += x * gr; if (++p == n) p = 0; }
    }
};

// Eight feedback delays mixed by a Householder matrix, darker as it dies away.
inline void reverb(Bus& b, double seconds, double size, double damp, double pre) {
    static const int base[8] = {1433, 1601, 1867, 2053, 2251, 2399, 2617, 2797};
    std::vector<Sig> line(8); double g[8], lp[8] = {}; int at[8] = {}; Biquad hpL = Biquad::hp(160), hpR = Biquad::hp(160);
    for (int k = 0; k < 8; k++) { line[k].assign(base[k] * size, 0); g[k] = pow(10, -3.0 * line[k].size() / SR / seconds); }
    int n = b.l.size(), d = pre * SR; Sig ol(n), orr(n);
    for (int pass = 0; pass < 2; pass++) for (int i = 0; i < n; i++) {
        int j = (i - d + n) % n; double xl = hpL(b.l[j]), xr = hpR(b.r[j]), y[8], sum = 0;
        for (int k = 0; k < 8; k++) { double v = line[k][at[k]]; lp[k] += (1 - damp) * (v - lp[k]); y[k] = lp[k]; sum += y[k]; }
        for (int k = 0; k < 8; k++) { line[k][at[k]] = ((k & 1 ? xr : xl) + y[k] - sum * .25) * g[k]; if (++at[k] == (int)line[k].size()) at[k] = 0; }
        ol[i] = (y[0] - y[2] + y[4] - y[6]) * .5; orr[i] = (y[1] - y[3] + y[5] - y[7]) * .5;
    }
    b.l = ol; b.r = orr;
}

// Echo that bounces from side to side.
inline void pingPong(Bus& b, double seconds, double feedback) {
    int n = b.l.size(), d = seconds * SR; Sig dl(d), dr(d), ol(n), orr(n); double fl = 0, fr = 0; int p = 0;
    for (int pass = 0; pass < 2; pass++) for (int i = 0; i < n; i++) {
        double yl = dl[p], yr = dr[p]; fl += .35 * (yl - fl); fr += .35 * (yr - fr);
        dl[p] = (b.l[i] + b.r[i]) * .5 + fr * feedback; dr[p] = fl; if (++p == d) p = 0;
        ol[i] = yl; orr[i] = yr;
    }
    b.l = ol; b.r = orr;
}
