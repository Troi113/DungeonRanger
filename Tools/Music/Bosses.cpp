// Boss songs: one loud, looping piece each. They start at full strength, because a fight does too.
#include "Song.h"

namespace {
using S = std::string; using P = const std::string&;
const std::vector<double> LOUD = {3, 0, -.5, -9.5};
constexpr double BOSS = .195;
void pad(Song& s, Bus& b, double bar, const S& notes, double bars, double gain, Ens e) { std::istringstream in(notes); S w; double pan = -.6; while (in >> w) { for (int side : {-1, 1}) b.add(s.at(bar), ensemble(midiOf(w), s.at(bars) - e.release * .5, e, s.rng), gain, std::clamp(pan * .5 + side * .5, -1.0, 1.0)); pan += .4; } }
}

// ---------------------------------------------------------------- Tengu, masked assassin of the Prison
// 132 BPM, D. The shamisen figure never stops; guitars, great drums, shouts and a wailing voice pile up round it.
// 0-7 riff | 8-15 flute over chords | 16-23 voice, half time | 24-31 shamisen and drums alone, building | 32-39 all of it
void tengu(P path) {
    Song s(132, 40, 601); Kit kit(s, 48, 190); s.drive = 7.5; s.presence = 4.5;
    auto& sh = s.bus("shamisen", .513, .15, .1, .08); auto pluckIt = [&](const Note& x) { return shamisen(x.midi, std::max(.32, x.dur * 1.7), s.rng); };
    // A 3+3+2 figure that keeps coming back to the open string.
    const S home = "D5:1 r:1 D4:1 A4:1 r:1 D4:1 G4:1 A4:1 Bb4:1 A4:1 r:1 G4:1 D4:1 r:1 G4:1 Eb4:1", home2 = "D5:1 r:1 D4:1 A4:1 r:1 D4:1 Eb5:1 D5:1 Bb4:1 A4:1 G4:1 A4:1 r:1 D4:1 Eb4:1 D4:1";
    auto figure = [&](int bar, int bars, double gain) { for (int k = 0; k < bars; k++) s.play(sh, s.tune(bar + k, k % 2 ? home2 : home), gain, -.3, pluckIt, .002); };
    figure(0, 8, 1); figure(8, 8, .7); figure(16, 8, .85); figure(24, 8, 1.35); figure(32, 8, .95);
    for (int b : {4, 6, 24, 25, 26, 27, 28, 29, 30, 31, 36, 38}) s.play(sh, s.tune(b, b % 2 ? home2 : home, 12), .45, .5, pluckIt, .003);
    const S a = "0m 0m 0m 3 . 0m 0m 5 . 0m 0m 6 . 5 . 3 | 0m 0m 0m 3 . 0m 0m 8 . 7 . 5 . 3 . 1"; s.repeat(0, 4, 2, 38, a);
    const S chords[8] = {"8 . 8m 8m 8 . 8m 8 . 8m 8m 8 . 8m 8m 8m", "10 . 10m 10m 10 . 10m 10 . 10m 10m 10 . 10m 10m 10m", "0 . 0m 0m 0 . 0m 0 . 0m 0m 3 . 0m 5 .", "0 . 0m 0m 0 . 0m 0 . 0m 0m 7 . 5 . 3", "8 . 8m 8m 8 . 8m 8 . 8m 8m 8 . 8m 8m 8m", "10 . 10m 10m 10 . 10m 10 . 10m 10m 10 . 10m 10m 10m", "1 . 1m 1m 1 . 1m 1 . 1m 1m 5 . 5m 5m 5m", "7 . 7m 7m 7 . 7m 7 . 8 . 7 . 5 . 3"};
    for (int k = 0; k < 8; k++) { s.riff(8 + k, 38, chords[k]); s.riff(32 + k, 38, chords[k]); }
    const S held[8] = {"0 . . . . . . . . . . . 0m 0m 0m 0m", "3 . . . . . . . 5 . . . . . . .", "8 . . . . . . . . . . . 8m 8m 8m 8m", "7 . . . . . . . 1 . . . . . . .", "0 . . . . . . . . . . . 0m 0m 0m 0m", "5 . . . . . . . 3 . . . . . . .", "8 . . . . . . . 10 . . . . . . .", "7 . . . . . . . 7t . . . 8t . . ."}; for (int k = 0; k < 8; k++) s.riff(16 + k, 38, held[k]);
    s.riff(28, 38, "0 . . . . . . . . . . . . . . . | - - - - - - - - 0m 0m 3 . 0m 0m 1 . | 0 . . . . . . . . . . . . . . . | 0m 0m 0m 0m 1m 1m 1m 1m 3m 3m 3m 3m 5 . 7 .");
    kit.beat(0, 8, "XxX...xXx.X..xX.", "....X.......X..o", "X.x.X.x.X.x.X.x."); kit.beat(8, 8, "X.xxX.xX..xxX.xx", "....X.......X...", "", "X.x.X.x.X.x.X.x."); kit.beat(16, 8, "X.....x...X...x.", "........X.......", "x...x...x...x...", "X...x...X...x..."); kit.beat(28, 3, "X...X...X...X...", "", "x...x...x...x..."); kit.beat(32, 8, "XxXxXxXxXxXxXxXx", "....X.......X...", "", "X...X...X...X..."); s.drum(s.bus("snare"), 31, 1, "o.o.o.o.xxxxXXXX", kit.sn, 1);
    for (int b : {0, 4, 8, 12, 16, 20, 32, 34, 36, 38}) kit.hit(b, 0, b % 8 == 4); for (int b : {7, 11, 15, 23, 35, 39}) kit.fill(b, b % 3);
    auto big = s.takes(2, [](Rng& r) { return taiko(50, 1.3, r); }), mid = s.takes(3, [](Rng& r) { return taiko(96, .6, r); }), small = s.takes(3, [](Rng& r) { return taiko(280, .18, r); }); auto& t = s.bus("taiko", .468, .2, .28);
    s.drum(t, 0, 40, "X..x..X.X..x..x.|X..x..X.X.x.X.xx", big, .8, -.1); s.drum(t, 0, 24, "..xx..x...xx..x.", mid, .5, .5); s.drum(t, 24, 8, "x.xxx.xxX.xxx.xX|x.xxx.xxXxXxXxXx", mid, .8, .5); s.drum(t, 32, 8, "..xx..x...xx..xx", mid, .55, .5); s.drum(t, 24, 8, "xxxxXxxxXxxxXxxx", small, .4, -.6); for (int b : {0, 16, 32}) t.add(s.at(b), gong(92, 5, s.rng), .5, .2);
    auto& fl = s.bus("flute", .48, .1, .3, .22); auto blow = [&](const Note& x) { return bamboo(x.midi, x.dur * .96, .45, 1, .45, s.rng); };
    const S air = "D5:6 Eb5:2 D5:4 Bb4:4 | C5:6 D5:2 G4:8 | A4:4 D5:4 F5:4 G5:4 | A5:12 G5:2 F5:2 | Bb5:6 A5:2 F5:8 | G5:6 F5:2 E5:4 C5:4 | Eb5:6 F5:2 G5:4 Bb5:4 | A5:16"; s.play(fl, s.tune(8, air), .9, .3, blow); s.play(fl, s.tune(32, air), .6, .4, blow); s.play(fl, s.tune(26, "r:8 A5:2 G5:2 Eb5:4 | D5:16 | r:8 D5:2 Eb5:2 G5:4 | A5:16"), .8, .4, blow);
    // The voice: long open vowels that slide and shake. No words.
    Singer w; w.count = 2; w.size = 1.16; w.effort = 3000; w.attack = .06; w.release = .35; w.vibrato = .5; w.glide = .07; w.scoop = 2.5; w.breath = .07; w.width = .25; w.detune = 6;
    std::vector<Syl> part = s.lyrics(16, "r:4 A4:4/oa D5:8/~ | Eb5:2/~ D5:2/~ Bb4:4/~ A4:8/~ | r:4 Bb4:4/ae D5:4/~ F5:4/~ | E5:2/~ F5:1/~ E5:1/~ C#5:12/~ | r:4 D5:4/oa F5:4/~ G5:4/~ | A5:8/~ G5:2/~ F5:2/~ G5:4/~ | F5:6/ae Eb5:2/~ D5:4/~ Bb4:4/~ | A4:14/~ r:2"); for (auto& x : s.lyrics(36, "r:8 D5:2/ea F5:6/~ | G5:4/~ F5:2/~ E5:2/~ C5:8/~ | r:4 Eb5:4/oa G5:4/~ Bb5:4/~ | A5:14/~ r:2")) part.push_back(x); choir(s.bus("voice", .72, .05, .4, .25), part, w, .6, 61);
    Singer m; m.count = 9; m.effort = 4200; m.attack = .012; m.release = .1; m.scoop = 4; m.fall = 5; m.rough = .25; m.vibrato = 0; m.detune = 40; std::vector<Syl> shout; for (int b : {3, 7, 11, 15, 35, 39}) for (auto& x : s.lyrics(b, "r:10 G3:2/yo A3:3/ho r:1")) shout.push_back(x); for (int b = 24; b < 32; b++) for (auto& x : s.lyrics(b, b % 2 ? "r:4 A3:2/sei r:6 A3:3/ha r:1" : "r:12 G3:3/yo r:1")) shout.push_back(x); std::sort(shout.begin(), shout.end(), [](auto& a, auto& b) { return a.t < b.t; }); choir(s.bus("shout", 1.3, .25, .2), shout, m, .6, 62);
    s.lead(4, "D5:3/b F5:3 G5:2 A5:8/b | G5:2 F5:2 D5:2 F5:2 D5:2 C5:2 A4:4 | D5:2 Eb5:2 G5:2 A5:2 Bb5:4/b A5:2 G5:2 | A5:6/b G5:2 Eb5:2 D5:6"); s.lead(20, "D5:8/b F5:8 | G5:8/b F5:4 D5:4 | F5:8 G5:8/b | A5:16/b", -12); s.lead(36, "D5:2 F5:2 Bb5:2 D6:2 C6:4/b Bb5:2 A5:2 | G5:2 C6:2 E6:4/b D6:2 C6:2 G5:4 | G5:2 Bb5:2 Eb6:4/b D6:2 Bb5:2 G5:2 Bb5:2 | A5:4 C#6:4/b E6:4 D6:2 C#6:2");
    s.finishBand(0.31, 0.5, 0.2); s.write(path, BOSS, s.step() * 3, 2.4, LOUD);
}

