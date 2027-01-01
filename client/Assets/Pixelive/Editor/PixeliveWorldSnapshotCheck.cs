using System;
using System.Collections;
using System.Reflection;
using Pixelive;
using UnityEditor;
using UnityEngine;

// No -quit: resource requests complete across real editor updates.
public static class PixeliveWorldSnapshotCheck
{
    public static void Run()
    {
        if (!Application.isBatchMode) throw new Exception("Use the isolated batch project");
        var routine = Check();
        void Next()
        {
            int exit = 0;
            try
            {
                if (routine.MoveNext()) return;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                exit = 1;
            }
            EditorApplication.update -= Next;
            EditorApplication.Exit(exit);
        }
        EditorApplication.update += Next;
    }

    private static IEnumerator Check()
    {
        PixeliveSceneCheck.Run();
        var root = new GameObject("Snapshot test");
        root.SetActive(false);
        var world = root.AddComponent<PixeliveWorld>();
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = typeof(PixeliveWorld);
        void Set(string name, object value) => type.GetField(name, flags).SetValue(world, value);
        var composer = new PixeliveTailorComposer();
        var queue = new PixeliveTownQueue(composer);
        var library = PixeliveAtlasLibrary.Load();
        if (library == null || library.Spec.layers.Length != 82) throw new Exception("Require full manifest");
        Set("atlasLibrary", library);
        Set("townQueue", queue);
        Set("tailorComposer", composer);
        Set("plazaConfig", PixelivePlazaConfig.CreateP02Candidate());
        Set("artCatalog", Resources.Load<PixeliveArtCatalog>("PixeliveArtCatalog"));
        Set("visualProvider", new PixelivePlaceholderVisualProvider(null));
        // A steady room version avoids unrelated entry HUD and room transports.
        Set("hasReceivedSnapshot", true);
        Set("lastAppliedStateVersion", 7);
        var receive = type.GetMethod("HandleWorldSnapshot", flags);
        var tick = type.GetMethod("TickTownPresentation", flags);
        var data = new WorldSnapshot { stateVersion = 7, players = new PlayerState[8] };
        var views = (IDictionary)type.GetField("actors", flags).GetValue(world);
        PixeliveAtlasActor Atlas(int i)
        {
            var view = views["p" + i];
            return (PixeliveAtlasActor)view.GetType().GetField("Atlas").GetValue(view);
        }
        void Sample(float dx, float dy)
        {
            foreach (var player in data.players) { player.x += dx; player.y += dy; }
            receive.Invoke(world, new object[] { JsonUtility.ToJson(data) });
            tick.Invoke(world, new object[] { 0.05f });
        }
        bool Ready()
        {
            for (int i = 0; i < 8; i++) if (!Atlas(i).Active) return false;
            return true;
        }
        void Dress(int seed)
        {
            for (int i = 0; i < data.players.Length; i++)
            {
                int c = i % 2;
                var outfit = PixeliveAppearanceCatalog.DefaultOutfit(c);
                if (i > 1 || seed != 0)
                {
                    for (int slot = 0; slot < 8; slot++) outfit.SetSlot(slot, (seed + i + slot) % 6);
                    outfit.Color = (seed + i) % 7;
                }
                string role = PixeliveAppearanceCatalog.RoleIdFromIndex(c);
                data.players[i] = new PlayerState { id = "p" + i, name = "QA" + i, roleId = role,
                    seatIndex = i, appearance = PixeliveAppearanceCatalog.EncodeCompact(role, outfit) };
            }
        }
        Dress(0);
        Sample(0, 0);
        if (Ready() || queue.Pending == 0) throw new Exception("No cold fallback");
        var clock = System.Diagnostics.Stopwatch.StartNew();
        int updates = 0;
        double peak = 0;
        while (!Ready())
        {
            if (clock.Elapsed.TotalSeconds > 180) throw new Exception("Load stalled");
            yield return null;
            var timer = System.Diagnostics.Stopwatch.StartNew();
            Sample(0, 0);
            peak = Math.Max(peak, timer.Elapsed.TotalMilliseconds);
            updates++;
        }
        Debug.Log($"World JSON: 8 mixed actors, asynchronous fallback to Town8 in {updates} updates, {clock.ElapsedMilliseconds}ms elapsed, peak sample {peak:F2}ms");
        foreach (int sign in new[] { 1, -1 })
        {
            Sample(sign * 0.1f, sign * 0.1f);
            Sample(0.1f, -0.1f);
            for (int i = 0; i < 8; i++)
                if (Atlas(i).Frame / 12 != 2) throw new Exception("History-dependent east");
            Sample(0, 0);
            if (Atlas(0).Frame != 32) throw new Exception("Stopped facing");
        }
        // Simulate one unavailable sheet on an already active, unchanged outfit.
        var activeSheets = (IList)typeof(PixeliveAtlasActor).GetField("sheets", flags).GetValue(Atlas(0));
        var missing = activeSheets[0];
        var failed = missing.GetType().GetField("failed");
        var body = (SpriteRenderer)views["p0"].GetType().GetField("Body").GetValue(views["p0"]);
        failed.SetValue(missing, true);
        Sample(0, 0);
        if (Atlas(0).Active || !body.enabled) throw new Exception("Stale active atlas");
        failed.SetValue(missing, false);
        Sample(0, 0);
        if (!Ready() || body.enabled) throw new Exception("Missing sheet recovery failed");
        Debug.Log("World JSON: active layer failure restored fallback, then recovered");
        Dress(1);
        Sample(0, 0);
        Dress(2);
        Sample(0, 0);
        while (!Ready())
        {
            if (clock.Elapsed.TotalSeconds > 240) throw new Exception("Replacement load stalled");
            yield return null;
            Sample(0, 0);
        }
        Debug.Log("World JSON: W-D and S-D resolve east, stop=32, superseded wardrobe recovered");
        for (int i = 0; i < 8; i++) Atlas(i).Dispose();
        queue.Dispose();
        library.Dispose();
        composer.Dispose();
    }
}
