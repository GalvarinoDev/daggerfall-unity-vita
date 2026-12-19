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
using System.Collections.Generic;
using DaggerfallConnect;
using DaggerfallConnect.Arena2;
using DaggerfallWorkshop.Utility.AssetInjection;
using DaggerfallWorkshop.Game;
using System.Linq;
using DaggerfallWorkshop.Game.Questing;

namespace DaggerfallWorkshop.Utility
{
    /// <summary>
    /// Helper for laying out RMB (city block) data in scene.
    /// </summary>
    public static class RMBLayout
    {

        #region Fields

        public const int RMBTilesPerBlock = 16;
        public const int RMBTilesPerTerrain = 128;
        public const float RMBSide = 4096f * MeshReader.GlobalScale;
        public const float RMBTileSide = 256f * MeshReader.GlobalScale;

        const float propsOffsetY = -4f;
        const float blockFlatsOffsetY = -6f;
        const float natureFlatsOffsetY = -2f;
        public const uint CityGateOpenModelID = 446;
        public const uint CityGateClosedModelID = 447;
        public const uint BulletinBoardModelID = 41739;

#if !UNITY_EDITOR
        private static int maxLocationCacheSize = 12;
#endif
        private static List<KeyValuePair<int, DFBlock[]>> locationCache = new List<KeyValuePair<int, DFBlock[]>>();

        /// <summary>Clear the location cache. Use if block data is changed dynamically.</summary>
        public static void ClearLocationCache()
        {
            locationCache.Clear();
        }

        #endregion

        #region Structures

        class BuildingPoolItem
        {
            public DFLocation.BuildingData buildingData;
            public bool used;
        }

        #endregion

        #region Layout Methods

        /// <summary>
        /// Gets the model scale vector, converting zeros to 1s if needed.
        /// </summary>
        /// <param name="obj">RmbBlock3dObjectRecord structure</param>
        /// <returns>Vector3 with the scaling factors</returns>
        public static Vector3 GetModelScaleVector(DFBlock.RmbBlock3dObjectRecord obj)
        {
            return new Vector3(obj.XScale == 0 ? 1 : obj.XScale, obj.YScale == 0 ? 1 : obj.YScale, obj.ZScale == 0 ? 1 : obj.ZScale);
        }

        /// <summary>
        /// Gets block data with validation.
        /// </summary>
        /// <param name="blockName">Block name.</param>
        /// <param name="blockDataOut">DFBlock data out.</param>
        /// <returns>True if validated and successful.</returns>
        public static bool GetBlockData(string blockName, out DFBlock blockDataOut)
        {
            blockDataOut = new DFBlock();

            // Validate
            if (string.IsNullOrEmpty(blockName))
                return false;
            if (!blockName.EndsWith(".RMB", StringComparison.InvariantCultureIgnoreCase))
                return false;
            DaggerfallUnity dfUnity = DaggerfallUnity.Instance;
            if (!dfUnity.IsReady)
                return false;

            // Get block data
            blockDataOut = dfUnity.ContentReader.BlockFileReader.GetBlock(blockName);

            return true;
        }

        /// <summary>
        /// Create base RMB block by name.
        /// </summary>
        /// <param name="blockName">Name of block.</param>
        /// <param name="layoutX">X coordinate in parent map layout.</param>
        /// <param name="layoutY">Y coordinate in parent map layout.</param>
        /// <param name="cloneFrom">Prefab to clone from.</param>
        /// <returns>Block GameObject.</returns>
        public static GameObject CreateBaseGameObject(string blockName, int layoutX, int layoutY, DaggerfallRMBBlock cloneFrom = null)
        {
            DFBlock blockData;
            return CreateBaseGameObject(blockName, layoutX, layoutY, out blockData, cloneFrom);
        }

        /// <summary>
        /// Create base RMB block by name and get back DFBlock data.
        /// </summary>
        /// <param name="blockName">Name of block.</param>
        /// <param name="layoutX">X coordinate in parent map layout.</param>
        /// <param name="layoutY">Y coordinate in parent map layout.</param>
        /// <param name="blockDataOut">DFBlock data out.</param>
        /// <param name="cloneFrom">Prefab to clone from.</param>
        /// <returns>Block GameObject.</returns>
        public static GameObject CreateBaseGameObject(string blockName, int layoutX, int layoutY, out DFBlock blockDataOut, DaggerfallRMBBlock cloneFrom = null)
        {
            // Get block data
            if (!GetBlockData(blockName, out blockDataOut))
                return null;

            return CreateBaseGameObject(ref blockDataOut, layoutX, layoutY, cloneFrom);
        }

        /// <summary>
        /// Instantiate base RMB block by DFBlock data.
        /// </summary>
        /// <param name="blockData">Block data.</param>
        /// <param name="layoutX">X coordinate in parent map layout.</param>
        /// /// <param name="layoutY">Y coordinate in parent map layout.</param>
        /// <param name="cloneFrom">Prefab to clone from.</param>
        /// <returns>Block GameObject.</returns>
        public static GameObject CreateBaseGameObject(ref DFBlock blockData, int layoutX, int layoutY, DaggerfallRMBBlock cloneFrom = null)
        {
            DaggerfallUnity dfUnity = DaggerfallUnity.Instance;
            if (!dfUnity.IsReady)
                return null;

            // Create gameobject
            GameObject go;
            string name = string.Format("DaggerfallBlock [{0}]", blockData.Name);
            if (cloneFrom != null)
                go = GameObjectHelper.InstantiatePrefab(cloneFrom.gameObject, name, null, Vector3.zero);
            else
                go = new GameObject(name);

#if UNITY_PSP2 && !UNITY_EDITOR
            // Baked block (VitaBlockBake): the same objects, from the PC bake instead of ARCH3D reads and merging
            if (VitaBlockBake.TryBuild(ref blockData, layoutX, layoutY, go))
            {
#if VITA_MODS
                VitaChimneys.Spawn(ref blockData, go.transform);
#endif
                return go;
            }
#endif

            // Setup combiner
            ModelCombiner combiner = null;
            if (dfUnity.Option_CombineRMB)
                combiner = new ModelCombiner();

            // Lists to receive any doors found in this block
            List<StaticDoor> modelDoors;
            List<StaticDoor> propDoors;
            List<StaticBuilding> modelBuildings;

            // Add models and static props
            GameObject modelsNode = new GameObject("Models");
            modelsNode.transform.parent = go.transform;
            AddModels(dfUnity, layoutX, layoutY, ref blockData, out modelDoors, out modelBuildings, combiner, modelsNode.transform);
#if UNITY_PSP2
#endif
#if UNITY_PSP2 && VITA_MODS && !UNITY_EDITOR
            VitaChimneys.Spawn(ref blockData, modelsNode.transform);
#endif
            AddProps(dfUnity, ref blockData, out propDoors, combiner, modelsNode.transform);
#if UNITY_PSP2
#endif

            // Combine list of doors found in models and props
            List<StaticDoor> allDoors = new List<StaticDoor>();
            if (modelDoors.Count > 0) allDoors.AddRange(modelDoors);
            if (propDoors.Count > 0) allDoors.AddRange(propDoors);

            // Assign building key to each door
            for (int i = 0; i < allDoors.Count; i++)
            {
                StaticDoor door = allDoors[i];
                door.buildingKey = BuildingDirectory.MakeBuildingKey((byte)layoutX, (byte)layoutY, (byte)door.recordIndex);
                allDoors[i] = door;
            }

            // Assign building key to each building
            for (int i = 0; i < modelBuildings.Count; i++)
            {
                StaticBuilding building = modelBuildings[i];
                building.buildingKey = BuildingDirectory.MakeBuildingKey((byte)layoutX, (byte)layoutY, (byte)building.recordIndex);
                modelBuildings[i] = building;
            }

            // Add static doors component
            if (allDoors.Count > 0)
                AddStaticDoors(allDoors.ToArray(), go);

            // Add static buildings component
            if (modelBuildings.Count > 0)
                AddStaticBuildings(modelBuildings.ToArray(), go);

            // Apply combiner
            if (combiner != null)
            {
                if (combiner.VertexCount > 0)
                {
                    combiner.Apply();
#if UNITY_PSP2
#endif
                    GameObjectHelper.CreateCombinedMeshGameObject(
                        combiner,
                        "CombinedModels",
                        modelsNode.transform,
                        dfUnity.Option_SetStaticFlags);
                }
            }

            return go;
        }

