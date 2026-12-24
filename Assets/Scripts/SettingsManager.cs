// Project:         Daggerfall Unity
// Copyright:       Copyright (C) 2009-2023 Daggerfall Workshop
// Web Site:        http://www.dfworkshop.net
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
// Source Code:     https://github.com/Interkarma/daggerfall-unity
// Original Author: Gavin Clayton (interkarma@dfworkshop.net)
// Contributors:    
// 
// Notes:
//

using UnityEngine;
using System;
using System.Globalization;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DaggerfallWorkshop.Game;
using IniParser;
using IniParser.Model;

namespace DaggerfallWorkshop
{
    /// <summary>
    /// Settings manager for reading game configuration from INI file.
    /// Deploys new settings from Resources/defaults.ini to persistentDataPath/settings.ini.
    /// Settings no longer present in defaults.ini are removed from settings.ini.
    /// Reads on start to public property cache. This prevents expensive string parsing if property checked every frame.
    /// Transfers settings from public property cache back to ini data on save.
    /// </summary>
    public class SettingsManager
    {
        private static string GetFullPath(string basePath, string path)
        {
            if(string.IsNullOrEmpty(path) || Path.IsPathRooted(path))
            {
                return path;
            }

            return Path.GetFullPath(Path.Combine(basePath, path));
        }

        // Returns a relative path if embedded within the base path,
        // returns the full path as is if outside the base path
        private static string GetPortablePath(string basePath, string path)
        {
            if(string.IsNullOrEmpty(path))
            {
                return path;
            }

            char lastChar = basePath.Last();
            if (lastChar != Path.DirectorySeparatorChar && lastChar != Path.AltDirectorySeparatorChar)
            {
                basePath += Path.DirectorySeparatorChar;
            }

            Uri baseUri = new Uri(basePath);
            Uri relUri = baseUri.MakeRelativeUri(new Uri(path));

            string relativePath = Uri.UnescapeDataString(relUri.ToString()).Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
            if (relativePath.StartsWith(".." + Path.DirectorySeparatorChar))
            {
                return path;
            }

            return relativePath;
        }

        const string defaultsIniName = "defaults.ini";
        const string settingsIniName = "settings.ini";
        const string settingsBakExt = ".bak";
        const string settingsDistIniName = "settings-{0}.ini";
        const string controllerActionKeyNamesIniName = "ControllerActionKeyNames.ini";
        const string controllerActionKeyNamesIniXBoxName = "ControllerActionKeyNames - XBox.ini";
        const string controllerActionKeyNamesIniDS4Name = "ControllerActionKeyNames - DualShock 4.ini";

        const string sectionDaggerfall = "Daggerfall";
        const string sectionVideo = "Video";
        const string sectionEffects = "Effects";
        const string sectionAudio = "Audio";
        const string sectionChildGuard = "ChildGuard";
        const string sectionGUI = "GUI";
        const string sectionSpells = "Spells";
        const string sectionMeleeAttacks = "MeleeAttacks";
        const string sectionControls = "Controls";
        const string sectionMap = "Map";
        const string sectionStartup = "Startup";
        const string sectionExperimental = "Experimental";
        const string sectionEnhancements = "Enhancements";

        FileIniDataParser iniParser = new FileIniDataParser();
        IniData defaultIniData = null;
        IniData userIniData = null;

        string distributionSuffix = null;

        // Legacy way to get the persistent path. Better to just go through DaggerfallUnityApplication now
        public string PersistentDataPath
        {
            get
            {
                return DaggerfallUnityApplication.PersistentDataPath;
            }
        }

        /// <summary>
        /// Distribution suffix for alternate distributions of DFU.
        /// Can be null or empty if no distribution suffix is loaded.
        /// </summary>
        public string DistributionSuffix
        {
            get { return distributionSuffix == null ? ReadDistributionSuffix() : distributionSuffix; }
        }

        public SettingsManager()
        {
            LoadSettings();
        }

        /// <summary>
        /// Reads a distribution suffix name of up to 16 characters in length from Application.dataFile/dist.suf.
        /// This suffix is appended to settings.ini and keybinds.txt to form a unique config for a distribution.
        /// If no distribution suffix file is provided then none will be used.
        /// </summary>
        /// <returns>Distribution suffix name. Can be be an empty string.</returns>
        string ReadDistributionSuffix()
        {
            distributionSuffix = string.Empty;

            try
            {
                // Attempt to load distribution name file
                string distributionFilePath = Path.Combine(Application.dataPath, "dist.suf");
                if (File.Exists(distributionFilePath))
                {
                    distributionSuffix = File.ReadAllText(distributionFilePath);
                    distributionSuffix.Trim();
                    if (distributionSuffix.Length > 16)
                        distributionSuffix = distributionSuffix.Substring(0, 16);
                }
            }
            catch (Exception ex)
            {
                DaggerfallUnity.LogMessage(string.Format("Exception loading distribution suffix. {0}", ex.Message));
                distributionSuffix = string.Empty;
            }

            return distributionSuffix;
        }

        #region Public Settings Properties

        // [Daggerfall]
        public string MyDaggerfallPath { get; set; }
        public string MyDaggerfallUnitySavePath { get; set; }
        public string MyDaggerfallUnityScreenshotsPath { get; set; }

        // [Video]
        public int ResolutionWidth { get; set; }
        public int ResolutionHeight { get; set; }
        public int RetroRenderingMode { get; set; }
        public int PostProcessingInRetroMode { get; set; }
        public bool UseMipMapsInRetroMode { get; set; }
        public int RetroModeAspectCorrection { get; set; }
        public int PalettizationLUTShift { get; set; }
        public bool VSync { get { return VSyncRate >= 1; } }
        public int VSyncRate { get; set; }
        public int TargetFrameRate { get; set; }
        public bool Fullscreen { get; set; }
        public bool ExclusiveFullscreen { get; set; }
        public int FieldOfView { get; set; }
        public int ShadowResolutionMode { get; set; }
        public int MainFilterMode { get; set; }
        public int QualityLevel { get; set; }
#if UNITY_PSP2
        public int VitaTextureLimit { get; set; }
        public bool VitaCulling { get; set; }
        public bool VitaTerrainGrid2x2 { get; set; }
        public bool VitaStaticBatching { get; set; }
        public bool VitaLowPolyTrees { get; set; }
        public int VitaCityMerge { get; set; }
        public int VitaTownDistance { get; set; }
        public int VitaFogDistance { get; set; }
        public bool VitaSyncGuard { get; set; }
        public bool VitaPinAudioThread { get; set; }
        public bool VitaExteriorLowRes { get; set; }
        public int VitaPixelLights { get; set; }
        public int VitaGpuMode { get; set; }
        public int VitaFrameLimit { get; set; }    // 0 = unlocked (VSync setting as is), 1 = 30 FPS
        public bool VitaAtlas { get; set; }
        public bool VitaFlatBatch { get; set; }
        public bool VitaModelBatch { get; set; }
        public bool VitaDynamicSkies { get; set; }
        public bool VitaBasicRoads { get; set; }
        public bool VitaLoadScreenArt { get; set; }
        public bool VitaWindmills { get; set; }
        public bool VitaDragonRider { get; set; }
        public bool VitaTravelOptions { get; set; }
        public bool VitaWorldOfDaggerfall { get; set; }
        public bool VitaWodTerrain { get; set; }
        public bool VitaSnowlessSwampJungle { get; set; }
        public bool VitaDungeonVariety { get; set; }
        public bool VitaWorldOfDaggerfallBiomes { get; set; }
        public bool VitaDistantTerrain { get; set; }
        public bool VitaDistantTerrainReference { get; set; }
        public bool VitaBeautifulCities { get; set; }
        public bool VitaBeautifulVillages { get; set; }
        public bool VitaFindingMyReligion { get; set; }
        public bool VitaFixedDesertArchitecture { get; set; }
        public bool VitaFixedDungeonExteriors { get; set; }
        public bool VitaRedguards { get; set; }
        public bool VitaExpandedTextures { get; set; }
        public bool VitaRmbResourcePack { get; set; }
        public bool VitaDiep { get; set; }
        public bool VitaNewPaintings { get; set; }
        public bool VitaHarvestableCrops { get; set; }
        public int VitaFireLight { get; set; }
        public int VitaFireColour { get; set; }     // VitaLights warmth 0-3 (White / Slightly warm / Warm / Warmest)
        public int VitaTorchReach { get; set; }     // the player torch's range in metres (6 = stock)
        public int VitaFarThin { get; set; }        // nature billboards smaller than this many pixels are not drawn (0 = all)
        public int VitaQuickTime { get; set; }      // quick menu (hold L): 0 = paused, 1 = real time, 2 = slow motion
        public int VitaHudMode { get; set; }        // HUD style (hold Select): 0 = no HUD, 1 = classic, 2 = minimal (default; DaggerfallHUD)
        public bool VitaDpadUpAutomap { get; set; } // D-pad Up: true = tap automap, hold travel map (default since 0.5.0); false = the other way round
        public bool VitaTouchScreen { get; set; } // false = front screen (InputManager) and rear pad (DaggerfallHUD) do nothing, menus use the buttons
        public string VitaQuickSpell { get; set; }  // L tap spell: "<character name>|<spell name>"
        public string VitaHotkeys { get; set; }     // D-pad Left/Right tap/hold: "<character name>|<key 1>|..|<key 4>" (VitaQuickMenuWindow)
#endif
        public bool DungeonLightShadows { get; set; }
        public bool InteriorLightShadows { get; set; }
        public bool ExteriorLightShadows { get; set; }
        public bool AmbientLitInteriors { get; set; }
        public bool MobileNPCShadows { get; set; }
        public bool GeneralBillboardShadows { get; set; }
        public bool NatureBillboardShadows { get; set; }
        public float DungeonShadowDistance { get; set; }
        public float InteriorShadowDistance { get; set; }
        public float ExteriorShadowDistance { get; set; }
        public bool EnableTextureArrays { get; set; }
        public bool EnableObjectCulling { get; set; }
        public int RandomDungeonTextures { get; set; }
        public int CursorWidth { get; set; }
        public int CursorHeight { get; set; }

