// The desk: a looping song made of buses, small text notations for riffs, tunes and drum patterns,
// a rock band that reads them, and the final mix.
//   drums   "X..x..o."          one character per step: X loud, x normal, o soft, . nothing
//   riffs   "0m 0m 3 . 5s -"    one word per sixteenth: semitones over the root; m palm muted,
//                               s single string, t picked twice as fast, . ring on, - silence
//   tunes   "D5:4 r:2 F5:2/ho"  note:sixteenths, optional sung syllable, ~ keeps the vowel going
#pragma once
#include "Instruments.h"
#include "Voice.h"

struct Note { double t, dur, midi; std::string text; };

inline int midiOf(const std::string& s) {
    static const std::map<char, int> n = {{'C', 0}, {'D', 2}, {'E', 4}, {'F', 5}, {'G', 7}, {'A', 9}, {'B', 11}};
    int v = n.at(s[0]), i = 1; if (s[1] == '#') v++, i++; else if (s[1] == 'b') v--, i++; return v + 12 * (std::stoi(s.substr(i)) + 1);
}

struct Song {
    double bpm; int bars; int n; std::map<std::string, Bus> buses; Rng rng;
    Sig diL, diR, diBass, diLead; double drive = 7, presence = 4, leadDrive = 9;
    Song(double bpm, int bars, uint32_t seed) : bpm(bpm), bars(bars), n(llround(bars * 240 / bpm * SR)), rng(seed) {}
    double step() const { return 15 / bpm; }
    double at(double bar, double st = 0) const { return (bar * 16 + st) * step(); }
    double seconds() const { return n / SR; }
    Bus& bus(const std::string& name, double gain = 1, double room = 0, double hall = 0, double echo = 0) {
        auto& b = buses[name]; if (b.l.empty()) { b.l.assign(n, 0); b.r.assign(n, 0); b.gain = gain; b.room = room; b.hall = hall; b.echo = echo; } return b;
    }
    std::vector<Note> tune(double bar, const std::string& text, double up = 0) const {
        std::vector<Note> out; std::istringstream in(text); std::string w; double st = 0;
        while (in >> w) { if (w == "|") continue; auto c = w.find(':'), s = w.find('/'); double len = std::stod(w.substr(c + 1)); if (w[0] != 'r') out.push_back({at(bar, st), len * step(), midiOf(w.substr(0, c)) + up, s == std::string::npos ? "" : w.substr(s + 1)}); st += len; }
        return out;
    }
    std::vector<Syl> lyrics(double bar, const std::string& text, double up = 0) const { std::vector<Syl> v; for (auto& x : tune(bar, text, up)) v.push_back({x.t, x.dur, x.midi, x.text}); return v; }
    // Plays `make(note)` for every note of a tune.
    template <class F> void play(Bus& b, const std::vector<Note>& notes, double gain, double pan, F make, double loose = .004) {
        for (auto& x : notes) b.add(x.t + rng.uni(-loose, loose), make(x), gain * rng.uni(.88, 1), pan);
    }
    void drum(Bus& b, double bar, int count, const std::string& pat, const std::vector<Sig>& hit, double gain, double pan = 0, double perBar = 16) {
        std::string p; for (char c : pat) if (c != ' ' && c != '|') p += c;
        for (int i = 0; i < count * perBar; i++) { char c = p[i % p.size()]; double v = c == 'X' ? 1 : c == 'x' ? .72 : c == 'o' ? .4 : 0; if (v > 0) b.add(at(bar + i / perBar) + rng.uni(-.003, .003), hit[rng.next() % hit.size()], gain * v * rng.uni(.92, 1), pan); }
    }
    template <class F> std::vector<Sig> takes(int k, F make) { std::vector<Sig> v; while (k--) v.push_back(make(rng)); return v; }