        /// <summary>
        /// Add nature billboards.
        /// </summary>
        public static void AddNatureFlats(
            ref DFBlock blockData,
            Transform flatsParent,
            DaggerfallBillboardBatch billboardBatch = null,
            ClimateNatureSets climateNature = ClimateNatureSets.TemperateWoodland,
            ClimateSeason climateSeason = ClimateSeason.Summer)
        {
            DaggerfallUnity dfUnity = DaggerfallUnity.Instance;
            if (!dfUnity.IsReady)
                return;

            List<DaggerfallBillboardBatch.BasicInfo> basicItems = new List<DaggerfallBillboardBatch.BasicInfo>();
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    // Get scenery item - ignore indices -1 (empty) and 0 (marker/waypoint of some kind)
                    DFBlock.RmbGroundScenery scenery = blockData.RmbBlock.FldHeader.GroundData.GroundScenery[x, 15 - y];
                    if (scenery.TextureRecord < 1)
                        continue;

                    // Calculate position
                    Vector3 billboardPosition = new Vector3(
                        x * BlocksFile.TileDimension,
                        natureFlatsOffsetY,
                        y * BlocksFile.TileDimension + BlocksFile.TileDimension) * MeshReader.GlobalScale;

                    // Get Archive
                    int natureArchive = ClimateSwaps.GetNatureArchive(climateNature, climateSeason);

                    // Import custom 3d gameobject instead of flat
                    if (MeshReplacement.ImportCustomFlatGameobject(natureArchive, scenery.TextureRecord, billboardPosition, flatsParent) != null)
                        continue;
#if UNITY_PSP2 && VITA_MODS
                    // Low Poly Trees' models for location trees near the player, as PC DFU places them; billboards beyond (VitaNearTrees)
                    if (VitaNearTrees.AddLocationTree(natureArchive, scenery.TextureRecord, billboardPosition, flatsParent, billboardBatch))
                        continue;
#endif

                    // Add billboard to batch or standalone
                    if (billboardBatch != null)
                    {
                        basicItems.Add(new DaggerfallBillboardBatch.BasicInfo
                        {
                            textureRecord = scenery.TextureRecord,
                            localPosition = new Unity.Mathematics.float3(billboardPosition.x, billboardPosition.y, billboardPosition.z)
                        });
                    }
                    else
                    {
                        GameObject go = GameObjectHelper.CreateDaggerfallBillboardGameObject(natureArchive, scenery.TextureRecord, flatsParent);
                        go.transform.position = billboardPosition;
                        AlignBillboardToBase(go);
                    }
                }
            }
            if (billboardBatch != null && basicItems.Count > 0)
            {
                billboardBatch.AddItemsAsync(basicItems.ToArray()).Complete();
            }
        }

        /// <summary>
        /// Adds light flats and prefabs.
        /// </summary>
        public static void AddLights(
            ref DFBlock blockData,
            Transform flatsParent,
            Transform lightsParent,
            DaggerfallBillboardBatch billboardBatch = null)
        {
            DaggerfallUnity dfUnity = DaggerfallUnity.Instance;
            if (!dfUnity.IsReady)
                return;

            // Do nothing if import option not enabled or missing prefab
            if (!dfUnity.Option_ImportLightPrefabs || dfUnity.Option_CityLightPrefab == null)
                return;

            List<DaggerfallBillboardBatch.BasicInfo> basicItems = new List<DaggerfallBillboardBatch.BasicInfo>();
            // Iterate block flats for lights
            foreach (DFBlock.RmbBlockFlatObjectRecord obj in blockData.RmbBlock.MiscFlatObjectRecords)
            {
                // Add point lights
                if (obj.TextureArchive == TextureReader.LightsTextureArchive)
                {
                    // Calculate position
                    Vector3 billboardPosition = new Vector3(
                        obj.XPos,
                        -obj.YPos + blockFlatsOffsetY,
                        obj.ZPos + BlocksFile.RMBDimension) * MeshReader.GlobalScale;

                    // Import custom 3d gameobject instead of flat
                    if (MeshReplacement.ImportCustomFlatGameobject(obj.TextureArchive, obj.TextureRecord, billboardPosition, flatsParent) != null)
                        continue;

                    // Add billboard to batch or standalone
                    if (billboardBatch != null)
                    {
                         basicItems.Add(new DaggerfallBillboardBatch.BasicInfo
                        {
                            textureRecord = obj.TextureRecord,
                            localPosition = new Unity.Mathematics.float3(billboardPosition.x, billboardPosition.y, billboardPosition.z)
                        });
                    }
                    else
                    {
                        GameObject go = GameObjectHelper.CreateDaggerfallBillboardGameObject(obj.TextureArchive, obj.TextureRecord, flatsParent);
                        go.transform.position = billboardPosition;
                        AlignBillboardToBase(go);
                    }

                    // Import light prefab
                    AddLight(dfUnity, obj, lightsParent);
                }
            }
            if (billboardBatch != null && basicItems.Count > 0)
            {
                 billboardBatch.AddItemsAsync(basicItems.ToArray()).Complete();
            }
        }