// ---------------------------------------------------------------- DM-300, a digging machine that learned to hate
// 140 BPM, F, half time. 0-15 first drop | 16-23 dusty break: twang guitar, soft beat | 24-31 build | 32-47 second drop, meaner
void dm300(P path) {
    Song s(140, 48, 701); s.drive = 9; Kit kit(s, 45, 200); double q = s.bpm / 60; auto& gr = s.bus("growl", 1.44, .06), &sb = s.bus("sub", .378), &fx = s.bus("fx", .7, .1, .3);
    struct G { double st, len, midi, perBeat, top, talk; }; // when, how long, which note, wobbles per beat, how bright, how much it talks
    const std::vector<std::vector<G>> A = {{{0, 6, 29, 2, 3200, .5}, {6, 2, 32, 4, 5200, .9}, {10, 6, 29, 3, 3600, .7}}, {{0, 4, 29, 1, 5200, 1}, {4, 4, 35, 4, 3000, .4}, {8, 3, 34, 3, 4200, .9}, {12, 4, 32, 6, 5600, .7}}, {{0, 6, 29, 2, 3200, .5}, {6, 2, 32, 4, 5200, .9}, {10, 6, 30, 1.5, 4600, 1}}, {{0, 3, 36, 4, 5600, .9}, {3, 3, 35, 4, 5200, .9}, {6, 2, 32, 4, 4600, .9}, {8, 8, 29, 1, 6000, 1}}};
    const std::vector<std::vector<G>> B = {{{0, 3, 29, 1.333, 5600, 1}, {3, 3, 29, 1.333, 5600, 1}, {6, 2, 41, 8, 6500, .6}, {8, 8, 29, 6, 4200, .8}}, {{0, 2, 35, 2, 6000, 1}, {2, 2, 34, 2, 6000, 1}, {4, 4, 32, 8, 4200, .5}, {8, 4, 30, 3, 5200, 1}, {12, 4, 29, 12, 6500, .7}}, {{0, 3, 29, 1.333, 5600, 1}, {3, 3, 32, 1.333, 5600, 1}, {6, 2, 41, 8, 6500, .6}, {8, 8, 34, 4, 5200, .9}}, {{0, 4, 36, 6, 6200, .8}, {4, 4, 35, 4, 5600, .8}, {8, 4, 32, 3, 5000, .9}, {12, 4, 29, 2, 6500, 1}}};
    auto drop = [&](int bar, int bars, const std::vector<std::vector<G>>& p) { for (int k = 0; k < bars; k++) for (auto& g : p[k % 4]) { double sec = g.len * s.step() * .96; gr.add(s.at(bar + k, g.st), growl(g.midi, sec, g.perBeat * q, g.top, g.talk, s.rng), .8, 0); Sig side = growl(g.midi + .12, sec, g.perBeat * q, g.top * .9, g.talk, s.rng); gr.add(s.at(bar + k, g.st), side, .3, k % 2 ? .8 : -.8); sb.add(s.at(bar + k, g.st), sub(g.midi > 36 ? g.midi - 12 : g.midi, sec), .8); } };
    drop(0, 16, A); drop(32, 16, B); drop(40, 4, A);
    const S chug = "0 . 0m 0m - - 3 . - - 0m 0m 0 . . . | 0m 0m 0m 0m 6 . . . 5 . 0m 0m 3 . . . | 0 . 0m 0m - - 3 . - - 1 . 1 . . . | 7 . 7m 6 . 6m 3 . 0 . . . . . . ."; for (int b : {0, 4, 8, 12, 32, 36, 40, 44}) s.riff(b, 29, chug, true, false); 
    for (int b : {4, 12, 36, 44}) s.riff(b, 41, "0m 0m - 0m 0m - 0m 0m - 0m 0m - 1 . 0 .", true, false);
    for (int b : {0, 8, 32, 40}) { kit.beat(b, 8, "X.....x...X..x..|X..X......x.X...", "........X.......|........X.....oo", "x.xxx.xxx.xxX.xx"); kit.open(b, 8, "....x.......x..."); kit.hit(b, 0, true); kit.hit(b + 4); kit.fill(b + 7, 2); }
    // The break: a lonely guitar out in the dust, a small broken beat, a machine idling.
    kit.beat(16, 8, "x.....o...x.....", "........o.......", "o.x.o.x.o.xoo.x."); auto& tw = s.bus("twang", .816, .1, .35, .4); s.play(tw, s.tune(16, "F4:6 G#4:2 C5:8 | B4:4 Bb4:4 G#4:8 | F4:6 G#4:2 Eb5:8/ | C5:16 | F4:4 F5:4 Eb5:2 C5:2 B4:4 | Bb4:6 G#4:2 F4:8 | F#4:6 Bb4:2 C#5:8 | C5:16"), .9, -.2, [&](const Note& x) { return twang(x.midi, x.dur + 1.2, s.rng); });
    auto& pads = s.bus("pad", .16, 0, .4); pad(s, pads, 16, "F2 C3 G#3 C4", 4, .5, {6, 14, 1, 2, 700, 500, .003}); pad(s, pads, 20, "F2 C3 F3 G#3", 2, .5, {6, 14, .5, 1, 800, 500, .003}); pad(s, pads, 22, "F#2 C#3 F#3 Bb3", 2, .5, {6, 14, .5, 1, 900, 500, .003});
    for (int k = 0; k < 32; k++) fx.add(s.at(16, k * 4), anvil(k % 4 == 3 ? 520 : 390, .25, s.rng), k % 8 == 7 ? .3 : .14, k % 2 ? .7 : -.7); for (int b = 16; b < 24; b++) sb.add(s.at(b), sub(b >= 22 ? 30 : 29, s.at(0, 10)), .5);
    // The build: snares double and double again, a rising scream, then half a bar of nothing.
    s.riff(24, 29, "0m . . . 0m . . . 0m . . . 0m . . . | 0m . . . 0m . . . 0m . . . 3m . . . | 0m . 0m . 0m . 0m . 0m . 0m . 0m . 0m . | 1m . 1m . 1m . 1m . 1m . 1m . 1m . 1m . | 0m 0m 0m 0m 0m 0m 0m 0m 3m 3m 3m 3m 3m 3m 3m 3m | 5m 5m 5m 5m 5m 5m 5m 5m 6m 6m 6m 6m 6m 6m 6m 6m | 7t . . . . . . . . . . . . . . . | 7t . . . 8t . . . - - - - - - - -", true, true, 0);
    kit.beat(24, 4, "X...X...X...X...", "", "x.x.x.x.x.x.x.x."); s.drum(s.bus("snare"), 24, 8, "o...o...o...o...|o...o...o...o...|o.o.o.o.o.o.o.o.|o.o.o.o.x.x.x.x.|x.x.x.x.x.x.x.x.|xxxxxxxxxxxxxxxx|xxxxxxxxXXXXXXXX|XXXXXXXX........", kit.sn, .7); fx.add(s.at(24), riser(s.at(7, 8), s.rng), .55); fx.add(s.at(12), riser(s.at(4), s.rng), .25); fx.add(s.at(44), riser(s.at(4), s.rng), .3);
    for (int b : {0, 8, 32, 40}) fx.add(s.at(b), boom(2.6, s.rng), .8); fx.add(s.at(16), boom(3.5, s.rng), .7);
    // The machine speaks, chopped.
    Singer v; v.size = .8; v.rough = .8; v.effort = 4500; v.vibrato = 0; v.glide = .01; v.attack = .008; v.release = .04; v.count = 3; v.detune = 25; v.width = .5; std::vector<Syl> talk; for (int b : {3, 11, 31, 35, 43}) for (auto& x : s.lyrics(b, b == 31 ? "r:8 F2:3/de r:1 F2:3/dai" : "r:10 F2:1/do F2:1/do F#2:3/gai r:1")) talk.push_back(x); choir(s.bus("machine", 1.65, .2, .1, .15), talk, v, .8, 71);
    s.lead(36, "F4:2 G#4:2 C5:4/b B4:2 Bb4:2 G#4:4 | F4:4 Eb5:4/b C5:8 | G#4:2 Bb4:2 B4:2 C5:2 F5:8/b | Eb5:4 C5:4 B4:4 G#4:4", 0); s.lead(44, "F5:8/b G#5:8/b | B5:4/b Bb5:4 G#5:4 F5:4 | F#5:6/b F5:2 Eb5:4 C5:4 | F5:12/b r:4", 0);
    s.finishBand(0.21, 0.3, 0.16); s.write(path, BOSS, s.step() * 3, 2, {4.5, 0, -.5, -9.5}, "kick");
}