    // ---- The band ----
    static void put(Sig& di, double t, const Sig& s, double g) { long n = di.size(), p = ((long)llround(t * SR) % n + n) % n; for (float x : s) { di[p] += x * g; if (++p == n) p = 0; } }
    // Both guitars and the bass play the riff from `bar`; `root` is the guitar's low string.
    void riff(double bar, double root, const std::string& text, bool guitars = true, bool bass = true, double bassUp = -12) {
        if (diL.empty()) { diL.assign(n, 0); diR.assign(n, 0); } if (diBass.empty()) diBass.assign(n, 0);
        std::vector<std::string> w; { std::istringstream in(text); std::string x; while (in >> x) if (x != "|") w.push_back(x); }
        for (size_t i = 0; i < w.size(); i++) {
            if (w[i] == "." || w[i] == "-") continue; size_t j = i + 1; while (j < w.size() && w[j] == ".") j++;
            char mode = isalpha(w[i].back()) ? w[i].back() : 0; double semi = std::stod(w[i]), dur = (j - i) * step(), m = root + semi; int reps = mode == 't' ? (j - i) * 2 : 1; dur /= reps;
            for (int q = 0; q < reps; q++) {
                double t = at(bar, i) + q * dur, accent = i % 4 == 0 && !q ? 1 : .86;
                if (guitars) for (int side = 0; side < 2; side++) {
                    std::vector<double> notes = mode == 's' ? std::vector<double>{m} : mode == 'm' ? std::vector<double>{m, m + 7} : std::vector<double>{m, m + 7, m + 12}; double hum = rng.uni(-.004, .004);
                    for (size_t k = 0; k < notes.size(); k++) { String o = mode == 'm' ? String{.16, .5, .12, .35} : String{4, .82, .13, .3}; double len = mode == 'm' ? std::min(dur, .16) : dur * .985; put(side ? diR : diL, t + hum + k * .0025, string_(hz(notes[k] + rng.uni(-.05, .05)), len, o, rng), accent * (k ? .8 : 1) * (mode == 'm' ? 1.15 : 1)); }
                }
                if (bass) { double b = m + bassUp; while (b < 26) b += 12; if (q % 2 == 0) put(diBass, t, string_(hz(b), std::min(dur * (reps > 1 ? 2 : 1) * .97, 3.0), {mode == 'm' ? .5 : 3, .62, .12, .3}, rng), accent); }
            }
            i = j - 1;
        }
    }
    void repeat(double bar, int times, int len, double root, const std::string& text) { for (int k = 0; k < times; k++) riff(bar + k * len, root, text); }
    // Singing lead guitar: each note leans up into pitch, then shakes.
    void lead(double bar, const std::string& text, double up = 0) {
        if (diLead.empty()) diLead.assign(n, 0);
        for (auto& x : tune(bar, text, up)) {
            bool lean = x.text == "b", slide = x.text == "s"; double dur = x.dur;
            Sig s = string_(hz(x.midi), dur + .3, {9, .85, .16, .2}, rng);
            s = bend(s, [&](double t) { double low = lean ? -2 * (1 - clamp01((t - .03) / .16)) : slide ? -5 * (1 - clamp01(t / .09)) : 0; return pow(2, (low + .32 * sin(PI2 * 5.7 * t) * clamp01((t - .22) * 3)) / 12); });
            if (s.size() > dur * SR) s.resize(dur * SR); fadeEnds(s, .001, .008); put(diLead, x.t, s, 1);
        }
    }
    void finishBand(double guitar = .5, double bass = .5, double solo = .34) {
        if (!diL.empty() && peakOf(diL) > 0) { auto& g = bus("guitar", guitar, .10, .03); amp(diL, drive, presence); amp(diR, drive * .93, presence - 1); g.add(0, diL, 1, -.82); g.add(0, diR, 1, .82); }
        if (!diBass.empty() && peakOf(diBass) > 0) {
            Sig clean = diBass, dirt = diBass; filterLoop(clean, {Biquad::lp(420), Biquad::peak(75, .8, 3)}); level(clean, 1); for (auto& x : clean) x = tanh(2 * x); amp(dirt, 3, 1); filterLoop(dirt, {Biquad::hp(350), Biquad::peak(1100, .9, 5), Biquad::lp(3200)});
            auto& b = bus("bass", bass, .02); b.add(0, clean, .85); b.add(0, dirt, .5);
        }
        if (!diLead.empty() && peakOf(diLead) > 0) { amp(diLead, leadDrive, 2); bus("lead", solo, .1, .22, .3).add(0, diLead, 1, .08); }
    }