#if UNITY_PSP2
        // In play, a farm or town block's standalone billboards (animals, NPCs: ~2.4 ms each) cost 25-50 ms in the block's last step.
        // While a list is set here, AddMiscBlockFlats queues them instead, and the stepped builders make them over the next frames
        // with VitaCreateDeferredFlats, the block back at the world origin as for the other steps. TRIAL (revert candidate).
        public struct VitaDeferredFlat
        {
            public DFBlock.RmbBlockFlatObjectRecord obj;
            public Vector3 position;
        }
        public static List<VitaDeferredFlat> VitaDeferFlats;
        public static bool VitaFlatDeferOff;   // test harness A/B: all in the block's last step, as before

        // One block step per frame across every stepped block builder: a WoD farm location's two blocks ran each step in the same frame
        // (step 2 40 + 8 ms, wodspawn frames ~71 ms). Callers wait with `do yield return null; while (!VitaBlockStepFree());`.
        // TRIAL (revert candidate).
        public static bool VitaStepGateOff;    // test harness A/B: no gate
        static int vitaBlockStepFrame = -1;
        public static bool VitaBlockStepFree()
        {
            if (!VitaStepGateOff && Time.frameCount == vitaBlockStepFrame)
                return false;
            vitaBlockStepFrame = Time.frameCount;
            return true;
        }

        /// <summary>Makes queued flats from index i until budgetMs is spent (at least one); returns the next index.</summary>
        public static int VitaCreateDeferredFlats(List<VitaDeferredFlat> list, int i, Transform flatsParent, int mapId, int locationIndex, float budgetMs)
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            long limit = (long)(budgetMs * System.Diagnostics.Stopwatch.Frequency / 1000);
            do
            {
                // AddMiscBlockFlats' standalone billboard branch
                DFBlock.RmbBlockFlatObjectRecord obj = list[i].obj;
                GameObject go = GameObjectHelper.CreateDaggerfallBillboardGameObject(obj.TextureArchive, obj.TextureRecord, flatsParent);
                go.transform.position = list[i].position;
                AlignBillboardToBase(go);
                if (obj.TextureArchive == TextureReader.AnimalsTextureArchive)
                    GameObjectHelper.AddAnimalAudioSource(go, obj.TextureRecord);
                if (obj.FactionID != 0)
                {
                    Billboard dfBillboard = go.GetComponent<Billboard>();
                    if (dfBillboard != null)
                        dfBillboard.SetRMBPeopleData(obj.FactionID, obj.Flags, obj.Position);
                    StaticNPC npc = go.AddComponent<StaticNPC>();
                    npc.SetLayoutData(obj, mapId, locationIndex);
                    QuestMachine.Instance.SetupIndividualStaticNPC(go, obj.FactionID);
                }
                i++;
            } while (i < list.Count && System.Diagnostics.Stopwatch.GetTimestamp() - t0 < limit);
            return i;
        }