        // [Effects]
        public int AntialiasingMethod { get; set; }
        public bool AntialiasingFXAAFastMode { get; set; }
        public int AntialiasingSMAAQuality { get; set; }
        public float AntialiasingTAASharpness { get; set; }
        public bool AmbientOcclusionEnable { get; set; }
        public int AmbientOcclusionMethod { get; set; }
        public float AmbientOcclusionIntensity { get; set; }
        public float AmbientOcclusionThickness { get; set; }
        public float AmbientOcclusionRadius { get; set; }
        public int AmbientOcclusionQuality { get; set; }
        public bool BloomEnable { get; set; }
        public float BloomIntensity { get; set; }
        public float BloomThreshold { get; set; }
        public float BloomDiffusion { get; set; }
        public bool BloomFastMode { get; set; }
        public bool MotionBlurEnable { get; set; }
        public int MotionBlurShutterAngle { get; set; }
        public int MotionBlurSampleCount { get; set; }
        public bool VignetteEnable { get; set; }
        public float VignetteIntensity { get; set; }
        public float VignetteSmoothness { get; set; }
        public float VignetteRoundness { get; set; }
        public bool VignetteRounded { get; set; }
        public bool DepthOfFieldEnable { get; set; }
        public float DepthOfFieldFocusDistance { get; set; }
        public float DepthOfFieldAperture { get; set; }
        public int DepthOfFieldFocalLength { get; set; }
        public int DepthOfFieldMaxBlurSize { get; set; }
        public bool DitherEnable { get; set; }
        public bool ColorBoostEnable { get; set; }
        public float ColorBoostRadius { get; set; }
        public float ColorBoostIntensity { get; set; }
        public float ColorBoostDungeonScale { get; set; }
        public float ColorBoostExteriorScale { get; set; }
        public float ColorBoostInteriorScale { get; set; }
        public float ColorBoostDungeonFalloff { get; set; }

        // [Audio]
        public string SoundFont { get; set; }
        public bool AlternateMusic { get; set; }

        // [ChildGuard]
        public bool PlayerNudity { get; set; }

        // [GUI]
        public bool ShowOptionsAtStart { get; set; }
        public int GUIFilterMode { get; set; }
        public int VideoFilterMode { get; set; }
        public bool Crosshair { get; set; }
        public string InteractionModeIcon { get; set; }
        public bool SwapHealthAndFatigueColors { get; set; }
        public float DimAlphaStrength { get; set; }
        public bool EnableToolTips { get; set; }
        public float ToolTipDelayInSeconds { get; set; }
        public Color32 ToolTipBackgroundColor { get; set; }
        public Color32 ToolTipTextColor { get; set; }
        public int ShopQualityPresentation { get; set; }
        public int ShopQualityHUDDelay { get; set; }
        public bool ShowQuestJournalClocksAsCountdown { get; set; }
        public bool EnableInventoryInfoPanel { get; set; }
        public bool EnableEnhancedItemLists { get; set; }
        public bool EnableModernConversationStyleInTalkWindow { get; set; }
        public string IconsPositioningScheme { get; set; }
        public int HelmAndShieldMaterialDisplay { get; set; }
        public bool AccelerateUICopyTexture { get; set; }
        public bool EnableVitalsIndicators { get; set; }
        public bool SDFFontRendering { get; set; }
        public bool EnableGeographicBackgrounds { get; set; }
        public bool EnableArrowCounter { get; set; }
        public bool DungeonExitWagonPrompt { get; set; }
        public bool TravelMapLocationsOutline { get; set; }
        public bool IllegalRestWarning { get; set; }
        public bool LargeHUD { get; set; }
        public bool LargeHUDDocked { get; set; }
        public float LargeHUDUndockedScale { get; set; }
        public int LargeHUDUndockedAlignment { get; set; }
        public bool LargeHUDUndockedOffsetWeapon { get; set; }
        public bool LargeHUDOffsetHorse { get; set; }
        public bool CanDropQuestItems { get; set; }
        public bool RunInBackground { get; set; }
        public bool EnableQuestDebugger { get; set; }
        public int QuestRumorWeight { get; set; }
        public bool DisableEnemyDeathAlert { get; set; }
        public bool HideLoginName { get; set; }

        // [Spells]
        public bool EnableSpellLighting { get; set; }
        public bool EnableSpellShadows { get; set; }

        // [MeleeAttacks]
        public int MeleeAttackDetection { get; set; }
        public bool MeleeAttackFriendlyProtection { get; set; }

        // [Controls]
        public bool InvertMouseVertical { get; set; }
        public float MouseLookSmoothingFactor { get; set; }
        public float MouseLookSensitivity { get; set; }
        public float JoystickLookSensitivity { get; set; }
        public float JoystickCursorSensitivity { get; set; }
        public float JoystickMovementThreshold { get; set; }
        public float JoystickDeadzone { get; set; }
        public bool EnableController { get; set; }

        public bool HeadBobbing { get; set; }
        public int Handedness { get; set; }
        public float WeaponAttackThreshold { get; set; }
        //public float WeaponSensitivity { get; set; }
        public bool MovementAcceleration { get; set; }
        public bool ToggleSneak { get; set; }
        public bool ToggleRun { get; set; }
        public int WeaponSwingMode { get; set; }
        public int CameraRecoilStrength { get; set; }
        public float MusicVolume { get; set; }
        public float SoundVolume { get; set; }
        public bool InstantRepairs { get; set; }
        public bool AllowMagicRepairs { get; set; }
        public bool BowDrawback { get; set; }

        // [Map]
        public int AutomapNumberOfDungeons { get; set; }
        public bool AutomapDisableMicroMap { get; set; }
        public bool AutomapRememberSliceLevel { get; set; }
        public bool AutomapAlwaysMaxOutSliceLevel { get; set; }
        public float ExteriorMapDefaultZoomLevel { get; set; }
        public bool ExteriorMapResetZoomLevelOnNewLocation { get; set; }
        public Color32 AutomapTempleColor { get; set; }
        public Color32 AutomapShopColor { get; set; }
        public Color32 AutomapTavernColor { get; set; }
        public Color32 AutomapHouseColor { get; set; }
        public bool DungeonMicMapQoL { get; set; }
        public Color32 DunMicMapInnerColor { get; set; }
        public Color32 DunMicMapBorderColor { get; set; }

        // [Startup]
        public int StartCellX { get; set; }
        public int StartCellY { get; set; }
        public bool StartInDungeon { get; set; }

        // [Experimental]
        public int TerrainDistance { get; set; }
#if UNITY_PSP2
        // Larger values run out of memory with mods on: 4 died in a NULL memcpy building a terrain texture, and 2 left 52 MB less
        // free main memory than 1 after a Daggerfall load. A settings.ini carried over from an older install or edited by hand is clamped too.
        public const int VitaMaxTerrainDistance = 1;
#endif
        public float TerrainHeightmapPixelError { get; set; }
        public bool SmallerDungeons { get; set; }
        public int AssetCacheThreshold { get; set; }
        public int DungeonsPoolSizeTarget { get; set; }

        // [Enhancements]
        public bool LypyL_GameConsole { get; set; }
        public bool LypyL_ModSystem { get; set; }
        public bool AssetInjection { get; set; }
        public bool CompressModdedTextures { get; set; }
        public bool NearDeathWarning { get; set; }
        public bool AlternateRandomEnemySelection { get; set; }
        public bool AdvancedClimbing { get; set; }
        public float DungeonAmbientLightScale { get; set; }
        public float NightAmbientLightScale { get; set; }
        public float PlayerTorchLightScale { get; set; }
        public bool PlayerTorchFromItems { get; set; }
        public bool CombatVoices { get; set; }
        public bool EnemyInfighting { get; set; }
        public bool EnhancedCombatAI { get; set; }
        public bool GuildQuestListBox { get; set; }
        public bool BowLeftHandWithSwitching { get; set; }
        public int LoiterLimitInHours { get; set; }

        // Controller action key names
        public static Dictionary<String, String> ControllerActionKeyNames = new Dictionary<String, String>();

        #endregion

        #region Public Methods

        public static float[] GetMouseLookSmoothingFactors()
        {
            return new float[] { 0.0f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f };
        }

        public static int GetMouseLookSmoothingStrength(float factor)
        {
            float[] factors = GetMouseLookSmoothingFactors();

            for (int i = 0; i < factors.Length; ++i)
                if (factors[i] == factor)
                    return i;

            return 0;
        }

        public static float GetMouseLookSmoothingFactor(int index)
        {
            return GetMouseLookSmoothingFactors()[index];
        }

