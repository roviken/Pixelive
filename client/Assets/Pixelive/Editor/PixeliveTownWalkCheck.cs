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
        var composer = new PixeliveTailorComposer();
        try
        {
            for (int character = 0; character < 2; character++)
            for (int style = 0; style < 2; style++)
            foreach (PixeliveFacing facing in Enum.GetValues(typeof(PixeliveFacing)))
            {
                var role = PixeliveAppearanceCatalog.RoleIdFromIndex(character);
                var outfit = PixeliveAppearanceCatalog.DefaultOutfit(character);
                outfit.Hat = style - 1;
                outfit.Shoe = outfit.Coat = style;
                var wire = PixeliveAppearanceCatalog.EncodeCompact(role, outfit);
                var decoded = PixeliveAppearanceCatalog.ResolveNetworkOutfit(role, wire);
                var look = composer.Compose(role, decoded, facing, PixeliveTailorComposer.TownPpu);
                if (look.Walk.Length != 4 || look.Sprite.bounds.max.y > 1.1f)
                    throw new Exception($"Invalid town size or cycle {wire} {facing}");
                var hashes = new HashSet<int>();
                foreach (var frame in look.Walk)
                {
                    if (frame.pivot != look.Sprite.pivot) throw new Exception("Foot pivot changed");
                    var pixels = frame.texture.GetPixels32();
                    bool grounded = false;
                    int hash = 17;
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        if (i < look.Width * 3 && pixels[i].a > 64) grounded = true;
                        hash = unchecked(hash * 31 + pixels[i].GetHashCode());
                    }
                    if (!grounded || !hashes.Add(hash))
                        throw new Exception($"Floating or duplicate step {wire} {facing}");
                }
            }
            Debug.Log("Town walk checks passed for 16 dressed views.");
        }
        finally { composer.Dispose(); }
    }
}
