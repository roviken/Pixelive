using System;
using System.Collections.Generic;
using Pixelive;
using UnityEngine;

public static class PixeliveTownWalkCheck
{
    public static void Run()
    {
        foreach (PixeliveFacing facing in Enum.GetValues(typeof(PixeliveFacing)))
        {
            bool east = facing == PixeliveFacing.SE || facing == PixeliveFacing.NE;
            bool north = facing == PixeliveFacing.NE || facing == PixeliveFacing.NW;
            float u = east ? 1f : -1f;
            float v = north ? 1f : -1f;
            foreach (var delta in new[] { Vector2.zero, new Vector2(u + v, v - u),
                new Vector2(v, v + 0.0001f), new Vector2(u, -u - 0.0001f) })
                if (PixeliveCharacterAnimSpec.FromLogicalDelta(delta, facing) != facing)
                    throw new Exception($"Facing jitter {facing} {delta}");
        }
        var plaza = new PixelivePlazaConfig();
        for (int x = -1; x <= 1; x++)
        for (int y = -1; y <= 1; y++)
        {
            if (x == 0 && y == 0) continue;
            var stride = new PixeliveTownStride();
            if (stride.Advance(false, 0) != -1) throw new Exception("Spawn must be idle");
            var delta = new Vector2(x, y).normalized * 0.2f;
            float travel = plaza.Project(delta).magnitude;
            int mask = 0;
            for (int tick = 1; tick <= 40; tick++)
            {
                int phase = stride.Advance(true, tick <= 20 ? travel : plaza.Project(-delta).magnitude);
                mask |= 1 << phase;
                float expected = tick * travel % 0.8f;
                if (Math.Abs(stride.Distance - expected) > 0.0001f || phase != (int)(expected / 0.2f))
                    throw new Exception($"Stride mismatch {x},{y} at {tick}");
            }
            if (mask != 15 || stride.Advance(false, 0) != -1 || stride.Distance != 0 ||
                stride.Advance(true, travel) != 0) throw new Exception("Stop/restart failed");
            Debug.Log($"direction {x},{y} travel={travel:F6} phases={mask} reversal/stop OK");
        }
        var composer = new PixeliveTailorComposer();
        try
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var boy = PixeliveAppearanceCatalog.DefaultOutfit(0);
            var pinned = composer.AcquireTown("boy", boy, PixeliveFacing.SE, null);
            Debug.Log($"First town bake ms={watch.Elapsed.TotalMilliseconds:F3}");
            watch.Restart();
            for (int i = 0; i < 1000; i++)
                if (composer.AcquireTown("boy", boy, PixeliveFacing.SE, pinned) != pinned)
                    throw new Exception("Cache miss");
            Debug.Log($"1000 hits ms={watch.Elapsed.TotalMilliseconds:F3}");
            CheckCrossing();
            var shared = composer.AcquireTown("boy", boy, PixeliveFacing.SE, null);
            composer.ReleaseTown(shared);
            if (composer.TownBakeCount != 1 || composer.IdleTownCount != 0) throw new Exception("Shared ownership");
            PixeliveComposedLook look = null;
            var timings = new List<double>();
            for (int character = 0; character < 2; character++)
            for (int style = 0; style < 6; style++)
            foreach (PixeliveFacing facing in Enum.GetValues(typeof(PixeliveFacing)))
            {
                var role = PixeliveAppearanceCatalog.RoleIdFromIndex(character);
                var outfit = PixeliveAppearanceCatalog.DefaultOutfit(character);
                outfit.Hat = style == 0 ? -1 : style;
                outfit.Hair = 0;
                outfit.Bag = style % 2;
                outfit.Shoe = outfit.Coat = style;
                var wire = PixeliveAppearanceCatalog.EncodeCompact(role, outfit);
                var decoded = PixeliveAppearanceCatalog.ResolveNetworkOutfit(role, wire);
                watch.Restart();
                look = composer.AcquireTown(role, decoded, facing, look);
                timings.Add(watch.Elapsed.TotalMilliseconds);
                if (composer.TintCount > 32) throw new Exception("Tint cache exceeded budget");
                if (look.Walk.Length != 4 || look.HeadHeight > 1.1f || composer.IdleTownCount > PixeliveTailorComposer.IdleTownLimit)
                    throw new Exception($"Invalid size, cycle or cache {wire} {facing}");
                var hashes = new HashSet<int>();
                int top = 0;
                foreach (var frame in new[] { look.Sprite, look.Walk[0], look.Walk[1], look.Walk[2], look.Walk[3] })
                {
                    if (frame.pivot != look.Sprite.pivot || frame.pivot.y != 0)
                        throw new Exception("Foot pivot changed");
                    var pixels = frame.texture.GetPixels32();
                    bool grounded = false;
                    int hash = 17;
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        if (pixels[i].a > 64)
                        {
                            if (i < look.Width) grounded = true;
                            top = Math.Max(top, i / look.Width + 1);
                        }
                        hash = unchecked(hash * 31 + pixels[i].GetHashCode());
                    }
                    if (!grounded || !hashes.Add(hash))
                        throw new Exception($"Floating or duplicate step {wire} {facing}");
                }
                if (Math.Abs(look.HeadHeight - top / look.Sprite.pixelsPerUnit - 0.05f) > 0.0001f)
                    throw new Exception("Nameplate includes transparent padding");
            }
            timings.Sort();
            Debug.Log($"New outfit ms median={timings[24]:F3} p95={timings[45]:F3} max={timings[47]:F3}");
            composer.ReleaseTown(look);
            if (composer.IdleTownCount != PixeliveTailorComposer.IdleTownLimit || pinned.Sprite == null || pinned.Sprite.texture == null ||
                composer.AcquireTown("boy", boy, PixeliveFacing.SE, pinned) != pinned)
                throw new Exception("Pinned look lost");
            composer.ReleaseTown(pinned);
            Debug.Log($"48 dressed views / 240 frames passed, bakes={composer.TownBakeCount} idle={composer.IdleTownCount}");
        }
        finally { composer.Dispose(); }
    }

    private static void CheckCrossing()
    {
        // Two solid boot halves with known colors distinguish actual draw order.
        var type = typeof(PixeliveTailorComposer);
        var bake = type.GetMethod("ComposeTown", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var release = type.GetMethod("DestroyTown", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var composer = new PixeliveTailorComposer();
        var pixels = new Color32[128 * 120];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color32((byte)(i % 128 < 64 ? 10 : 200), 0, 0, 255);
        for (int dir = 0; dir < 4; dir++)
        {
            var look = (PixeliveComposedLook)bake.Invoke(composer, new object[] { pixels, 128, 120, 64, dir, 0 });
            try
            {
                int crossing = dir == 0 || dir == 2 ? 2 : 0;
                var contact = look.Walk[crossing].texture.GetPixels32();
                int expected = dir == 0 || dir == 3 ? 10 : 200;
                if (contact[look.Width / 2].r != expected) throw new Exception($"Occlusion failed {dir}");
            }
            finally { release.Invoke(null, new object[] { look }); }
        }
        Debug.Log("Four crossing poses passed");
    }
}