        /// <summary>
        /// Load settings from settings.ini to live properties.
        /// </summary>
        public void LoadSettings()
        {
            // Read settings from persistent file
            ReadSettingsFile();

            // Read ini data to property cache
            MyDaggerfallPath = GetString(sectionDaggerfall, "MyDaggerfallPath");
            MyDaggerfallUnitySavePath = GetString(sectionDaggerfall, "MyDaggerfallUnitySavePath");
            MyDaggerfallUnityScreenshotsPath = GetString(sectionDaggerfall, "MyDaggerfallUnityScreenshotsPath");
#if UNITY_PSP2
#if UNITY_PSP2 && !UNITY_EDITOR
            // No folder browser on Vita: game files (folder containing ARENA2) go here
            if (string.IsNullOrEmpty(MyDaggerfallPath))
                MyDaggerfallPath = "ux0:/data/DaggerfallUnity";
#endif
#endif

            // In Portable Install mode, we save those paths as relative to the current directory
            // This allows users to move the directory around without breaking the settings
            if(DaggerfallUnityApplication.IsPortableInstall)
            {
                if(!string.IsNullOrEmpty(MyDaggerfallPath))
                {
                    MyDaggerfallPath = GetFullPath(AppDomain.CurrentDomain.BaseDirectory, MyDaggerfallPath);
                }
                if(!string.IsNullOrEmpty(MyDaggerfallUnitySavePath))
                {
                    MyDaggerfallUnitySavePath = GetFullPath(AppDomain.CurrentDomain.BaseDirectory, MyDaggerfallUnitySavePath);
                }
                if(!string.IsNullOrEmpty(MyDaggerfallUnityScreenshotsPath))
                {
                    MyDaggerfallUnityScreenshotsPath = GetFullPath(AppDomain.CurrentDomain.BaseDirectory, MyDaggerfallUnityScreenshotsPath);
                }
            }

            ResolutionWidth = GetInt(sectionVideo, "ResolutionWidth");
            ResolutionHeight = GetInt(sectionVideo, "ResolutionHeight");
#if UNITY_PSP2
#if UNITY_PSP2 && !UNITY_EDITOR
            // The Vita display is always 960x544; the PC default (1920x1080) made Screen.SetResolution size buffers for 1080p.
            // Smaller sizes the display scaler upscales for free (720x408, 640x368, 480x272) are kept.
            string vitaResolution = ResolutionWidth + "x" + ResolutionHeight;
            if (vitaResolution != "720x408" && vitaResolution != "640x368" && vitaResolution != "480x272")
            {
                ResolutionWidth = 960;
                ResolutionHeight = 544;
            }
#endif
            // Vita: modes 3-7 render larger than the screen and present through a 4K texture, so only off, 320x200 and 640x400
            RetroRenderingMode = GetInt(sectionVideo, "RetroRenderingMode", 0, 2);
#else
            RetroRenderingMode = GetInt(sectionVideo, "RetroRenderingMode", 0, 7);
#endif
            PostProcessingInRetroMode = GetInt(sectionVideo, "PostProcessingInRetroMode");
            UseMipMapsInRetroMode = GetBool(sectionVideo, "UseMipMapsInRetroMode");
            RetroModeAspectCorrection = GetInt(sectionVideo, "RetroModeAspectCorrection", 0, 2);
            PalettizationLUTShift = GetInt(sectionVideo, "PalettizationLUTShift");
            bool VSyncTemp = GetBool(sectionVideo, "VSync");
            VSyncRate = GetInt(sectionVideo, "VSyncRate");
            if (VSyncTemp && VSyncRate == 0) VSyncRate = 1; //Case VSyncRate not present into Settings.ini
            TargetFrameRate = GetInt(sectionVideo, "TargetFrameRate", 0, 300);
            Fullscreen = GetBool(sectionVideo, "Fullscreen");
            ExclusiveFullscreen = GetBool(sectionVideo, "ExclusiveFullscreen");
            RunInBackground = GetBool(sectionVideo, "RunInBackground");
            FieldOfView = GetInt(sectionVideo, "FieldOfView", 60, 120);
            MainFilterMode = GetInt(sectionVideo, "MainFilterMode", 0, 2);
            ShadowResolutionMode = GetInt(sectionVideo, "ShadowResolutionMode", 0, 3);
            QualityLevel = GetInt(sectionVideo, "QualityLevel", 0, 5);
#if UNITY_PSP2
            // Vita texture size: 0 = full (default: the original art), 1 = half, 2 = quarter. Drops the top
            // mip levels of every mipmapped texture (QualitySettings.masterTextureLimit), so world/sprite textures take 1/4 (1/16) of the memory.
            int vitaTextureLimit;
            VitaTextureLimit = int.TryParse(GetData(sectionVideo, "VitaTextureLimit"), out vitaTextureLimit) ? Mathf.Clamp(vitaTextureLimit, 0, 2) : 0;
            // Vita: switch off far dungeon objects (VitaCulling.cs); on unless "False"
            VitaCulling = GetData(sectionVideo, "VitaCulling") != "False";
            // Vita: 2x2 terrain tiles around the player instead of 3x3 at TerrainDistance 1 (StreamingWorld); on unless "False"
            VitaTerrainGrid2x2 = GetData(sectionVideo, "VitaTerrainGrid2x2") != "False";
            // Vita: Unity static batching of the city blocks (StreamingWorld; cities are draw-call bound, ~45 us per draw); off unless "True"
            VitaStaticBatching = GetData(sectionVideo, "VitaStaticBatching") == "True";
            // Vita: Low Poly Trees mod models near the player (VitaNearTrees.cs); off unless "True" (billboards = the PC default look)
            VitaLowPolyTrees = GetData(sectionVideo, "VitaLowPolyTrees") == "True";
            // Vita: merge city block meshes per texture in chunks of N x N blocks (VitaCityMerge.cs); 0 = off
            int vitaCityMerge;
            VitaCityMerge = int.TryParse(GetData(sectionVideo, "VitaCityMerge"), out vitaCityMerge) ? Mathf.Clamp(vitaCityMerge, 0, 8) : 0;
            // Vita: hide town block models and flats beyond N metres (VitaCulling.cs); 0 = off
            int vitaTownDistance;
            VitaTownDistance = int.TryParse(GetData(sectionVideo, "VitaTownDistance"), out vitaTownDistance) ? Mathf.Max(0, vitaTownDistance) : 300;
            // Vita: outdoor fog at least this thick by N metres (WeatherManager.SetFog); 0 = weather fog only
            int vitaFogDistance;
            VitaFogDistance = int.TryParse(GetData(sectionVideo, "VitaFogDistance"), out vitaFogDistance) ? Mathf.Max(0, vitaFogDistance) : 360;
            // Vita: GC when free kernel sync objects run low (VitaMemory.SyncGuard, trial: ~380 ms hitch per GC); off unless "True"
            VitaSyncGuard = GetData(sectionVideo, "VitaSyncGuard") == "True";
            // Vita: keep FMOD's threads attached to IL2CPP after the first C# audio callback (VitaMemory.PinAudioThread); on unless "False"
            VitaPinAudioThread = GetData(sectionVideo, "VitaPinAudioThread") != "False";
            // Vita: 720x408 outside, where the frame is fragment bound (VitaResolution.cs); off unless "True" (native 960x544 is the goal)
            VitaExteriorLowRes = GetData(sectionVideo, "VitaExteriorLowRes") == "True";
            // Vita: Unity per-pixel lights (forward-add passes) on top of the Fastest quality level. Default 0: the palette wall shader
            // already lights its 4 nearest lights per pixel in one pass. Each one costs a lot outside dungeons (0/1/2/4: Tavern
            // 60/41/27/16 fps, exterior 21/13/13/13, dungeon 25/21/20/20). PC's Fantastic has 4.
            int vitaPixelLights;
            VitaPixelLights = int.TryParse(GetData(sectionVideo, "VitaPixelLights"), out vitaPixelLights) ? Mathf.Clamp(vitaPixelLights, 0, 4) : 0;
            // Vita: power configuration mode A/B/C = 0/1/2; 3 = A with a high GPU clock (VitaPower.cs). Default 3: the high GPU clock with
            // Wi-Fi on and full screen brightness (an exterior went from 25 to 35.6 FPS)
            int vitaGpuMode;
            VitaGpuMode = int.TryParse(GetData(sectionVideo, "VitaGpuMode"), out vitaGpuMode) ? Mathf.Clamp(vitaGpuMode, 0, 3) : 3;
            // Mode B (1) is no longer offered: it switched Wi-Fi off, and Wi-Fi stayed off after leaving the game. Mode 3 has the same
            // clocks with Wi-Fi on, so a saved 1 loads as 3.
            if (VitaGpuMode == 1)
                VitaGpuMode = 3;
            // Vita: 1 = lock to 30 FPS (vSyncCount 2: every frame 33 ms, even pacing where the rate swings 40-60); off unless set
            int vitaFrameLimit;
            VitaFrameLimit = int.TryParse(GetData(sectionVideo, "VitaFrameLimit"), out vitaFrameLimit) ? Mathf.Clamp(vitaFrameLimit, 0, 1) : 0;
            // Vita: one texture atlas per dungeon, one draw per model (VitaAtlas.cs); on unless "False"
            VitaAtlas = GetData(sectionVideo, "VitaAtlas") != "False";
            // Vita: a dungeon block's plain flats merged per material, one draw each (VitaFlatBatch.cs); on unless "False"
            VitaFlatBatch = GetData(sectionVideo, "VitaFlatBatch") != "False";
            // Vita: a dungeon block's standalone models (doors, levers, banners) merged per material (VitaModelBatch.cs); on unless "False"
            VitaModelBatch = GetData(sectionVideo, "VitaModelBatch") != "False";
            // Vita: Dynamic Skies mod, Pixel look (VitaDynamicSkies.cs); off unless "True"
            VitaDynamicSkies = GetData(sectionVideo, "VitaDynamicSkies") == "True";
            // Vita: BasicRoads mod, roads and tracks on the terrain (VitaBasicRoads.cs); off unless "True"
            VitaBasicRoads = GetData(sectionVideo, "VitaBasicRoads") == "True";
            // Vita: Vanilla Friendly Loading Screens pictures on the loading window (VitaLoadingWindow.cs); on unless "False"
            VitaLoadScreenArt = GetData(sectionVideo, "VitaLoadScreenArt") != "False";
            // Vita: Windmills of Daggerfall mod (VitaWindmills.cs); on unless "False"
            VitaWindmills = GetData(sectionVideo, "VitaWindmills") != "False";
            // Vita: Dragon Rider mod (VitaDragonRider.cs); on unless "False"
            VitaDragonRider = GetData(sectionVideo, "VitaDragonRider") != "False";
            // Vita: Travel Options mod (VitaTravelOptions.cs); on unless "False"
            VitaTravelOptions = GetData(sectionVideo, "VitaTravelOptions") != "False";
            // Vita: World of Daggerfall on Location Loader (VitaWorldOfDaggerfall.cs); off unless "True" until it passes a hardware run
            VitaWorldOfDaggerfall = GetData(sectionVideo, "VitaWorldOfDaggerfall") == "True";
            // Vita: World of Daggerfall - Terrain (VitaWodTerrain.cs); off unless "True" until it passes a hardware run
            VitaWodTerrain = GetData(sectionVideo, "VitaWodTerrain") == "True";
            // Vita: SphincterVision Snowless Swamp and Jungle (snowless.pak, VitaWorldTextures); off unless "True"
            VitaSnowlessSwampJungle = GetData(sectionVideo, "VitaSnowlessSwampJungle") == "True";
            // Vita: Daggerfall Dungeon Variety (VitaDungeonVariety.cs); off unless "True"
            VitaDungeonVariety = GetData(sectionVideo, "VitaDungeonVariety") == "True";
            VitaWorldOfDaggerfallBiomes = GetData(sectionVideo, "VitaWorldOfDaggerfallBiomes") != "False";
            // Vita: Distant Terrain mod (VitaDistantTerrain.cs); off unless "True"
            VitaDistantTerrain = GetData(sectionVideo, "VitaDistantTerrain") == "True";
            // Vita: with VitaDistantTerrain on, the reference port (DistantTerrain/) instead of the light far mesh (VitaFarTerrain.cs); comparisons only
            VitaDistantTerrainReference = GetData(sectionVideo, "VitaDistantTerrainReference") == "True";
            // Vita: Beautiful Cities / Beautiful Villages of Daggerfall world data (VitaWorldPack.cs); off unless "True" until measured
            VitaBeautifulCities = GetData(sectionVideo, "VitaBeautifulCities") == "True";
            VitaBeautifulVillages = GetData(sectionVideo, "VitaBeautifulVillages") == "True";
            VitaFindingMyReligion = GetData(sectionVideo, "VitaFindingMyReligion") == "True";
            VitaFixedDesertArchitecture = GetData(sectionVideo, "VitaFixedDesertArchitecture") == "True";
            VitaFixedDungeonExteriors = GetData(sectionVideo, "VitaFixedDungeonExteriors") == "True";
            VitaRedguards = GetData(sectionVideo, "VitaRedguards") == "True";
            // Resource mods Cities/Villages/FDA/FMR need (VitaModsWindow keeps them on while those are); on unless the ini says False
            VitaExpandedTextures = GetData(sectionVideo, "VitaExpandedTextures") != "False";
            VitaRmbResourcePack = GetData(sectionVideo, "VitaRmbResourcePack") != "False";
            VitaDiep = GetData(sectionVideo, "VitaDiep") != "False";
            VitaNewPaintings = GetData(sectionVideo, "VitaNewPaintings") != "False";
            VitaHarvestableCrops = GetData(sectionVideo, "VitaHarvestableCrops") != "False";
            // Vita: torch/lantern light strength and reach in % for the palette shaders' 4 near lights (VitaLights.cs); same GPU cost at any value
            int vitaFireLight;
            // New key names (were VitaFireLight 150 / VitaFireColour 2): saved inis get the new PC-matched defaults (same-pose screenshots against PC)
            VitaFireLight = int.TryParse(GetData(sectionVideo, "VitaFireLevel"), out vitaFireLight) ? Mathf.Clamp(vitaFireLight, 50, 300) : 100;
            int vitaFireColour, vitaTorchReach;
            VitaFireColour = int.TryParse(GetData(sectionVideo, "VitaFireTone"), out vitaFireColour) ? Mathf.Clamp(vitaFireColour, 0, 3) : 0;
            VitaTorchReach = int.TryParse(GetData(sectionVideo, "VitaTorchReach"), out vitaTorchReach) ? Mathf.Clamp(vitaTorchReach, 3, 20) : 6;
            int vitaFarThin;
            VitaFarThin = int.TryParse(GetData(sectionVideo, "VitaFarThin"), out vitaFarThin) ? Mathf.Clamp(vitaFarThin, 0, 8) : 4;
            int vitaQuickTime;
            VitaQuickTime = int.TryParse(GetData(sectionVideo, "VitaQuickTime"), out vitaQuickTime) ? Mathf.Clamp(vitaQuickTime, 0, 2) : 0;
            int vitaHudMode;
            VitaHudMode = int.TryParse(GetData(sectionVideo, "VitaHudMode"), out vitaHudMode) ? Mathf.Clamp(vitaHudMode, 0, 2) : 2;
            // Saved as VitaDpadUpTravelMap since the default became the automap: the old key held everyone's old default
            VitaDpadUpAutomap = GetData(sectionVideo, "VitaDpadUpTravelMap") != "True";
            VitaTouchScreen = GetData(sectionVideo, "VitaTouchScreen") != "False";
            VitaQuickSpell = GetData(sectionVideo, "VitaQuickSpell") ?? "";
            VitaHotkeys = GetData(sectionVideo, "VitaHotkeys") ?? "";
#if !VITA_MODS
            // No-mods alpha (vita/nomods.txt): no mod is in the build, whatever an older ini says
            VitaLowPolyTrees = VitaDynamicSkies = VitaBasicRoads = VitaLoadScreenArt = VitaWindmills = VitaDragonRider = VitaTravelOptions = false;
            VitaWorldOfDaggerfall = VitaWodTerrain = VitaSnowlessSwampJungle = VitaWorldOfDaggerfallBiomes = VitaDistantTerrain = VitaDistantTerrainReference = false;
            VitaBeautifulCities = VitaBeautifulVillages = VitaFindingMyReligion = VitaFixedDesertArchitecture = VitaFixedDungeonExteriors = false;
            VitaDungeonVariety = VitaRedguards = VitaExpandedTextures = VitaRmbResourcePack = VitaDiep = VitaNewPaintings = VitaHarvestableCrops = false;
#endif
#endif
            DungeonLightShadows = GetBool(sectionVideo, "DungeonLightShadows");
            InteriorLightShadows = GetBool(sectionVideo, "InteriorLightShadows");
            ExteriorLightShadows = GetBool(sectionVideo, "ExteriorLightShadows");
            AmbientLitInteriors = GetBool(sectionVideo, "AmbientLitInteriors");
            MobileNPCShadows = GetBool(sectionVideo, "MobileNPCShadows");
            GeneralBillboardShadows = GetBool(sectionVideo, "GeneralBillboardShadows");
            NatureBillboardShadows = GetBool(sectionVideo, "NatureBillboardShadows");
            DungeonShadowDistance = GetFloat(sectionVideo, "DungeonShadowDistance", 0.1f, 50.0f);
            InteriorShadowDistance = GetFloat(sectionVideo, "InteriorShadowDistance", 0.1f, 50.0f);
            ExteriorShadowDistance = GetFloat(sectionVideo, "ExteriorShadowDistance", 0.1f, 150.0f);
            EnableTextureArrays = GetBool(sectionVideo, "EnableTextureArrays");
            EnableObjectCulling = GetBool(sectionVideo, "EnableObjectCulling");
            RandomDungeonTextures = GetInt(sectionVideo, "RandomDungeonTextures", 0, 4);

            AntialiasingMethod = GetInt(sectionEffects, "AntialiasingMethod", 0, 3);
            AntialiasingFXAAFastMode = GetBool(sectionEffects, "AntialiasingFXAAFastMode");
            AntialiasingSMAAQuality = GetInt(sectionEffects, "AntialiasingSMAAQuality", 0, 2);
            AntialiasingTAASharpness = GetFloat(sectionEffects, "AntialiasingTAASharpness", 0.0f, 3.0f);
            AmbientOcclusionEnable = GetBool(sectionEffects, "AmbientOcclusionEnable");
            AmbientOcclusionMethod = GetInt(sectionEffects, "AmbientOcclusionMethod", 0, 1);
            AmbientOcclusionIntensity = GetFloat(sectionEffects, "AmbientOcclusionIntensity", 0.0f, 4.0f);
            AmbientOcclusionThickness = GetFloat(sectionEffects, "AmbientOcclusionThickness", 1.0f, 10.0f);
            AmbientOcclusionRadius = GetFloat(sectionEffects, "AmbientOcclusionRadius", 0.0f, 2.0f);
            AmbientOcclusionQuality = GetInt(sectionEffects, "AmbientOcclusionQuality", 0, 5);
            BloomEnable = GetBool(sectionEffects, "BloomEnable");
            BloomIntensity = GetFloat(sectionEffects, "BloomIntensity", 0, 50);
            BloomThreshold = GetFloat(sectionEffects, "BloomThreshold", 0.1f, 10);
            BloomDiffusion = GetFloat(sectionEffects, "BloomDiffusion", 1, 10);
            BloomFastMode = GetBool(sectionEffects, "BloomFastMode");
            MotionBlurEnable = GetBool(sectionEffects, "MotionBlurEnable");
            MotionBlurShutterAngle = GetInt(sectionEffects, "MotionBlurShutterAngle", 0, 360);
            MotionBlurSampleCount = GetInt(sectionEffects, "MotionBlurSampleCount", 4, 32);
            VignetteEnable = GetBool(sectionEffects, "VignetteEnable");
            VignetteIntensity = GetFloat(sectionEffects, "VignetteIntensity", 0.0f, 1.0f);
            VignetteSmoothness = GetFloat(sectionEffects, "VignetteSmoothness", 0.0f, 1.0f);
            VignetteRoundness = GetFloat(sectionEffects, "VignetteRoundness", 0.0f, 1.0f);
            VignetteRounded = GetBool(sectionEffects, "VignetteRounded");
            DepthOfFieldEnable = GetBool(sectionEffects, "DepthOfFieldEnable");
            DepthOfFieldFocusDistance = GetFloat(sectionEffects, "DepthOfFieldFocusDistance", 0.1f, 100.0f);
            DepthOfFieldAperture = GetFloat(sectionEffects, "DepthOfFieldAperture", 0.1f, 32.0f);
            DepthOfFieldFocalLength = GetInt(sectionEffects, "DepthOfFieldFocalLength", 0, 300);
            DepthOfFieldMaxBlurSize = GetInt(sectionEffects, "DepthOfFieldMaxBlurSize", 0, 3);
            DitherEnable = GetBool(sectionEffects, "DitherEnable");
            ColorBoostEnable = GetBool(sectionEffects, "ColorBoostEnable");
            ColorBoostRadius = GetFloat(sectionEffects, "ColorBoostRadius", 0.1f, 50);
            ColorBoostIntensity = GetFloat(sectionEffects, "ColorBoostIntensity", 0.0f, 1.0f);
            ColorBoostDungeonScale = GetFloat(sectionEffects, "ColorBoostDungeonScale", 0.0f, 8.0f);
            ColorBoostExteriorScale = GetFloat(sectionEffects, "ColorBoostExteriorScale", 0.0f, 8.0f);
            ColorBoostInteriorScale = GetFloat(sectionEffects, "ColorBoostInteriorScale", 0.0f, 8.0f);
            ColorBoostDungeonFalloff = GetFloat(sectionEffects, "ColorBoostDungeonFalloff", 0.0f, 8.0f);

            SoundFont = GetString(sectionAudio, "SoundFont");
            AlternateMusic = GetBool(sectionAudio, "AlternateMusic");

            PlayerNudity = GetBool(sectionChildGuard, "PlayerNudity");

            ShowOptionsAtStart = GetBool(sectionGUI, "ShowOptionsAtStart");
            GUIFilterMode = GetInt(sectionGUI, "GUIFilterMode", 0, 2);
            VideoFilterMode = GetInt(sectionGUI, "VideoFilterMode");
            Crosshair = GetBool(sectionGUI, "Crosshair");
            InteractionModeIcon = GetString(sectionGUI, "InteractionModeIcon");
            SwapHealthAndFatigueColors = GetBool(sectionGUI, "SwapHealthAndFatigueColors");
            DimAlphaStrength = GetFloat(sectionGUI, "DimAlphaStrength", 0, 1);
            EnableToolTips = GetBool(sectionGUI, "EnableToolTips");
            ToolTipDelayInSeconds = GetFloat(sectionGUI, "ToolTipDelayInSeconds", 0, 10);
            ToolTipBackgroundColor = GetColor(sectionGUI, "ToolTipBackgroundColor", DaggerfallUI.DaggerfallUnityDefaultToolTipBackgroundColor);
            ToolTipTextColor = GetColor(sectionGUI, "ToolTipTextColor", DaggerfallUI.DaggerfallUnityDefaultToolTipTextColor);
            EnableInventoryInfoPanel = GetBool(sectionGUI, "EnableInventoryInfoPanel");
            EnableEnhancedItemLists = GetBool(sectionGUI, "EnableEnhancedItemLists");
            EnableModernConversationStyleInTalkWindow = GetBool(sectionGUI, "EnableModernConversationStyleInTalkWindow");
            IconsPositioningScheme = GetString(sectionGUI, "IconsPositioningScheme");
            HelmAndShieldMaterialDisplay = GetInt(sectionGUI, "HelmAndShieldMaterialDisplay", 0, 3);            
            ShopQualityPresentation = GetInt(sectionGUI, "ShopQualityPresentation", 0, 2);
            ShopQualityHUDDelay = GetInt(sectionGUI, "ShopQualityHUDDelay", 1, 10);
            ShowQuestJournalClocksAsCountdown = GetBool(sectionGUI, "ShowQuestJournalClocksAsCountdown");
            AccelerateUICopyTexture = GetBool(sectionGUI, "AccelerateUICopyTexture");
            EnableVitalsIndicators = GetBool(sectionGUI, "EnableVitalsIndicators");
            SDFFontRendering = GetBool(sectionGUI, "SDFFontRendering");
            EnableGeographicBackgrounds = GetBool(sectionGUI, "EnableGeographicBackgrounds");
            EnableArrowCounter = GetBool(sectionGUI, "EnableArrowCounter");
            DungeonExitWagonPrompt = GetBool(sectionGUI, "DungeonExitWagonPrompt");
            TravelMapLocationsOutline = GetBool(sectionGUI, "TravelMapLocationsOutline");
            IllegalRestWarning = GetBool(sectionGUI, "IllegalRestWarning");
            LargeHUD = GetBool(sectionGUI, "LargeHUD");
            LargeHUDDocked = GetBool(sectionGUI, "LargeHUDDocked");
            LargeHUDUndockedScale = GetFloat(sectionGUI, "LargeHUDUndockedScale", 0.25f, 2.0f);
            LargeHUDUndockedAlignment = GetInt(sectionGUI, "LargeHUDUndockedAlignment", 0, 3);
            LargeHUDUndockedOffsetWeapon = GetBool(sectionGUI, "LargeHUDUndockedOffsetWeapon");
            LargeHUDOffsetHorse = GetBool(sectionGUI, "LargeHUDOffsetHorse");
            CanDropQuestItems = GetBool(sectionGUI, "CanDropQuestItems");
            EnableQuestDebugger = GetBool(sectionGUI, "EnableQuestDebugger");
            QuestRumorWeight = GetInt(sectionGUI, "QuestRumorWeight", 1, 100);
            DisableEnemyDeathAlert = GetBool(sectionGUI, "DisableEnemyDeathAlert");
            HideLoginName = GetBool(sectionGUI, "HideLoginName");

            MeleeAttackDetection = GetInt(sectionMeleeAttacks, "MeleeAttackDetection", 0, 1);
            MeleeAttackFriendlyProtection = GetBool(sectionMeleeAttacks, "MeleeAttackFriendlyProtection");

            EnableSpellLighting = GetBool(sectionSpells, "EnableSpellLighting");
            EnableSpellShadows = GetBool(sectionSpells, "EnableSpellShadows");

            InvertMouseVertical = GetBool(sectionControls, "InvertMouseVertical");
            MouseLookSmoothingFactor = GetFloat(sectionControls, "MouseLookSmoothingFactor", 0.0f, 0.9f);
            MouseLookSensitivity = GetFloat(sectionControls, "MouseLookSensitivity", 0.1f, 16.0f);
            JoystickLookSensitivity = GetFloat(sectionControls, "JoystickLookSensitivity", 0.1f, 4.0f);
            JoystickCursorSensitivity = GetFloat(sectionControls, "JoystickCursorSensitivity", 0.1f, 5.0f);
            JoystickMovementThreshold = GetFloat(sectionControls, "JoystickMovementThreshold", 0.0f, 1.0f);
            MovementAcceleration = GetBool(sectionControls, "MovementAcceleration");
            JoystickDeadzone = GetFloat(sectionControls, "JoystickDeadzone", 0.001f, 1.0f);
            EnableController = GetBool(sectionControls, "EnableController");
            ToggleSneak = GetBool(sectionControls, "ToggleSneak");
            ToggleRun = GetBool(sectionControls, "ToggleRun");
            HeadBobbing = GetBool(sectionControls, "HeadBobbing");
            Handedness = GetInt(sectionControls, "Handedness", 0, 3);
            WeaponAttackThreshold = GetFloat(sectionControls, "WeaponAttackThreshold", 0.001f, 1.0f);
            //WeaponSensitivity = GetFloat(sectionControls, "WeaponSensitivity", 0.1f, 10.0f);
            WeaponSwingMode = GetInt(sectionControls, "WeaponSwingMode", 0, 2);
            CameraRecoilStrength = GetInt(sectionControls, "CameraRecoilStrength", 0, 4);
            SoundVolume = GetFloat(sectionControls, "SoundVolume", 0f, 1.0f);
            MusicVolume = GetFloat(sectionControls, "MusicVolume", 0f, 1.0f);
            InstantRepairs = GetBool(sectionControls, "InstantRepairs");
            AllowMagicRepairs = GetBool(sectionControls, "AllowMagicRepairs");
            BowDrawback = GetBool(sectionControls, "BowDrawback");

            AutomapNumberOfDungeons = GetInt(sectionMap, "AutomapNumberOfDungeons", 0, 100);
            AutomapDisableMicroMap = GetBool(sectionMap, "AutomapDisableMicroMap");
            AutomapRememberSliceLevel = GetBool(sectionMap, "AutomapRememberSliceLevel");
            AutomapAlwaysMaxOutSliceLevel = GetBool(sectionMap, "AutomapAlwaysMaxOutSliceLevel");            
            ExteriorMapDefaultZoomLevel = GetFloat(sectionMap, "ExteriorMapDefaultZoomLevel", 4, 31);
            ExteriorMapResetZoomLevelOnNewLocation = GetBool(sectionMap, "ExteriorMapResetZoomLevelOnNewLocation");
            AutomapTempleColor = GetColor(sectionMap, "AutomapTempleColor", DaggerfallUI.DaggerfallDefaultTempleAutomapColor);
            AutomapShopColor = GetColor(sectionMap, "AutomapShopColor", DaggerfallUI.DaggerfallDefaultShopAutomapColor);
            AutomapTavernColor = GetColor(sectionMap, "AutomapTavernColor", DaggerfallUI.DaggerfallDefaultTavernAutomapColor);
            AutomapHouseColor = GetColor(sectionMap, "AutomapHouseColor", DaggerfallUI.DaggerfallDefaultHouseAutomapColor);
            DungeonMicMapQoL = GetBool(sectionMap, "DungeonMicMapQoL");
            DunMicMapInnerColor = GetColor(sectionMap, "DunMicMapInnerColor", DaggerfallUI.DaggerfallDefaultMicMapInnerQoLColor);
            DunMicMapBorderColor = GetColor(sectionMap, "DunMicMapBorderColor", DaggerfallUI.DaggerfallDefaultMicMapBorderQoLColor);

            StartCellX = GetInt(sectionStartup, "StartCellX", 2, 997);
            StartCellY = GetInt(sectionStartup, "StartCellY", 2, 497);
            StartInDungeon = GetBool(sectionStartup, "StartInDungeon");

#if UNITY_PSP2
            TerrainDistance = GetInt(sectionExperimental, "TerrainDistance", 1, VitaMaxTerrainDistance);
#else
            TerrainDistance = GetInt(sectionExperimental, "TerrainDistance", 1, 4);
#endif
            TerrainHeightmapPixelError = GetFloat(sectionExperimental, "TerrainHeightmapPixelError", 1, 10);
            SmallerDungeons = GetBool(sectionExperimental, "SmallerDungeons");
            AssetCacheThreshold = GetInt(sectionExperimental, "AssetCacheThreshold", 0, 120);
            DungeonsPoolSizeTarget = GetInt(sectionExperimental, "DungeonsPoolSizeTarget", 0, 999);

            LypyL_GameConsole = GetBool(sectionEnhancements, "LypyL_GameConsole");
            LypyL_ModSystem = GetBool(sectionEnhancements, "LypyL_ModSystem");
            AssetInjection = GetBool(sectionEnhancements, "AssetInjection");
            CompressModdedTextures = GetBool(sectionEnhancements, "CompressModdedTextures");
            NearDeathWarning = GetBool(sectionEnhancements, "NearDeathWarning");
            AlternateRandomEnemySelection = GetBool(sectionEnhancements, "AlternateRandomEnemySelection");
            AdvancedClimbing = GetBool(sectionEnhancements, "AdvancedClimbing");
            DungeonAmbientLightScale = GetFloat(sectionEnhancements, "DungeonAmbientLightScale", 0.0f, 1.0f);
            NightAmbientLightScale = GetFloat(sectionEnhancements, "NightAmbientLightScale", 0.0f, 1.0f);
            PlayerTorchLightScale = GetFloat(sectionEnhancements, "PlayerTorchLightScale", 0.0f, 1.0f);
            PlayerTorchFromItems = GetBool(sectionEnhancements, "PlayerTorchFromItems");
            CombatVoices = GetBool(sectionEnhancements, "CombatVoices");
            EnemyInfighting = GetBool(sectionEnhancements, "EnemyInfighting");
            EnhancedCombatAI = GetBool(sectionEnhancements, "EnhancedCombatAI");
            GuildQuestListBox = GetBool(sectionEnhancements, "GuildQuestListBox");
            BowLeftHandWithSwitching = GetBool(sectionEnhancements, "BowLeftHandWithSwitching");
            LoiterLimitInHours = GetInt(sectionEnhancements, "LoiterLimitInHours");

            // Load action key names for controllers
            LoadControllerActionKeyNames();

        }

