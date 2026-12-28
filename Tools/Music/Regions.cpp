// The dungeon below the sewers: one sparse atmosphere and one battle layer per region.
// Calm is 16 bars at 56 BPM and battle 32 bars at 112, so both last 68.57 s and share the same
// chords (two calm bars or four battle bars each): the game fades battle in over calm at any moment.
#include "Song.h"

namespace {
using S = std::string; using P = const std::string&;
const std::vector<double> ROCK = {3, 0, -1, -10};
constexpr double CALM = .092, BATTLE = .165, HALLWAY = 5.5;

Sig wind(int n, uint32_t seed, double base, double depth, double cycles) {
    Rng r(seed); Svf a, b; double len = n / SR;
    return looped(n, 2, [&](int m) { Sig s(m); for (int i = 0; i < m; i++) { double t = i / SR, g = .5 + .3 * sin(PI2 * cycles * t / len) + .2 * sin(PI2 * (cycles * 2 + 1) * t / len + 1); a.run(r.noise(), base + depth * g, 3); b.run(a.band, 180, .7); s[i] = b.high * g; } return s; });
}
void drips(Song& s, Bus& b, double least, double most, double gain) {
    for (double t = 1; t < s.seconds() - 1; t += s.rng.uni(least, most)) { double f = s.rng.uni(800, 1700), p = 0; Sig d(.16 * SR); for (size_t i = 0; i < d.size(); i++) { double u = i / SR; p += PI2 * f * (1 + 1.6 * u) / SR; d[i] = sin(p) * exp(-u * 34) * clamp01(u * 900); } b.add(t, d, gain * s.rng.uni(.5, 1), s.rng.uni(-.9, .9)); }
}
void drone(Song& s, Bus& b, double t, double midi, double seconds, double gain) { Sig x = ensemble(midi, seconds, {3, 5, 3, 3.5, 240, 60, .001}, s.rng); level(x, 1); b.add(t, x, gain); }
void pad(Song& s, Bus& b, double t, const S& notes, double seconds, double gain, Ens e) { std::istringstream in(notes); S w; double pan = -.6; while (in >> w) { for (int side : {-1, 1}) { Sig x = ensemble(midiOf(w), seconds, e, s.rng); b.add(t, x, gain, std::clamp(pan * .5 + side * .5, -1.0, 1.0)); } pan += .5; } }
}

// ---------------------------------------------------------------- 2. Prison: a night watch in old Japan
void prisonCalm(P path) {
    Song s(56, 16, 201); double bar = s.at(1);
    auto& low = s.bus("drone", .136), &sho = s.bus("sho", .111, 0, .5), &k = s.bus("koto", .34, 0, .35, .25), &fl = s.bus("flute", .24, 0, .6, .2), &air = s.bus("air", .5, 0, .2), &dr = s.bus("drums", .3, 0, .5), &fx = s.bus("fx", .4, 0, .6);
    const char* roots[8] = {"D2", "D2", "Bb1", "G2", "D2", "Eb2", "Bb1", "A1"}; const char* reeds[8] = {"A4 D5 E5", "A4 D5 G5", "Bb4 D5 F5", "G4 A4 D5", "A4 D5 E5", "G4 Bb4 Eb5", "Bb4 D5 F5", "A4 E5 G5"};
    for (int i = 0; i < 8; i++) { drone(s, low, i * 2 * bar, midiOf(roots[i]), 2 * bar - 2, 1); pad(s, sho, i * 2 * bar + .5, reeds[i], 2 * bar - 4, .5, {3, 3, 3, 3.5, 2200, 0, .001}); }
    // Koto: a phrase, then a long silence. The number after / leans the note up.
    for (auto& x : s.tune(0, "r:4 D5:4 Eb5:8/1 r:16 r:8 A4:3 G4:3 D4:10 r:32 r:4 F5:4 D5:4 Bb4:4/2 r:16 r:8 G4:8 A4:16/1 r:32 r:2 Eb5:3 D5:3 Bb4:8/1 r:16 r:4 F4:4 Bb4:8 r:16 r:8 A4:4 Bb4:4/1 A4:16")) k.add(x.t, koto(x.midi, 4.5, x.text.empty() ? 0 : std::stod(x.text), s.rng), .8 * s.rng.uni(.7, 1), s.rng.uni(-.4, .1));
    for (auto& x : s.tune(4, "r:4 A4:14 G4:3 Eb4:3 D4:20 r:20 r:64 r:4 D5:12 Eb5:4 D5:4 Bb4:4 A4:22")) fl.add(x.t, bamboo(x.midi, x.dur, .5, 1, .45, s.rng), .8, .35);
    auto big = taiko(48, 2.2, s.rng), wood = click(.06, 1100, 9, s.rng); level(wood, 1);
    for (int b : {0, 5, 8, 13}) { dr.add(s.at(b), big, .8); dr.add(s.at(b, 3), big, .4); }
    double t = s.at(10), gap = .7; while (gap > .05) { fx.add(t, wood, .35 * clamp01(gap * 2), -.6); t += gap; gap *= .82; } // the watchman's clappers
    for (int i = 0; i < 4; i++) for (int q = 0; q < 5; q++) fx.add(s.at(3 + i * 4, 6) + q * s.rng.uni(.09, .16), anvil(s.rng.uni(1900, 2900), .35, s.rng), .12, .8 - i * .5); // chains
    air.add(0, wind(s.n, 11, 260, 500, 5), .25, -.4); air.add(0, wind(s.n, 12, 300, 460, 4), .25, .4); drips(s, fx, 5, 11, .35);
    s.write(path, CALM, .8, HALLWAY, {}, "", 1.6);
}

