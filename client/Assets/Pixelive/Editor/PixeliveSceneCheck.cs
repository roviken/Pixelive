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
        var queue = new PixeliveTownQueue(composer);
        var pose = new PixeliveTownActor(queue, Vector2.zero, player, player.gameObject.AddComponent<PixeliveSpriteAnimator>(), null);
        var library = PixeliveAtlasLibrary.Load();
        if (library == null) throw new Exception("Missing Town8 manifest");
        library.TestTexture = path => Resources.Load<Texture2D>(path);
        var atlas = new PixeliveAtlasActor(library, pose, player);
        var peerPose = new PixeliveTownActor(queue, Vector2.zero, peer, peer.gameObject.AddComponent<PixeliveSpriteAnimator>(), null);
        var peerAtlas = new PixeliveAtlasActor(library, peerPose, peer);
        string peerWire = PixeliveAppearanceCatalog.EncodeCompact("girl", PixeliveAppearanceCatalog.DefaultOutfit(1));
        if (!peerAtlas.Snapshot(Vector2.zero, config, "girl", peerWire) || !peerAtlas.Active || peer.enabled)
            throw new Exception("Female companion fell back");
        var boy = PixeliveAppearanceCatalog.DefaultOutfit(0);
        string role = "boy";
        string wire = PixeliveAppearanceCatalog.EncodeCompact(role, boy);
        void Move(Vector2 logical, float dt)
        {
            if (!atlas.Snapshot(logical, config, role, wire)) throw new Exception("Atlas fell back " + wire);
            atlas.Tick(dt);
            if (player.enabled || !atlas.Active) throw new Exception("Legacy renderer active");
        }
        Move(Vector2.zero, 0);
        var target = new RenderTexture(1920, 1080, 24);
        camera.targetTexture = target;
        void Capture(string name, Vector3 feet)
        {
            camera.transform.position = feet + new Vector3(0, 0, -10);
            player.transform.position = feet;
            peer.transform.position = feet + new Vector3(0.55f, -0.37f, 0);
            PixeliveSorting.ApplyDynamic(player, feet.y, PixeliveSorting.BiasLocalActor);
            PixeliveSorting.ApplyDynamic(peer, peer.transform.position.y, PixeliveSorting.BiasRemoteActor);
            var peerFeet = peer.transform.position;
            peerAtlas.Tick(0);
            peer.transform.position = peerFeet;
            atlas.Tick(0);
            player.transform.position = feet;
            UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            var atlasRoot = player.transform.Find("Town8").gameObject;
            atlasRoot.SetActive(false);
            UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
            camera.Render();
            var reference = new Texture2D(96, 128, TextureFormat.RGB24, false);
            RenderTexture.active = target;
            reference.ReadPixels(new Rect(912, 532, 96, 128), 0, 0);
            reference.Apply();
            var actual = image.GetPixels(912, 532, 96, 128);
            var hidden = reference.GetPixels();
            int changed = 0;
            for (int i = 0; i < actual.Length; i++) if (actual[i] != hidden[i]) changed++;
            Debug.Log($"Town8 visibility {name} changed={changed}");
            atlasRoot.SetActive(true);
            UnityEngine.Object.DestroyImmediate(reference);
            if (changed < 400) throw new Exception("Town8 invisible " + name);
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(image);
            Debug.Log($"Captured {name} at {feet} Town8 frame={atlas.Frame}, wire={wire}");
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
            Debug.Log($"Door {r.Id} visible red height={door:F3} legacyBounds={player.sprite.bounds.size.y:F3}");
            if (door < 1f || door > 1.25f) throw new Exception("Door scale " + r.Id);
            if (r.Id != "cabin") continue;
            var canStand = typeof(PixeliveWorld).GetMethod("CanStand", flags);
            bool Clear(Vector2 pos) => (bool)canStand.Invoke(world, new object[] { pos });
            var fader = roof.GetComponent<PixeliveOcclusionFade>();
            fader.SetTrackedPlayer(player.transform);
            foreach (var normal in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down })
            {
                var edge = r.Center + Vector2.Scale(normal, r.Size) * 0.5f;
                var outside = edge + normal * (config.PlayerRadius + 0.001f);
                var inside = outside - normal * 0.05f;
                if (!Clear(outside) || Clear(inside) || !Clear(outside + new Vector2(normal.y, -normal.x) * 0.2f))
                    throw new Exception("Cabin side rejected or penetrated " + normal);
                player.transform.position = config.Project(outside);
                fader.TickFade(1);
                bool behind = normal.x + normal.y > 0;
                if (behind != (roof.color.a < 0.8f) || behind != (wall.color.a < 0.8f))
                    throw new Exception("Cabin occlusion " + normal);
                Debug.Log($"CanStand outside={outside} true inside={inside} false tangent=true faded={behind}");
                Capture($"side-{normal.x:F0}-{normal.y:F0}", player.transform.position);
            }
            fader.SetTrackedPlayer(null);
            fader.TickFade(1);
            if (!Clear(new Vector2(r.MinX - 0.26f, r.MinY - 0.26f)))
                throw new Exception("Valid rounded corner blocked");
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
        var cabin = Array.Find(config.RectObstacles, r => r.Id == "cabin");
        var point = new Vector2(cabin.MinX - config.PlayerRadius - 1.0f, cabin.Center.y - 0.3f);
        Move(point, 0.05f);
        Move(point, 0.05f);
        int seen = 0;
        for (int tick = 0; tick < 4; tick++)
        {
            point += new Vector2(1, -1).normalized * 0.2f;
            Move(point, 1f / 60f);
            for (int sub = 0; sub < 3; sub++)
            {
                if (sub != 0) atlas.Tick(1f / 60f);
                if (atlas.Frame / 12 != 2 || atlas.Frame % 12 >= 8) throw new Exception("East walk selection");
                seen |= 1 << (atlas.Frame % 12);
                Capture($"walk-{tick * 3 + sub:D2}", player.transform.position);
            }
        }
        if (seen != 255) throw new Exception("Skipped walk cells " + seen);
        Debug.Log("All eight walk cells observed over four 50ms samples at 60fps");
        var axisX = config.Project(1, 0);
        var axisY = config.Project(0, 1);
        float determinant = axisX.x * axisY.y - axisY.x * axisX.y;
        foreach (var character in new[] { 0, 1 })
        {
            role = PixeliveAppearanceCatalog.RoleIdFromIndex(character);
            var outfit = PixeliveAppearanceCatalog.DefaultOutfit(character);
            wire = PixeliveAppearanceCatalog.EncodeCompact(role, outfit);
            for (int row = 0; row < 8; row++)
            {
                float angle = row * Mathf.PI / 4;
                float x = Mathf.Sin(angle), y = Mathf.Cos(angle);
                var delta = new Vector2(axisY.y * x - axisY.x * y, axisX.x * y - axisX.y * x) / determinant;
                Move(point, 0.05f);
                Move(point + delta * 0.1f, 0.05f);
                if (atlas.Frame / 12 != row || atlas.Frame % 12 >= 8) throw new Exception("Direction " + role + row);
                Capture($"direction-{role}-{row}", player.transform.position);
                Move(point + delta * 0.1f, 0.05f);
                if (atlas.Frame != row * 12 + 8) throw new Exception("Idle " + role + row);
            }
        }
        peerAtlas.Dispose();
        peerPose.Dispose();
        atlas.Dispose();
        pose.Dispose();
        queue.Dispose();
        library.Dispose();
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
        players[0].FullName = "WebQA";
        solver.Solve(players, null, new Rect(0, 0, 800, 600));
        if (solver.Placed[0].DisplayText != "WebQA" || solver.Placed[0].PanelRect.width < 100f)
            throw new Exception("Short Latin name clipped by solver");
    }
}