        /// <summary>
        /// Save live properties back to settings.ini.
        /// </summary>
        public void SaveSettings()
        {
            // Write property cache to ini data
            if (DaggerfallUnityApplication.IsPortableInstall)
            {
                // Save relative paths
                SetString(sectionDaggerfall, "MyDaggerfallPath", GetPortablePath(AppDomain.CurrentDomain.BaseDirectory, MyDaggerfallPath));
                SetString(sectionDaggerfall, "MyDaggerfallUnitySavePath", GetPortablePath(AppDomain.CurrentDomain.BaseDirectory, MyDaggerfallUnitySavePath));
                SetString(sectionDaggerfall, "MyDaggerfallUnityScreenshotsPath", GetPortablePath(AppDomain.CurrentDomain.BaseDirectory,MyDaggerfallUnityScreenshotsPath));
            }
            else
            {
                SetString(sectionDaggerfall, "MyDaggerfallPath", MyDaggerfallPath);
                SetString(sectionDaggerfall, "MyDaggerfallUnitySavePath", MyDaggerfallUnitySavePath);
                SetString(sectionDaggerfall, "MyDaggerfallUnityScreenshotsPath", MyDaggerfallUnityScreenshotsPath);
            }

            SetInt(sectionVideo, "ResolutionWidth", ResolutionWidth);
            SetInt(sectionVideo, "ResolutionHeight", ResolutionHeight);
            SetInt(sectionVideo, "RetroRenderingMode", RetroRenderingMode);
            SetInt(sectionVideo, "PostProcessingInRetroMode", PostProcessingInRetroMode);
            SetBool(sectionVideo, "UseMipMapsInRetroMode", UseMipMapsInRetroMode);
            SetInt(sectionVideo, "RetroModeAspectCorrection", RetroModeAspectCorrection);
            SetInt(sectionVideo, "PalettizationLUTShift", PalettizationLUTShift);
            SetBool(sectionVideo, "VSync", VSync);
            SetInt(sectionVideo, "VSyncRate", VSyncRate);
            SetInt(sectionVideo, "TargetFrameRate", TargetFrameRate);
            SetBool(sectionVideo, "Fullscreen", Fullscreen);
            SetBool(sectionVideo, "ExclusiveFullscreen", ExclusiveFullscreen);
            SetBool(sectionVideo, "RunInBackground", RunInBackground);
            SetInt(sectionVideo, "FieldOfView", FieldOfView);
            SetInt(sectionVideo, "MainFilterMode", MainFilterMode);
            SetInt(sectionVideo, "ShadowResolutionMode", ShadowResolutionMode);
            SetInt(sectionVideo, "QualityLevel", QualityLevel);
#if UNITY_PSP2
            SetInt(sectionVideo, "VitaTextureLimit", VitaTextureLimit);
            SetBool(sectionVideo, "VitaCulling", VitaCulling);
            SetBool(sectionVideo, "VitaTerrainGrid2x2", VitaTerrainGrid2x2);
            SetBool(sectionVideo, "VitaStaticBatching", VitaStaticBatching);
            SetBool(sectionVideo, "VitaLowPolyTrees", VitaLowPolyTrees);
            SetInt(sectionVideo, "VitaCityMerge", VitaCityMerge);
            SetInt(sectionVideo, "VitaTownDistance", VitaTownDistance);
            SetInt(sectionVideo, "VitaFogDistance", VitaFogDistance);
            SetBool(sectionVideo, "VitaSyncGuard", VitaSyncGuard);
            SetBool(sectionVideo, "VitaPinAudioThread", VitaPinAudioThread);
            SetBool(sectionVideo, "VitaExteriorLowRes", VitaExteriorLowRes);
            SetInt(sectionVideo, "VitaPixelLights", VitaPixelLights);
            SetInt(sectionVideo, "VitaGpuMode", VitaGpuMode);
            SetInt(sectionVideo, "VitaFrameLimit", VitaFrameLimit);
            SetBool(sectionVideo, "VitaAtlas", VitaAtlas);
            SetBool(sectionVideo, "VitaFlatBatch", VitaFlatBatch);
            SetBool(sectionVideo, "VitaModelBatch", VitaModelBatch);
            SetBool(sectionVideo, "VitaDynamicSkies", VitaDynamicSkies);
            SetBool(sectionVideo, "VitaBasicRoads", VitaBasicRoads);
            SetBool(sectionVideo, "VitaLoadScreenArt", VitaLoadScreenArt);
            SetBool(sectionVideo, "VitaWindmills", VitaWindmills);
            SetBool(sectionVideo, "VitaDragonRider", VitaDragonRider);
            SetBool(sectionVideo, "VitaTravelOptions", VitaTravelOptions);
            SetBool(sectionVideo, "VitaWorldOfDaggerfall", VitaWorldOfDaggerfall);
            SetBool(sectionVideo, "VitaWodTerrain", VitaWodTerrain);
            SetBool(sectionVideo, "VitaSnowlessSwampJungle", VitaSnowlessSwampJungle);
            SetBool(sectionVideo, "VitaDungeonVariety", VitaDungeonVariety);
            SetBool(sectionVideo, "VitaWorldOfDaggerfallBiomes", VitaWorldOfDaggerfallBiomes);
            SetBool(sectionVideo, "VitaDistantTerrain", VitaDistantTerrain);
            SetBool(sectionVideo, "VitaDistantTerrainReference", VitaDistantTerrainReference);
            SetBool(sectionVideo, "VitaBeautifulCities", VitaBeautifulCities);
            SetBool(sectionVideo, "VitaBeautifulVillages", VitaBeautifulVillages);
            SetBool(sectionVideo, "VitaFindingMyReligion", VitaFindingMyReligion);
            SetBool(sectionVideo, "VitaFixedDesertArchitecture", VitaFixedDesertArchitecture);
            SetBool(sectionVideo, "VitaFixedDungeonExteriors", VitaFixedDungeonExteriors);
            SetBool(sectionVideo, "VitaRedguards", VitaRedguards);
            SetBool(sectionVideo, "VitaExpandedTextures", VitaExpandedTextures);
            SetBool(sectionVideo, "VitaRmbResourcePack", VitaRmbResourcePack);
            SetBool(sectionVideo, "VitaDiep", VitaDiep);
            SetBool(sectionVideo, "VitaNewPaintings", VitaNewPaintings);
            SetBool(sectionVideo, "VitaHarvestableCrops", VitaHarvestableCrops);
            SetInt(sectionVideo, "VitaFireLevel", VitaFireLight);
            SetInt(sectionVideo, "VitaFireTone", VitaFireColour);
            SetInt(sectionVideo, "VitaTorchReach", VitaTorchReach);
            SetInt(sectionVideo, "VitaFarThin", VitaFarThin);
            SetInt(sectionVideo, "VitaQuickTime", VitaQuickTime);
            SetInt(sectionVideo, "VitaHudMode", VitaHudMode);
            SetBool(sectionVideo, "VitaDpadUpTravelMap", !VitaDpadUpAutomap);
            SetBool(sectionVideo, "VitaTouchScreen", VitaTouchScreen);
            SetString(sectionVideo, "VitaQuickSpell", VitaQuickSpell ?? "");
            SetString(sectionVideo, "VitaHotkeys", VitaHotkeys ?? "");
#endif
            SetBool(sectionVideo, "DungeonLightShadows", DungeonLightShadows);
            SetBool(sectionVideo, "InteriorLightShadows", InteriorLightShadows);
            SetBool(sectionVideo, "ExteriorLightShadows", ExteriorLightShadows);
            SetBool(sectionVideo, "AmbientLitInteriors", AmbientLitInteriors);
            SetBool(sectionVideo, "MobileNPCShadows", MobileNPCShadows);
            SetBool(sectionVideo, "GeneralBillboardShadows", GeneralBillboardShadows);
            SetBool(sectionVideo, "NatureBillboardShadows", NatureBillboardShadows);
            SetFloat(sectionVideo, "DungeonShadowDistance", DungeonShadowDistance);
            SetFloat(sectionVideo, "InteriorShadowDistance", InteriorShadowDistance);
            SetFloat(sectionVideo, "ExteriorShadowDistance", ExteriorShadowDistance);
            SetBool(sectionVideo, "EnableTextureArrays", EnableTextureArrays);
            SetBool(sectionVideo, "EnableObjectCulling", EnableObjectCulling);
            SetInt(sectionVideo, "RandomDungeonTextures", RandomDungeonTextures);

            SetInt(sectionEffects, "AntialiasingMethod", AntialiasingMethod);
            SetBool(sectionEffects, "AntialiasingFXAAFastMode", AntialiasingFXAAFastMode);
            SetInt(sectionEffects, "AntialiasingSMAAQuality", AntialiasingSMAAQuality);
            SetFloat(sectionEffects, "AntialiasingTAASharpness", AntialiasingTAASharpness);
            SetBool(sectionEffects, "AmbientOcclusionEnable", AmbientOcclusionEnable);
            SetInt(sectionEffects, "AmbientOcclusionMethod", AmbientOcclusionMethod);
            SetFloat(sectionEffects, "AmbientOcclusionIntensity", AmbientOcclusionIntensity);
            SetFloat(sectionEffects, "AmbientOcclusionThickness", AmbientOcclusionThickness);
            SetFloat(sectionEffects, "AmbientOcclusionRadius", AmbientOcclusionRadius);
            SetInt(sectionEffects, "AmbientOcclusionQuality", AmbientOcclusionQuality);
            SetBool(sectionEffects, "BloomEnable", BloomEnable);
            SetFloat(sectionEffects, "BloomIntensity", BloomIntensity);
            SetFloat(sectionEffects, "BloomThreshold", BloomThreshold);
            SetFloat(sectionEffects, "BloomDiffusion", BloomDiffusion);
            SetBool(sectionEffects, "BloomFastMode", BloomFastMode);
            SetBool(sectionEffects, "MotionBlurEnable", MotionBlurEnable);
            SetInt(sectionEffects, "MotionBlurShutterAngle", MotionBlurShutterAngle);
            SetInt(sectionEffects, "MotionBlurSampleCount", MotionBlurSampleCount);
            SetBool(sectionEffects, "VignetteEnable", VignetteEnable);
            SetFloat(sectionEffects, "VignetteIntensity", VignetteIntensity);
            SetFloat(sectionEffects, "VignetteSmoothness", VignetteSmoothness);
            SetFloat(sectionEffects, "VignetteRoundness", VignetteRoundness);
            SetBool(sectionEffects, "VignetteRounded", VignetteRounded);
            SetBool(sectionEffects, "DepthOfFieldEnable", DepthOfFieldEnable);
            SetFloat(sectionEffects, "DepthOfFieldFocusDistance", DepthOfFieldFocusDistance);
            SetFloat(sectionEffects, "DepthOfFieldAperture", DepthOfFieldAperture);
            SetInt(sectionEffects, "DepthOfFieldFocalLength", DepthOfFieldFocalLength);
            SetInt(sectionEffects, "DepthOfFieldMaxBlurSize", DepthOfFieldMaxBlurSize);
            SetBool(sectionEffects, "DitherEnable", DitherEnable);
            SetBool(sectionEffects, "ColorBoostEnable", ColorBoostEnable);
            SetFloat(sectionEffects, "ColorBoostRadius", ColorBoostRadius);
            SetFloat(sectionEffects, "ColorBoostIntensity", ColorBoostIntensity);
            SetFloat(sectionEffects, "ColorBoostDungeonScale", ColorBoostDungeonScale);
            SetFloat(sectionEffects, "ColorBoostExteriorScale", ColorBoostExteriorScale);
            SetFloat(sectionEffects, "ColorBoostInteriorScale", ColorBoostInteriorScale);
            SetFloat(sectionEffects, "ColorBoostDungeonFalloff", ColorBoostDungeonFalloff);

            SetString(sectionAudio, "SoundFont", SoundFont);
            SetBool(sectionAudio, "AlternateMusic", AlternateMusic);

            SetBool(sectionChildGuard, "PlayerNudity", PlayerNudity);

            SetBool(sectionGUI, "ShowOptionsAtStart", ShowOptionsAtStart);
            SetInt(sectionGUI, "GUIFilterMode", GUIFilterMode);
            SetInt(sectionGUI, "VideoFilterMode", VideoFilterMode);
            SetBool(sectionGUI, "Crosshair", Crosshair);
            SetString(sectionGUI, "InteractionModeIcon", InteractionModeIcon);
            SetBool(sectionGUI, "SwapHealthAndFatigueColors", SwapHealthAndFatigueColors);
            SetFloat(sectionGUI, "DimAlphaStrength", DimAlphaStrength);
            SetBool(sectionGUI, "EnableToolTips", EnableToolTips);
            SetFloat(sectionGUI, "ToolTipDelayInSeconds", ToolTipDelayInSeconds);
            SetColor(sectionGUI, "ToolTipBackgroundColor", ToolTipBackgroundColor);
            SetColor(sectionGUI, "ToolTipTextColor", ToolTipTextColor);
            SetBool(sectionGUI, "EnableInventoryInfoPanel", EnableInventoryInfoPanel);
            SetBool(sectionGUI, "EnableEnhancedItemLists", EnableEnhancedItemLists);
            SetBool(sectionGUI, "EnableModernConversationStyleInTalkWindow", EnableModernConversationStyleInTalkWindow);
            SetString(sectionGUI, "IconsPositioningScheme", IconsPositioningScheme);
            SetInt(sectionGUI, "HelmAndShieldMaterialDisplay", HelmAndShieldMaterialDisplay);
            SetInt(sectionGUI, "ShopQualityPresentation", ShopQualityPresentation);
            SetInt(sectionGUI, "ShopQualityHUDDelay", ShopQualityHUDDelay);
            SetBool(sectionGUI, "ShowQuestJournalClocksAsCountdown", ShowQuestJournalClocksAsCountdown);
            SetBool(sectionGUI, "AccelerateUICopyTexture", AccelerateUICopyTexture);
            SetBool(sectionGUI, "EnableVitalsIndicators", EnableVitalsIndicators);
            SetBool(sectionGUI, "SDFFontRendering", SDFFontRendering);
            SetBool(sectionGUI, "EnableGeographicBackgrounds", EnableGeographicBackgrounds);
            SetBool(sectionGUI, "EnableArrowCounter", EnableArrowCounter);
            SetBool(sectionGUI, "DungeonExitWagonPrompt", DungeonExitWagonPrompt);
            SetBool(sectionGUI, "TravelMapLocationsOutline", TravelMapLocationsOutline);
            SetBool(sectionGUI, "IllegalRestWarning", IllegalRestWarning);
            SetBool(sectionGUI, "LargeHUD", LargeHUD);
            SetBool(sectionGUI, "LargeHUDDocked", LargeHUDDocked);
            SetFloat(sectionGUI, "LargeHUDUndockedScale", LargeHUDUndockedScale);
            SetInt(sectionGUI, "LargeHUDUndockedAlignment", LargeHUDUndockedAlignment);
            SetBool(sectionGUI, "LargeHUDUndockedOffsetWeapon", LargeHUDUndockedOffsetWeapon);
            SetBool(sectionGUI, "LargeHUDOffsetHorse", LargeHUDOffsetHorse);
            SetBool(sectionGUI, "CanDropQuestItems", CanDropQuestItems);
            SetBool(sectionGUI, "EnableQuestDebugger", EnableQuestDebugger);
            SetInt(sectionGUI, "QuestRumorWeight", QuestRumorWeight);
            SetBool(sectionGUI, "DisableEnemyDeathAlert", DisableEnemyDeathAlert);
            SetBool(sectionGUI, "HideLoginName", HideLoginName);

            SetInt(sectionMeleeAttacks, "MeleeAttackDetection", MeleeAttackDetection);
            SetBool(sectionMeleeAttacks, "MeleeAttackFriendlyProtection", MeleeAttackFriendlyProtection);

            SetBool(sectionSpells, "EnableSpellLighting", EnableSpellLighting);
            SetBool(sectionSpells, "EnableSpellShadows", EnableSpellShadows);

            SetBool(sectionControls, "InvertMouseVertical", InvertMouseVertical);
            SetFloat(sectionControls, "MouseLookSmoothingFactor", MouseLookSmoothingFactor);
            SetFloat(sectionControls, "MouseLookSensitivity", MouseLookSensitivity);
            SetFloat(sectionControls, "JoystickLookSensitivity", JoystickLookSensitivity);
            SetFloat(sectionControls, "JoystickCursorSensitivity", JoystickCursorSensitivity);
            SetFloat(sectionControls, "JoystickMovementThreshold", JoystickMovementThreshold);
            SetBool(sectionControls, "MovementAcceleration", MovementAcceleration);
            SetFloat(sectionControls, "JoystickDeadzone", JoystickDeadzone);
            SetBool(sectionControls, "EnableController", EnableController);
            SetBool(sectionControls, "ToggleSneak", ToggleSneak);
            SetBool(sectionControls, "ToggleRun", ToggleRun);
            SetBool(sectionControls, "HeadBobbing", HeadBobbing);
            SetInt(sectionControls, "Handedness", Handedness);
            SetFloat(sectionControls, "WeaponAttackThreshold", WeaponAttackThreshold);
            //SetFloat(sectionControls, "WeaponSensitivity", WeaponSensitivity);
            SetInt(sectionControls, "WeaponSwingMode", WeaponSwingMode);
            SetInt(sectionControls, "CameraRecoilStrength", CameraRecoilStrength);
            SetFloat(sectionControls, "SoundVolume", SoundVolume);
            SetFloat(sectionControls, "MusicVolume", MusicVolume);
            SetBool(sectionControls, "InstantRepairs", InstantRepairs);
            SetBool(sectionControls, "AllowMagicRepairs", AllowMagicRepairs);
            SetBool(sectionControls, "BowDrawback", BowDrawback);

            SetInt(sectionMap, "AutomapNumberOfDungeons", AutomapNumberOfDungeons);
            SetColor(sectionMap, "AutomapTempleColor", AutomapTempleColor);
            SetColor(sectionMap, "AutomapShopColor", AutomapShopColor);
            SetColor(sectionMap, "AutomapTavernColor", AutomapTavernColor);
            SetColor(sectionMap, "AutomapHouseColor", AutomapHouseColor);
            SetBool(sectionMap, "DungeonMicMapQoL", DungeonMicMapQoL);
            SetColor(sectionMap, "DunMicMapInnerColor", DunMicMapInnerColor);
            SetColor(sectionMap, "DunMicMapBorderColor", DunMicMapBorderColor);

            SetInt(sectionStartup, "StartCellX", StartCellX);
            SetInt(sectionStartup, "StartCellY", StartCellY);
            SetBool(sectionStartup, "StartInDungeon", StartInDungeon);

            SetInt(sectionExperimental, "TerrainDistance", TerrainDistance);
            SetFloat(sectionExperimental, "TerrainHeightmapPixelError", TerrainHeightmapPixelError);
            SetBool(sectionExperimental, "SmallerDungeons", SmallerDungeons);
            SetInt(sectionExperimental, "AssetCacheThreshold", AssetCacheThreshold);
            SetInt(sectionExperimental, "DungeonsPoolSizeTarget", DungeonsPoolSizeTarget);

            SetBool(sectionEnhancements, "LypyL_GameConsole", LypyL_GameConsole);
            SetBool(sectionEnhancements, "LypyL_ModSystem", LypyL_ModSystem);
            SetBool(sectionEnhancements, "AssetInjection", AssetInjection);
            SetBool(sectionEnhancements, "CompressModdedTextures", CompressModdedTextures);
            SetBool(sectionEnhancements, "NearDeathWarning", NearDeathWarning);
            SetBool(sectionEnhancements, "AlternateRandomEnemySelection", AlternateRandomEnemySelection);
            SetBool(sectionEnhancements, "AdvancedClimbing", AdvancedClimbing);
            SetFloat(sectionEnhancements, "DungeonAmbientLightScale", DungeonAmbientLightScale);
            SetFloat(sectionEnhancements, "NightAmbientLightScale", NightAmbientLightScale);
            SetFloat(sectionEnhancements, "PlayerTorchLightScale", PlayerTorchLightScale);
            SetBool(sectionEnhancements, "PlayerTorchFromItems", PlayerTorchFromItems);
            SetBool(sectionEnhancements, "CombatVoices", CombatVoices);
            SetBool(sectionEnhancements, "EnemyInfighting", EnemyInfighting);
            SetBool(sectionEnhancements, "EnhancedCombatAI", EnhancedCombatAI);
            SetBool(sectionEnhancements, "GuildQuestListBox", GuildQuestListBox);
            SetBool(sectionEnhancements, "BowLeftHandWithSwitching", BowLeftHandWithSwitching);
            SetInt(sectionEnhancements, "LoiterLimitInHours", LoiterLimitInHours);

            // Write settings to persistent file
            WriteSettingsFile();
        }