void prisonBattle(P path) {
    Song s(112, 32, 202); Kit kit(s); s.drive = 6.5;
    // D5 | D5 | Bb5 | G5 | D5 | Eb5 | Bb5 | A5, four bars each.
    const S a = "0m 0m 3 . 0m 0m 1 . 0m 0m 5 . 3 . 1 . | 0m 0m 3 . 0m 0m 7 . 6 . 5 . 3 . 1 .", b = "8 . . 8m 8m 8 . 8m 8 . . . 10 . . . | 8 . . 8m 8m 8 . 8m 7 . . . 5 . 3 .", c = "5 . . 5m 5m 5 . 5m 5 . . . 8 . . . | 5 . . 5m 5m 5 . 5m 3 . . . 1 . . .", d = "1 . . 1m 1m 1 . 1m 1 . . . 5 . . . | 1 . . 1m 1m 1 . 1m 3 . . . 5 . 3 .", e = "7 . . 7m 7m 7 . 7m 7 . . . 10 . . . | 7 . 7m 7m 8 . 7m 7m 10 . 7m 7m 8 . 7 .";
    int bar = 0; for (auto* r : {&a, &a, &b, &c, &a, &d, &b, &e}) { s.repeat(bar, 2, 2, 38, *r); bar += 4; }
    for (int i = 0; i < 8; i++) { bool open = i == 2 || i == 3 || i > 4; kit.beat(i * 4, 4, open ? "X..x..X...xx..X." : "X.xx..X.X.x..xX.", "....X.......X..o", open ? "" : "X.x.X.x.X.x.X.x."); if (open) kit.open(i * 4, 4, "X...X...X...X..."); kit.hit(i * 4); kit.fill(i * 4 + 3, i % 3); }
    auto big = s.takes(2, [](Rng& r) { return taiko(52, 1.2, r); }), mid = s.takes(3, [](Rng& r) { return taiko(98, .6, r); }), small = s.takes(3, [](Rng& r) { return taiko(270, .2, r); });
    auto& t = s.bus("taiko", .4, .2, .22); s.drum(t, 0, 32, "X.....x.X...x.x.|X.....x.X..x.xXx", big, 1, -.1); s.drum(t, 0, 32, "..x.xx....x.x...|..x.xx....xxx.xx", mid, .6, -.55); s.drum(t, 0, 32, "x.xxx.xxx.xxx.xx", small, .28, .55);
    auto& sh = s.bus("shamisen", .54, .15, .1); auto pluckIt = [&](const Note& x) { return shamisen(x.midi, std::max(.35, x.dur * 1.6), s.rng); };
    const S oD = "D4:1 r:1 A4:1 D4:1 Eb5:1 D5:1 r:1 A4:1 Bb4:1 A4:1 r:1 G4:1 A4:1 r:1 D4:1 Eb4:1", oB = "D4:1 r:1 Bb4:1 D4:1 F5:1 D5:1 r:1 Bb4:1 C5:1 Bb4:1 r:1 A4:1 Bb4:1 r:1 F4:1 D4:1", oG = "D4:1 r:1 G4:1 D4:1 D5:1 Bb4:1 r:1 G4:1 A4:1 G4:1 r:1 D4:1 G4:1 r:1 Bb4:1 A4:1", oE = "Eb4:1 r:1 Bb4:1 Eb4:1 Eb5:1 D5:1 r:1 Bb4:1 G4:1 Bb4:1 r:1 G4:1 Bb4:1 r:1 Eb4:1 D4:1", oA = "E4:1 r:1 A4:1 E4:1 E5:1 D5:1 r:1 A4:1 Bb4:1 A4:1 r:1 G4:1 A4:1 r:1 Bb4:1 A4:1";
    int o = 0; for (auto* q : {&oD, &oD, &oB, &oG, &oD, &oE, &oB, &oA}) for (int k = 0; k < 4; k++) s.play(sh, s.tune(o++, *q), .9, -.35, pluckIt);
    auto& fl = s.bus("flute", .506, .1, .3, .2); auto blow = [&](const Note& x) { return bamboo(x.midi, x.dur * .95, .4, .8, .4, s.rng); };
    s.play(fl, s.tune(8, "D5:6 F5:2 Bb5:6 A5:2 | F5:12 D5:4 | G5:6 F5:2 D5:4 Eb5:4 | D5:16 | D5:4 G5:8 A5:4 | Bb5:6 A5:2 G5:8 | A5:3 G5:3 Eb5:2 D5:8 | r:16"), .9, .3, blow);
    s.lead(20, "Bb4:4/b D5:2 Eb5:6 D5:2 Bb4:2 | G4:4 Bb4:2 Eb5:10/b | F5:3 Eb5:3 D5:2 Eb5:2 D5:2 Bb4:4 | G4:12 A4:4 | Bb4:4/b D5:4 F5:8 | A5:3/b G5:3 F5:2 D5:4 F5:4 | G5:2 F5:2 D5:2 C5:2 D5:2 C5:2 Bb4:2 G4:2 | F4:4 G4:4 Bb4:8/b | A4:8/b C5:4 E5:4 | G5:6/b E5:2 D5:2 E5:2 C5:2 D5:2 | A4:2 C5:2 D5:2 E5:2 G5:2 E5:2 D5:2 C5:2 | A4:12/b r:4");
    s.finishBand(0.3, 0.42, 0.21); s.write(path, BATTLE, s.step() * 3, 2.2, ROCK);
}

