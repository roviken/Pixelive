using System;
using System.IO;
using System.Reflection;
using Pixelive;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering.Universal;

// Batch-only isolated scene, never save the project or the scene.
public static class PixeliveSceneCheck
{
    public static void Run()
    {
        if (!Application.isBatchMode) throw new Exception("Use an isolated batch editor");
        PixeliveTownWalkCheck.Run();
        CheckLabels();
        string folder = Path.Combine(Directory.GetParent(Application.dataPath).Parent.FullName, "scene-evidence");
        Directory.CreateDirectory(folder);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var config = PixelivePlazaConfig.CreateP02Candidate();
        var catalog = Resources.Load<PixeliveArtCatalog>("PixeliveArtCatalog");
        var camera = new GameObject("Evidence").AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 4.21875f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.gray;
        var sky = new GameObject("Global").AddComponent<Light2D>();
        sky.lightType = Light2D.LightType.Global;
        var owner = new GameObject("Town");
        owner.SetActive(false);
        var world = owner.AddComponent<PixeliveWorld>();
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        void Set(string field, object value) => typeof(PixeliveWorld).GetField(field, flags).SetValue(world, value);
        Set("plazaConfig", config);
        Set("artCatalog", catalog);
        Set("cam", camera);
        typeof(PixeliveWorld).GetMethod("ConfigureGlobalNightLighting", flags).Invoke(world, null);
        typeof(PixeliveWorld).GetMethod("BuildPlazaWorld", flags).Invoke(world, null);

        var composer = new PixeliveTailorComposer();
        SpriteRenderer Actor(string role)
        {
            var actor = new GameObject(role).AddComponent<SpriteRenderer>();
            int character = PixeliveAppearanceCatalog.CharacterIndex(role);
            var outfit = PixeliveAppearanceCatalog.DefaultOutfit(character);
            actor.sprite = composer.AcquireTown(role, outfit, PixeliveFacing.SE, null).Sprite;
            return actor;
        }
        var player = Actor("boy");
        var peer = Actor("girl");
        var target = new RenderTexture(1920, 1080, 24);
        camera.targetTexture = target;
        void Capture(string name, Vector3 feet)
        {
            camera.transform.position = feet + new Vector3(0, 0, -10);
            player.transform.position = feet;
            peer.transform.position = feet + new Vector3(0.55f, -0.37f, 0);
            PixeliveSorting.ApplyDynamic(player, feet.y, PixeliveSorting.BiasLocalActor);
            PixeliveSorting.ApplyDynamic(peer, peer.transform.position.y, PixeliveSorting.BiasRemoteActor);
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(image);
            Debug.Log($"Captured {name} at {feet}");
        }
        foreach (var r in config.RectObstacles)
        {
            if (r.Id == "gift_stall") continue;
            var wall = GameObject.Find("Bld_" + r.Id + "_Walls").GetComponent<SpriteRenderer>();
            var roof = GameObject.Find("Bld_" + r.Id + "_Roof").GetComponent<SpriteRenderer>();
            float expected = (r.Size.x + r.Size.y) / 2;
            var tex = wall.sprite.texture;
            var data = tex.GetPixels32();
            int lo = tex.width, hi = -1;
            for (int i = 0; i < data.Length; i++)
            {
                if (data[i].a <= 64) continue;
                lo = Math.Min(lo, i % tex.width);
                hi = Math.Max(hi, i % tex.width);
            }
            float actual = (hi - lo + 1) / wall.sprite.pixelsPerUnit;
            if (Math.Abs(actual - expected) > 0.05f || wall.transform.position != config.Project(r.MinX, r.MinY))
                throw new Exception("Footprint mismatch " + r.Id);
            Debug.Log($"Cabin {r.Id} width={actual:F3} expected={expected:F3} front={wall.transform.position}");
            int doorColumn = Mathf.RoundToInt(wall.sprite.pivot.x - r.Size.y * 32f * 26f / 47.5f);
            var cover = roof.sprite.texture.GetPixels32();
            int visibleDoor = 0;
            for (int y = 0; y < tex.height; y++)
            {
                int index = y * tex.width + doorColumn;
                var pixel = data[index];
                if (cover[index].a < 64 && pixel.a > 64 && pixel.r > 2 * pixel.g && pixel.b < pixel.r)
                    visibleDoor++;
            }
            float door = visibleDoor / wall.sprite.pixelsPerUnit;
            Debug.Log($"Door {r.Id} visible red height={door:F3} actor={player.sprite.bounds.size.y:F3}");
            if (door < 1f || door > 1.25f) throw new Exception("Door scale " + r.Id);
            if (r.Id != "cabin") continue;
            var feet = config.Project(r.MinX - config.PlayerRadius, r.Center.y);
            Capture("cabin-after", feet);
            var wallSprite = wall.sprite;
            var roofSprite = roof.sprite;
            wall.sprite = catalog.CabinWallsBase;
            roof.sprite = catalog.CabinRoofFade;
            wall.transform.position = roof.transform.position = config.Project(r.Center);
            Capture("cabin-original-geometry", feet);
            wall.sprite = wallSprite;
            roof.sprite = roofSprite;
            wall.transform.position = roof.transform.position = config.Project(r.MinX, r.MinY);
        }
        Capture("north-gate", config.Project(12, 11));
        camera.targetTexture = null;
        target.Release();
        composer.Dispose();
    }

    private static void CheckLabels()
    {
        var solver = new PixeliveNicknameLayoutSolver();
        var players = new[]
        {
            new PixeliveNicknameInput { PlayerId="self", FullName="Self", IsSelf=true,
                AnchorPanelPos=new Vector2(400, 300), FaceBounds=new Rect(380, 322, 40, 45) },
            new PixeliveNicknameInput { PlayerId="peer", FullName="Peer", DistanceSqToSelf=1,
                AnchorPanelPos=new Vector2(404, 263), FaceBounds=new Rect(384, 263, 40, 45) }
        };
        solver.Solve(players, null, new Rect(0, 0, 800, 600));
        if (solver.Placed.Count != 2) throw new Exception("Missing label");
        foreach (var label in solver.Placed)
            foreach (var player in players)
                if (label.PanelRect.Overlaps(player.FaceBounds)) throw new Exception("Covered face");
        Debug.Log("Two overlapping head anchors: both labels clear of both faces");
    }
}
