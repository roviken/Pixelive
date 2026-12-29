using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Pixelive;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public sealed class SnowbellArenaBuilder : IPreprocessBuildWithReport
{
    private const string Folder = "Assets/Pixelive/Resources/Snowbell";
    private const string PrefabPath = Folder + "/SnowbellArena.prefab";
    private const string CatalogPath = "Assets/Pixelive/Resources/PixeliveArtCatalog.asset";

    [Serializable] private sealed class Point { public float x, y; }
    [Serializable] private sealed class Decoration { public string kind; public float x, y; }
    [Serializable] private sealed class Obstacle
    {
        public string id, kind;
        public float minX, maxX, minY, maxY, x, y, radius;
    }
    [Serializable] private sealed class Map
    {
        public int arenaSize;
        public float centerHalf, crossHalf, ringStart;
        public Point[] spawnPoints, powerupAnchors;
        public Obstacle[] obstacles;
        public Decoration[] decorations;
    }

    public int callbackOrder => 0;

    private static string ReadSource() =>
        File.ReadAllText(Path.Combine(Application.dataPath, "../../server/snowbell_arena.json")).Replace("\r\n", "\n");

    private static string Revision(string source)
    {
        using var sha = SHA256.Create();
        string tokens = Regex.Replace(source, @"""(?:\\.|[^""\\])*""|\s+",
            match => match.Value[0] == '"' ? match.Value : "");
        return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(tokens))).Replace("-", "").ToLowerInvariant();
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        var layout = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)?.GetComponent<SnowbellArenaLayout>();
        if (layout == null || layout.MapRevision != Revision(ReadSource()))
            throw new BuildFailedException("Snowbell map changed. Run Pixelive > Snowbell > Rebuild Arena.");
    }

    [MenuItem("Pixelive/Snowbell/Rebuild Arena")]
    public static void Rebuild()
    {
        string source = ReadSource();
        var map = JsonUtility.FromJson<Map>(source);
        if (map.arenaSize <= 0 || (map.arenaSize & 1) != 0 || map.spawnPoints.Length != 8 ||
            map.powerupAnchors.Length != 3)
            throw new InvalidDataException("Expected an even arena size, eight spawns and three supply anchors.");

        var catalog = AssetDatabase.LoadAssetAtPath<PixeliveArtCatalog>(CatalogPath);
        if (catalog == null) throw new InvalidDataException($"Missing art catalog: {CatalogPath}");
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Pixelive/Resources", "Snowbell");

        var current = SceneManager.GetActiveScene();
        var mode = SceneManager.sceneCount == 1 && string.IsNullOrEmpty(current.path) && !current.isDirty
            ? NewSceneMode.Single : NewSceneMode.Additive;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
        try
        {
            var root = new GameObject("SnowbellArena", typeof(SnowbellArenaLayout));
            SceneManager.MoveGameObjectToScene(root, scene);
            var layout = root.GetComponent<SnowbellArenaLayout>();
            layout.SetMap(Revision(source), map.arenaSize);
            BuildTilemap(root.transform, map, catalog);
            BuildObjects(root.transform, map, catalog);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (prefab == null) throw new IOException($"Failed to save {PrefabPath}");
            UnityEngine.Object.DestroyImmediate(root);

            // Preserve scene-local camera and lighting edits when updating the shared prefab.
            if (!File.Exists(SnowbellArenaLayout.ScenePath))
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                SceneManager.MoveGameObjectToScene(cameraObject, scene);
                cameraObject.tag = "MainCamera";
                instance.GetComponent<SnowbellArenaLayout>().Frame(cameraObject.GetComponent<Camera>());
                if (!EditorSceneManager.SaveScene(scene, SnowbellArenaLayout.ScenePath))
                    throw new IOException("Could not save Snowbell Arena scene.");
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Snowbell Arena rebuilt ({Revision(source)}).");
        }
        finally
        {
            if (mode == NewSceneMode.Additive) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void BuildTilemap(Transform parent, Map map, PixeliveArtCatalog catalog)
    {
        var grid = new GameObject("Isometric Terrain", typeof(Grid)).GetComponent<Grid>();
        grid.transform.SetParent(parent, false);
        grid.cellLayout = GridLayout.CellLayout.Isometric;
        grid.cellSize = new Vector3(1f, 0.5f, 1f);
        var ground = new GameObject("Snow and paths", typeof(Tilemap), typeof(TilemapRenderer));
        ground.transform.SetParent(grid.transform, false);
        var tilemap = ground.GetComponent<Tilemap>();
        tilemap.tileAnchor = new Vector3(.5f, .5f, 0f);
        ground.GetComponent<TilemapRenderer>().sortingOrder = -3000;

        var snow = TileAsset("Snow", catalog.TileSnowFlat, Color.white);
        var snowShade = TileAsset("SnowShade", catalog.TileSnowFlat, new Color32(231, 240, 251, 255));
        var path = TileAsset("CrossPath", catalog.TileSnowCobble, Color.white);
        var ring = TileAsset("RingPath", catalog.TileSnowCobble, new Color32(183, 208, 233, 255));
        var center = TileAsset("CenterIce", catalog.TileIcePatch, new Color32(211, 228, 252, 255));
        int half = map.arenaSize / 2;
        for (int x = -half - 1; x <= half; x++)
        for (int y = -half - 1; y <= half; y++)
        {
            float ax = Mathf.Abs(x + .5f);
            float ay = Mathf.Abs(y + .5f);
            float edge = Mathf.Max(ax, ay);
            // The outer snow apron supports non-playable border decorations.
            Tile tile = edge > half ? snowShade
                : edge <= map.centerHalf ? center
                : edge >= map.ringStart ? ring
                : Mathf.Min(ax, ay) <= map.crossHalf ? path
                : ((x + y) & 1) == 0 ? snow : snowShade;
            tilemap.SetTile(new Vector3Int(x, y, 0), tile);
        }

        var expected = PixeliveBattleProtocol.IsoProject(.5f, .5f);
        var actual = (Vector2)tilemap.GetCellCenterWorld(Vector3Int.zero);
        grid.transform.localPosition += (Vector3)(expected - actual);
        var positiveX = (Vector2)tilemap.GetCellCenterWorld(Vector3Int.right);
        var positiveY = (Vector2)tilemap.GetCellCenterWorld(Vector3Int.up);
        if (Vector2.Distance(positiveX, PixeliveBattleProtocol.IsoProject(1.5f, .5f)) > .001f ||
            Vector2.Distance(positiveY, PixeliveBattleProtocol.IsoProject(.5f, 1.5f)) > .001f)
            throw new InvalidOperationException("Arena Tilemap projection differs from gameplay projection.");
        tilemap.CompressBounds();
    }

    private static Tile TileAsset(string name, Sprite sprite, Color tint)
    {
        if (sprite == null) throw new InvalidDataException($"Missing Snowbell tile sprite: {name}");
        string path = $"{Folder}/{name}.asset";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, path);
        }
        tile.sprite = sprite;
        tile.color = tint;
        tile.colliderType = Tile.ColliderType.None;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    private static void BuildObjects(Transform root, Map map, PixeliveArtCatalog catalog)
    {
        var walls = Group(root, "Solid cover and crates");
        var markers = Group(root, "Spawn and supply markers");
        var border = Group(root, "Holiday border");
        var wall = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Pixelive/Art/Tiles/tile_snow_block.png");
        var crate = Placeholder("Crate", 48, 42, new Color32(161, 110, 66, 255), false);
        var fence = Placeholder("Fence", 72, 34, new Color32(151, 97, 65, 255), true);
        foreach (var o in map.obstacles)
        {
            if (o.kind == "aabb")
            {
                var group = Group(walls, o.id);
                float width = o.maxX - o.minX;
                float height = o.maxY - o.minY;
                int cols = Mathf.CeilToInt(width);
                int rows = Mathf.CeilToInt(height);
                for (int x = 0; x < cols; x++)
                for (int y = 0; y < rows; y++)
                {
                    var block = Prop(group, $"Snow block {x},{y}", wall,
                        o.minX + (x + .5f) * width / cols, o.minY + (y + .5f) * height / rows);
                    float scale = (width / cols + height / rows) * .5f;
                    block.transform.localScale = new Vector3(scale, scale, 1f);
                }
            }
            else
            {
                var sprite = Prop(walls, o.id, crate, o.x, o.y);
                sprite.transform.localScale = Vector3.one * (o.radius / .55f);
            }
        }

        for (int i = 0; i < map.spawnPoints.Length; i++)
        {
            var p = map.spawnPoints[i];
            var renderer = Prop(markers, $"Spawn {i + 1}", catalog.TileSnowTracks, p.x, p.y);
            renderer.color = new Color32(150, 199, 237, 255);
            renderer.sortingOrder = -2900;
        }
        for (int i = 0; i < map.powerupAnchors.Length; i++)
        {
            var p = map.powerupAnchors[i];
            var renderer = Prop(markers, $"Supply {i + 1}", catalog.TileIcePatch, p.x, p.y);
            renderer.color = new Color32(255, 206, 126, 255);
            renderer.sortingOrder = -2890;
        }

        foreach (var d in map.decorations)
        {
            switch (d.kind)
            {
                case "tree":
                    Prop(border, "Tree trunk", catalog.TreeTrunkBase, d.x, d.y);
                    Prop(border, "Decorated canopy", catalog.TreeCanopyFade, d.x, d.y, 1);
                    break;
                case "lamp":
                    var pool = Prop(border, "Warm lamp pool", catalog.DecalLampPoolWarm, d.x, d.y);
                    pool.sortingOrder = -2800;
                    pool.color = new Color(1f, .87f, .60f, .8f);
                    Prop(border, "Street lamp", catalog.PropStreetLamp, d.x, d.y);
                    break;
                case "gifts":
                    Prop(border, "Gift pile", catalog.PropGifts, d.x, d.y);
                    break;
                case "candy":
                    Prop(border, "Candy cane", catalog.PropCandyCanePost, d.x, d.y);
                    break;
                case "lightsX":
                case "lightsY":
                    Prop(border, "Holiday string lights", d.kind == "lightsX" ?
                        catalog.PropStringLightsIsoNe : catalog.PropStringLightsIsoNw, d.x, d.y, 2);
                    break;
                default:
                    var fenceSegment = Prop(border, "Snowy fence", fence, d.x, d.y);
                    fenceSegment.flipX = d.kind == "fenceY";
                    break;
            }
        }
    }

    private static Transform Group(Transform parent, string label)
    {
        var group = new GameObject(label).transform;
        group.SetParent(parent, false);
        return group;
    }

    private static SpriteRenderer Prop(Transform parent, string label, Sprite sprite, float x, float y, int bias = 0)
    {
        if (sprite == null) throw new InvalidDataException($"Missing Snowbell prop sprite: {label}");
        var group = Group(parent, label);
        var position = PixeliveBattleProtocol.IsoProject(x, y);
        group.localPosition = position;
        var renderer = group.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = Mathf.RoundToInt(-position.y * 100f) + bias;
        return renderer;
    }

    private static Sprite Placeholder(string name, int width, int height, Color32 wood, bool fence)
    {
        string path = $"{Folder}/{name}Placeholder.asset";
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            if (asset is Sprite existing) return existing;

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[width * height];
        var snow = new Color32(222, 240, 251, 255);
        var shadow = new Color32(102, 67, 54, 255);
        if (fence)
        {
            Face(pixels, width, height, wood, new(2, 8), new(69, 24), new(69, 30), new(2, 14));
            Face(pixels, width, height, shadow, new(2, 3), new(69, 19), new(69, 22), new(2, 6));
            Face(pixels, width, height, snow, new(2, 13), new(69, 29), new(69, 31), new(2, 15));
            Face(pixels, width, height, wood, new(2, 0), new(8, 0), new(8, 18), new(2, 18));
            Face(pixels, width, height, wood, new(64, 15), new(70, 15), new(70, 33), new(64, 33));
        }
        else
        {
            Face(pixels, width, height, wood, new(2, 13), new(24, 2), new(24, 24), new(2, 35));
            Face(pixels, width, height, shadow, new(24, 2), new(46, 13), new(46, 35), new(24, 24));
            Face(pixels, width, height, snow, new(2, 35), new(24, 24), new(46, 35), new(24, 41));
            Face(pixels, width, height, shadow, new(5, 29), new(20, 8), new(23, 8), new(8, 29));
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, fence ? .25f : .28f), 64f);
        sprite.name = name;
        AssetDatabase.CreateAsset(texture, path);
        AssetDatabase.AddObjectToAsset(sprite, texture);
        return sprite;
    }

    private static void Face(Color32[] pixels, int width, int height, Color32 color, params Vector2[] polygon)
    {
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            bool inside = false;
            for (int i = 0, previous = polygon.Length - 1; i < polygon.Length; previous = i++)
            {
                var a = polygon[previous];
                var b = polygon[i];
                if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            if (inside) pixels[y * width + x] = color;
        }
    }
}
