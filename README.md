# Daggerfall Unity Vita

English | [Deutsch](README.de.md) | [Español](README.es.md) | [Français](README.fr.md) | [Italiano](README.it.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [中文](README.zh.md)

<p align="center"><img src="./.github/images/intro.png"></p>

This is a port of [Daggerfall Unity](https://github.com/Interkarma/daggerfall-unity), the open source recreation of The Elder Scrolls II: Daggerfall, for the *PS Vita*.

The port runs on the Vita's own Unity player, so nothing is emulated. I backported upstream's code to Unity 2018.2.19f1 and build it with IL2CPP, and the game renders at the native 960x544. Most game data is baked on a PC into packs made for the Vita and ships inside the VPK, which keeps load times and memory use down.

This is an alpha, so expect bugs. Back up your saves before updating.

## Changelog

### v.0.5.1-alpha

- With Touch Screen off, a finger on the front screen no longer moves the camera, and a tap on the rear touch pad no longer makes you crouch.
- You can switch Touch Screen on and off from the pause menu's options list.
- The song that plays while the game starts is a recording again, because the 0.5.0 version could sound choppy.

<details>
<summary>Older versions</summary>

### v.0.5.0-alpha

- One VPK (`DFU.vpk`, about 125 MB) for every language. The first start asks for yours, and the launcher or the pause menu changes it later. Your saves switch with it.
- Russian is new, with Jagget's translation. Chinese now uses Pack Rat's translation, art and font, and the menu pictures are lettered again in every language.
- Random quest characters no longer all share one name, and quest givers pay you when you come back. Thanks to DownTriangle and fatherfigure.
- Fixed a black screen after leaving a building, saves inside modded towns not loading, and a 5 to 10 minute wait on the start screen on some networks. Thanks to DownTriangle, fatherfigure and Jsjsjdjdusie.
- Your HUD style and other settings no longer reset on every start. Thanks to snoman_003 and DownTriangle.
- The system keyboard opens in your language, and riddles and the palace guard take answers in every language.
- Follow Road in the transport menu (hold Circle), with or without Dragon Rider.
- New optional mod: Daggerfall Dungeon Variety by demifiend000.
- New Touch Screen setting, the console with the system keyboard, and automap rotation with L and R.
- Music plays from the game's own MIDI songs, and the code is merged with the latest Daggerfall Unity.

### v.0.4.3-alpha

- Fixed dying right after the game restarts itself to free memory. The load after the restart ran unpaused, so you could drown before the city finished building. Thanks to DownTriangle for the report.
- During the memory restart the loading screen stays up, apart from a short blink. It used to go black for about 15 seconds.
- Terrain Distance is capped at 1 on the Vita, because higher values ran out of memory with mods on. Thanks to energy_underthesun for the crash report.
- The title theme plays while the engine loads.
- New pause menu option: a tap of D-pad Up can open the Automap instead of the Travel Map. Holding it opens the other one.

### v.0.4.2-alpha

- Fixed a freeze in cities after a lot of shopping, where the picture stopped but the music kept playing. Menus left small textures behind, and clearing over a thousand at once hung the Vita. Thanks to DownTriangle for the report.
- The HUD style you pick with Select is saved between sessions.
- The action ring has a Status slice that opens your character status.
- Only the Steam copy of Daggerfall works. The GOG and CD versions don't.

### v.0.4.1-alpha

- Chinese: small text in the quick menu, the action ring, the HUD style box, the effects window and the controls window no longer loses strokes, and the inventory's item info now sits in a framed box under the portrait. Long help texts in character creation fit on the screen again, so the Finish button shows. Thanks to Lin for the reports.
- World of Daggerfall's rocks and mountains are back. They had been missing since 0.3.x.
- SphincterVision Snowless Swamp and Jungle (asphinctersayswhat) replaces the snowless option I made for the Vita: in winter, swamps and jungles keep snow-free ground and buildings, and it rains there instead of snowing. If you used the old option, turn the new mod on in Mods.
- Smaller VPK: the testing code no longer ships with the game.

### v.0.4.0-alpha

- New controls. Hold L for a quick menu of your weapons, spells and items, and hold D-pad Down for an action ring with Talk, Info, Grab, Steal, Rest and the maps. D-pad Left and Right hold four hotkeys. See [Controls](#controls). The manual on the LiveArea has the new layout too.
- Dragon Rider's buttons changed to match: R shoots a bolt, and tapping L gives a wingbeat of speed. See [Dragon Rider controls](#dragon-rider-controls).
- Portuguese (Brazil) VPK (`DFU-pt.vpk`), translated by Equipe Adaga.
- Faster with mods on: 49 to 56 FPS on average over the same 46 stops, and the loading screens add up to 85 s instead of 150 s. See [Performance](#performance).
- Merged 50 changes from upstream Daggerfall Unity.
- Fixed a freeze when the same spells were cast over and over with many effects active.
- Dragon Rider: loading a save made in flight puts you back at the same height above the ground.
- Trees too far away to see are no longer drawn, which speeds up forests.
- Look sensitivity is higher by default. Change it in the pause menu.

### v.0.3.2-alpha

Chinese, two new mods, a new D-pad layout and some fixes.

- Chinese VPK (`DFU-zh.vpk`), translated by Czy2007.
- Two new mods, both off by default: Dragon Rider (relentlessp0sitivity and Kamer) and Travel Options (Hazelnut). Turn them on from the Mods button on the setup screen. They're heavy on the Vita and can lower the frame rate. See [Dragon Rider controls](#dragon-rider-controls).
- In the Chinese VPK, Dragon Rider's messages and its quest, The Stolen Egg, are in Chinese. Lines the translator didn't cover stay in English.
- Long messages at the top of the screen wrap onto a second line instead of running off both edges.
- D-pad Right opens the travel map, holding it opens the automap, and Down crouches or stands up. Tapping the rear touch pad still crouches too.
- At the closest travel map zoom, the cursor picks the place it points at, not one a few rows below.
- With Dynamic Skies on, the pale box around the moons is gone, and distant hills at the horizon are drawn in front of a rising moon again.

### v.0.3.1-alpha

Fixes for the translated versions, plus a frame rate option.

- New Frame Rate option in the pause menu: lock the game to 30 FPS for even pacing, or leave it unlocked.
- Fast is now the default CPU/GPU speed. I removed the "Fast, no Wi-Fi" mode because Wi-Fi could stay off after you left the game. If you had it selected, you now get Fast.
- Exit in the pause menu now always takes you back to the title screen. To close the game, use the PS button.
- Translated popups no longer show stray question marks, and long lines stay on screen.
- Accented letters in the small UI font no longer sit below the line.
- Spanish: re-lettered menu images, a Spanish title on the race map, and fixes to books, class questions and a few typos.

### v.0.3.0-alpha

Built-in mods and four more languages.

- French, German, Italian and Spanish, one VPK per language. Menus, books, quests, dialogue, the map, images and movie subtitles are translated.
- 21 mods built into the port, all off until you turn them on from the Mods button on the setup screen. See [Mods](#mods).
- The setup screen opens at first launch so new players can find the Mods button.
- Long translated labels shrink to fit their box.
- Fixed a band of water colour on far hillsides with World of Daggerfall - Terrain on.
- The Video settings page no longer puts Frame Rate on top of the Close button.

### v.0.2.0-alpha

Mostly smoother play: towns build a little at a time while you walk, hidden civilians stop moving, songs loop without a freeze, fewer garbage collection hitches, and a smoother camera.

### v.0.1.0-alpha

- Initial release.

</details>

## Disclaimer

Daggerfall Unity Vita is an unofficial fan project. It is not affiliated with or endorsed by Bethesda Softworks, Sony or Unity.

You need your own copy of Daggerfall to play. DOS Daggerfall is free on [Steam](https://store.steampowered.com/app/1812390/The_Elder_Scrolls_II_Daggerfall/). Only the Steam version works. The GOG and CD versions don't.

Please report bugs in this port here, not to the Daggerfall Unity team.

## Setup for players

You need a Vita running HENkaku or Enso with [VitaShell](https://github.com/TheOfficialFloW/VitaShell/releases) installed, and about 1 GB free on `ux0:` for the install. The game and its data take about 0.8 GB once you delete the VPK.

- Download `DFU.vpk` from the [Releases](https://github.com/GalvarinoDev/daggerfall-unity-vita/releases) page and install it with VitaShell. It has every language: the first start asks for yours, and the Language button on the launcher or the pause menu changes it later. If you had an earlier version in any language, install over it: your saves and settings stay.
- Install DOS Daggerfall on your PC. On Steam, the folder you need is `DF/DAGGER/ARENA2` inside the game's install folder.
- Copy the whole `ARENA2` folder to your Vita, so that you end up with:

```
ux0:data/DaggerfallUnity/ARENA2
```

- Launch the game from the LiveArea. The engine load can take about a minute.

The original 1996 manual is included. Open it with the Manual button on the game's LiveArea screen. It also has the port's own pages in every language, and the full Italian manual.

The game keeps saves and settings in `ux0:data/DaggerfallUnity/UserData`.

## New to Daggerfall?

- The [Unofficial Daggerfall FAQ on UESP](https://en.uesp.net/wiki/Daggerfall:Unofficial_Daggerfall_FAQ) answers most questions about quests, character creation, skills and spells.
- Shpan's [Complete Daggerfall Unity Settings and Beginner's Guide 2026](https://www.youtube.com/watch?v=rv5-9PAu_OU) is a video guide for new players. It covers the PC version, so some settings look different on the Vita or aren't there.
- More help is on this project's [wiki](https://github.com/GalvarinoDev/daggerfall-unity-vita/wiki).

[![The Complete Daggerfall Unity Settings and Beginner's Guide 2026](https://img.youtube.com/vi/rv5-9PAu_OU/hqdefault.jpg)](https://www.youtube.com/watch?v=rv5-9PAu_OU)

## Controls

<p align="center"><img src="./.github/images/controls.png"></p>
<p align="center"><img src="./.github/images/menus.png"></p>
<p align="center"><img src="./.github/images/rings.png"></p>

A new game starts with the HUD hidden. Hold Select to pick a HUD style, move left or right to choose one, then let go. The game remembers your choice. In a text box, Triangle reopens the system keyboard.

### Quick menu (hold L)

Hold L to open a ring of your weapons, spells and items. Point the right stick at a slice, and press R to switch between Weapons, Spells and Items. If a page holds more than eight things, D-pad Up and Down show the rest. Let go of L to close it.

- Weapons: Cross puts the weapon in your right hand and Square in your left. Pressing the same button again takes it off. The Swap Hands slice swaps them.
- Spells: Cross casts the spell. Square makes it your L spell, so a quick tap of L casts it from then on. The Spellbook slice opens the spellbook.
- Items: Cross uses a potion or magic item. Square on a magic item puts its power on L.
- Hotkeys: on any page, tap D-pad Left or Right to put the slice on hotkey 1 or 2, or hold it for hotkey 3 or 4. In play, the same taps and holds use them: spells are cast, weapons drawn and potions drunk.

By default the game pauses while the ring is open. You can change that to real time or slow motion with Quick Menu in the pause menu.

### Action ring (hold D-pad Down)

Hold D-pad Down for a second ring with Talk, Info, Grab, Steal, Rest, the Character Sheet, the Travel Map and the Automap. Beside it you see where you are, the date, your legal standing and your health. Point the right stick at one and let go of Down to choose it. A quick tap of Down still crouches or stands up.

### Dragon Rider controls

These only apply if you turn on the Dragon Rider mod (it's off by default). Without it, the buttons work as shown above.

- Activate your dragon in Steal or Grab mode to mount it, or in Talk mode to tell it to follow, wait or take a gem. You can also mount and dismount from the transport menu (hold Circle).
- R shoots a bolt of your dragon's element. Tap L for a wingbeat of speed, and keep tapping to keep it going. Holding L still opens the quick menu.
- Triangle climbs and Cross dives.
- Tap D-pad Down to switch between hovering and flying.
- Flick the left stick hard to one side to dodge. Flick it twice for a barrel roll.

## Mods

The Vita can't load PC `.dfmod` files, so each mod is converted for it. Turn them on from the Mods button on the setup screen, before the game loads. The Mods screen, Dragon Rider, Travel Options and the statues and temples of Finding My Religion are translated in every language. Other mod text stays in English.

If a mod breaks on the Vita, it's most likely a mistake I made while converting it. Please report it here, not to the mod's author.

I repackage each mod for the Vita and ship it only inside this port's releases, as an optional mod. Textures go into Daggerfall's 256-colour palette or the Vita's own texture formats and then into atlases, and models, maps and other data get baked into the port's own packs. I never share the mods' original files. Their authors keep all rights to their work and gave permission for this port only (see License).

Dragon Rider and Travel Options are heavy on the Vita and can lower the frame rate.

<details>
<summary>All 24 mods and their authors</summary>

| Mod | Version | By | Links |
|---|---|---|---|
| Basic Roads | 1.3.1 | Hazelnut | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/134), [GitHub](https://github.com/ajrb/dfunity-mods) |
| Beautiful Cities of Daggerfall | 0.5.0 | carademono | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/720) |
| Beautiful Villages of Daggerfall | 1.4.2 | carademono | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/566), [GitHub](https://github.com/drcarademono/beautiful-villages) |
| Daggerfall Dungeon Variety | 1.3 | demifiend000 | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/1341) |
| Daggerfall Expanded Textures | 1.3.0 | Ninelan-Ruinar | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/307) |
| DET Harvestable Crops | 1.0.1 | carademono, Ninelan and TheLacus | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/882) |
| DIEP - Rosy's Resources | 1.1 | AlexanderSig, BenGamey974, PRAEst76 and RosyTheRascal | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/1053) |
| Distant Terrain of the World of Daggerfall | 3.69 | MaoDeVaca, based on Nystul's [Distant Terrain](https://www.nexusmods.com/daggerfallunity/mods/128) | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/1284) |
| Dragon Rider | 1.1 | relentlessp0sitivity and Kamer (SquidKamer) | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/1334) |
| Dynamic Skies | 2.3.4 | BadLuckBurt and carademono | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/376), [GitHub](https://github.com/drcarademono/dynamic-skies) |
| Finding My Religion | 1.23 | Cliffworms, with statues by King of Worms | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/344) |
| Fixed Desert Architecture | 1.3.7 | Cliffworms | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/333) |
| Fixed Dungeon Exteriors | 1.4.4 | Cliffworms | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/225) |
| Low Poly Trees | 5 | Kamer (SquidKamer) | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/380) |
| Redguards of Hammerfell | 0.6 | WilhelmBlack | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/666) |
| RMB Resource Pack | 0.3.0 | many asset creators, uploaded by Cliffworms and maintained by carademono | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/528), [GitHub](https://github.com/drcarademono/rmb-resource-pack) |
| SphincterVision Snowless Swamp and Jungle | 1.2.1 | asphinctersayswhat | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/735) |
| Travel Options | 1.11 | Hazelnut | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/122), [GitHub](https://github.com/ajrb/dfunity-mods) |
| Vanilla Friendly Loading Screens | 1.1 | WilhelmBlack | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/838) |
| Windmills of Daggerfall | 2.2 | Kamer (SquidKamer) | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/33) |
| World of Daggerfall | 0.4.0 | World of Daggerfall Team: carademono, Cliffworms, JayH and Kamer, with Location Loader by KABoissonneault and UncannyValley | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/249), [GitHub](https://github.com/drcarademono/world-of-daggerfall), [Location Loader](https://github.com/KABoissonneault/DFU-LocationLoader) |
| World of Daggerfall - Biomes | 0.4.0 | carademono and KABoissonneault | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/249), [GitHub](https://github.com/drcarademono/wod-biomes) |
| World of Daggerfall - Terrain | 1.5.0 | carademono, Freak2121, monobelisk and Ninelan | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/249), [GitHub](https://github.com/drcarademono/wod-terrain) |

Each mod's author or project lead was asked for permission. Where an author couldn't be reached but the mod is under the MIT license, it's still included. If you made one of these mods and would prefer it taken out of the port, open an issue and I'll remove it.

One is new for the Vita: Old Masters of Tamriel, a set of public-domain paintings from Wikimedia Commons.

World of Daggerfall - Terrain and Distant Terrain cost the most frame rate.

</details>

## Light settings

<details>
<summary>Dungeon light, torches and fire colour</summary>

These are in the dropdown list in the pause menu. Each entry moves to its next value when you click it, and the changes apply right away.

| Option | Values | Default |
|---|---|---|
| Dungeon light | 30%, 50%, 70%, 100% | 100% |
| Fire light (torches and lanterns) | 50%, 75%, 100%, 150%, 200% | 100% |
| Fire colour | White, Slightly warm, Warm, Warmest | White |
| Torch reach | 6 m, 9 m, 12 m | 6 m |

The defaults match the look of Daggerfall Unity on PC.

</details>

## Performance

<details>
<summary>Frame rates and load times</summary>

I measured these on one PCH-1000 with 0.4.0, with a bot visiting the same 46 stops at running speed: a dungeon, the wilderness, and Daggerfall, Wayrest and Sentinel (streets at noon and at night, taverns, shops and palaces). Each stop's number is the better of two runs.

| | No mods | All mods |
|---|---|---|
| Average | 59 FPS | 56 FPS |
| Taverns, shops, palaces, dungeon | 60 FPS | 60 FPS |
| City streets | 52-60 FPS | 31-60 FPS |
| Wilderness | 46-60 FPS | 51-60 FPS |
| All loading screens added up | 81 s | 85 s |
| Longest single load | 11 s | 11 s |

For comparison, 0.3.2 averaged 58 FPS without mods and 49 FPS with all of them, and its loading screens added up to 100 s and 150 s.

None of the runs crashed. The default speed setting raises the CPU to 444 MHz and the GPU clock, and limits screen brightness. You can change this with CPU/GPU speed in the pause menu.

</details>

## Known issues

- In Chinese, people's names stay in English, as they do in the Chinese translation on PC. The game makes them up from an English name list.
- Daggerfall castle still has short hitches at some doorways.
- The web browser and PlayStation Store can't run alongside the game, because it uses the Vita's extra memory mode.
- Replacement videos, Post Processing and TextMeshPro fonts from PC Daggerfall Unity are not available. The original cutscenes still play.

## Building it yourself

<details>
<summary>How to build it</summary>

The Vita's Unity support is not publicly available, so you need your own licensed copy of Unity 2018.2.19f1 with PS Vita build support.

The scripts in `vita/` are written for a Linux machine running the editor under Proton, and you will need to adjust their paths for your setup. `vita/unity2017.sh` expects a machine-specific `vita/local.env`, which is not in the repository. Baked data, rendered music and some images are not in the repository either, so a fresh clone has to generate them. I haven't tested that yet.

With the Unity editor closed, run from the repository root:

```bash
vita/apply_settings.sh

# Bake game data. Set ARENA2 if your copy isn't the default Steam one.
export ARENA2=/path/to/ARENA2
for s in textures texfiles skies models blocks weapons maps mapdata blockdata images fonts strings books quests careers biogs locbooks; do
  vita/tools/bake_$s.sh
done
vita/tools/faction_bake.sh
vita/tools/namegen_bake.sh

# Render the music with Daggerfall Unity's own synth.
vita/tools/render_music.sh

# Build and pack vita/build/DFU.vpk.
vita/build.sh && python3 vita/tools/pack_vpk.py
```

Vita-only changes to upstream's files sit behind `#if UNITY_PSP2` with upstream's original lines kept beside them, so upstream merges stay readable. `vita/tools/guard_diff.py` helps keep them that way. Neither the mods' converted data nor their code is in this repository; they're only in the VPK releases. Before building, take `VITA_MODS`, `VITA_DRAGONRIDER` and `VITA_TRAVELOPTIONS` out of `Assets/csc.rsp`. I haven't tested a build without them yet.

`vita/bootmusic` builds the module that plays the title theme during the engine load and keeps the loading screen up through a memory restart. The game loads it from its own package, so no taiHEN plugin is needed.

</details>

## Credits

- My girlfriend. I started the port because she was going to borrow my Vita when she visited her family this Thanksgiving.
- [Interkarma](https://github.com/Interkarma), Daggerfall Workshop and all the Daggerfall Unity contributors for [Daggerfall Unity](https://github.com/Interkarma/daggerfall-unity).
- Bethesda Softworks for The Elder Scrolls II: Daggerfall.

### Translations

- Chinese: [Pack Rat (驮鼠汉化组)](https://www.nexusmods.com/daggerfallunity/mods/1523), with gaps filled from [Czy2007](https://www.nexusmods.com/daggerfallunity/users/230972787)'s [Chinese translation](https://www.nexusmods.com/daggerfallunity/mods/1418)
- French: [Daneel53](https://www.nexusmods.com/daggerfallunity/users/6838829) ([GitHub](https://github.com/Daneel53)) and Pango, [French Daggerfall](https://www.nexusmods.com/daggerfallunity/mods/456)
- German: [Deepfighter](https://github.com/deepfighter) and Numenorean, [Daggerfall Deutsch](https://www.nexusmods.com/daggerfallunity/mods/826)
- Italian: [XSpettro101X](https://www.nexusmods.com/profile/XSpettro101X?gameId=2927), with images and movies by [Rotary00](https://www.nexusmods.com/profile/Rotary00), [Traduzione Italiana](https://www.nexusmods.com/daggerfallunity/mods/1182)
- Portuguese (Brazil): Equipe Adaga (Geavy, NecroBardo and Darkuby), uploaded by [Antony827](https://www.nexusmods.com/profile/Antony827?gameId=2927), [Tradução de Daggerfall Unity](https://www.nexusmods.com/daggerfallunity/mods/565)
- Russian: Jagget, building on Triplay's translation and VorteX DrAgON's work, with thanks to Alexium, [Daggerfall in Russian](https://www.nexusmods.com/daggerfallunity/mods/511)
- Spanish: [raulpuro](https://forums.dfworkshop.net/memberlist.php?mode=viewprofile&u=1633), with some lines from [NarrodRecandriall](https://github.com/Narrod-Dev)'s [Spanish translation](https://www.nexusmods.com/daggerfallunity/mods/1251)

I'm open to adding more languages if the translators approve. If you made a Daggerfall Unity translation and would like it on the Vita, open an issue here or message me on the Lysandus' Tomb: DFU Fan Server Discord.

### Mod authors

These authors let their mods come to the Vita. Each mod's own page is linked under [Mods](#mods).

[AlexanderSig](https://www.nexusmods.com/profile/alexandersig?gameId=2927), [BadLuckBurt](https://github.com/BadLuckBurt), [BenGamey974](https://en.uesp.net/wiki/User:Bengamey_974), [carademono](https://www.nexusmods.com/daggerfallunity/users/107697598) ([GitHub](https://github.com/drcarademono)), [Cliffworms](https://www.nexusmods.com/daggerfallunity/users/13821) ([GitHub](https://github.com/Cliffworms)), [Freak2121](https://www.nexusmods.com/daggerfallunity/users/1626563) ([GitHub](https://github.com/Freak2121)), [Hazelnut](https://github.com/ajrb), [JayH](https://github.com/JayH2971), [KABoissonneault](https://www.nexusmods.com/daggerfallunity/users/5856175) ([GitHub](https://github.com/KABoissonneault)), [Kamer (SquidKamer)](https://github.com/SquidKamer), [King of Worms](https://www.nexusmods.com/profile/KingOfWormsDFU?gameId=2927), [MaoDeVaca](https://www.nexusmods.com/daggerfallunity/users/98208923), [monobelisk](https://www.nexusmods.com/daggerfallunity/users/14045140) ([GitHub](https://github.com/monobelisk)), [Ninelan-Ruinar](https://www.nexusmods.com/daggerfallunity/users/39888770), [Nystul](https://www.nexusmods.com/daggerfallunity/users/91388288) ([GitHub](https://github.com/Nystul-the-Magician)), [PRAEst76](https://www.nexusmods.com/daggerfallunity/users/56241), [RosyTheRascal](https://www.nexusmods.com/daggerfallunity/users/50021166), [TheLacus](https://github.com/TheLacus), [UncannyValley](https://forums.dfworkshop.net/memberlist.php?mode=viewprofile&u=72) and [WilhelmBlack](https://www.nexusmods.com/profile/WilhelmBlack?gameId=2927).

### Help with the port

- [AJ](https://github.com/AJ170) and the PS Vita Forever server.
- [Vwing](https://github.com/Vwing) for ideas from their Android port of Daggerfall Unity.
- [Kenney](https://www.kenney.nl) for the [Input Prompts](https://kenney.nl/assets/input-prompts) pack (CC0). The button icons in the quick menu are based on it.
- [shoui520](https://github.com/shoui520) for [vita-agent-use](https://github.com/shoui520/vita-agent-use). It lets an AI assistant control a Vita, and I used it with one for stress testing and hardware diagnostics: installing test builds, running an auto-walk bot through them overnight, and reading the crash dumps and frame-rate logs afterwards. The game is about the size of the UK and I can't visit every place myself, so this caught a lot of crashes and slow spots I'd never have found by hand.

## License

The port's code is MIT, the same as upstream Daggerfall Unity. See [LICENSE](./LICENSE).

The license covers the code only. It doesn't cover the game's data or the mods, converted or not, and neither is in this repository. The mods belong to their authors, who gave permission for this port only, so anyone who wants to use them in a fork or anywhere else has to ask the authors first.