        #endregion

        #region Private Methods

        string SettingsName(bool isBackup = false)
        {
            string name;
            if (string.IsNullOrEmpty(DistributionSuffix))
                name = settingsIniName;
            else
                name = string.Format(settingsDistIniName, DistributionSuffix);

            if (isBackup)
                name = Path.ChangeExtension(name, settingsBakExt);

            return name;
        }

        void CreateDefaultSettingsFile(string userIniPath)
        {
            // Load defaults.ini
            TextAsset asset = Resources.Load<TextAsset>(defaultsIniName);

            // Create file
            File.WriteAllBytes(userIniPath, asset.bytes);

            Debug.LogFormat("Creating new '{0}' at path '{1}'", SettingsName(), userIniPath);
        }

        void ReadSettingsFile()
        {
            // Load defaults.ini
            // This is required for fallback sync if everything else goes wrong
            TextAsset asset = Resources.Load<TextAsset>(defaultsIniName);
            MemoryStream stream = new MemoryStream(asset.bytes);
            StreamReader reader = new StreamReader(stream);
            defaultIniData = iniParser.ReadData(reader);
            reader.Close();

            // Must have settings.ini in persistent data path
            string userIniPath = Path.Combine(PersistentDataPath, SettingsName());
#if UNITY_PSP2
            bool createdIni = !File.Exists(userIniPath);
            if (createdIni)
#else
            if (!File.Exists(userIniPath))
#endif
                CreateDefaultSettingsFile(userIniPath);

            // Load settings.ini and try to handle exception
            // Failing to load settings at this stage might cause game to freeze at startup
            // First try backup from last good startup then fallback to defaults
            try
            {
                userIniData = iniParser.ReadFile(userIniPath);
            }
            catch (Exception)
            {
                Debug.Log("Error parsing settings.ini. Trying backup file.");
                string userIniBakPath = Path.Combine(PersistentDataPath, SettingsName(true));
                try
                {
                    userIniData = iniParser.ReadFile(userIniBakPath);
                }
                catch(Exception)
                {
                    Debug.Log("Error parsing settings backup. Restoring defaults.");
                    CreateDefaultSettingsFile(userIniPath);
                    userIniData = iniParser.ReadFile(userIniPath);
                }
            }

            // Log ini path in use
            Debug.LogFormat("Using '{0}' at path '{1}'", SettingsName(), userIniPath);

#if UNITY_PSP2
            // Vita first run: the classic button bar gives touch access to rest, transport, modes, etc.
            // Lowest-cost graphics: Fastest quality (no shadows), no light/spell shadows or spell lights, no texture arrays, nearest terrain
            if (createdIni)
            {
                userIniData[sectionGUI]["LargeHUD"] = "True";
                userIniData[sectionVideo]["QualityLevel"] = "0";
                userIniData[sectionVideo]["DungeonLightShadows"] = "False";
                userIniData[sectionVideo]["InteriorLightShadows"] = "False";
                userIniData[sectionVideo]["ExteriorLightShadows"] = "False";
                userIniData[sectionVideo]["EnableTextureArrays"] = "False";
                userIniData[sectionVideo]["RetroRenderingMode"] = "0";
                userIniData[sectionSpells]["EnableSpellLighting"] = "False";
                userIniData[sectionSpells]["EnableSpellShadows"] = "False";
                userIniData[sectionExperimental]["TerrainDistance"] = "1";
            }

#endif
            // Create a backup after successfully parsing ini data
            WriteSettingsFile(true);

            // Ensure user ini data in sync with default ini data
            SyncIniData();
        }