// ---------------------------------------------------------------- 3. Caves: lost, and the way back has moved
void cavesCalm(P path) {
    Song s(56, 16, 301); double bar = s.at(1), len = s.seconds();
    auto& low = s.bus("drone", .104), &fall = s.bus("falling", .075, 0, .3), &pads = s.bus("pad", .12, 0, .5), &w = s.bus("whisper", 1.3, 0, .18, .35), &air = s.bus("air", .5, 0, .2), &fx = s.bus("fx", .476, 0, .7, .4), &g = s.bus("clean", .36, 0, .45, .7);
    const char* roots[8] = {"E2", "E2", "F2", "E2", "Bb1", "E2", "F2", "B1"}; const char* chords[8] = {"B3 E4 G4", "Bb3 E4 G4", "C4 F4 G#4", "B3 E4 F#4", "Bb3 D4 F4", "B3 E4 G4", "A3 C4 E4", "A3 D#4 F#4"};
    for (int i = 0; i < 8; i++) {
        drone(s, low, i * 2 * bar, midiOf(roots[i]), 2 * bar - 2, 1); std::istringstream in(chords[i]); S name; double pan = -.8;
        while (in >> name) { Sig x = ensemble(midiOf(name), 2 * bar - 2, {5, 12, 4, 4, 700, 300, .003}, s.rng); double sink = s.rng.uni(-.9, -.3), hold = bar; x = bend(x, [&](double t) { return pow(2, sink * clamp01((t - hold) / hold) / 12); }); pads.add(i * 2 * bar, x, .5, pan); pan += .8; } // each chord sags out of tune
    }
    // Endless descent: eight octaves of sines all sliding down, new ones appearing at the top.
    fall.add(0, looped(s.n, 2, [&](int m) { Sig x(m); double ph[8] = {}; for (int i = 0; i < m; i++) { double u = i / SR / len * 2; u -= floor(u); for (int k = 0; k < 8; k++) { double pos = k + 1 - u, f = 27.5 * pow(2, pos); ph[k] += PI2 * f / SR; x[i] += sin(ph[k]) * exp(-pow((pos - 3.6) / 1.25, 2)); } } return x; }), .5);
    // Whispers, close to one ear, then the other. No real words.
    Singer sp; sp.whisper = true; sp.spread = .05; sp.attack = .04; sp.release = .1; sp.glide = .02; const char* lines[7] = {"sa he lisu o hana si", "xs so lo si", "hu le sa he ke le sis", "ko si to le", "si o sa hau", "te lo si su he sa la", "lis lis so"};
    double times[7] = {1.2, 4.1, 5.7, 8.4, 10.1, 12.3, 14.2}, side[7] = {-1, 1, -.7, .8, -1, 1, 0};
    for (int i = 0; i < 7; i++) { std::vector<Syl> p; std::istringstream in(lines[i]); S y; double t = .1; while (in >> y) { double d = s.rng.uni(.2, .42); p.push_back({t, d, 50, y}); t += d + s.rng.uni(0, .1); } for (int v = 0; v < 2; v++) { sp.size = v ? 1.18 : .95; w.add(s.at(times[i]) + v * .09, sing((t + .6) * SR, p, sp, s.rng), v ? .22 : .34, side[i] * (v ? .4 : 1)); } }
    // The same little tune each time, never in quite the same key: were we here before?
    double off[4] = {0, -1, 1, -2}; int from[4] = {1, 5, 9, 13}; for (int i = 0; i < 4; i++) for (auto& x : s.tune(from[i], "r:4 E5:4 G5:4 F#5:4 | B4:12", off[i])) g.add(x.t, twang(x.midi, 4, s.rng), .45, i & 1 ? .5 : -.5);
    // Footsteps: yours, then a set that is not.
    for (int i = 0; i < 3; i++) for (int q = 0; q < 6; q++) { auto st = click(.09, 260, 1, s.rng); level(st, 1); fx.add(s.at(2 + i * 5) + q * .62, st, .3, -.3); if (q > 2) fx.add(s.at(2 + i * 5) + q * .62 + 2.25, st, .16, .8); }
    for (int b : {0, 6, 11}) { fx.add(s.at(b, 8), anvil(1150, .8, s.rng), .16, .7); fx.add(s.at(b, 8) + .55, anvil(1150, .8, s.rng), .1, .7); fx.add(s.at(b, 0), boom(3.5, s.rng), .3); }
    air.add(0, wind(s.n, 21, 160, 420, 3), .4, -.7); air.add(0, wind(s.n, 22, 200, 380, 4), .4, .7); drips(s, fx, 3.5, 9, .3);
    s.write(path, CALM, s.at(0, 3), 7.5, {}, "", 1.6);
}

