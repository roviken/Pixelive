using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Pixelive.Editor
{
    /// <summary>
    /// Explicit Editor & batchmode utility for P02 art import (47 base + 11 #11 weather/lighting),
    /// 6 Sorting Layer setup, Global Light 2D (#A9BFE0 @ 0.72) layer mask sync,
    /// #14 audio clip importer setup (Standalone + WebGL), and PixeliveArtCatalog generation.
    /// Intentionally NOT an AssetPostprocessor (never mutates assets unexpectedly).
    /// </summary>
    public static class PixeliveP02AssetImporter
    {
        private const string ArtRoot = "Assets/Pixelive/Art";
        private const string AudioRoot = "Assets/Pixelive/Resources/Audio";
        private const string CatalogAssetPath = "Assets/Pixelive/Resources/PixeliveArtCatalog.asset";
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

        private const string BoySheetPath = ArtRoot + "/Characters/Boy/char_boy_sheet_640x256.png";
        private const string GirlSheetPath = ArtRoot + "/Characters/Girl/char_girl_sheet_640x256.png";
        private const string SnowHitSheetPath = ArtRoot + "/VFX/vfx_snow_hit_sheet_256x64.png";

        // #11 Weather & Festive Lighting animated sheets
        private const string StringLightsSheetPath = ArtRoot + "/Props/prop_string_lights_sheet_192x28.png";
        private const string BrazierSheetPath = ArtRoot + "/Props/prop_brazier_lit_sheet_96x40.png";
        private const string SnowSparkleSheetPath = ArtRoot + "/VFX/vfx_snow_sparkle_sheet_64x16.png";

        private static readonly Color GlobalNightColor = new Color(169f / 255f, 191f / 255f, 224f / 255f, 1f); // #A9BFE0
        private const float GlobalNightIntensity = 0.72f;

        // Exact Unity normalized pivots from RUNTIME_MANIFEST_P02.json + MANIFEST_P02_11.json
        private static readonly Dictionary<string, Vector2> SinglePivots = new Dictionary<string, Vector2>(StringComparer.OrdinalIgnoreCase)
        {
            { "Buildings/cabin_roof_fade.png", new Vector2(0.5f, 0.1429f) },
            { "Buildings/cabin_walls_base.png", new Vector2(0.5f, 0.1429f) },
            { "Buildings/prop_market_stall.png", new Vector2(0.5208f, 0.1136f) },
            { "Buildings/tree_canopy_fade.png", new Vector2(0.5f, 0.0781f) },
            { "Buildings/tree_trunk_base.png", new Vector2(0.5f, 0.0781f) },
            { "Props/arch_overhead_beam.png", new Vector2(0.5f, 0.15f) },
            { "Props/arch_pillars_base.png", new Vector2(0.5f, 0.15f) },
            { "Props/prop_bench_se.png", new Vector2(0.5f, 0.2083f) },
            { "Props/prop_bench_sw.png", new Vector2(0.5f, 0.2083f) },
            { "Props/prop_bunting_overhead.png", new Vector2(0.5f, 0.5f) },
            { "Props/prop_candy_cane_post.png", new Vector2(0.5f, 0.0833f) },
            { "Props/prop_gifts.png", new Vector2(0.5f, 0.1667f) },
            { "Props/prop_mailbox.png", new Vector2(0.5f, 0.0833f) },
            { "Props/prop_notice_board.png", new Vector2(0.5f, 0.1562f) },
            { "Props/prop_snowball_pile.png", new Vector2(0.5f, 0.25f) },
            { "Props/prop_snowman.png", new Vector2(0.5f, 0.125f) },
            { "Props/prop_street_lamp.png", new Vector2(0.5f, 0.1053f) },
            { "Props/prop_target_flag.png", new Vector2(0.4167f, 0.1333f) },
            { "Props/prop_wood_stack.png", new Vector2(0.5f, 0.1111f) },
            { "Props/prop_wreath.png", new Vector2(0.5f, 0.1667f) },
            { "Props/prop_string_lights_iso_ne.png", new Vector2(0.5f, 0.5f) },
            { "Props/prop_string_lights_iso_nw.png", new Vector2(0.5f, 0.5f) },
            { "Decals/decal_char_shadow.png", new Vector2(0.5f, 0.5f) },
            { "Decals/decal_lamp_pool_warm.png", new Vector2(0.5f, 0.5f) },
            { "Decals/decal_window_spill.png", new Vector2(0.5f, 0.5f) },
            { "Lights/light_halo_amber_64.png", new Vector2(0.5f, 0.5f) },
            { "Lights/light_halo_tree_128.png", new Vector2(0.5f, 0.5f) },
            { "Tiles/tile_ice_patch.png", new Vector2(0.5f, 0.5f) },
            { "Tiles/tile_path_cross.png", new Vector2(0.5f, 0.5f) },
            { "Tiles/tile_snow_block.png", new Vector2(0.5f, 0.6667f) },
            { "Tiles/tile_snow_cobble.png", new Vector2(0.5f, 0.5f) },
            { "Tiles/tile_snow_flat.png", new Vector2(0.5f, 0.5f) },
            { "Tiles/tile_snow_tracks.png", new Vector2(0.5f, 0.5f) },
            { "Tiles/tile_trans_cobble_ne.png", new Vector2(0.5f, 0.5f) },
            { "Tiles/tile_trans_cobble_nw.png", new Vector2(0.5f, 0.5f) },
            { "Tiles/tile_trans_cobble_se.png", new Vector2(0.5f, 0.5f) },
            { "Tiles/tile_trans_cobble_sw.png", new Vector2(0.5f, 0.5f) },
            { "Tiles/tile_trans_ice_nw.png", new Vector2(0.5f, 0.5f) },
            { "Tiles/tile_trans_ice_se.png", new Vector2(0.5f, 0.5f) },
            { "VFX/vfx_flake_big_crystal.png", new Vector2(0.5f, 0.5f) },
            { "VFX/vfx_flake_med.png", new Vector2(0.5f, 0.5f) },
            { "VFX/vfx_flake_small.png", new Vector2(0.5f, 0.5f) },
            { "VFX/vfx_flake_star.png", new Vector2(0.5f, 0.5f) },
            { "VFX/vfx_ice_shield_0.png", new Vector2(0.5f, 0.5f) },
            { "VFX/vfx_ice_shield_1.png", new Vector2(0.5f, 0.5f) },
            { "VFX/vfx_smoke_0.png", new Vector2(0.5f, 0.5f) },
            { "VFX/vfx_smoke_1.png", new Vector2(0.5f, 0.5f) },
            { "VFX/vfx_smoke_2.png", new Vector2(0.5f, 0.5f) },
            { "VFX/vfx_snowball_fly_0.png", new Vector2(0.5f, 0.5f) },
            { "VFX/vfx_snowball_fly_1.png", new Vector2(0.5f, 0.5f) },
            { "VFX/vfx_snowball_fly_2.png", new Vector2(0.5f, 0.5f) },
            { "VFX/vfx_snowball_fly_3.png", new Vector2(0.5f, 0.5f) },
        };

        private static readonly HashSet<string> BilinearSprites = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Decals/decal_char_shadow.png",
            "Decals/decal_lamp_pool_warm.png",
            "Decals/decal_window_spill.png",
            "Lights/light_halo_amber_64.png",
            "Lights/light_halo_tree_128.png",
        };

        [MenuItem("Pixelive/P02/Audit Sorting Layers (Read-Only)")]
        public static void AuditSortingLayers()
        {
            var missing = new List<string>();
            for (int i = 0; i < PixeliveSorting.ExpectedLayers.Length; i++)
            {
                string layer = PixeliveSorting.ExpectedLayers[i];
                if (!PixeliveSorting.SortingLayerExists(layer))
                    missing.Add(layer);
            }

            if (missing.Count == 0)
                Debug.Log("[Pixelive P02] All 6 expected Sorting Layers are present.");
            else
                Debug.LogWarning("[Pixelive P02] Missing Sorting Layers: " + string.Join(", ", missing));
        }

        [MenuItem("Pixelive/P02/Setup 6 Layers, Import Art+Weather+Audio & Build Catalog")]
        public static void ConfigureAll()
        {
            ConfigureSortingLayersAndGlobalLight();
            ConfigureCjkFont();
            ConfigureAllSingleSprites();
            SliceImportedSheets();
            ConfigureAudioClips();
            BuildArtCatalog();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Pixelive P02] ConfigureAll completed cleanly.");
        }

        public static void ConfigureCjkFont()
        {
            const string fontPath = "Assets/Pixelive/Resources/Fonts/NotoSansSC-Regular.otf";
            var importer = AssetImporter.GetAtPath(fontPath) as TrueTypeFontImporter;
            if (importer == null)
                throw new FileNotFoundException("Expected SIL OFL CJK font not found at " + fontPath);

            importer.includeFontData = true;
            importer.fontTextureCase = FontTextureCase.Dynamic;
            importer.SaveAndReimport();
            Debug.Log("[Pixelive P02] Configured NotoSansSC-Regular.otf (includeFontData=true, Dynamic).");
        }

        public static void ConfigureAudioClips()
        {
            // Note: Unity 6 WebGL audio backend requires DecompressOnLoad + AAC (or PCM) to avoid
            // FMOD_OPENMEMORY_POINT / FSB load errors on CompressedInMemory/Vorbis clips during WebGL builds.
            ConfigureAudioFile("bgm_christmas_town_loop.wav", forceMono: false,
                defaultLoad: AudioClipLoadType.Streaming, defaultFormat: AudioCompressionFormat.Vorbis, defaultQuality: 0.70f,
                webglLoad: AudioClipLoadType.DecompressOnLoad, webglFormat: AudioCompressionFormat.AAC, webglQuality: 0.70f);
            ConfigureAudioFile("amb_winter_wind_loop.wav", forceMono: false,
                defaultLoad: AudioClipLoadType.CompressedInMemory, defaultFormat: AudioCompressionFormat.Vorbis, defaultQuality: 0.60f,
                webglLoad: AudioClipLoadType.DecompressOnLoad, webglFormat: AudioCompressionFormat.AAC, webglQuality: 0.60f);
            ConfigureAudioFile("amb_sleigh_bells_soft.wav", forceMono: false,
                defaultLoad: AudioClipLoadType.CompressedInMemory, defaultFormat: AudioCompressionFormat.Vorbis, defaultQuality: 0.65f,
                webglLoad: AudioClipLoadType.DecompressOnLoad, webglFormat: AudioCompressionFormat.AAC, webglQuality: 0.65f);
            ConfigureAudioFile("sfx_bell_chime.wav", forceMono: true,
                defaultLoad: AudioClipLoadType.DecompressOnLoad, defaultFormat: AudioCompressionFormat.ADPCM, defaultQuality: 0.75f,
                webglLoad: AudioClipLoadType.DecompressOnLoad, webglFormat: AudioCompressionFormat.AAC, webglQuality: 0.75f);
            ConfigureAudioFile("sfx_ready_complete.wav", forceMono: false,
                defaultLoad: AudioClipLoadType.DecompressOnLoad, defaultFormat: AudioCompressionFormat.Vorbis, defaultQuality: 0.75f,
                webglLoad: AudioClipLoadType.DecompressOnLoad, webglFormat: AudioCompressionFormat.AAC, webglQuality: 0.75f);
            ConfigureAudioFile("sfx_ready_cancel.wav", forceMono: true,
                defaultLoad: AudioClipLoadType.DecompressOnLoad, defaultFormat: AudioCompressionFormat.ADPCM, defaultQuality: 0.75f,
                webglLoad: AudioClipLoadType.DecompressOnLoad, webglFormat: AudioCompressionFormat.AAC, webglQuality: 0.75f);
            ConfigureAudioFile("sfx_ui_click.wav", forceMono: true,
                defaultLoad: AudioClipLoadType.DecompressOnLoad, defaultFormat: AudioCompressionFormat.PCM, defaultQuality: 1.0f,
                webglLoad: AudioClipLoadType.DecompressOnLoad, webglFormat: AudioCompressionFormat.PCM, webglQuality: 1.0f);
            ConfigureAudioFile("sfx_footstep_snow_01.wav", forceMono: true,
                defaultLoad: AudioClipLoadType.DecompressOnLoad, defaultFormat: AudioCompressionFormat.ADPCM, defaultQuality: 0.70f,
                webglLoad: AudioClipLoadType.DecompressOnLoad, webglFormat: AudioCompressionFormat.AAC, webglQuality: 0.70f);
            ConfigureAudioFile("sfx_footstep_snow_02.wav", forceMono: true,
                defaultLoad: AudioClipLoadType.DecompressOnLoad, defaultFormat: AudioCompressionFormat.ADPCM, defaultQuality: 0.70f,
                webglLoad: AudioClipLoadType.DecompressOnLoad, webglFormat: AudioCompressionFormat.AAC, webglQuality: 0.70f);
            ConfigureAudioFile("sfx_footstep_snow_03.wav", forceMono: true,
                defaultLoad: AudioClipLoadType.DecompressOnLoad, defaultFormat: AudioCompressionFormat.ADPCM, defaultQuality: 0.70f,
                webglLoad: AudioClipLoadType.DecompressOnLoad, webglFormat: AudioCompressionFormat.AAC, webglQuality: 0.70f);
            Debug.Log("[Pixelive P02] Configured 10 #14 audio clips (Standalone + WebGL DecompressOnLoad/AAC overrides).");
        }

        private static void ConfigureAudioFile(
            string fileName,
            bool forceMono,
            AudioClipLoadType defaultLoad,
            AudioCompressionFormat defaultFormat,
            float defaultQuality,
            AudioClipLoadType webglLoad,
            AudioCompressionFormat webglFormat,
            float webglQuality)
        {
            string path = AudioRoot + "/" + fileName;
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null)
            {
                Debug.LogWarning("[Pixelive P02] Audio file missing: " + path);
                return;
            }

            importer.forceToMono = forceMono;
            importer.loadInBackground = defaultLoad == AudioClipLoadType.Streaming;

            var def = importer.defaultSampleSettings;
            def.loadType = defaultLoad;
            def.compressionFormat = defaultFormat;
            def.quality = defaultQuality;
            def.preloadAudioData = defaultLoad != AudioClipLoadType.Streaming;
            importer.defaultSampleSettings = def;

            var web = importer.GetOverrideSampleSettings("WebGL");
            web.loadType = webglLoad;
            web.compressionFormat = webglFormat;
            web.quality = webglQuality;
            web.preloadAudioData = true;
            importer.SetOverrideSampleSettings("WebGL", web);

            importer.SaveAndReimport();
        }

        public static void ConfigureSortingLayersAndGlobalLight()
        {
            var tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets == null || tagManagerAssets.Length == 0)
                throw new InvalidOperationException("Failed to load ProjectSettings/TagManager.asset");

            var tagManager = new SerializedObject(tagManagerAssets[0]);
            var sortingLayersProp = tagManager.FindProperty("m_SortingLayers");
            if (sortingLayersProp == null)
                throw new InvalidOperationException("m_SortingLayers property missing in TagManager.asset");

            var existingIds = new HashSet<string>(StringComparer.Ordinal);
            int maxUniqueId = 0;
            for (int i = 0; i < sortingLayersProp.arraySize; i++)
            {
                var el = sortingLayersProp.GetArrayElementAtIndex(i);
                existingIds.Add(el.FindPropertyRelative("name").stringValue);
                int uid = el.FindPropertyRelative("uniqueID").intValue;
                if (uid > maxUniqueId) maxUniqueId = uid;
            }

            int nextUid = Math.Max(maxUniqueId + 1, 101);
            foreach (var layerName in PixeliveSorting.ExpectedLayers)
            {
                if (existingIds.Contains(layerName)) continue;
                int idx = sortingLayersProp.arraySize;
                sortingLayersProp.InsertArrayElementAtIndex(idx);
                var el = sortingLayersProp.GetArrayElementAtIndex(idx);
                el.FindPropertyRelative("name").stringValue = layerName;
                el.FindPropertyRelative("uniqueID").intValue = nextUid++;
                el.FindPropertyRelative("locked").boolValue = false;
                existingIds.Add(layerName);
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();

            // Sync SampleScene Global Light 2D to #A9BFE0 @ 0.72 across Default + all 6 layers.
            var scene = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
            int lightUpdated = 0;
            var allLights = UnityEngine.Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var light in allLights)
            {
                if (light.lightType != Light2D.LightType.Global) continue;
                light.color = GlobalNightColor;
                light.intensity = GlobalNightIntensity;
                var so = new SerializedObject(light);
                var applyProp = so.FindProperty("m_ApplyToSortingLayers");
                if (applyProp != null)
                {
                    var layers = SortingLayer.layers;
                    applyProp.arraySize = layers.Length;
                    for (int i = 0; i < layers.Length; i++)
                    {
                        applyProp.GetArrayElementAtIndex(i).intValue = layers[i].id;
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorUtility.SetDirty(light);
                lightUpdated++;
            }

            if (lightUpdated == 0)
                throw new InvalidOperationException("No Global Light 2D found in SampleScene.unity");

            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Pixelive P02] Configured 6 Sorting Layers and updated {lightUpdated} Global Light 2D (#A9BFE0 @ 0.72).");
        }

        private static void ConfigureAllSingleSprites()
        {
            int count = 0;
            foreach (var kv in SinglePivots)
            {
                string assetPath = ArtRoot + "/" + kv.Key;
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null)
                    throw new FileNotFoundException("Expected runtime PNG not found in project: " + assetPath);

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = PixeliveCharacterAnimSpec.PixelsPerUnit;
                importer.filterMode = BilinearSprites.Contains(kv.Key) ? FilterMode.Bilinear : FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = kv.Value;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);

                importer.SaveAndReimport();
                count++;
            }
            Debug.Log($"[Pixelive P02] Configured {count} single runtime PNG sprites (PPU=64, Uncompressed, MipMaps=Off).");
        }

        [MenuItem("Pixelive/P02/Slice Imported Character, VFX & Weather Sheets")]
        public static void SliceImportedSheets()
        {
            int processed = 0;
            foreach (var path in new[] { BoySheetPath, GirlSheetPath })
            {
                if (SliceGridSheet(
                    path,
                    PixeliveCharacterAnimSpec.Columns,
                    PixeliveCharacterAnimSpec.Rows,
                    PixeliveCharacterAnimSpec.CellSize,
                    PixeliveCharacterAnimSpec.CellSize,
                    PixeliveCharacterAnimSpec.UnityPivot,
                    (col, rowTopDown) =>
                    {
                        string dir = PixeliveCharacterAnimSpec.RowOrder[rowTopDown].ToLowerInvariant();
                        string act = PixeliveCharacterAnimSpec.ColumnOrder[col];
                        return $"{dir}_{act}";
                    }))
                {
                    processed++;
                }
            }

            if (SliceGridSheet(
                SnowHitSheetPath,
                PixeliveCharacterAnimSpec.SnowHitCols,
                PixeliveCharacterAnimSpec.SnowHitRows,
                PixeliveCharacterAnimSpec.CellSize,
                PixeliveCharacterAnimSpec.CellSize,
                PixeliveCharacterAnimSpec.SnowHitUnityPivot,
                (col, _) => $"vfx_snow_hit_{col}"))
            {
                processed++;
            }

            // #11 Weather & Festive Lighting sprite sheets
            if (SliceGridSheet(StringLightsSheetPath, 2, 1, 96, 28, new Vector2(0.5f, 0.5f), (col, _) => $"prop_string_lights_{col}"))
                processed++;
            if (SliceGridSheet(BrazierSheetPath, 3, 1, 32, 40, new Vector2(0.5f, 0.15f), (col, _) => $"prop_brazier_lit_{col}"))
                processed++;
            if (SliceGridSheet(SnowSparkleSheetPath, 4, 1, 16, 16, new Vector2(0.5f, 0.5f), (col, _) => $"vfx_snow_sparkle_{col}"))
                processed++;

            if (processed != 6)
                throw new InvalidOperationException($"Expected 6 sprite sheets sliced, got {processed}.");

            Debug.Log($"[Pixelive P02] Sliced {processed} sprite sheets.");
        }

        private static bool SliceGridSheet(
            string assetPath,
            int cols,
            int rows,
            int cellW,
            int cellH,
            Vector2 pivotNorm,
            Func<int, int, string> nameBuilder)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[Pixelive P02] Missing sheet: {assetPath}");
                return false;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PixeliveCharacterAnimSpec.PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
                throw new InvalidOperationException($"No ISpriteEditorDataProvider for {assetPath}");

            dataProvider.InitSpriteEditorDataProvider();

            var rects = new List<SpriteRect>(cols * rows);
            for (int rowTopDown = 0; rowTopDown < rows; rowTopDown++)
            {
                int unityY = (rows - 1 - rowTopDown) * cellH;
                for (int col = 0; col < cols; col++)
                {
                    rects.Add(new SpriteRect
                    {
                        name = nameBuilder(col, rowTopDown),
                        rect = new Rect(col * cellW, unityY, cellW, cellH),
                        alignment = SpriteAlignment.Custom,
                        pivot = pivotNorm,
                        border = Vector4.zero,
                        spriteID = GUID.Generate(),
                    });
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            var nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameFileIdProvider != null)
            {
                var pairs = new List<SpriteNameFileIdPair>(rects.Count);
                for (int i = 0; i < rects.Count; i++)
                    pairs.Add(new SpriteNameFileIdPair(rects[i].name, rects[i].spriteID));
                nameFileIdProvider.SetNameFileIdPairs(pairs);
            }

            dataProvider.Apply();
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
            return true;
        }

        private static void BuildArtCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<PixeliveArtCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<PixeliveArtCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            catalog.TileSnowFlat = LoadSingle("Tiles/tile_snow_flat.png");
            catalog.TileSnowCobble = LoadSingle("Tiles/tile_snow_cobble.png");
            catalog.TileIcePatch = LoadSingle("Tiles/tile_ice_patch.png");
            catalog.TilePathCross = LoadSingle("Tiles/tile_path_cross.png");
            catalog.TileSnowTracks = LoadSingle("Tiles/tile_snow_tracks.png");

            catalog.TreeTrunkBase = LoadSingle("Buildings/tree_trunk_base.png");
            catalog.TreeCanopyFade = LoadSingle("Buildings/tree_canopy_fade.png");
            catalog.CabinWallsBase = LoadSingle("Buildings/cabin_walls_base.png");
            catalog.CabinRoofFade = LoadSingle("Buildings/cabin_roof_fade.png");
            catalog.MarketStall = LoadSingle("Buildings/prop_market_stall.png");

            catalog.ArchPillarsBase = LoadSingle("Props/arch_pillars_base.png");
            catalog.ArchOverheadBeam = LoadSingle("Props/arch_overhead_beam.png");
            catalog.PropBenchSe = LoadSingle("Props/prop_bench_se.png");
            catalog.PropBenchSw = LoadSingle("Props/prop_bench_sw.png");
            catalog.PropBuntingOverhead = LoadSingle("Props/prop_bunting_overhead.png");
            catalog.PropCandyCanePost = LoadSingle("Props/prop_candy_cane_post.png");
            catalog.PropGifts = LoadSingle("Props/prop_gifts.png");
            catalog.PropMailbox = LoadSingle("Props/prop_mailbox.png");
            catalog.PropNoticeBoard = LoadSingle("Props/prop_notice_board.png");
            catalog.PropSnowballPile = LoadSingle("Props/prop_snowball_pile.png");
            catalog.PropSnowman = LoadSingle("Props/prop_snowman.png");
            catalog.PropStreetLamp = LoadSingle("Props/prop_street_lamp.png");
            catalog.PropTargetFlag = LoadSingle("Props/prop_target_flag.png");
            catalog.PropWoodStack = LoadSingle("Props/prop_wood_stack.png");
            catalog.PropWreath = LoadSingle("Props/prop_wreath.png");

            // #11 Weather & Festive Lighting sprites
            catalog.DecalCharShadow = LoadSingle("Decals/decal_char_shadow.png");
            catalog.DecalLampPoolWarm = LoadSingle("Decals/decal_lamp_pool_warm.png");
            catalog.DecalWindowSpill = LoadSingle("Decals/decal_window_spill.png");
            catalog.LightHaloAmber = LoadSingle("Lights/light_halo_amber_64.png");
            catalog.LightHaloTree = LoadSingle("Lights/light_halo_tree_128.png");
            catalog.PropStringLightsIsoNe = LoadSingle("Props/prop_string_lights_iso_ne.png");
            catalog.PropStringLightsIsoNw = LoadSingle("Props/prop_string_lights_iso_nw.png");
            catalog.VfxFlakeBigCrystal = LoadSingle("VFX/vfx_flake_big_crystal.png");
            catalog.PropStringLightsFrames = LoadNamedFrames(StringLightsSheetPath, new[] { "prop_string_lights_0", "prop_string_lights_1" });
            catalog.PropBrazierFrames = LoadNamedFrames(BrazierSheetPath, new[] { "prop_brazier_lit_0", "prop_brazier_lit_1", "prop_brazier_lit_2" });
            catalog.VfxSnowSparkleFrames = LoadNamedFrames(SnowSparkleSheetPath, new[] { "vfx_snow_sparkle_0", "vfx_snow_sparkle_1", "vfx_snow_sparkle_2", "vfx_snow_sparkle_3" });

            catalog.BoyFrames = LoadCharacterFrames(BoySheetPath);
            catalog.GirlFrames = LoadCharacterFrames(GirlSheetPath);
            catalog.SnowHitFrames = LoadNamedFrames(SnowHitSheetPath, new[]
            {
                "vfx_snow_hit_0", "vfx_snow_hit_1", "vfx_snow_hit_2", "vfx_snow_hit_3"
            });
            catalog.SnowballFlyFrames = new[]
            {
                LoadSingle("VFX/vfx_snowball_fly_0.png"),
                LoadSingle("VFX/vfx_snowball_fly_1.png"),
                LoadSingle("VFX/vfx_snowball_fly_2.png"),
                LoadSingle("VFX/vfx_snowball_fly_3.png"),
            };

            var all = new List<Sprite>(SinglePivots.Count);
            foreach (var rel in SinglePivots.Keys)
                all.Add(LoadSingle(rel));
            catalog.AllSingleSprites = all.ToArray();

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Pixelive P02] Built PixeliveArtCatalog: {all.Count} single + Boy({catalog.BoyFrames.Length}) + Girl({catalog.GirlFrames.Length}) + SnowHit({catalog.SnowHitFrames.Length}) + #11 sheets.");
        }

        private static Sprite LoadSingle(string relPath)
        {
            string full = ArtRoot + "/" + relPath;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(full);
            if (sprite == null)
                throw new InvalidOperationException("Failed to load Sprite at " + full);
            return sprite;
        }

        private static Sprite[] LoadCharacterFrames(string sheetPath)
        {
            var expected = new List<string>(PixeliveCharacterAnimSpec.Rows * PixeliveCharacterAnimSpec.Columns);
            for (int r = 0; r < PixeliveCharacterAnimSpec.Rows; r++)
            {
                string dir = PixeliveCharacterAnimSpec.RowOrder[r].ToLowerInvariant();
                for (int c = 0; c < PixeliveCharacterAnimSpec.Columns; c++)
                    expected.Add($"{dir}_{PixeliveCharacterAnimSpec.ColumnOrder[c]}");
            }
            return LoadNamedFrames(sheetPath, expected.ToArray());
        }

        private static Sprite[] LoadNamedFrames(string sheetPath, string[] names)
        {
            var map = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(sheetPath))
            {
                if (obj is Sprite sp)
                    map[sp.name] = sp;
            }
            var ordered = new Sprite[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                if (!map.TryGetValue(names[i], out var sp))
                    throw new InvalidOperationException($"Missing sliced sprite '{names[i]}' in {sheetPath}");
                ordered[i] = sp;
            }
            return ordered;
        }
    }
}