#endif

        /// <summary>
        /// Add misc block flats.
        /// Batching is conditionally supported.
        /// </summary>
        public static void AddMiscBlockFlats(
            ref DFBlock blockData,
            Transform flatsParent,
            int mapId,
            int locationIndex,
            DaggerfallBillboardBatch animalsBillboardBatch = null,
            TextureAtlasBuilder miscBillboardsAtlas = null,
            DaggerfallBillboardBatch miscBillboardsBatch = null)
        {
            DaggerfallUnity dfUnity = DaggerfallUnity.Instance;
            if (!dfUnity.IsReady)
                return;

#if UNITY_PSP2 && !UNITY_EDITOR
#if VITA_PROBES
            long vmImport = 0, vmBatch = 0, vmGo = 0, vmCrop = 0, vmCreate = 0, vmAudio = 0; int vmFlats = 0, vmGos = 0, vmCrops = 0;   // probe (VITAMISCLAPS)
#endif
#endif
            // Add block flats
            foreach (DFBlock.RmbBlockFlatObjectRecord obj in blockData.RmbBlock.MiscFlatObjectRecords)
            {
                // Ignore lights as they are handled by AddLights()
                if (obj.TextureArchive == TextureReader.LightsTextureArchive)
                    continue;
#if UNITY_PSP2 && !UNITY_EDITOR
#if VITA_PROBES
                long vm0 = System.Diagnostics.Stopwatch.GetTimestamp();
                vmFlats++;
#endif
#endif

                // Calculate position
                Vector3 billboardPosition = new Vector3(
                    obj.XPos,
                    -obj.YPos + blockFlatsOffsetY,
                    obj.ZPos + BlocksFile.RMBDimension) * MeshReader.GlobalScale;
                
                GameObject go = MeshReplacement.ImportCustomFlatGameobject(obj.TextureArchive, obj.TextureRecord, billboardPosition, flatsParent);
#if UNITY_PSP2 && !UNITY_EDITOR
#if VITA_PROBES
                long vm1 = System.Diagnostics.Stopwatch.GetTimestamp();
                vmImport += vm1 - vm0;
#endif
                // Plain flats go into the block's flat batches, no billboard object (VitaFlatBatch.BuildCityBlock)
                if (go == null && VitaFlatBatch.IsWinterCrop(obj.TextureArchive))
                {
                    if (VitaFlatBatch.AddCityFlat(VitaFlatBatch.WinterCropArchive, VitaFlatBatch.WinterCropRecord, billboardPosition, -1, true))
                        continue;
                    go = GameObjectHelper.CreateDaggerfallBillboardGameObject(VitaFlatBatch.WinterCropArchive, VitaFlatBatch.WinterCropRecord, flatsParent);
                    go.transform.position = billboardPosition;
                    AlignBillboardToBase(go);
                }
                if (go == null && obj.FactionID == 0 && VitaFlatBatch.AddCityFlat(obj.TextureArchive, obj.TextureRecord, billboardPosition))
                {
#if VITA_PROBES
                    vmBatch += System.Diagnostics.Stopwatch.GetTimestamp() - vm1;
#endif
                    continue;
                }
#if VITA_PROBES
                vmGos++;
#endif
#endif
#if UNITY_PSP2
                if (go == null && VitaDeferFlats != null)
                {
                    VitaDeferFlats.Add(new VitaDeferredFlat { obj = obj, position = billboardPosition });
                    continue;
                }
#endif
                if (go == null)
                {
                    // Add standalone billboard gameobject
#if UNITY_PSP2 && !UNITY_EDITOR
#if VITA_PROBES
                    long vg0 = System.Diagnostics.Stopwatch.GetTimestamp();
#endif
#endif
                    go = GameObjectHelper.CreateDaggerfallBillboardGameObject(obj.TextureArchive, obj.TextureRecord, flatsParent);
                    go.transform.position = billboardPosition;
                    AlignBillboardToBase(go);
#if UNITY_PSP2 && !UNITY_EDITOR
#if VITA_PROBES
                    vmCreate += System.Diagnostics.Stopwatch.GetTimestamp() - vg0;
#endif
#endif
                }

#if UNITY_PSP2 && !UNITY_EDITOR
#if VITA_PROBES
                long va0 = System.Diagnostics.Stopwatch.GetTimestamp();
#endif
#endif
                // Add animal sound
                if (obj.TextureArchive == TextureReader.AnimalsTextureArchive)
                    GameObjectHelper.AddAnimalAudioSource(go, obj.TextureRecord);
#if UNITY_PSP2 && !UNITY_EDITOR
#if VITA_PROBES
                vmAudio += System.Diagnostics.Stopwatch.GetTimestamp() - va0;
#endif
#endif

                // If flat record has a non-zero faction id, then it's an exterior NPC
                if (obj.FactionID != 0)
                {
                    // Add RMB data to billboard
                    Billboard dfBillboard = go.GetComponent<Billboard>();
                    if (dfBillboard != null)
                        dfBillboard.SetRMBPeopleData(obj.FactionID, obj.Flags, obj.Position);

                    // Add StaticNPC behaviour
                    StaticNPC npc = go.AddComponent<StaticNPC>();
                    npc.SetLayoutData(obj, mapId, locationIndex);

                    QuestMachine.Instance.SetupIndividualStaticNPC(go, obj.FactionID);
                }
#if UNITY_PSP2 && !UNITY_EDITOR
#if VITA_PROBES
                vmGo += System.Diagnostics.Stopwatch.GetTimestamp() - vm1;
#endif
#endif
            }
#if UNITY_PSP2 && !UNITY_EDITOR

#if VITA_PROBES
            long vc0 = System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            foreach (DFBlock.RmbBlock3dObjectRecord obj in blockData.RmbBlock.Misc3dObjectRecords)
            {
                if (VitaFlatBatch.IsCropField(obj.ModelIdNum))
                {
#if VITA_PROBES
                    vmCrops++;
#endif
                    VitaFlatBatch.AddCropField(obj.ModelIdNum, new Vector3(obj.XPos, -obj.YPos + propsOffsetY, obj.ZPos + BlocksFile.RMBDimension) * MeshReader.GlobalScale,
                        blockData.Name, flatsParent.parent, flatsParent);
                }
            }
#if VITA_PROBES
            vmCrop = System.Diagnostics.Stopwatch.GetTimestamp() - vc0;
            if (StreamingWorld.VitaPromoteLog)
            {
                double vf = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                Debug.LogFormat("VITAMISCLAPS {0}: import {1:F1} ({2} flats), batched {3:F1}, objects {4:F1} ({5}: create {8:F1}, audio {9:F1}), crops {6:F1} ({7})",
                    blockData.Name, vmImport * vf, vmFlats, vmBatch * vf, vmGo * vf, vmGos, vmCrop * vf, vmCrops, vmCreate * vf, vmAudio * vf);
            }
#endif
#endif
        }

        /// <summary>
        /// Add subrecord (building) exterior block flats.
        /// </summary>
        public static void AddExteriorBlockFlats(
            ref DFBlock blockData,
            Transform flatsParent,
            Transform lightsParent,
            int mapId,
            int locationIndex,
            ClimateNatureSets climateNature = ClimateNatureSets.TemperateWoodland,
            ClimateSeason climateSeason = ClimateSeason.Summer)
        {
            DaggerfallUnity dfUnity = DaggerfallUnity.Instance;
            if (!dfUnity.IsReady)
                return;

            // Get Nature Archive
            int natureArchive = ClimateSwaps.GetNatureArchive(climateNature, climateSeason);

            foreach (DFBlock.RmbSubRecord subRecord in blockData.RmbBlock.SubRecords)
            {
                Vector3 subRecordPosition = new Vector3(subRecord.XPos, 0, -subRecord.ZPos) * MeshReader.GlobalScale;

                foreach (DFBlock.RmbBlockFlatObjectRecord obj in subRecord.Exterior.BlockFlatObjectRecords)
                {
#if UNITY_PSP2
#endif
                    // Don't add building exterior editor flats since they can't be used by any DFU systems
                    int archive = obj.TextureArchive;
                    if (archive == TextureReader.EditorFlatsTextureArchive)
                        continue;

                    // Calculate position
                    Vector3 billboardPosition = new Vector3(
                        obj.XPos,
                        -obj.YPos + blockFlatsOffsetY,
                        obj.ZPos + BlocksFile.RMBDimension) * MeshReader.GlobalScale;

                    billboardPosition += subRecordPosition;

                    // Add natures using correct climate set archive
                    if (archive >= (int)DFLocation.ClimateTextureSet.Nature_RainForest && archive <= (int)DFLocation.ClimateTextureSet.Nature_Mountains_Snow)
                    {
                        archive = natureArchive;
                        billboardPosition.z = natureFlatsOffsetY;
                    }

                    GameObject go = MeshReplacement.ImportCustomFlatGameobject(archive, obj.TextureRecord, billboardPosition, flatsParent);
#if UNITY_PSP2
#endif
                    bool isImported = go != null;
#if UNITY_PSP2 && !UNITY_EDITOR
                    if (!isImported && VitaFlatBatch.IsWinterCrop(archive))
                    {
                        if (VitaFlatBatch.AddCityFlat(VitaFlatBatch.WinterCropArchive, VitaFlatBatch.WinterCropRecord, billboardPosition, -1, true))
                            continue;
                        go = GameObjectHelper.CreateDaggerfallBillboardGameObject(VitaFlatBatch.WinterCropArchive, VitaFlatBatch.WinterCropRecord, flatsParent);
                        go.transform.position = billboardPosition;
                        AlignBillboardToBase(go);
                        isImported = true;  // skips the standalone billboard below; light/animal code doesn't apply to archive 301
                    }
                    if (!isImported && obj.FactionID == 0 && VitaFlatBatch.AddCityFlat(archive, obj.TextureRecord, billboardPosition))
                        continue;
#endif
                    if (!isImported)
                    {
                        // Add standalone billboard gameobject
                        go = GameObjectHelper.CreateDaggerfallBillboardGameObject(archive, obj.TextureRecord, flatsParent);
                        go.transform.position = billboardPosition;
                        AlignBillboardToBase(go);
                    }
#if UNITY_PSP2
#endif

                    // Add animal sound
                    if (archive == TextureReader.AnimalsTextureArchive)
                        GameObjectHelper.AddAnimalAudioSource(go, obj.TextureRecord);

                    // If flat record has a non-zero faction id, then it's an exterior NPC
                    if (obj.FactionID != 0)
                    {
                        // Add RMB data to billboard
                        Billboard dfBillboard = go.GetComponent<Billboard>();
                        if (dfBillboard != null)
                            dfBillboard.SetRMBPeopleData(obj.FactionID, obj.Flags, obj.Position);

                        // Add StaticNPC behaviour
                        StaticNPC npc = go.AddComponent<StaticNPC>();
                        npc.SetLayoutData(obj, mapId, locationIndex);

                        QuestMachine.Instance.SetupIndividualStaticNPC(go, obj.FactionID);
                    }
#if UNITY_PSP2
#endif

                    // If this is a light flat, import light prefab
                    if (archive == TextureReader.LightsTextureArchive && !isImported)
                    {
                        if (dfUnity.Option_CityLightPrefab == null)
                            return;

                        Vector2 size = dfUnity.MeshReader.GetScaledBillboardSize(210, obj.TextureRecord);
                        Vector3 position = new Vector3(
                            obj.XPos,
                            -obj.YPos + size.y,
                            obj.ZPos + BlocksFile.RMBDimension) * MeshReader.GlobalScale;
                        position += subRecordPosition;

                        GameObjectHelper.InstantiatePrefab(dfUnity.Option_CityLightPrefab.gameObject, string.Empty, lightsParent, position);
                    }
#if UNITY_PSP2
#endif
                }
            }
        }

        /// <summary>
        /// Aligns billboard GameObject to centre of base.
        /// This is required for exterior billboard.
        /// </summary>
        /// <param name="go">GameObject with DaggerfallBillboard component.</param>
        public static void AlignBillboardToBase(GameObject go)
        {
            Billboard c = go.GetComponent<Billboard>();
            if (c)
            {
                c.AlignToBase();
            }
        }

        /// <summary>
        /// Add simple ground plane to block layout.
        /// </summary>
        public static GameObject AddGroundPlane(
            ref DFBlock blockData,
            Transform parent = null,
            ClimateBases climateBase = ClimateBases.Temperate,
            ClimateSeason climateSeason = ClimateSeason.Summer)
        {
            DaggerfallUnity dfUnity = DaggerfallUnity.Instance;
            if (!dfUnity.IsReady)
                return null;

            GameObject go = new GameObject("Ground");
            if (parent != null)
                go.transform.parent = parent;

            // Assign components
            DaggerfallGroundPlane dfGround = go.AddComponent<DaggerfallGroundPlane>();
            MeshFilter meshFilter = go.GetComponent<MeshFilter>();

            // Assign climate and mesh
            Color32[] tileMap;
            Mesh mesh = dfUnity.MeshReader.GetSimpleGroundPlaneMesh(
                ref blockData,
                out tileMap,
                dfUnity.MeshReader.AddMeshTangents,
                dfUnity.MeshReader.AddMeshLightmapUVs);
            if (mesh)
            {
                meshFilter.sharedMesh = mesh;
            }

            // Assign tileMap and climate
            dfGround.tileMap = tileMap;
            dfGround.SetClimate(dfUnity, climateBase, climateSeason);

            // Assign collider
            if (dfUnity.Option_AddMeshColliders)
                go.AddComponent<BoxCollider>();

            // Assign static
            if (dfUnity.Option_SetStaticFlags)
                GameObjectHelper.TagStaticGeometry(go);

            return go;
        }

        #endregion

        #region Building Methods

        /// <summary>
        /// Gets BuildingSummary array generated from DFBlock data.
        /// DFBlock data should be provided from RMBLayout.GetLocationBuildingData() output.
        /// Otherwise not all building data will be present.
        /// </summary>
        /// <param name="blockData">DFBlock data.</param>
        /// <param name="layoutX">X coordindate in map layout used to generate building key.</param>
        /// <param name="layoutY">Y coordindate in map layout used to generate building key.</param>
        /// <returns>BuildingSummary.</returns>