void cavesBattle(P path) {
    Song s(112, 32, 302); Kit kit(s, 45, 175); s.drive = 8;
    // E5 | E5 b5 | F5 | E5 | Bb5 | E5 | F5 | B5: lurching, with holes to fall into.
    const S a = "0m 0m - 0m 6 . - 0m 0m - 5 . - 0m 1 . | 0m 0m - 0m 6 . - 0m 7 . 6 . 3 . 1 .", b = "1 . . . - 1m 1m - 1 . 0 . 1 . 4 . | 1 . . . - 1m 1m - 7 . 6 . 4 . 1 .", c = "6 . . . - 6m 6m - 6 . 5 . 6 . 10 . | 6 . . . - 6m 6m - 9 . 6 . 5 . 1 .", d = "7 . . . - 7m 7m - 7 . 6 . 7 . 11 . | 7 . 7m 7m 8 . 7m 7m 11 . 7m 7m 6 . 1 .";
    int bar = 0; for (auto* r : {&a, &a, &b, &a, &c, &a, &b, &d}) { s.repeat(bar, 2, 2, 40, *r); bar += 4; }
    for (int i = 0; i < 8; i++) { bool half = i == 2 || i == 4 || i == 6; kit.beat(i * 4, 4, half ? "X....xx.X.x...x." : "XX.X..X.X..X.xX.", half ? "........X......." : "....X.......X.o.", half ? "" : "X.xxX.xxX.xxX.xx", half ? "X...x...X...x..." : ""); kit.hit(i * 4, 0, half); kit.fill(i * 4 + 3, (i + 1) % 3); s.drum(s.bus("toms"), i * 4, 4, "..x...x....x....|..x...x...xx.x..", kit.t3, .6, -.4); }
    auto& ac = s.bus("acoustic", .2, .1, .2, .3); const S arp = "E4:1 B4:1 E5:1 F5:1 B4:1 E5:1 G4:1 B4:1 E4:1 Bb4:1 E5:1 G5:1 Bb4:1 E5:1 F#4:1 B4:1"; double mv[8] = {0, 0, 1, 0, -6, 0, 1, -5};
    for (int i = 0; i < 32; i++) s.play(ac, s.tune(i, arp, mv[i / 4]), .8, i % 2 ? .4 : -.4, [&](const Note& x) { return harp(x.midi, .7, s.rng); });
    auto& pads = s.bus("pad", .112, 0, .3); const char* ch[8] = {"E3 B3 E4 G4", "E3 Bb3 E4 G4", "F3 C4 F4 G#4", "E3 B3 E4 F#4", "Bb2 F3 Bb3 D4", "E3 B3 E4 G4", "F3 C4 E4 A4", "B2 F#3 A3 D#4"}; for (int i = 0; i < 8; i++) pad(s, pads, s.at(i * 4), ch[i], s.at(4) - .3, .5, {6, 14, .15, .5, 1400, 900, .004});
    Singer sp; sp.whisper = true; sp.count = 6; sp.spread = .03; std::vector<Syl> chant; for (int i = 0; i < 32; i++) for (auto& x : s.lyrics(i, i % 2 ? "E3:2/sa E3:2/ke r:2 E3:2/lo r:2 E3:2/si E3:4/hau" : "E3:3/he E3:3/sa r:2 E3:2/to r:6")) chant.push_back(x);
    choir(s.bus("whisper", 2, .1, .2, .2), chant, sp, .35, 31);
    s.lead(12, "B4:6/b D5:2 E5:8/b | F5:2 E5:2 D5:2 B4:2 Bb4:8/b | E5:3 G5:3 F#5:2 E5:4 B4:4 | G4:2 A4:2 Bb4:2 B4:2 D5:2 E5:2 G5:4/b | F5:8/b D5:4 Bb4:4 | D5:2 F5:2 Bb5:8/b A5:4 | F5:3 E5:3 D5:2 C5:2 Bb4:6 | r:4 Bb4:4/b D5:4 F5:4 | E5:12/b r:4");
    s.finishBand(0.32, 0.45, 0.2); s.write(path, BATTLE, s.step() * 3, 2.8, ROCK);
}