    // ---- The mix ----
    // tone: how loud the lows, low mids, highs and air should be next to each other (dB); empty leaves it.
    void write(const std::string& path, double loud, double echoSeconds, double hallSeconds, std::vector<double> tone = {}, const std::string& duck = "", double glue = 3) {
        Sig L(n), R(n); Bus room, hall, echo; for (auto* b : {&room, &hall, &echo}) { b->l.assign(n, 0); b->r.assign(n, 0); }
        Sig env(n, 1);
        if (!duck.empty()) { auto& k = buses[duck]; double e = 0; for (int p = 0; p < 2; p++) for (int i = 0; i < n; i++) { e = std::max(fabs((double)k.l[i]) * k.gain * 1.2, e * .99987); env[i] = 1 - .75 * clamp01(e); } }
        for (auto& [name, b] : buses) { bool ducked = !duck.empty() && name != duck && name != "snare" && name != "hat"; for (int i = 0; i < n; i++) { double g = b.gain * (ducked ? env[i] : 1), l = b.l[i] * g, r = b.r[i] * g; L[i] += l; R[i] += r; room.l[i] += l * b.room; room.r[i] += r * b.room; hall.l[i] += l * b.hall; hall.r[i] += r * b.hall; echo.l[i] += l * b.echo; echo.r[i] += r * b.echo; }
            if (getenv("STEMS")) printf("   %-10s rms %.3f\n", name.c_str(), rms(b.l) * b.gain); }
        pingPong(echo, echoSeconds, .45); for (int i = 0; i < n; i++) { hall.l[i] += echo.l[i] * .3; hall.r[i] += echo.r[i] * .3; }
        reverb(room, .55, .55, .35, .004); reverb(hall, hallSeconds, 1.6, .38, .03);
        for (int i = 0; i < n; i++) { L[i] += room.l[i] + hall.l[i] + echo.l[i]; R[i] += room.r[i] + hall.r[i] + echo.r[i]; }
        for (auto* s : {&L, &R}) filterLoop(*s, {Biquad::hp(28)});
        for (int pass = 0; pass < 4 && !tone.empty(); pass++) {
            Sig mono(n); for (int i = 0; i < n; i++) mono[i] = (L[i] + R[i]) / 2;
            auto band = [&](std::vector<Biquad> f) { Sig x = mono; filter(x, f); return 20 * log10(rms(x) + 1e-9); };
            double b[4] = {band({Biquad::lp(150), Biquad::lp(150)}), band({Biquad::hp(150), Biquad::hp(150), Biquad::lp(800), Biquad::lp(800)}), band({Biquad::hp(800), Biquad::hp(800), Biquad::lp(4000), Biquad::lp(4000)}), band({Biquad::hp(4000), Biquad::hp(4000)})}, mean = 0; for (int k = 0; k < 4; k++) mean += (tone[k] - b[k]) / 4;
            double want[4]; for (int k = 0; k < 4; k++) want[k] = std::clamp((tone[k] - b[k] - mean) * .75, -5.0, 5.0); if (getenv("STEMS")) printf("   tone fix %.1f %.1f %.1f %.1f\n", want[0], want[1], want[2], want[3]);
            for (auto* s : {&L, &R}) filterLoop(*s, {Biquad::shelf(130, want[0], false), Biquad::peak(350, .6, want[1]), Biquad::peak(1800, .6, want[2]), Biquad::shelf(5000, want[3], true)});
        }
        double e = 0, ref = std::max(1e-9, (rms(L) + rms(R)) / 2); // glue compressor
        for (int p = 0; p < 2; p++) for (int i = 0; i < n; i++) { double x = std::max(fabs(L[i]), fabs(R[i])); e += (x > e ? .004 : .0001) * (x - e); if (p) { double over = 20 * log10(std::max(1e-9, e / (ref * 1.2))); double g = over > 0 ? db(-over * (1 - 1 / glue)) : 1; L[i] *= g; R[i] *= g; } }
        double gain = loud / ((rms(L) + rms(R)) / 2); int look = 90;
        for (int round = 0; round < 3; round++) { // limiter, louder until the song is as loud as asked
            Sig l(n), r(n), need(n); for (int i = 0; i < n; i++) need[i] = std::min(1.0, .95 / std::max(1e-9, std::max(fabs(L[i]), fabs(R[i])) * gain));
            Sig low(n); std::vector<int> q(n * 2 + look); int h = 0, t = 0; for (int i = 0; i < n * 2; i++) { while (t > h && need[q[t - 1] % n] >= need[i % n]) t--; q[t++] = i; while (q[h] <= i - look) h++; if (i >= n) low[((i - look + 1) % n + n) % n] = need[q[h] % n]; }
            double g = 1, sm = 1; for (int p = 0; p < 2; p++) for (int i = 0; i < n; i++) { g = std::min((double)low[i], g + (1 - g) * .0003); sm += (sm > g ? .06 : .002) * (g - sm); if (p) { l[i] = std::clamp(L[i] * gain * sm, -.97, .97); r[i] = std::clamp(R[i] * gain * sm, -.97, .97); } }
            double got = (rms(l) + rms(r)) / 2; if (round == 2 || got > loud * .985) { save(path, l, r); return; } gain *= std::min(1.4, loud / got);
        }
    }
    static void save(const std::string& path, const Sig& l, const Sig& r) {
        FILE* f = fopen(path.c_str(), "wb"); if (!f) { perror(path.c_str()); exit(1); } uint32_t n = l.size(), data = n * 4, riff = data + 36, sz = 16, sr = SR, br = sr * 4; uint16_t fmt = 1, ch = 2, al = 4, bits = 16;
        fwrite("RIFF", 1, 4, f); fwrite(&riff, 4, 1, f); fwrite("WAVEfmt ", 1, 8, f); fwrite(&sz, 4, 1, f); fwrite(&fmt, 2, 1, f); fwrite(&ch, 2, 1, f); fwrite(&sr, 4, 1, f); fwrite(&br, 4, 1, f); fwrite(&al, 2, 1, f); fwrite(&bits, 2, 1, f); fwrite("data", 1, 4, f); fwrite(&data, 4, 1, f);
        std::vector<int16_t> o(n * 2); for (uint32_t i = 0; i < n; i++) { o[i * 2] = lround(l[i] * 32767); o[i * 2 + 1] = lround(r[i] * 32767); } fwrite(o.data(), 2, o.size(), f); fclose(f); printf("wrote %s (%.2f s)\n", path.c_str(), n / SR);
    }
};