        void WriteSettingsFile(bool isBackup = false)
        {
            string name = SettingsName(isBackup);
            if (iniParser != null)
            {
                try
                {
                    string path = Path.Combine(PersistentDataPath, name);
#if UNITY_PSP2
                    VitaFile.Delete(path);
#endif
                    iniParser.WriteFile(path, userIniData);
                }
                catch
                {
                    Debug.LogFormat("Failed to write {0}", name);
                }
            }
        }

        void CreateDefaultActionKeyNamesFile(string userIniPath, string iniName)
        {
            // Load the ini file put into Resources folder at build time.
            TextAsset asset = Resources.Load<TextAsset>(iniName);

            // Convert to string with UTF8 encoding and create file with UTF8 encoding.
            // Needed to keep non-ASCII characters used by other languages than English.
            string iniText = System.Text.Encoding.UTF8.GetString(asset.bytes);
            File.WriteAllText(userIniPath, iniText, System.Text.Encoding.UTF8);

            Debug.LogFormat("Creating new '{0}' at path '{1}'", iniName, PersistentDataPath);
        }

        void LoadControllerActionKeyNames()
        {
            // Must have ControllerActionKeyNames.ini in persistent data path
            string controllerIniPath = Path.Combine(PersistentDataPath, controllerActionKeyNamesIniName);
            if (!File.Exists(controllerIniPath))
                CreateDefaultActionKeyNamesFile(controllerIniPath, controllerActionKeyNamesIniName);

            // Load controller key names from ini file
            IniData controllerIniData;
            controllerIniData = iniParser.ReadFile(controllerIniPath);

            // Store controller key names into dictionary
            ControllerActionKeyNames = controllerIniData.Global.ToDictionary(kd => kd.KeyName, kd => kd.Value);

            // Log ini path in use
            Debug.LogFormat("Using '{0}' at path '{1}'", controllerActionKeyNamesIniName, controllerIniPath);

            // Check if both ini file examples are present in the persistent data path.
            // If not, extract them from the Resources folder and create them in the persistent data path.

            controllerIniPath = Path.Combine(PersistentDataPath, controllerActionKeyNamesIniXBoxName);
            if (!File.Exists(controllerIniPath))
                CreateDefaultActionKeyNamesFile(controllerIniPath, controllerActionKeyNamesIniXBoxName);

            controllerIniPath = Path.Combine(PersistentDataPath, controllerActionKeyNamesIniDS4Name);
            if (!File.Exists(controllerIniPath))
                CreateDefaultActionKeyNamesFile(controllerIniPath, controllerActionKeyNamesIniDS4Name);
        }

