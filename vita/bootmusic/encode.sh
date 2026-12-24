#!/bin/bash
# vita/bootmusic/build/bootmusic.raw -> bootmusic.adpcm (adpcm.h). Run by render.sh.
cd "$(dirname "$0")" || exit 1
gcc -O2 -Wall -o build/encode encode.c -lm && build/encode build/bootmusic.raw build/bootmusic.adpcm build/bootmusic-decoded.raw