// ---------------------------------------------------------------- 4. Sunken City: a drowned hall of northern kings
void cityCalm(P path) {
    Song s(56, 16, 401); double bar = s.at(1);
    auto& low = s.bus("drone", .12), &fd = s.bus("fiddle", .255, 0, .5), &ly = s.bus("lyre", .26, 0, .35, .25), &horn = s.bus("horn", .26, 0, .85), &men = s.bus("men", .4, 0, .6), &dr = s.bus("drums", .32, .05, .4), &air = s.bus("air", .5, 0, .2), &fx = s.bus("fx", .52, 0, .8);
    const char* roots[8] = {"C2", "C2", "Ab1", "Bb1", "C2", "Eb2", "Bb1", "G1"}; const char* hum[8] = {"C3", "G2", "Ab2", "Bb2", "C3", "Bb2", "Bb2", "G2"};
    std::vector<Syl> song; for (int i = 0; i < 8; i++) { drone(s, low, i * 2 * bar, midiOf(roots[i]), 2 * bar - 2, 1); for (double up : {24.0, 31.0}) { Sig f = fiddle(midiOf(roots[i]) + up, 2 * bar - 2.2, 2.5, s.rng); fadeEnds(f, 2.5, 2.2); fd.add(i * 2 * bar, f, .45, up > 25 ? .6 : -.6); } if (i % 2) song.push_back({i * 2 * bar + 1, bar * 1.4, (double)midiOf(hum[i]), "uoo"}); }
    Singer m; m.count = 10; m.size = .93; m.effort = 900; m.attack = 1.6; m.release = 1.4; m.breath = .03; m.vibrato = .1; choir(men, song, m, .5, 41);
    for (auto& x : s.tune(0, "r:8 C4:2 Eb4:2 G4:4 | F4:4 Eb4:12 | r:32 | r:8 Ab4:4 G4:4 | Eb4:16 | r:32 | r:4 G4:4 Bb4:4 C5:4 | G4:16 | r:32 | r:8 D4:4 F4:4 | Bb4:4 G4:12")) ly.add(x.t, lyre(x.midi, 3.5, s.rng), .8, -.35);
    for (auto& [b, t] : std::vector<std::pair<int, S>>{{4, "C3:10 G3:20"}, {12, "Bb2:8 F3:8 Eb3:18"}}) for (auto& x : s.tune(b, t)) { Sig h = ensemble(x.midi, x.dur, {5, 7, .8, 1.6, 300, 700, .002}, s.rng); level(h, .8); horn.add(x.t, h, .8, .5); }
    auto skin = s.takes(2, [](Rng& r) { return taiko(58, 1.1, r); }); for (int b = 0; b < 16; b++) if (b % 4 != 3) { dr.add(s.at(b), skin[0], .5); dr.add(s.at(b, 1.5), skin[1], .28); }
    for (int b : {2, 7, 10, 15}) for (int q = 0; q < 3; q++) fx.add(s.at(b, 8) + q * .8, anvil(840, 1.1, s.rng), .2 - q * .05, .75); // a smithy, still working
    air.add(0, wind(s.n, 31, 220, 380, 4), .25, -.5); air.add(0, wind(s.n, 32, 180, 420, 5), .25, .5); drips(s, fx, 3, 7, .5);
    s.write(path, CALM, .8, 6.5, {}, "", 1.6);
}