// ---------------------------------------------------------------- The King of Dwarves
// 92 BPM, C minor. 0-7 the court chants him in | 8-15 the hammer riff | 16-23 his anthem | 24-27 stamping, shields | 28-31 the blow falls
void dwarfKing(P path) {
    Song s(92, 32, 801); Kit kit(s, 42, 160); s.drive = 8; s.presence = 3.5;
    // Invented syllables: no real language.
    Singer m; m.count = 22; m.size = .9; m.effort = 2700; m.attack = .025; m.release = .16; m.vibrato = .1; m.rough = .22; m.spread = .03; m.detune = 18; Singer deep = m; deep.count = 8; deep.size = .82; deep.rough = .5; deep.effort = 2200;
    const S call = "C3:3/ha C3:1/gar C3:4/drom r:2 Eb3:2/ko F3:4/nung | Eb3:3/va Eb3:1/ra D3:4/dor r:2 C3:2/en C3:4/hal | C3:3/ha C3:1/gar G3:4/drom r:2 F3:2/ko Eb3:4/nung | D3:3/go D3:1/ra Bb2:4/stor r:2 C3:6/hau";
    std::vector<Syl> tune, fifth, low; auto chant = [&](int b) { for (auto& x : s.lyrics(b, call)) { tune.push_back(x); fifth.push_back({x.t, x.dur, x.midi + 7, x.text}); low.push_back({x.t, x.dur, x.midi - 12, x.text}); } };
    auto stab = [&](int b, int bars, P p) { for (int k = 0; k < bars; k++) for (auto& x : s.lyrics(b + k, p)) { tune.push_back(x); fifth.push_back({x.t, x.dur, x.midi + 7, x.text}); low.push_back({x.t, x.dur, x.midi - 12, x.text}); } };
    chant(0); chant(4); stab(8, 8, "r:12 C3:2/hu C3:2/ha"); for (auto& x : s.lyrics(16, "C3:16/o | Ab2:16/a | Bb2:16/o | G2:16/a | C3:16/o | Eb3:16/a | Bb2:8/o F3:8/a | G3:16/a")) { tune.push_back(x); fifth.push_back({x.t, x.dur, x.midi + 7, x.text}); low.push_back({x.t, x.dur, x.midi - 12 < 33 ? x.midi : x.midi - 12, x.text}); } chant(24); chant(28);
    auto& men = s.bus("men", 1.24, .12, .4); choir(men, tune, m, .8, 81); Singer f = m; f.count = 10; f.size = .97; choir(men, fifth, f, .38, 82); choir(men, low, deep, .5, 83);
    s.riff(0, 36, "0 . . . . . . . . . . . 3 . 5 . | 3 . . . 2 . . . . . . . 0 . . . | 0 . . . 7 . . . . . . . 3 . . . | 2 . . . -2 . . . . . 0 . . . . .");
    s.repeat(4, 2, 1, 36, "0 . 0m 0m 0 . . . - - 0m 0m 3 . 5 ."); s.riff(6, 36, "0 . 0m 0m 7 . . . - - 5 . 3 . . . | 2 . 2m 2m -2 . . . - - 0 . . . 0m 0m");
    const S hammer = "0 . . 0m 0m . 0m . 3 . . 0m 5 . 3 . | 0 . . 0m 0m . 0m . 6 . 5 . 3 . -2 . | 0 . . 0m 0m . 0m . 3 . . 0m 7 . 8 . | 7 . . . 3 . . . 2 . . . -2 . . ."; s.riff(8, 36, hammer); s.riff(12, 36, hammer);
    const S under[8] = {"0 . . . 0m 0m 0 . . . 0m 0m 0 . 0m 0m", "8 . . . 8m 8m 8 . . . 8m 8m 8 . 7 .", "10 . . . 10m 10m 10 . . . 10m 10m 10 . 10m 10m", "7 . . . 7m 7m 7 . . . 7m 7m 7 . 11 .", "0 . . . 0m 0m 0 . . . 0m 0m 0 . 2 .", "3 . . . 3m 3m 3 . . . 3m 3m 3 . 5 .", "10 . . . 10m 10m 10 . 5 . . . 5m 5m 5 .", "7 . . . 7m 7m 7 . . . 7t . . . 8t ."}; for (int k = 0; k < 8; k++) s.riff(16 + k, 36, under[k]);
    s.riff(27, 36, "- - - - - - - - 0m . 0m . 0m 0m 0m 0m"); s.riff(28, 36, "0 . 0m 0m 0 . 0m 0m 0 . 3 . 5 . . . | 3 . 3m 3m 2 . 2m 2m 2 . 0 . 0 . . . | 0 . 0m 0m 7 . 7m 7m 7 . 5 . 3 . . . | 2 . 2m 2m -2 . -2m -2m 0 . . . 0t . . .");
    kit.beat(0, 4, "X.......X.......", "", ""); kit.beat(4, 4, "X.xx..x.X.....xx", "....X.......X...", "", "X...x...X...x..."); kit.beat(8, 8, "X..xx.x.X..xx.x.", "....X.......X..o", "X.x.X.x.X.x.X.x."); kit.beat(16, 8, "X...xxX...xxX.xx", "....X.......X...", "", "X...X...X...X..."); kit.beat(28, 4, "XxXxXxXxXxXxXxXx", "....X.......X...", "", "X...X...X...X...");
    for (int b : {0, 4, 8, 12, 16, 18, 20, 22, 28, 30}) kit.hit(b, 0, b == 28); for (int b : {3, 7, 11, 15, 19, 23, 31}) kit.fill(b, b % 3);
    auto war = s.takes(3, [](Rng& r) { return taiko(46, 1.5, r); }), foot = s.takes(4, [](Rng& r) { Sig x = taiko(64, .4, r); mixIn(x, click(.12, 500, .5, r), 1.6); return level(x, 1); }), shield = s.takes(4, [](Rng& r) { Sig x = metal(.25, 900, .3, r); mixIn(x, anvil(330, .5, r), .7); mixIn(x, click(.05, 700, 1, r), 1); return level(x, 1); });
    auto& w = s.bus("war", .525, .25, .3); s.drum(w, 0, 32, "X...x...X...x.x.", war, 1); s.drum(w, 0, 4, "X.....xXX.....xX", foot, .6, -.2); s.drum(w, 24, 4, "X...X...X...X.XX", foot, .9, -.2); s.drum(w, 24, 4, "....X.......X...", shield, .5, .35); s.drum(w, 0, 8, "............X...", shield, .35, .35);
    auto& horn = s.bus("horn", .45, .1, .45); const S anthem = "G3:6 C4:2 Eb4:8 | D4:4 C4:4 Ab3:8 | F3:6 Bb3:2 D4:8 | Eb4:4 D4:4 B3:8 | G3:4 C4:4 Eb4:4 G4:4 | Bb4:8 G4:4 Eb4:4 | F4:6 D4:2 C4:4 Bb3:4 | B3:8 D4:4 G4:4"; for (double up : {0.0, -12.0}) for (auto& x : s.tune(16, anthem, up)) { Sig h = ensemble(x.midi, x.dur * .94, {7, 9, .07, .3, 420, 2100, .002}, s.rng); level(h, .8); horn.add(x.t, h, up ? .6 : .85, up ? .35 : -.3); }
    for (int b : {0, 4, 24, 28}) for (auto& x : s.tune(b, "C3:12 r:4 | Eb3:4 D3:8 r:4")) { Sig h = ensemble(x.midi, x.dur, {7, 10, .15, .4, 300, 1300, .002}, s.rng); level(h, .8); horn.add(x.t, h, .7, .3); }
    auto& fd = s.bus("fiddle", .3, .1, .3); for (double up : {0.0, .07}) s.play(fd, s.tune(8, "C5:3 G4:1 C5:2 D5:2 Eb5:3 D5:1 F5:2 Eb5:2 | C5:3 G4:1 C5:2 D5:2 F#5:2 F5:2 Eb5:2 Bb4:2 | C5:3 G4:1 C5:2 D5:2 Eb5:3 D5:1 G5:2 Ab5:2 | G5:8 D5:4 Bb4:4 | C5:3 G4:1 C5:2 D5:2 Eb5:3 D5:1 F5:2 Eb5:2 | C5:3 G4:1 C5:2 D5:2 F#5:2 F5:2 Eb5:2 Bb4:2 | C5:3 G4:1 C5:2 D5:2 Eb5:3 D5:1 G5:2 Ab5:2 | G5:8 B5:8", up), .7, up ? -.5 : .3, [&](const Note& x) { return fiddle(x.midi, x.dur * .93, .02, s.rng); }, .008);
    auto& bl = s.bus("bell", .32, 0, .4); for (int b = 0; b < 32; b += 4) bl.add(s.at(b), churchBell(48, 6), .7, .1);
    s.lead(12, "G4:4/b C5:4 Eb5:8/b | F#5:4/b F5:2 Eb5:2 C5:8 | Eb5:3 F5:3 G5:2 Bb5:8/b | G5:16/b"); s.lead(20, "Eb5:8/b G5:4 C6:4/b | Bb5:4 G5:4 Eb5:4 G5:4 | F5:2 G5:2 Bb5:4/b D6:4 C6:2 Bb5:2 | B5:8/b D6:8/b"); s.lead(28, "C5:2 Eb5:2 G5:4/b F5:2 Eb5:2 F5:4 | Eb5:4 D5:4 C5:8/b | G5:4/b C6:4 Bb5:2 G5:2 Eb5:4 | D5:4 F5:4/b C6:8/b");
    s.finishBand(0.32, 0.46, 0.18); s.write(path, BOSS, s.step() * 3, 3.6, LOUD);
}

