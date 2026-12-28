#!/bin/zsh
# Builds the composer and writes songs. Needs only Apple's command line tools (clang++).
#   Tools/Music/build.sh                     list the songs
#   Tools/Music/build.sh all                 write every song this tool owns
#   Tools/Music/build.sh tengu caves_calm    write just these
# OUT=/some/folder writes somewhere else. The songs the project owner supplied are never written.
set -e
here=${0:A:h}
bin=${TMPDIR:-/tmp}/dungeonranger_composer
if [[ ! -x $bin || -n $(find $here -name '*.h' -newer $bin -o -name '*.cpp' -newer $bin) ]]; then
  clang++ -std=c++17 -O3 -o $bin $here/*.cpp
fi
OUT=${OUT:-$here/../../Assets/Audio/Resources/Music} MUSIC=$here/../../Assets/Audio/Resources/Music $bin "$@"
