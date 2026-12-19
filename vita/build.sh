#!/bin/bash
# PC Hosted PS Vita build in the real 2018.2.19 editor. Output: vita/build/DFU. Log: ~/Games/unity2017/drive_c/2018_vitabuild.log
# Unity reports shader compile errors as build errors; the build still completes, so pass/fail is the output files plus shader errors.
cd "$(dirname "$0")/.." || exit 1
rm -rf vita/build/DFU vita/build/DFU.stamp
# Resources the Vita never loads stay out of the build (Unity ships every Resources file), moved aside for the build only so the upstream
# files stay in the project: the C# synth's SoundFont (6 MB in the download; the native player VitaMusic uses StreamingAssets music.bank,
# and without the file the C# fallback stays silent), the SDF font variants (DaggerfallFont.LoadSDFFontAsset is off on the Vita) and
# the 1920-wide title backgrounds (the setup wizard loads Vita/StartupBackground2). Also fonts, logos and a title picture that no code,
# scene or asset in the build names (OpenSansRegular stays: the game scene uses it).
aside=vita/.build/resources-aside
unused=(Assets/Resources/TimGM6mb.sf2.bytes Assets/Resources/Fonts/FONT000{0,1,2,3,4}-SDF.asset Assets/Resources/StartupBackground.jpg
        Assets/Resources/StartupBackground2.jpg
        Assets/Resources/Fonts/OpenSans/OpenSans{Bold,Semibold,-ExtraBold,Light}.ttf Assets/Resources/Fonts/Other/{im-fell-french-canon.bold,Lohengrin}.ttf
        "Assets/Resources/Daggerfall Unity Splash.png" "Assets/Resources/Daggerfall Unity Splash 2.png" Assets/Resources/{workshop_logo_hd,TitleScreen}.png)
put_back() { for f in "${unused[@]}"; do mv "$aside/$(basename "$f")" "$aside/$(basename "$f").meta" "$(dirname "$f")/"; done; }
mkdir -p "$aside" && for f in "${unused[@]}"; do mv "$f" "$f.meta" "$aside/"; done && trap put_back EXIT
vita/unity2017.sh VitaBuild.Build vitabuild
log=~/Games/unity2017/drive_c/2018_vitabuild.log
grep -h "VITABUILD\|error CS\|Error building" "$log"
grep -o "Shader error in '[^']*'" "$log" | sort | uniq -c
# No shader errors expected: shaders the Vita can't run (ColorBoost, RetroPalettization) have #pragma exclude_renderers psp2
[ -f vita/build/DFU/DFU.self ] && [ -f vita/build/DFU/Media/Modules/il2CppAssemblies.suprx ] &&
  ! grep -q "Shader error in" "$log" || exit 1
# What this build was made from (vita/tools/code_stamp.py; release_check.sh's VPK audit compares it with the code), after put_back
put_back; trap - EXIT
python3 vita/tools/code_stamp.py > vita/build/DFU.stamp