// ---------------------------------------------------------------- Yog-Dzewa, ruler of the underworld
// 126 BPM, F# with the flat second and the tritone. 0-7 it wakes | 8-15 the mass | 16-23 it sings to you, half time | 24-31 the fists | 32-39 everything burns
void yog(P path) {
    Song s(126, 40, 901); Kit kit(s, 46, 180); s.drive = 9.5; s.presence = 5;
    const S a = "0m 0m 0m 6 . . 0m 0m 7 . . 0m 6 . 1 . | 0m 0m 0m 6 . . 0m 0m 10 . 9 . 6 . 1 ."; s.repeat(0, 4, 2, 30, a);
    const S mass[8] = {"0t . . . . . . . 0m 0m 0m 0m 1 . 0 .", "8t . . . . . . . 8m 8m 8m 8m 8 . 7 .", "1t . . . . . . . 1m 1m 1m 1m 1 . 4 .", "0t . . . . . . . 0m 0m 0m 0m 4 . 1 .", "0t . . . . . . . 0m 0m 0m 0m 1 . 0 .", "5t . . . . . . . 5m 5m 5m 5m 8 . 5 .", "1t . . . . . . . 6t . . . . . . .", "7t . . . . . . . 7m 7m 7m 7m 11 . 7 ."}; for (int k = 0; k < 8; k++) { s.riff(8 + k, 30, mass[k]); s.riff(32 + k, 30, mass[k]); }
    const S crawl[8] = {"0 . . . . . . . . . . . . . 1 .", "0 . . . . . 6 . . . . . . . . .", "8 . . . . . . . . . . . . . 7 .", "1 . . . . . . . 1 . . . 4 . . .", "0 . . . . . . . . . . . . . 1 .", "5 . . . . . . . 8 . . . . . . .", "1 . . . . . . . 6 . . . . . . .", "7 . . . . . . . 7t . . . 8t . . ."}; for (int k = 0; k < 8; k++) s.riff(16 + k, 30, crawl[k]);
    // The fists take turns: 3+3+3+3+4, then 3+3+2+4+4.
    s.repeat(24, 3, 2, 30, "0 . 0m 6 . 0m 0 . 0m 7 . 0m 6 . 1 . | 0 . 0m 1 . 0m 4 . 0m 0m 0m 0m 7m 7m 6m 6m"); s.riff(30, 30, "0m 0m 0m 0m 1m 1m 1m 1m 4m 4m 4m 4m 6m 6m 6m 6m | 7t . . . . . . . 11t . . . 7 . . .");
    kit.beat(0, 8, "XXX.x.XXX..xX.x.", "....X.......X...", "X.x.X.x.X.x.X.x."); kit.beat(8, 8, "XxXxXxXxXxXxXxXx", "....X.......X...", "", "X...X...X...X..."); kit.beat(16, 8, "X.....x.....x.x.", "........X.......", "", "X...x...X...x..."); kit.beat(24, 6, "X.xX.xX.xX.xX.xx", "....X.......X...", "x.xx.xx.xx.xx.x."); kit.beat(30, 2, "XxXxXxXxXxXxXxXx", "x...x...x.x.xxXX", ""); kit.beat(32, 8, "XxXxXxXxXxXxXxXx", "..X...X...X...X.", "", "X...X...X...X...");
    for (int b : {0, 4, 8, 10, 12, 14, 16, 20, 24, 26, 28, 32, 34, 36, 38}) kit.hit(b, 0, b % 8 == 0); for (int b : {7, 11, 15, 23, 27, 35, 39}) kit.fill(b, b % 3);
    auto war = s.takes(3, [](Rng& r) { return taiko(47, 1.4, r); }); s.drum(s.bus("war", .5, .2, .3), 0, 40, "X.....X...X.....|X.....X...X.x.xx", war, .9);
    auto& og = s.bus("organ", .306, 0, .4); const char* ch[8] = {"F#2 F#3 C#4 F#4 A4", "D3 A3 D4 F#4", "G2 G3 B3 D4 G4", "F#2 F#3 A#3 C#4 F#4", "F#2 F#3 C#4 F#4 A4", "B2 F#3 B3 D4 F#4", "G2 G3 C4 Eb4 G4", "C#3 G#3 C#4 F4 B4"};
    for (int sec : {8, 16, 32}) for (int k = 0; k < 8; k++) { std::istringstream in(ch[k]); S n; double pan = -.5; while (in >> n) { og.add(s.at(sec + k), organ(midiOf(n), s.at(0, 15), s.rng), sec == 16 ? .55 : .7, pan); pan += .25; } }
    for (int b : {0, 2, 4, 6, 24, 26, 28}) s.play(og, s.tune(b, "F#4:3 G4:3 C5:4 A#4:4 G4:2 | F#4:3 G4:3 C#5:4 C5:4 G4:2"), .6, .3, [&](const Note& x) { return organ(x.midi, x.dur * .9, s.rng); });
    // A choir with no words, a throat far below it, and one sweet voice in the middle of the fire.
    Singer c; c.effort = 2900; c.attack = .025; c.release = .18; c.vibrato = .22; c.spread = .03; const char* top[8] = {"A4", "F#4", "B4", "A#4", "C#5", "D5", "Eb5", "F5"}; const char* mid[8] = {"F#4", "D4", "G4", "F#4", "A4", "B4", "C5", "C#5"}; const char* bas[8] = {"F#3", "D3", "G3", "F#3", "F#3", "B2", "G3", "C#3"};
    std::vector<Syl> v[3]; const char** rows[3] = {top, mid, bas}; for (int sec : {8, 32}) for (int k = 0; k < 8; k++) for (int j = 0; j < 3; j++) { S n = rows[j][k]; for (auto& x : s.lyrics(sec + k, k % 2 ? n + ":3/do " + n + ":3/mi " + n + ":2/ra " + n + ":8/te" : n + ":6/ig " + n + ":2/na " + n + ":8/a")) v[j].push_back(x); }
    for (int j = 0; j < 3; j++) { Singer q = c; q.count = j == 2 ? 9 : 7; q.size = j == 0 ? 1.17 : j == 1 ? 1.08 : .92; choir(s.bus("choir", .75, .1, .4), v[j], q, .5, 91 + j); }
    Singer th; th.count = 4; th.size = .78; th.rough = .95; th.effort = 3800; th.vibrato = 0; th.detune = 14; th.attack = .05; th.release = .25; th.breath = .16; std::vector<Syl> growls; for (int b : {0, 2, 4, 6}) for (auto& x : s.lyrics(b, "F#2:14/uoa r:2 | G2:6/or F#2:8/ao")) growls.push_back(x); for (int b : {24, 26, 28}) for (auto& x : s.lyrics(b, "F#2:6/ra r:2 G2:6/zo r:2 | C3:6/yog F#2:10/uo")) growls.push_back(x); choir(s.bus("throat", 1.61, .1, .25), growls, th, .8, 94);
    Singer si; si.count = 3; si.size = 1.19; si.effort = 1700; si.attack = .2; si.release = .6; si.breath = .12; si.vibrato = .35; si.glide = .13; si.scoop = 1.5; si.width = .3; choir(s.bus("siren", 1.01, 0, .6, .25), s.lyrics(16, "r:4 F#4:4/oa A4:4/~ C#5:4/~ | C5:10/~ A4:6/~ | r:2 A4:4/ua B4:2/~ D5:8/~ | B4:8/~ A#4:8/~ | r:4 C#5:4/oa F#5:8/~ | E5:2/~ D5:6/~ B4:8/~ | C5:6/ua Eb5:4/~ G5:6/~ | F5:14/~ r:2"), si, .7, 95);
    auto& bl = s.bus("bell", .352, 0, .4); for (int b = 0; b < 40; b += 4) bl.add(s.at(b), churchBell(b % 8 ? 48 : 54, 5), .7, -.1); auto& hp = s.bus("harp", .16, 0, .3, .3); for (int k = 0; k < 8; k++) { std::istringstream in(ch[k]); S n; std::vector<double> h; while (in >> n) h.push_back(midiOf(n) + 12); for (int q = 0; q < 8; q++) hp.add(s.at(16 + k, q * 2), harp(h[1 + q % (h.size() - 1)], 1.6, s.rng), .6, q % 2 ? .5 : -.5); }
    s.lead(4, "F#5:4/b G5:4 C6:8/b | A#5:3 G5:3 F#5:2 G5:2 F#5:2 C#5:4 | F#5:2 G5:2 A#5:2 C6:2 C#6:4/b C6:2 A#5:2 | G5:4/b F#5:4 C#5:4 C5:4", -12); s.lead(28, "F#5:3 G5:3 A#5:3 C6:3 C#6:4/b | D6:3 C#6:3 A#5:2 G5:2 A#5:2 G5:2 F#5:2 | F#5:2 G5:2 A#5:2 G5:2 A#5:2 B5:2 C#6:2 D6:2 | F6:16/b"); s.lead(36, "C#6:4/b A5:2 F#5:2 A5:2 C#6:2 F#6:4/b | F#6:2 D6:2 B5:2 D6:2 F#6:2 E6:2 D6:4 | Eb6:4/b C6:2 G5:2 C6:2 Eb6:2 G6:4/b | F6:6/b C#6:2 B5:2 G#5:2 F5:4");
    s.finishBand(0.32, 0.42, 0.18); s.write(path, BOSS, s.step() * 3, 3.4, LOUD);
}