void cityBattle(P path) {
    Song s(112, 32, 402); Kit kit(s, 46, 170); s.drive = 6.5;
    // C5 | C5 | Ab5 | Bb5 | C5 | Eb5 | Bb5 | G5: a gallop.
    const S a = "0 . 0m 0m 0 . 0m 0m 3 . 0m 0m 5 . 3 . | 0 . 0m 0m 0 . 0m 0m 7 . 5 . 3 . -2 .";
    auto gallop = [](int r) { auto w = [&](const char* m, int up = 0) { return std::to_string(r + up) + m; }; return w("") + " . " + w("m") + " " + w("m") + " " + w("") + " . " + w("m") + " " + w("m") + " " + w("") + " . " + w("m") + " " + w("m") + " " + w("", 2) + " . " + w("") + " . "; };
    int bar = 0; for (int r : {0, 0, 8, 10, 0, 3, 10, 7}) { if (!r) s.repeat(bar, 2, 2, 36, a); else for (int k = 0; k < 4; k++) s.riff(bar + k, 36, gallop(r)); bar += 4; }
    for (int i = 0; i < 8; i++) { bool big = i == 2 || i == 3 || i > 5; kit.beat(i * 4, 4, "X.xxX.xxX.xxX.x.", "....X.......X...", big ? "" : "x...x...x...x...", big ? "X...X...X...X..." : ""); kit.hit(i * 4); kit.fill(i * 4 + 3, i % 3); }
    auto war = s.takes(3, [](Rng& r) { return taiko(60, 1, r); }), frame = s.takes(3, [](Rng& r) { return taiko(130, .35, r); }); auto& w = s.bus("war", .5, .2, .25); s.drum(w, 0, 32, "X.....x.X.....x.|X.....x.X.x.x.X.", war, 1, .1); s.drum(w, 0, 32, "x.xxx.xxx.xxx.xx", frame, .4, -.5);
    auto& fd = s.bus("fiddle", .391, .12, .25); auto bow = [&](const Note& x) { return fiddle(x.midi, x.dur * .93, .02, s.rng); };
    S jig = "C5:2 G4:1 C5:1 D5:2 Eb5:2 D5:2 C5:2 Bb4:2 G4:2 | C5:2 G4:1 C5:1 D5:2 Eb5:2 F5:2 Eb5:2 D5:2 Bb4:2"; for (int b : {0, 2, 4, 6, 16, 18}) for (double up : {0.0, .06}) s.play(fd, s.tune(b, jig, up), .7, up ? -.5 : .2, bow, .008);
    s.play(fd, s.tune(8, "Eb5:6 D5:2 C5:8 | Eb5:4 F5:4 G5:8 | Ab5:6 G5:2 Eb5:8 | C5:16 | D5:6 Eb5:2 F5:8 | D5:4 F5:4 Bb5:8 | G5:6 F5:2 D5:8 | F5:4 D5:4 Bb4:8"), .9, .1, bow);
    auto& horn = s.bus("horn", .34, .1, .4); for (auto& x : s.tune(20, "Eb3:12 Bb3:4 | G3:16 | Bb3:12 Eb4:4 | Bb3:16 | F3:12 Bb3:4 | D4:16 | Bb3:8 F3:8 | D3:16 | G3:16 | D4:8 B3:8 | G3:16 | D3:12 r:4")) { Sig h = ensemble(x.midi, x.dur * .9, {6, 9, .09, .3, 350, 1500, .002}, s.rng); level(h, .8); horn.add(x.t, h, .8, -.3); }
    Singer m; m.count = 12; m.size = .92; m.effort = 3200; m.attack = .015; m.release = .14; m.fall = 3; m.rough = .35; m.vibrato = 0; std::vector<Syl> shout; for (int b : {3, 7, 11, 15, 19, 23, 27, 31}) for (auto& x : s.lyrics(b, "r:8 C3:3/ho r:1 G3:4/hei")) shout.push_back(x); choir(s.bus("men", 1.1, .2, .25), shout, m, .6, 42);
    s.lead(24, "D5:4/b F5:4 Bb5:8/b | A5:2 Bb5:2 F5:4 D5:8 | F5:3 D5:3 C5:2 Bb4:2 C5:2 D5:4/b | F5:12/b r:4 | G5:6/b F5:2 D5:4 B4:4 | D5:2 Eb5:2 D5:2 B4:2 G4:8 | B4:2 D5:2 G5:4/b F5:2 D5:2 Eb5:2 D5:2 | G5:14/b r:2");
    s.finishBand(0.3, 0.42, 0.2); s.write(path, BATTLE, s.step() * 3, 2.4, ROCK);
}

