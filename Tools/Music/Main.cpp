// The song list. Names are the file names the game loads.
#include "Song.h"
#include <future>
#include <cstdlib>
void prisonCalm(const std::string&); void prisonBattle(const std::string&); void cavesCalm(const std::string&); void cavesBattle(const std::string&);
void cityCalm(const std::string&); void cityBattle(const std::string&); void hallsCalm(const std::string&); void hallsBattle(const std::string&);
void tengu(const std::string&); void dm300(const std::string&); void dwarfKing(const std::string&); void yog(const std::string&); void gooLoop(const std::string&);

int main(int argc, char** argv) {
    const std::vector<std::pair<std::string, void (*)(const std::string&)>> songs = {
        {"prison_calm", prisonCalm}, {"prison_battle", prisonBattle}, {"caves_calm", cavesCalm}, {"caves_battle", cavesBattle}, {"city_calm", cityCalm}, {"city_battle", cityBattle}, {"halls_calm", hallsCalm}, {"halls_battle", hallsBattle},
        {"boss_tengu", tengu}, {"boss_dm300", dm300}, {"boss_dwarf_king", dwarfKing}, {"boss_yog", yog}, {"boss_goo_loop", gooLoop}};
    std::vector<std::future<void>> jobs; std::string out = getenv("OUT") ? getenv("OUT") : ".";
    for (auto& [name, make] : songs) for (int i = 1; i < argc; i++) if (argv[i] == std::string("all") || name.find(argv[i]) != std::string::npos) { jobs.push_back(std::async(std::launch::async, make, out + "/" + name + ".wav")); break; }
    if (jobs.empty()) { puts("Name the songs to write, or all:"); for (auto& s : songs) printf("  %s\n", s.first.c_str()); }
    for (auto& j : jobs) j.get();
}