#if UNITY_PSP2
        public static BuildingSummary[] GetBuildingData(DFBlock blockData, int layoutX = -1, int layoutY = -1)
#else
        public static BuildingSummary[] GetBuildingData(in DFBlock blockData, int layoutX = -1, int layoutY = -1)
#endif
        {
            // Store building information
            int buildingCount = blockData.RmbBlock.SubRecords.Length;
            BuildingSummary[] buildings = new BuildingSummary[buildingCount];
            for (int i = 0; i < buildingCount; i++)
            {
                // Create building summary
                buildings[i] = new BuildingSummary();

                // Set building data
#if UNITY_PSP2
                DFLocation.BuildingData buildingData = blockData.RmbBlock.FldHeader.BuildingDataList[i];
#else
                ref readonly DFLocation.BuildingData buildingData = ref blockData.RmbBlock.FldHeader.BuildingDataList[i];
#endif
                buildings[i].buildingKey = BuildingDirectory.MakeBuildingKey((byte)layoutX, (byte)layoutY, (byte)i);
                buildings[i].NameSeed = buildingData.NameSeed;
                buildings[i].FactionId = buildingData.FactionId;
                buildings[i].BuildingType = buildingData.BuildingType;
                buildings[i].Quality = buildingData.Quality;

                // Set building transform info
#if UNITY_PSP2
                DFBlock.RmbSubRecord subRecord = blockData.RmbBlock.SubRecords[i];
#else
                ref readonly DFBlock.RmbSubRecord subRecord = ref blockData.RmbBlock.SubRecords[i];
#endif
                buildings[i].Position = new Vector3(subRecord.XPos, 0, BlocksFile.RMBDimension - subRecord.ZPos) * MeshReader.GlobalScale;
                buildings[i].Rotation = new Vector3(0, -subRecord.YRotation / BlocksFile.RotationDivisor, 0);
                buildings[i].Matrix = Matrix4x4.TRS(buildings[i].Position, Quaternion.Euler(buildings[i].Rotation), Vector3.one);

                // First model of record is building model
                if (subRecord.Exterior.Block3dObjectRecords.Length > 0)
                {
                    buildings[i].ModelID = subRecord.Exterior.Block3dObjectRecords[0].ModelIdNum;
                }
            }

            return buildings;
        }

        /// <summary>
        /// Gets all RMB blocks from a location populated with building data from MAPS.BSA.
        /// This method is using "best effort" process at this point in time.
        /// However, it does yield very accurate results most of the time.
        /// Please use exception handling when calling this method for now.
        /// It will be progressed over time.
        /// </summary>
        /// <param name="location">Location to use.</param>
#if UNITY_PSP2
        public static DFBlock[] GetLocationBuildingData(DFLocation location)
#else
        public static DFBlock[] GetLocationBuildingData(in DFLocation location)