// ---------------------------------------------------------------- 5. Ember Halls: hell, singing sweetly
void hallsCalm(P path) {
    Song s(56, 16, 501); double bar = s.at(1);
    auto& low = s.bus("drone", .128), &pads = s.bus("pad", .1, 0, .45), &sir = s.bus("siren", .323, 0, .9, .25), &bells = s.bus("bells", .15, 0, .6, .4), &hp = s.bus("harp", .196, 0, .4, .4), &fx = s.bus("fx", .32, 0, .4), &w = s.bus("whisper", 1.2, 0, .3, .3), &g = s.bus("clean", .33, 0, .45, .6);
    // Dark chords that keep opening into warm ones: the place wants you to like it.
    const char* roots[8] = {"F#1", "D2", "G1", "F#1", "D2", "B1", "G1", "C#2"}; const char* ch[8] = {"C#4 F#4 A4", "A3 D4 F#4 C#5", "B3 D4 G4 C#5", "C#4 F#4 A#4", "A3 D4 F#4 G#4", "B3 D4 F#4 C#5", "B3 D4 G4 F#4", "G#3 C#4 F4 B4"};
    for (int i = 0; i < 8; i++) { drone(s, low, i * 2 * bar, midiOf(roots[i]) + (i % 4 == 0 || i == 3 || i == 6 || i == 2 ? 12 : 0), 2 * bar - 2, 1); pad(s, pads, i * 2 * bar, ch[i], 2 * bar - 3, .4, {5, 11, 3, 3.5, 900, 700, .003}); }
    Singer v; v.count = 3; v.size = 1.19; v.effort = 1300; v.attack = .5; v.release = .9; v.breath = .14; v.vibrato = .28; v.glide = .16; v.scoop = 1; v.width = .5; v.spread = .05;
    std::vector<Syl> part = s.lyrics(2, "r:4 F#4:8/oa A4:4/~ C#5:12/~ B4:4/~ A4:12/~ r:20"); for (auto& x : s.lyrics(8, "r:4 A4:6/ua B4:2/~ C#5:8/~ F#5:14/~ E5:2/~ C#5:12/~ r:16 | r:4 D5:8/oa C#5:4/~ B4:8/~ G4:14/~ r:2")) part.push_back(x); choir(sir, part, v, .5, 51);
    for (auto& x : s.tune(0, "r:8 C#6:2 A5:2 F#5:4 | r:16 | r:4 F#6:2 E6:2 C#6:2 A5:6 | r:48 | r:4 A#5:2 C#6:2 F#6:8 | r:48 | r:8 C#6:2 D6:2 F#6:4 | r:48 | r:8 G5:2 B5:2 F#6:4 | r:32 | r:8 B5:2 G#5:2 F5:4")) bells.add(x.t, bell(x.midi, 3, .5), .6, s.rng.uni(-.6, .6));
    for (auto& x : s.tune(0, "r:16 | F#3:2 C#4:2 F#4:2 A4:10 | r:16 | D3:2 A3:2 D4:2 F#4:10 | r:48 | F#3:2 C#4:2 F#4:2 A#4:10 | r:16 | D3:2 A3:2 F#4:2 G#4:10 | r:16 | B2:2 F#3:2 D4:2 C#5:10 | r:48 | C#3:2 G#3:2 F4:2 B4:10")) hp.add(x.t, harp(x.midi, 4.5, s.rng), .6, -.3);
    for (auto& x : s.tune(6, "r:4 F#4:4 E4:4 C#4:4 | r:112 | B4:6 A4:2 G4:8")) g.add(x.t, twang(x.midi, 4, s.rng), .5, .4);
    for (int i = 0; i < 8; i++) if (i % 2) { Sig b = reversed(bell(midiOf("F#4") + (i % 4 == 1 ? 1 : 0), 3, .8)); bells.add(i * 2 * bar + 2 * bar - 3, b, .5, 0); }
    // Embers, heartbeat, and a voice that asks you to stay.
    Rng r(9); fx.add(0, looped(s.n, 1, [&](int m) { Sig x(m); Svf f; double sp = 0; for (int i = 0; i < m; i++) { if (r.uni(0, 1) < 9 / SR) sp = r.uni(.2, 1); f.run(r.noise() * sp, 2600, 1); sp *= .994; x[i] = f.band; } return x; }), .35, .2);
    fx.add(0, wind(s.n, 41, 70, 160, 4), 1.1); auto beat = taiko(42, .7, s.rng); for (int b = 0; b < 16; b++) { fx.add(s.at(b), beat, .3); fx.add(s.at(b, 1.3), beat, .2); }
    Singer sp; sp.whisper = true; sp.size = 1.15; sp.attack = .06; sp.release = .25; for (auto& [b, side] : std::vector<std::pair<double, double>>{{3.4, .9}, {7.2, -.9}, {11.5, .9}, {15.1, -.9}}) for (int k = 0; k < 2; k++) w.add(s.at(b) + k * .12, sing(3 * SR, {{.1, .75, 50, "stei"}, {1.15, .8, 50, k ? "hau" : "stei"}}, sp, s.rng), k ? .14 : .26, side * (k ? .3 : 1));
    s.write(path, CALM, s.at(0, 3), 8, {}, "", 1.6);
}