// ---------------------------------------------------------------- Goo: the owner's song, cut to its biggest part
// Reads boss_goo.wav and never changes it. Bars 25-40 of the song (0:48 to 1:20 at 120 BPM) go round and round.
void gooLoop(P path) {
    S from = S(getenv("MUSIC") ? getenv("MUSIC") : ".") + "/boss_goo.wav"; FILE* f = fopen(from.c_str(), "rb"); if (!f) { perror(from.c_str()); exit(1); } std::vector<char> b; char part[65536]; size_t got; while ((got = fread(part, 1, sizeof part, f))) b.insert(b.end(), part, part + got); fclose(f);
    size_t p = 12; while (memcmp(&b[p], "data", 4)) p += 8 + *(uint32_t*)&b[p + 4]; auto* in = (int16_t*)&b[p + 8]; long total = (b.size() - p - 8) / 4;
    const char* a = getenv("GOO_START"); long start = (a ? atof(a) : 48.0) * SR, len = 32 * SR, blend = .03 * SR; Sig l(len), r(len); if (start + len > total) exit(1);
    for (long i = 0; i < len; i++) { double x = i >= len - blend ? (double)(i - (len - blend)) / blend : 0; auto side = [&](int c) { return (in[(start + i) * 2 + c] * cos(x * M_PI / 2) + (x > 0 ? in[(start + i - len) * 2 + c] * sin(x * M_PI / 2) : 0)) / 32767; }; l[i] = side(0); r[i] = side(1); }
    Song::save(path, l, r);
}
