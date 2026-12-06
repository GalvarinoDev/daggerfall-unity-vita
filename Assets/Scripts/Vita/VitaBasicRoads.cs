// Project:         Daggerfall Unity - PS Vita port
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
//
// BasicRoads mod (Hazelnut) built in: paints roads and dirt tracks onto the terrain (BasicRoads/BasicRoadsTexturing.cs).
// settings.ini [Video] VitaBasicRoads = True turns it on; it's off by default. The setting is read each time the game scene loads, so
// the setup wizard's Options page applies it without a restart. When off, upstream's DefaultTerrainTexturing is used and no path data
// is loaded. When on, it costs 1 MB of main memory (road and track maps from VitaMods/basicroads.pak) and CPU time only on terrain
// tiles a path crosses.

#if UNITY_PSP2 && VITA_MODS     // the mod's code (BasicRoads/) ships only in the VPK
using UnityEngine;
using UnityEngine.SceneManagement;
using DaggerfallWorkshop;
using DaggerfallWorkshop.Game.Utility;
using DaggerfallWorkshop.BasicRoads;

public static class VitaBasicRoads
{
    // The mod's defaults (modsettings.json): light smoothing of road surfaces on, rivers and streams off
    const bool smoothRoads = true;
    const bool riversAndStreams = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += (scene, mode) => { if (scene.buildIndex == SceneControl.GameSceneIndex) Apply(); };
    }

    static void Apply()
    {
        DaggerfallUnity dfUnity = DaggerfallUnity.Instance;
        bool installed = dfUnity.TerrainTexturing is BasicRoadsTexturing;
        if (DaggerfallUnity.Settings.VitaBasicRoads && !installed)
        {
            dfUnity.TerrainTexturing = new BasicRoadsTexturing(smoothRoads, riversAndStreams);
            Debug.Log("VitaBasicRoads: on");
        }
        else if (!DaggerfallUnity.Settings.VitaBasicRoads && installed)
        {
            dfUnity.TerrainTexturing = new DefaultTerrainTexturing();
            BasicRoadsTexturing.ReleasePathData();
            Debug.Log("VitaBasicRoads: off");
        }
    }
}
#endif
