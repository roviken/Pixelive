using System.Collections.Generic;

namespace Pixelive
{
    public readonly struct PixeliveTailorHatMask
    {
        public readonly string Path;
        public readonly int X;
        public readonly int Y;
        public readonly int Width;
        public readonly int Height;
        public readonly int BrimCutY;
        public PixeliveTailorHatMask(string path, int x, int y, int width, int height, int brimCutY)
        {
            Path = path; X = x; Y = y; Width = width; Height = height; BrimCutY = brimCutY;
        }
    }

    public static class PixeliveTailorHatMasks
    {
        public static readonly Dictionary<string, Dictionary<string, PixeliveTailorHatMask>> Table = Build();
        private static Dictionary<string, Dictionary<string, PixeliveTailorHatMask>> Build()
        {
            var t = new Dictionary<string, Dictionary<string, PixeliveTailorHatMask>>(12);
            {
                var d = new Dictionary<string, PixeliveTailorHatMask>(4);
                d["0_0"] = new PixeliveTailorHatMask("m_hat_0_0_0_mask", -130, -540, 260, 123, -419);
                d["0_1"] = new PixeliveTailorHatMask("m_hat_0_0_1_mask", -130, -540, 260, 113, -429);
                d["0_2"] = new PixeliveTailorHatMask("m_hat_0_0_2_mask", -130, -540, 260, 125, -417);
                d["0_3"] = new PixeliveTailorHatMask("m_hat_0_0_3_mask", -130, -540, 260, 113, -429);
                t["m_hat_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorHatMask>(4);
                d["0_0"] = new PixeliveTailorHatMask("m_hat_1_0_0_mask", -130, -540, 260, 119, -423);
                d["0_1"] = new PixeliveTailorHatMask("m_hat_1_0_1_mask", -130, -540, 260, 120, -422);
                d["0_2"] = new PixeliveTailorHatMask("m_hat_1_0_2_mask", -130, -540, 260, 122, -420);
                d["0_3"] = new PixeliveTailorHatMask("m_hat_1_0_3_mask", -130, -540, 260, 120, -422);
                t["m_hat_1"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorHatMask>(4);
                d["0_0"] = new PixeliveTailorHatMask("m_hat_2_0_0_mask", -130, -540, 260, 130, -412);
                d["0_1"] = new PixeliveTailorHatMask("m_hat_2_0_1_mask", -130, -540, 260, 130, -412);
                d["0_2"] = new PixeliveTailorHatMask("m_hat_2_0_2_mask", -130, -540, 260, 138, -404);
                d["0_3"] = new PixeliveTailorHatMask("m_hat_2_0_3_mask", -130, -540, 260, 130, -412);
                t["m_hat_2"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorHatMask>(4);
                d["0_0"] = new PixeliveTailorHatMask("m_hat_3_0_0_mask", -130, -540, 260, 128, -414);
                d["0_1"] = new PixeliveTailorHatMask("m_hat_3_0_1_mask", -130, -540, 260, 128, -414);
                d["0_2"] = new PixeliveTailorHatMask("m_hat_3_0_2_mask", -130, -540, 260, 132, -410);
                d["0_3"] = new PixeliveTailorHatMask("m_hat_3_0_3_mask", -130, -540, 260, 128, -414);
                t["m_hat_3"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorHatMask>(4);
                d["0_0"] = new PixeliveTailorHatMask("m_hat_4_0_0_mask", -130, -540, 260, 125, -417);
                d["0_1"] = new PixeliveTailorHatMask("m_hat_4_0_1_mask", -130, -540, 260, 124, -418);
                d["0_2"] = new PixeliveTailorHatMask("m_hat_4_0_2_mask", -130, -540, 260, 126, -416);
                d["0_3"] = new PixeliveTailorHatMask("m_hat_4_0_3_mask", -130, -540, 260, 124, -418);
                t["m_hat_4"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorHatMask>(4);
                d["0_0"] = new PixeliveTailorHatMask("m_hat_5_0_0_mask", -130, -540, 260, 129, -413);
                d["0_1"] = new PixeliveTailorHatMask("m_hat_5_0_1_mask", -130, -540, 260, 122, -420);
                d["0_2"] = new PixeliveTailorHatMask("m_hat_5_0_2_mask", -130, -540, 260, 130, -412);
                d["0_3"] = new PixeliveTailorHatMask("m_hat_5_0_3_mask", -130, -540, 260, 128, -414);
                t["m_hat_5"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorHatMask>(4);
                d["1_0"] = new PixeliveTailorHatMask("f_hat_0_1_0_mask", -130, -540, 260, 152, -390);
                d["1_1"] = new PixeliveTailorHatMask("f_hat_0_1_1_mask", -130, -540, 260, 166, -376);
                d["1_2"] = new PixeliveTailorHatMask("f_hat_0_1_2_mask", -130, -540, 260, 168, -374);
                d["1_3"] = new PixeliveTailorHatMask("f_hat_0_1_3_mask", -130, -540, 260, 168, -374);
                t["f_hat_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorHatMask>(4);
                d["1_0"] = new PixeliveTailorHatMask("f_hat_1_1_0_mask", -130, -540, 260, 156, -386);
                d["1_1"] = new PixeliveTailorHatMask("f_hat_1_1_1_mask", -130, -540, 260, 156, -386);
                d["1_2"] = new PixeliveTailorHatMask("f_hat_1_1_2_mask", -130, -540, 260, 158, -384);
                d["1_3"] = new PixeliveTailorHatMask("f_hat_1_1_3_mask", -130, -540, 260, 156, -386);
                t["f_hat_1"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorHatMask>(4);
                d["1_0"] = new PixeliveTailorHatMask("f_hat_2_1_0_mask", -130, -540, 260, 158, -384);
                d["1_1"] = new PixeliveTailorHatMask("f_hat_2_1_1_mask", -130, -540, 260, 154, -388);
                d["1_2"] = new PixeliveTailorHatMask("f_hat_2_1_2_mask", -130, -540, 260, 164, -378);
                d["1_3"] = new PixeliveTailorHatMask("f_hat_2_1_3_mask", -130, -540, 260, 154, -388);
                t["f_hat_2"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorHatMask>(4);
                d["1_0"] = new PixeliveTailorHatMask("f_hat_3_1_0_mask", -130, -540, 260, 158, -384);
                d["1_1"] = new PixeliveTailorHatMask("f_hat_3_1_1_mask", -130, -540, 260, 154, -388);
                d["1_2"] = new PixeliveTailorHatMask("f_hat_3_1_2_mask", -130, -540, 260, 156, -386);
                d["1_3"] = new PixeliveTailorHatMask("f_hat_3_1_3_mask", -130, -540, 260, 154, -388);
                t["f_hat_3"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorHatMask>(4);
                d["1_0"] = new PixeliveTailorHatMask("f_hat_4_1_0_mask", -130, -540, 260, 158, -384);
                d["1_1"] = new PixeliveTailorHatMask("f_hat_4_1_1_mask", -130, -540, 260, 158, -384);
                d["1_2"] = new PixeliveTailorHatMask("f_hat_4_1_2_mask", -130, -540, 260, 164, -378);
                d["1_3"] = new PixeliveTailorHatMask("f_hat_4_1_3_mask", -130, -540, 260, 158, -384);
                t["f_hat_4"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorHatMask>(4);
                d["1_0"] = new PixeliveTailorHatMask("f_hat_5_1_0_mask", -130, -540, 260, 136, -406);
                d["1_1"] = new PixeliveTailorHatMask("f_hat_5_1_1_mask", -130, -540, 260, 136, -406);
                d["1_2"] = new PixeliveTailorHatMask("f_hat_5_1_2_mask", -130, -540, 260, 136, -406);
                d["1_3"] = new PixeliveTailorHatMask("f_hat_5_1_3_mask", -130, -540, 260, 136, -406);
                t["f_hat_5"] = d;
            }
            return t;
        }

        public static bool TryGet(string hatId, string dirKey, out PixeliveTailorHatMask mask)
        {
            mask = default;
            if (string.IsNullOrEmpty(hatId) || string.IsNullOrEmpty(dirKey)) return false;
            if (!Table.TryGetValue(hatId, out var dirs) || dirs == null) return false;
            return dirs.TryGetValue(dirKey, out mask);
        }
    }
}