#endif
        {
            int mapId = location.MapTableData.MapId;
            DFBlock[] blocksArray = locationCache.FirstOrDefault(l => l.Key == mapId).Value;
#if UNITY_PSP2
            if (blocksArray != null && !vitaWantFull)
                return blocksArray;
#else
            if (blocksArray != null)
                return blocksArray;
#endif
#if UNITY_PSP2
            // No location here (a wilderness map pixel asks too, through TalkManager): nothing to read, and clearing below would throw
            // away the town just left, so walking back into its pixel re-read every block on one frame (Daenia 1.5 s).
            if (location.Exterior.ExteriorData.Width == 0 || location.Exterior.ExteriorData.Height == 0)
                return new DFBlock[0];

            // Vita: whole-block entries were ~10-20 MB a city, so only the current location was kept. Slim entries (VitaSlim) are
            // ~0.1 MB a town, so keep upstream's 12 again: with one, a quest site lookup elsewhere evicted the current town and the
            // next door decoded all of it again
            if (VitaSlimOff)
                locationCache.Clear();
            else
                locationCache.RemoveAll(l => l.Key == mapId);
#endif

            List<BuildingPoolItem> namedBuildingPool = new List<BuildingPoolItem>();
            List<DFBlock> blocks = new List<DFBlock>();

            // Get content reader
            ContentReader contentReader = DaggerfallUnity.Instance.ContentReader;
            if (contentReader == null)
                throw new Exception("GetCompleteBuildingData() could not find ContentReader.");

            // Store named buildings in pool for distribution
            for (int i = 0; i < location.Exterior.BuildingCount; i++)
            {
                DFLocation.BuildingData building = location.Exterior.Buildings[i];
                if (IsNamedBuilding(building.BuildingType))
                {
                    BuildingPoolItem bpi = new BuildingPoolItem();
                    bpi.buildingData = building;
                    bpi.used = false;
                    namedBuildingPool.Add(bpi);
                }
            }

            // Get building summary of all blocks in this location
            int width = location.Exterior.ExteriorData.Width;
            int height = location.Exterior.ExteriorData.Height;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Get block name
                    string blockName = contentReader.BlockFileReader.CheckName(contentReader.MapFileReader.GetRmbBlockName(location, x, y));

                    // Get block data
                    DFBlock block;
                    if (!contentReader.GetBlock(blockName, out block))
                        throw new Exception("GetCompleteBuildingData() could not read block " + blockName);

                    // Make a copy of the building data array for our block copy since we're modifying it
                    DFLocation.BuildingData[] buildingArray = new DFLocation.BuildingData[block.RmbBlock.FldHeader.BuildingDataList.Length];
                    Array.Copy(block.RmbBlock.FldHeader.BuildingDataList, buildingArray, block.RmbBlock.FldHeader.BuildingDataList.Length);
                    block.RmbBlock.FldHeader.BuildingDataList = buildingArray;

                    // Assign building data for this block
                    BuildingReplacementData buildingReplacementData;
                    for (int i = 0; i < block.RmbBlock.SubRecords.Length; i++)
                    {
#if UNITY_PSP2
                        DFLocation.BuildingData building = block.RmbBlock.FldHeader.BuildingDataList[i];
#else
                        ref DFLocation.BuildingData building = ref block.RmbBlock.FldHeader.BuildingDataList[i];
#endif
                        if (IsNamedBuilding(building.BuildingType))
                        {
                            // Try to find next building and merge data
                            BuildingPoolItem item;
                            if (!GetNextBuildingFromPool(namedBuildingPool, building.BuildingType, out item))
                            {
                                Debug.LogFormat("End of city building list reached without finding building type {0} in location {1}.{2}", building.BuildingType, location.RegionName, location.Name);
                            }

                            // Copy found city building data to block level
                            building.NameSeed = item.buildingData.NameSeed;
                            building.FactionId = item.buildingData.FactionId;
                            building.Sector = item.buildingData.Sector;
                            building.LocationId = item.buildingData.LocationId;
                            building.Quality = item.buildingData.Quality;

                            // Check for replacement building data and use it if found
                            if (WorldDataReplacement.GetBuildingReplacementData(blockName, block.Index, i, out buildingReplacementData))
                            {
                                // Use custom building values from replacement data, but only use up pool item if factionId is zero
                                if (buildingReplacementData.FactionId != 0)
                                {
                                    // Don't use up pool item and set factionId, NameSeed, Quality from replacement data
                                    item.used = false;
                                    building.FactionId = buildingReplacementData.FactionId;
                                    building.Quality = buildingReplacementData.Quality;
                                    building.NameSeed = (ushort)(buildingReplacementData.NameSeed + location.LocationIndex);    // Vary name seed by location
                                }
                                // Always override type
                                building.BuildingType = (DFLocation.BuildingTypes)buildingReplacementData.BuildingType;
                            }

                            // Matched to classic: special handling for some Order of the Raven buildings
                            if (block.RmbBlock.FldHeader.OtherNames != null &&
                                block.RmbBlock.FldHeader.OtherNames[i] == "KRAVE01.HS2")
                            {
                                building.BuildingType = DFLocation.BuildingTypes.GuildHall;
                                building.FactionId = 414;
                            }
#if UNITY_PSP2

                            block.RmbBlock.FldHeader.BuildingDataList[i] = building;
#endif
                        }
                    }

                    // Save block data
                    blocks.Add(block);
                }
            }

            blocksArray = blocks.ToArray();

#if !UNITY_EDITOR // Cache blocks for this location if not in editor
            if (locationCache.Count == maxLocationCacheSize)
                locationCache.RemoveAt(0);
#if UNITY_PSP2
            locationCache.Add(new KeyValuePair<int, DFBlock[]>(mapId, VitaSlimOff ? blocksArray : VitaSlim(blocksArray)));
#else
            locationCache.Add(new KeyValuePair<int, DFBlock[]>(mapId, blocksArray));
#endif
#endif

            return blocksArray;
        }

#if UNITY_PSP2
        // Vita: the cached town held every block whole (interiors, loose objects): ~5.6 MB and ~45k GC-scanned objects in Daggerfall
        // city, and the first door decoded the whole town to fill it (~1 s). The cache now keeps only what its readers use: the building
        // list, automap image, building positions/models and each building's NPC list. Readers that need more ask for full blocks
        // (town build, quest site markers) or decode their one block (DaggerfallInterior).
        public static bool VitaSlimOff;     // test harness A/B: cache full blocks, as before
        static bool vitaWantFull;

        /// <summary>Full blocks of a location, as GetLocationBuildingData returns them on a cache miss.</summary>
        public static DFBlock[] VitaGetFullLocationBuildingData(DFLocation location)
        {
            if (VitaSlimOff)
                return GetLocationBuildingData(location);
            vitaWantFull = true;
            try
            {
                return GetLocationBuildingData(location);
            }
            finally
            {
                vitaWantFull = false;
            }
        }

        static DFBlock[] VitaSlim(DFBlock[] full)
        {
            DFBlock[] slim = new DFBlock[full.Length];
            for (int b = 0; b < full.Length; b++)
            {
                DFBlock block = full[b];        // struct copy: FldHeader (building list, automap) is shared, it is never written
                DFBlock.RmbSubRecord[] subs = block.RmbBlock.SubRecords;
                if (subs != null)
                {
                    DFBlock.RmbSubRecord[] slimSubs = new DFBlock.RmbSubRecord[subs.Length];
                    for (int i = 0; i < subs.Length; i++)
                    {
                        slimSubs[i].XPos = subs[i].XPos;
                        slimSubs[i].ZPos = subs[i].ZPos;
                        slimSubs[i].YRotation = subs[i].YRotation;
                        slimSubs[i].Exterior.Header = subs[i].Exterior.Header;
                        slimSubs[i].Exterior.Block3dObjectRecords = subs[i].Exterior.Block3dObjectRecords;     // [0] is the building model
                        slimSubs[i].Interior.Header = subs[i].Interior.Header;
                        slimSubs[i].Interior.BlockPeopleRecords = subs[i].Interior.BlockPeopleRecords;         // TalkManager's questor list
                    }
                    block.RmbBlock.SubRecords = slimSubs;
                }
                block.RmbBlock.Misc3dObjectRecords = null;
                block.RmbBlock.MiscFlatObjectRecords = null;
                block.RdbBlock = new DFBlock.RdbBlockDesc();
                slim[b] = block;
            }
            return slim;
        }