        string GetData(string sectionName, string valueName)
        {
            try
            {
                if (userIniData != null)
                    return userIniData[sectionName][valueName];
                else
                    throw new Exception();
            }
            catch
            {
                if (defaultIniData != null)
                    return defaultIniData[sectionName][valueName];
                else
                    throw new Exception("GetData() could not find settings.ini or defaults.ini.");
            }
        }

        void SetData(string sectionName, string valueName, string valueData)
        {
            try
            {
                if (userIniData != null)
                    userIniData[sectionName][valueName] = valueData;
                else
                    throw new Exception();
            }
            catch
            {
                throw new Exception(string.Format("Failed to SetData() for value {0}.", valueName));
            }
        }

        string GetString(string sectionName, string valueName)
        {
            return GetData(sectionName, valueName);
        }

        void SetString(string sectionName, string valueName, string value)
        {
            SetData(sectionName, valueName, value);
        }

        bool GetBool(string sectionName, string valueName)
        {
            try
            {
                return bool.Parse(GetData(sectionName, valueName));
            }
            catch (Exception ex)
            {
                Debug.LogWarningFormat("GetBool() could not read value [{0}]{1}. Returning False. The exception was '{2}'.", sectionName, valueName, ex.Message);
                return false;
            }
        }

        void SetBool(string sectionName, string valueName, bool value)
        {
            SetData(sectionName, valueName, value.ToString());
        }