void hallsBattle(P path) {
    Song s(112, 32, 502); Kit kit(s, 48, 190); s.drive = 8; s.presence = 5;
    // F#5 | D5 | G5 | F#5 | D5 | B5 | G5 | C#5, Phrygian and fast.
    const S a = "0m 0m 0m 1 . 0m 0m 4 . 0m 0m 5 . 4 . 1 | 0m 0m 0m 1 . 0m 0m 7 . 6 . 4 . 1 . 0m";
    auto run = [](int r) { S o; for (int m : {0, 0, 7, 0}) for (int k = 0; k < 4; k++) o += (k == 0 ? std::to_string(r + (m ? 1 : 0)) : std::to_string(r) + "m") + " "; return o; };
    int bar = 0; int up[8] = {0, 8, 1, 0, 8, 5, 1, 7}; for (int i = 0; i < 8; i++, bar += 4) { if (!up[i]) s.repeat(bar, 2, 2, 30, a); else for (int k = 0; k < 4; k++) s.riff(bar + k, 30, k % 2 ? std::to_string(up[i]) + "t . . . . . . . " + std::to_string(up[i] + 2) + "t . . . " + std::to_string(up[i] + 3) + "t . . ." : run(up[i])); }
    for (int i = 0; i < 8; i++) { bool fast = i % 2 || i == 6; kit.beat(i * 4, 4, fast ? "XxXxXxXxXxXxXxXx" : "XXX.X.X.XX..X.X.", "....X.......X...", fast ? "" : "X.x.X.x.X.x.X.x.", fast ? "X...x...X...x..." : ""); kit.hit(i * 4, 0, fast); kit.fill(i * 4 + 3, (i + 2) % 3); }
    auto& hp = s.bus("harp", .266, .1, .2, .2); const char* cell[8] = {"F#4 G4 A#4 C#5", "F#4 A4 D5 C#5", "G4 B4 D5 F#5", "F#4 G4 A#4 C#5", "F#4 A4 D5 E5", "F#4 B4 D5 C#5", "G4 B4 D5 F#5", "G#4 B4 C#5 F5"};
    for (int i = 0; i < 32; i++) { std::istringstream in(cell[i / 4]); S n[4]; for (auto& x : n) in >> x; int order[16] = {0, 1, 2, 3, 2, 1, 2, 3, 0, 1, 2, 3, 3, 2, 1, 2}; for (int k = 0; k < 16; k++) hp.add(s.at(i, k), harp(midiOf(n[order[k]]), .5, s.rng), .7 * (k % 4 ? .75 : 1), k % 2 ? .45 : -.45); }
    Singer c; c.count = 14; c.effort = 2600; c.attack = .03; c.release = .2; c.vibrato = .2; c.spread = .025; const char* st[8] = {"F#3 C#4 F#4 A#4", "D3 A3 D4 F#4", "G3 B3 D4 G4", "F#3 C#4 F#4 A#4", "D3 A3 D4 F#4", "B2 F#3 B3 D4", "G3 B3 D4 G4", "C#3 G#3 C#4 F4"};
    std::vector<Syl> v[4]; for (int i = 0; i < 8; i++) { std::istringstream in(st[i]); S n; for (int k = 0; k < 4; k++) { in >> n; for (int b : {0, 2}) for (auto& x : s.lyrics(i * 4 + b, b ? n + ":3/do r:3 " + n + ":2/mi " + n + ":6/na" : n + ":14/a")) v[k].push_back(x); } }
    for (int k = 0; k < 4; k++) { Singer q = c; q.count = 5; q.size = k > 1 ? 1.15 : .95; choir(s.bus("choir", .52, .1, .4), v[k], q, .5, 52 + k); }
    s.lead(16, "A5:6/b F#5:2 D5:4 E5:4 | F#5:3 E5:3 D5:2 C#5:2 D5:2 A4:4 | D5:2 E5:2 F#5:2 A5:2 G#5:8/b | A5:12/b r:4 | F#5:4/b D5:4 B4:8 | C#5:2 D5:2 F#5:2 B5:10/b | A5:2 F#5:2 D5:2 C#5:2 B4:2 C#5:2 D5:4 | F#5:12/b r:4 | G5:6/b F#5:2 D5:4 B4:4 | G5:2 A5:2 B5:4/b A5:2 G5:2 F#5:2 D5:2 | G5:2 F#5:2 G5:2 A5:2 B5:8/b | D5:8 G5:8/b | F5:6/b G#5:2 B5:8/b | C#6:4 B5:2 G#5:2 F5:4 D5:4 | C#5:2 D5:2 F5:2 G#5:2 B5:2 G#5:2 F5:2 D5:2 | C#5:12/b r:4");
    s.finishBand(0.3, 0.42, 0.19); s.write(path, BATTLE, s.step() * 3, 2.8, ROCK);
}