#endif

        /// <summary>
        /// Draws and consume building from pool.
        /// Checking if buildings are ordered by special type.
        /// </summary>
        static bool GetNextBuildingFromPool(List<BuildingPoolItem> namedBuildingPool, DFLocation.BuildingTypes buildingType, out BuildingPoolItem itemOut)
        {
            itemOut = new BuildingPoolItem();
            for (int i = 0; i < namedBuildingPool.Count; i++)
            {
                if (!namedBuildingPool[i].used && namedBuildingPool[i].buildingData.BuildingType == buildingType)
                {
                    itemOut = namedBuildingPool[i];
                    itemOut.used = true;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Checks if building type is a special named building.
        /// </summary>
        public static bool IsNamedBuilding(DFLocation.BuildingTypes buildingType)
        {
            switch (buildingType)
            {
                case DFLocation.BuildingTypes.Alchemist:
                case DFLocation.BuildingTypes.Armorer:
                case DFLocation.BuildingTypes.Bank:
                case DFLocation.BuildingTypes.Bookseller:
                case DFLocation.BuildingTypes.ClothingStore:
                case DFLocation.BuildingTypes.FurnitureStore:
                case DFLocation.BuildingTypes.GemStore:
                case DFLocation.BuildingTypes.GeneralStore:
                case DFLocation.BuildingTypes.Library:
                case DFLocation.BuildingTypes.GuildHall:
                case DFLocation.BuildingTypes.PawnShop:
                case DFLocation.BuildingTypes.WeaponSmith:
                case DFLocation.BuildingTypes.Temple:
                case DFLocation.BuildingTypes.Tavern:
                case DFLocation.BuildingTypes.Palace:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Checks if building is a residence.
        /// </summary>
        public static bool IsResidence(DFLocation.BuildingTypes buildingType)
        {
            // Only House1-House4 seem to ID as "Residence" (to confirm)
            if (buildingType >= DFLocation.BuildingTypes.House1 && buildingType <= DFLocation.BuildingTypes.House4)
                return true;
            else
                return false;
        }

        /// <summary>
        /// Checks if building is a shop with quality text.
        /// </summary>
        public static bool IsShop(DFLocation.BuildingTypes buildingType)
        {
            switch (buildingType)
            {
                case DFLocation.BuildingTypes.Alchemist:
                case DFLocation.BuildingTypes.Armorer:
                case DFLocation.BuildingTypes.Bookseller:
                case DFLocation.BuildingTypes.ClothingStore:
                case DFLocation.BuildingTypes.FurnitureStore:
                case DFLocation.BuildingTypes.GemStore:
                case DFLocation.BuildingTypes.GeneralStore:
                case DFLocation.BuildingTypes.PawnShop:
                case DFLocation.BuildingTypes.WeaponSmith:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Checks if building is a shop which offers repair service.
        /// </summary>
        public static bool IsRepairShop(DFLocation.BuildingTypes buildingType)
        {
            switch (buildingType)
            {
                case DFLocation.BuildingTypes.Armorer:
                case DFLocation.BuildingTypes.GeneralStore:
                case DFLocation.BuildingTypes.WeaponSmith:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Checks if building is a tavern.
        /// </summary>
        public static bool IsTavern(DFLocation.BuildingTypes buildingType) => buildingType == DFLocation.BuildingTypes.Tavern;

        #endregion

        #region Private Methods

        private static void AddModels(
            DaggerfallUnity dfUnity,
            int layoutX,
            int layoutY,
            ref DFBlock blockData,
            out List<StaticDoor> doorsOut,
            out List<StaticBuilding> buildingsOut,
            ModelCombiner combiner = null,
            Transform parent = null)
        {
            doorsOut = new List<StaticDoor>();
            buildingsOut = new List<StaticBuilding>();

            // Iterate through all subrecords
            int recordCount = 0;
            foreach (DFBlock.RmbSubRecord subRecord in blockData.RmbBlock.SubRecords)
            {
                // Get subrecord transform
                Vector3 subRecordPosition = new Vector3(subRecord.XPos, 0, BlocksFile.RMBDimension - subRecord.ZPos) * MeshReader.GlobalScale;
                Vector3 subRecordRotation = new Vector3(0, -subRecord.YRotation / BlocksFile.RotationDivisor, 0);
                Matrix4x4 subRecordMatrix = Matrix4x4.TRS(subRecordPosition, Quaternion.Euler(subRecordRotation), Vector3.one);

                // Iterate through models in this subrecord
                bool firstModel = true;
                foreach (DFBlock.RmbBlock3dObjectRecord obj in subRecord.Exterior.Block3dObjectRecords)
                {
                    // Get model transform
                    Vector3 modelPosition = new Vector3(obj.XPos, -obj.YPos, obj.ZPos) * MeshReader.GlobalScale;
                    Vector3 modelRotation = new Vector3(-obj.XRotation / BlocksFile.RotationDivisor, -obj.YRotation / BlocksFile.RotationDivisor, -obj.ZRotation / BlocksFile.RotationDivisor);
                    Vector3 modelScale = GetModelScaleVector(obj);
                    Matrix4x4 modelMatrix = subRecordMatrix * Matrix4x4.TRS(modelPosition, Quaternion.Euler(modelRotation), modelScale);

#if UNITY_PSP2 && VITA_MODS
                    if (VitaChimneys.Is(obj.ModelIdNum))
                        continue;   // smoke from VitaChimneys.Spawn (no model data; DFU would log "Could not load model")
#endif
#if UNITY_PSP2
#endif
                    // Get model data
                    ModelData modelData;
                    bool hasModelData = dfUnity.MeshReader.GetModelData(obj.ModelIdNum, out modelData);
#if UNITY_PSP2
#endif

                    // Does this Daggerfall model have any static doors?
                    StaticDoor[] staticDoors = null;
                    if (modelData.Doors != null)
                        staticDoors = GameObjectHelper.GetStaticDoors(ref modelData, blockData.Index, recordCount, modelMatrix);

                    // Import custom GameObject, or else use the Daggerfall model
                    GameObject go;
#if UNITY_PSP2
                    go = MeshReplacement.ImportCustomGameobject(obj.ModelIdNum, parent, modelMatrix);
                    if (!go)
#else
                    if (!(go = MeshReplacement.ImportCustomGameobject(obj.ModelIdNum, parent, modelMatrix)))
#endif
                    {
                        if (!hasModelData) {
                            Debug.LogError($"Could not load model '{obj.ModelIdNum}' in block '{blockData.Name}'");
                            continue;
                        } else if (combiner == null || IsCityGate(obj.ModelIdNum) || IsBulletinBoard(obj.ModelIdNum) || PlayerActivate.HasCustomActivation(obj.ModelIdNum)) {
                            AddStandaloneModel(dfUnity, ref modelData, modelMatrix, parent);
                        } else {
                            combiner.Add(ref modelData, modelMatrix);
                        }
#if UNITY_PSP2
#endif
                    }

                    // Store building information for first model of record
                    // First model is main record structure, others are attachments like posts
                    // Only main structure is needed to resolve building after hit-test
                    if (firstModel)
                    {
                        StaticBuilding staticBuilding = new StaticBuilding();
                        staticBuilding.modelMatrix = modelMatrix;
                        staticBuilding.recordIndex = recordCount;
                        if (go == null || modelData.Indices != null) {
                            staticBuilding.size = new Vector3(modelData.DFMesh.Size.X, modelData.DFMesh.Size.Y, modelData.DFMesh.Size.Z) * MeshReader.GlobalScale;
                            staticBuilding.centre = new Vector3(0, modelData.DFMesh.Size.Y / 2, 0) * MeshReader.GlobalScale; // All DF meshes are already centred on X & Z, moved this assumption to here from DaggerfallStaticBuildings.hasHit()
                        } else {
                            Renderer goRenderer = go.GetComponent<Renderer>();
                            staticBuilding.centre = new Vector3(goRenderer.bounds.center.x, goRenderer.bounds.center.y, goRenderer.bounds.center.z) - go.transform.position;
                            staticBuilding.size = new Vector3(goRenderer.bounds.size.x, goRenderer.bounds.size.y, goRenderer.bounds.size.z);
                        }
                        buildingsOut.Add(staticBuilding);
                        firstModel = false;
                    }

                    // For a custom model, create building key for this record and initialise any custom doors
                    bool disableClassicDoors = false;
                    if (go != null)
                    {
                        int buildingKey = BuildingDirectory.MakeBuildingKey((byte)layoutX, (byte)layoutY, (byte)recordCount);
                        List<StaticDoor> customStaticDoors = CustomDoor.InitDoors(go, staticDoors, buildingKey, blockData.Index, recordCount, modelMatrix, out disableClassicDoors);
                        doorsOut.AddRange(customStaticDoors);
                    }

                    // Add any DF model static doors unless suppressed
                    if (modelData.Doors != null && !disableClassicDoors)
                        doorsOut.AddRange(staticDoors);
                }

                // Increment record count
                recordCount++;
            }
        }

        private static void AddProps(
            DaggerfallUnity dfUnity,
            ref DFBlock blockData,
            out List<StaticDoor> doorsOut,
            ModelCombiner combiner = null,
            Transform parent = null)
        {
            doorsOut = new List<StaticDoor>();

            // Iterate through all misc records
            foreach (DFBlock.RmbBlock3dObjectRecord obj in blockData.RmbBlock.Misc3dObjectRecords)
            {
#if UNITY_PSP2
                if (VitaFlatBatch.IsCropField(obj.ModelIdNum))
                    continue;
#endif
                // Get model transform
                Vector3 modelPosition = new Vector3(obj.XPos, -obj.YPos + propsOffsetY, obj.ZPos + BlocksFile.RMBDimension) * MeshReader.GlobalScale;
                Vector3 modelRotation = new Vector3(-obj.XRotation / BlocksFile.RotationDivisor, -obj.YRotation / BlocksFile.RotationDivisor, -obj.ZRotation / BlocksFile.RotationDivisor);
                Vector3 modelScale = GetModelScaleVector(obj);
                Matrix4x4 modelMatrix = Matrix4x4.TRS(modelPosition, Quaternion.Euler(modelRotation), modelScale);

                // Get model data
                ModelData modelData;
                dfUnity.MeshReader.GetModelData(obj.ModelIdNum, out modelData);

                // Does this model have doors?
                if (modelData.Doors != null)
                    doorsOut.AddRange(GameObjectHelper.GetStaticDoors(ref modelData, blockData.Index, 0, modelMatrix));

                // Import custom GameObject
                if (MeshReplacement.ImportCustomGameobject(obj.ModelIdNum, parent, modelMatrix) != null)
                    continue;

                // Use Daggerfall Model
                // Add or combine
                if (combiner == null || IsBulletinBoard(obj.ModelIdNum) || PlayerActivate.HasCustomActivation(obj.ModelIdNum))
                {
                    AddStandaloneModel(dfUnity, ref modelData, modelMatrix, parent);
                }
                else
                {
                    combiner.Add(ref modelData, modelMatrix);
                }
            }
        }

        private static GameObject AddStandaloneModel(
            DaggerfallUnity dfUnity,
            ref ModelData modelData,
            Matrix4x4 matrix,
            Transform parent)
        {
            uint modelID = (uint)modelData.DFMesh.ObjectId;

            // Add GameObject
            GameObject go = GameObjectHelper.CreateDaggerfallMeshGameObject(modelID, parent, dfUnity.Option_SetStaticFlags);
            go.transform.position = matrix.GetColumn(3);
            go.transform.rotation = matrix.rotation;
            go.transform.localScale = matrix.lossyScale;

            // Is this a city gate?
            if (IsCityGate(modelID))
            {
                go.AddComponent<DaggerfallCityGate>();
            }

            // Is this a bulletin board?
            if (IsBulletinBoard(modelID))
            {
                go.AddComponent<DaggerfallBulletinBoard>();
            }

            return go;
        }

        private static void AddLight(DaggerfallUnity dfUnity, DFBlock.RmbBlockFlatObjectRecord obj, Transform parent = null)
        {
            if (dfUnity.Option_CityLightPrefab == null)
                return;

            Vector2 size = dfUnity.MeshReader.GetScaledBillboardSize(210, obj.TextureRecord);
            Vector3 position = new Vector3(
                obj.XPos,
                -obj.YPos + size.y,
                obj.ZPos + BlocksFile.RMBDimension) * MeshReader.GlobalScale;

            GameObjectHelper.InstantiatePrefab(dfUnity.Option_CityLightPrefab.gameObject, string.Empty, parent, position);
        }

        private static void AddStaticDoors(StaticDoor[] doors, GameObject target)
        {
            DaggerfallStaticDoors c = target.GetComponent<DaggerfallStaticDoors>();
            if (c == null)
                c = target.AddComponent<DaggerfallStaticDoors>();
            if (doors != null && target != null)
                c.Doors = doors;
        }

        private static void AddStaticBuildings(StaticBuilding[] buildings, GameObject target)
        {
            DaggerfallStaticBuildings c = target.GetComponent<DaggerfallStaticBuildings>();
            if (c == null)
                c = target.AddComponent<DaggerfallStaticBuildings>();
            if (buildings != null && target != null)
                c.Buildings = buildings;
        }

        private static bool IsCityGate(uint modelID)
        {
            // Two variants of City Gate model known
            return modelID == CityGateOpenModelID || modelID == CityGateClosedModelID;
        }

        private static bool IsBulletinBoard(uint modelID)
        {
            // Only a single variant of Bulletin Board model known
            return modelID == BulletinBoardModelID;
        }

        #endregion
    }
}
