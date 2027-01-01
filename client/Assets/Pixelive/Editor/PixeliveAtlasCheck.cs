using System;
using System.Collections.Generic;
using Pixelive;
using UnityEditor;
using UnityEngine;

public sealed class PixeliveAtlasImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Pixelive/Resources/Town8/", StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 4096;
        importer.mipmapEnabled = false;
        importer.isReadable = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
    }
}

public static class PixeliveAtlasCheck
{
    public static void Run()
    {
        var config = new PixeliveTownAtlas();
        var parts = new List<PixeliveTownAtlas.Layer>();
        for (int c = 0; c < 2; c++)
        {
            int start = parts.Count;
            string role = PixeliveAppearanceCatalog.RoleIdFromIndex(c);
            var outfit = PixeliveAppearanceCatalog.DefaultOutfit(c);
            void Add(string id) => parts.Add(new PixeliveTownAtlas.Layer
                { item = id, path = "Town8/" + id, order = parts.Count });
            Add(PixeliveAppearanceCatalog.BodyId(c));
            Add(PixeliveAppearanceCatalog.FaceId(c));
            for (int i = 0; i < 8; i++)
                if (outfit.GetSlot(i) >= 0) Add(PixeliveAppearanceCatalog.ItemId(c, i, outfit.GetSlot(i)));
            config.layers = parts.ToArray();
            config.Validate();
            if (config.Resolve(role, outfit)?.Count != parts.Count - start) throw new Exception("Default layers incomplete");
            CheckRenderers(config, role, outfit);
            outfit.Shoe = 5;
            if (config.Resolve(role, outfit) != null) throw new Exception("Partial outfits must fall back");
            var cells = new HashSet<Rect>();
            for (int row = 0; row < 8; row++)
            {
                var state = new PixeliveAtlasMotion();
                float angle = row * Mathf.PI / 4;
                var delta = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0);
                int mask = 0;
                for (int t = 0; t < 32; t++)
                {
                    state.Snapshot(delta * 0.051f, true, config.cycle);
                    if (state.Row != row || state.Column >= 8) throw new Exception("Walk direction");
                    mask |= 1 << state.Column;
                    cells.Add(config.Cell(row, state.Column));
                }
                state.Snapshot(Vector3.zero, false, config.cycle);
                for (int t = 0; t < 4; t++)
                {
                    if (state.Row != row || state.Column != t + 8) throw new Exception("Idle direction");
                    mask |= 1 << state.Column;
                    cells.Add(config.Cell(row, state.Column));
                    state.Tick(0.25f, config.idleFps);
                }
                state.Snapshot(-delta * 0.03f, true, config.cycle);
                if (mask != 4095 || state.Row != (row + 4) % 8 || state.Column != 0)
                    throw new Exception("Restart or reversal");
            }
            if (cells.Count != 96 || config.Cell(0, 0).y != 1008 || config.Cell(7, 11).x != 1056)
                throw new Exception("Atlas origin or cell layout");
            Debug.Log($"Town8 contract {role}: 96 distinct cells, eight rows, idle, reversal and incomplete fallback passed");
        }
        var json = Resources.Load<TextAsset>("Town8/manifest");
        if (json == null)
        {
            Debug.Log("Town8 art absent. Only contract checks ran.");
            return;
        }
        var actual = JsonUtility.FromJson<PixeliveTownAtlas>(json.text);
        actual.Validate();
        foreach (var layer in actual.layers)
        {
            var texture = Resources.Load<Texture2D>(layer.path);
            if (!actual.Fits(texture)) throw new Exception("Missing or resized layer " + layer.path);
        }
        for (int c = 0; c < 2; c++)
        {
            var role = PixeliveAppearanceCatalog.RoleIdFromIndex(c);
            var selected = actual.Resolve(role, PixeliveAppearanceCatalog.DefaultOutfit(c));
            Debug.Log($"Town8 {role} default layers available: {selected?.Count ?? 0}");
        }
    }

    private static void CheckRenderers(PixeliveTownAtlas spec, string role, PixeliveOutfitLoadout outfit)
    {
        var tex = new Texture2D(spec.cellWidth * 12, spec.cellHeight * 8, TextureFormat.RGBA32, false);
        var library = new PixeliveAtlasLibrary(spec) { TestTexture = _ => tex };
        var composer = new PixeliveTailorComposer();
        var queue = new PixeliveTownQueue(composer);
        var root = new GameObject("AtlasCheck");
        var body = root.AddComponent<SpriteRenderer>();
        var animator = root.AddComponent<PixeliveSpriteAnimator>();
        var pose = new PixeliveTownActor(queue, Vector2.zero, body, animator, null);
        var actor = new PixeliveAtlasActor(library, pose, body);
        var plaza = new PixelivePlazaConfig();
        try
        {
            string wire = PixeliveAppearanceCatalog.EncodeCompact(role, outfit);
            if (!actor.Snapshot(Vector2.zero, plaza, role, wire)) throw new Exception("Default attach failed");
            actor.Tick(0.05f);
            var group = root.GetComponentInChildren<UnityEngine.Rendering.SortingGroup>();
            var parts = group.GetComponentsInChildren<SpriteRenderer>();
            if (body.enabled || animator.enabled || parts.Length != spec.Resolve(role, outfit).Count)
                throw new Exception("Multiple writers or missing layers");
            foreach (var part in parts)
                if (part.sprite.rect != spec.Cell(3, 8) ||
                    Vector2.Distance(part.sprite.pivot, new Vector2(spec.footX, spec.cellHeight - spec.footY)) > 0.01f)
                    throw new Exception("Incorrect spawn frame or pivot");
            body.sortingOrder = 52;
            actor.Snapshot(new Vector2(0.1f, 0.1f), plaza, role, wire);
            actor.Tick(0.05f);
            if (group.sortingOrder != 52 || parts[0].sprite.rect != spec.Cell(0, 0))
                throw new Exception("North selection or sorting failed");
            actor.Snapshot(new Vector2(-0.1f, -0.1f), plaza, role, wire);
            actor.Tick(0.05f);
            if (parts[0].sprite.rect != spec.Cell(4, 1)) throw new Exception("South reversal failed");
            var missing = outfit.Clone();
            missing.Shoe = 5;
            if (actor.Snapshot(Vector2.zero, plaza, role, PixeliveAppearanceCatalog.EncodeCompact(role, missing)) ||
                !body.enabled || group.gameObject.activeSelf) throw new Exception("Stale outfit");
            Debug.Log($"Town8 {role} Unity renderer fixture: spawn, pivot, sorting, reversal and fallback passed");
        }
        finally
        {
            actor.Dispose();
            pose.Dispose();
            queue.Dispose();
            composer.Dispose();
            library.Dispose();
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