        int GetInt(string sectionName, string valueName)
        {
            try
            {
                return int.Parse(GetData(sectionName, valueName));
            }
            catch (Exception ex)
            {
                Debug.LogWarningFormat("GetInt() could not read value [{0}]{1}. Returning 0. The exception was '{2}'.", sectionName, valueName, ex.Message);
                return 0;
            }
        }

        int GetInt(string sectionName, string valueName, int min, int max)
        {
            try
            {
                int value = int.Parse(GetData(sectionName, valueName));
                return Mathf.Clamp(value, min, max);
            }
            catch (Exception ex)
            {
                Debug.LogWarningFormat("GetInt() could not read value [{0}]{1}. Returning {2}. The exception was '{3}'.", sectionName, valueName, min, ex.Message);
                return min;
            }
        }

        void SetInt(string sectionName, string valueName, int value)
        {
            SetData(sectionName, valueName, value.ToString());
        }

        float GetFloat(string sectionName, string valueName)
        {
            try
            {
                return float.Parse(GetData(sectionName, valueName), NumberStyles.Float, CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                Debug.LogWarningFormat("GetFloat() could not read value [{0}]{1}. Returning 0. The exception was '{2}'.", sectionName, valueName, ex.Message);
                return 0;
            }
        }

        float GetFloat(string sectionName, string valueName, float min, float max)
        {
            try
            {
                float value = float.Parse(GetData(sectionName, valueName), NumberStyles.Float, CultureInfo.InvariantCulture);
                return Mathf.Clamp(value, min, max);
            }
            catch (Exception ex)
            {
                Debug.LogWarningFormat("GetFloat() could not read value [{0}]{1}. Returning {2}. The exception was '{3}'.", sectionName, valueName, min, ex.Message);
                return min;
            }
        }

        void SetFloat(string sectionName, string valueName, float value)
        {
            SetData(sectionName, valueName, value.ToString(CultureInfo.InvariantCulture));
        }

        Color GetColor(string sectionName, string valueName, Color defaultColor)
        {
            try
            {
                string colorStr = GetData(sectionName, valueName);
                Color result = StringToColor(colorStr);
                return result;
            }
            catch (Exception ex)
            {
                Debug.LogWarningFormat("GetColor() could not read value [{0}]{1}. Returning {2}. The exception was '{3}'.", sectionName, valueName, defaultColor, ex.Message);
                return defaultColor;
            }
        }

        void SetColor(string sectionName, string valueName, Color value)
        {
            SetData(sectionName, valueName, ColorToString(value));
        }

        #endregion

        #region Custom Parsers

        string ColorToString(Color32 color)
        {
            return string.Format("{0:X02}{1:X02}{2:X02}{3:X02}", color.r, color.g, color.b, color.a);
        }

        Color32 StringToColor(string colorStr)
        {
            const string errorMsg = "Color must be in 32-bit RGBA format, e.g. black is 000000FF.";

            if (colorStr.Length != 8)
                throw new Exception(errorMsg);

            byte r = byte.Parse(colorStr.Substring(0, 2), NumberStyles.HexNumber);
            byte g = byte.Parse(colorStr.Substring(2, 2), NumberStyles.HexNumber);
            byte b = byte.Parse(colorStr.Substring(4, 2), NumberStyles.HexNumber);
            byte a = byte.Parse(colorStr.Substring(6, 2), NumberStyles.HexNumber);

            return new Color32(r, g, b, a);
        }

        #endregion

        #region Syncing

        void SyncIniData()
        {
            // Default and user settings must both be loaded
            if (defaultIniData == null || userIniData == null)
                return;

            // Sync sections
            AddSections(defaultIniData, userIniData);
            RemoveSections(defaultIniData, userIniData);

            // Sync settings
            foreach (var srcSection in defaultIniData.Sections)
            {
                SectionData dstSection = userIniData.Sections.GetSectionData(srcSection.SectionName);
                if (dstSection != null)
                {
                    AddSettings(srcSection, dstSection);
                    RemoveSettings(srcSection, dstSection);
                }
            }

            // Write updated settings
            WriteSettingsFile();
        }

        void AddSections(IniData srcData, IniData dstData)
        {
            // Must have data
            if (srcData == null || dstData == null)
                return;

            // Add any sections missing from source
            foreach (var section in srcData.Sections)
            {
                if (!dstData.Sections.ContainsSection(section.SectionName))
                {
                    Debug.Log("SettingsManager: Adding section " + section.SectionName);
                    dstData.Sections.AddSection(section.SectionName);
                }
            }
        }

        void RemoveSections(IniData srcData, IniData dstData)
        {
            // Must have data
            if (srcData == null || dstData == null)
                return;

            // Gather all sections not present in source
            List<string> sectionsToRemove = new List<string>();
            foreach (var section in dstData.Sections)
            {
                if (!srcData.Sections.ContainsSection(section.SectionName))
                    sectionsToRemove.Add(section.SectionName);
            }

            // Remove sections
            foreach (var name in sectionsToRemove)
            {
                Debug.Log("SettingsManager: Removing section " + name);
                dstData.Sections.RemoveSection(name);
            }
        }

        void AddSettings(SectionData srcSection, SectionData dstSection)
        {
            // Must have data
            if (srcSection == null || dstSection == null)
                return;

            // Add source keys missing in destination
            foreach (var key in srcSection.Keys)
            {
                if (!dstSection.Keys.ContainsKey(key.KeyName))
                {
                    Debug.Log("SettingsManager: Adding setting " + key.KeyName);
                    dstSection.Keys.AddKey(key);
                }
            }
        }

        void RemoveSettings(SectionData srcSection, SectionData dstSection)
        {
            // Must have data
            if (srcSection == null || dstSection == null)
                return;

            // Gather all keys missing in source
            List<string> keysToRemove = new List<string>();
            foreach (var key in dstSection.Keys)
            {
                if (!srcSection.Keys.ContainsKey(key.KeyName))
                    keysToRemove.Add(key.KeyName);
            }

            // Remove keys
            foreach(var name in keysToRemove)
            {
                Debug.Log("SettingsManager: Removing setting " + name);
                dstSection.Keys.RemoveKey(name);
            }
        }

        #endregion
    }
}