// A rock kit on its own buses.
struct Kit {
    Song& s; std::vector<Sig> k, sn, hatC, hatO, crash, ride, china, t1, t2, t3;
    Kit(Song& s, double kickHz = 47, double snareHz = 185) : s(s) {
        k = s.takes(3, [&](Rng& r) { return kick(kickHz, 1, .38, r); }); sn = s.takes(4, [&](Rng& r) { return snare(snareHz * r.uni(.98, 1.02), .32, r); });
        hatC = s.takes(4, [](Rng& r) { return metal(.07, 6500, .55, r); }); hatO = s.takes(2, [](Rng& r) { return metal(.42, 6000, .5, r); }); crash = s.takes(3, [](Rng& r) { return metal(2.4, 3600, .3, r); }); ride = s.takes(3, [](Rng& r) { return metal(.8, 4800, .75, r); }); china = s.takes(2, [](Rng& r) { return metal(1.1, 2200, .5, r); });
        t1 = s.takes(2, [](Rng& r) { return tom(165, .4, r); }); t2 = s.takes(2, [](Rng& r) { return tom(115, .5, r); }); t3 = s.takes(2, [](Rng& r) { return tom(78, .65, r); });
        s.bus("kick", .85, .05); s.bus("snare", .62, .42, .08); s.bus("hat", .13, .08); s.bus("cym", .2, .1, .1); s.bus("toms", .6, .3, .08);
    }
    void beat(double bar, int bars, const std::string& kick, const std::string& snare, const std::string& hat, const std::string& ridePat = "") {
        s.drum(s.bus("kick"), bar, bars, kick, k, 1); s.drum(s.bus("snare"), bar, bars, snare, sn, 1, .05); if (!hat.empty()) s.drum(s.bus("hat"), bar, bars, hat, hatC, 1, .35); if (!ridePat.empty()) s.drum(s.bus("cym"), bar, bars, ridePat, ride, .7, -.35);
    }
    void open(double bar, int bars, const std::string& p) { s.drum(s.bus("hat"), bar, bars, p, hatO, 1.1, .35); }
    void hit(double bar, double st = 0, bool chinaToo = false) { s.bus("cym").add(s.at(bar, st), crash[s.rng.next() % 3], 1, -.5); s.bus("cym").add(s.at(bar, st), chinaToo ? china[0] : crash[s.rng.next() % 3], .8, .5); }
    // Last half of a bar: down the toms.
    void fill(double bar, int kind = 0) {
        static const char* a[3][4] = {{"........xxXx....", "............XxXx", "", "..............XX"}, {"........X.xX.xX.", "........", "..........x..x.X", "...........x..x."}, {"........XxXxXxXx", "........X...X...", "........", "............X.X."}};
        auto run = [&](const char* p, std::vector<Sig>& h, const char* b, double pan) { if (*p) { std::string q = p; q.resize(16, '.'); s.drum(s.bus(b), bar, 1, q, h, 1, pan); } };
        run(a[kind][0], kind == 2 ? sn : t1, kind == 2 ? "snare" : "toms", .3); run(a[kind][1], t2, "toms", 0); run(a[kind][2], t3, "toms", -.3); run(a[kind][3], t3, "toms", -.35);
    }
};
