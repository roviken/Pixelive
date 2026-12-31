using System.Collections.Generic;

namespace Pixelive
{
    public readonly struct PixeliveTailorLayerPart
    {
        public readonly string Path;
        public readonly int X;
        public readonly int Y;
        public readonly int Z;
        public PixeliveTailorLayerPart(string path, int x, int y, int z) { Path = path; X = x; Y = y; Z = z; }
    }

    public static class PixeliveTailorLayers
    {
        public static readonly Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>> Table = Build();
        private static Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>> Build()
        {
            var t = new Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>>(82);
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_body_0_1_0_20", -54, -418, 20) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_body_0_1_1_20", -54, -418, 20) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_body_0_1_2_20", -63, -418, 20) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_body_0_1_3_20", -56, -418, 20) };
                t["f_body_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_coat_0_1_0_30", -92, -321, 30) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_coat_0_1_1_30", -77, -321, 30) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_coat_0_1_2_30", -92, -321, 30) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_coat_0_1_3_30", -77, -321, 30) };
                t["f_coat_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_coat_1_1_0_30", -92, -321, 30) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_coat_1_1_1_30", -77, -321, 30) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_coat_1_1_2_30", -92, -321, 30) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_coat_1_1_3_30", -77, -321, 30) };
                t["f_coat_1"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_coat_2_1_0_30", -92, -321, 30) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_coat_2_1_1_30", -77, -321, 30) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_coat_2_1_2_30", -92, -321, 30) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_coat_2_1_3_30", -77, -321, 30) };
                t["f_coat_2"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_coat_3_1_0_30", -92, -321, 30) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_coat_3_1_1_30", -77, -321, 30) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_coat_3_1_2_30", -92, -321, 30) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_coat_3_1_3_30", -77, -321, 30) };
                t["f_coat_3"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_coat_4_1_0_30", -92, -321, 30) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_coat_4_1_1_30", -77, -321, 30) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_coat_4_1_2_30", -92, -321, 30) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_coat_4_1_3_30", -77, -321, 30) };
                t["f_coat_4"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_coat_5_1_0_30", -92, -321, 30) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_coat_5_1_1_30", -77, -321, 30) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_coat_5_1_2_30", -92, -321, 30) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_coat_5_1_3_30", -77, -321, 30) };
                t["f_coat_5"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_face_0_1_0_50", -54, -418, 50) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_face_0_1_1_50", -54, -418, 50) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_face_0_1_2_50", -55, -418, 50) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_face_0_1_3_50", -56, -418, 50) };
                t["f_face_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_0_1_0_60", -119, -430, 60) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_0_1_1_60", -101, -430, 60) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_0_1_2_60", -109, -430, 60) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_0_1_3_60", -65, -430, 60) };
                t["f_hair_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_1_1_0_60", -90, -445, 60) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_1_1_1_60", -91, -445, 60) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_1_1_2_60", -81, -445, 60) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_1_1_3_60", -55, -445, 60) };
                t["f_hair_1"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_2_1_0_60", -101, -430, 60) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_2_1_1_60", -97, -430, 60) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_2_1_2_60", -87, -430, 60) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_2_1_3_60", -61, -430, 60) };
                t["f_hair_2"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_3_1_0_60", -85, -434, 60) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_3_1_1_60", -94, -434, 60) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_3_1_2_60", -76, -434, 60) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_3_1_3_60", -57, -434, 60) };
                t["f_hair_3"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_4_1_0_60", -88, -432, 60) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_4_1_1_60", -90, -432, 60) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_4_1_2_60", -78, -432, 60) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_4_1_3_60", -54, -432, 60) };
                t["f_hair_4"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_5_1_0_60", -81, -429, 60) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_5_1_1_60", -91, -429, 60) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_5_1_2_60", -72, -429, 60) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_5_1_3_60", -55, -429, 60) };
                t["f_hair_5"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hat_0_1_0_80", -75, -460, 80) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hat_0_1_1_80", -78, -452, 80) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hat_0_1_2_80", -78, -452, 80) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hat_0_1_3_80", -78, -452, 80) };
                t["f_hat_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hat_1_1_0_80", -75, -496, 80) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hat_1_1_1_80", -74, -492, 80) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hat_1_1_2_80", -75, -492, 80) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hat_1_1_3_80", -74, -492, 80) };
                t["f_hat_1"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hat_2_1_0_80", -75, -478, 80) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hat_2_1_1_80", -76, -475, 80) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hat_2_1_2_80", -75, -475, 80) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hat_2_1_3_80", -72, -475, 80) };
                t["f_hat_2"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hat_3_1_0_80", -75, -497, 80) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hat_3_1_1_80", -84, -494, 80) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hat_3_1_2_80", -78, -494, 80) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hat_3_1_3_80", -80, -494, 80) };
                t["f_hat_3"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hat_4_1_0_80", -75, -480, 80) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hat_4_1_1_80", -78, -480, 80) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hat_4_1_2_80", -76, -480, 80) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hat_4_1_3_80", -74, -480, 80) };
                t["f_hat_4"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hat_5_1_0_80", -75, -480, 80) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hat_5_1_1_80", -70, -480, 80) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hat_5_1_2_80", -75, -480, 80) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hat_5_1_3_80", -70, -480, 80) };
                t["f_hat_5"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_pin_0_1_0_90", -64, -391, 90) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_pin_0_1_1_90", -8, -391, 90) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_pin_0_1_2_90", 28, -391, 90) };
                d["1_3"] = System.Array.Empty<PixeliveTailorLayerPart>();
                t["f_pin_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_pin_1_1_0_90", -64, -391, 90) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_pin_1_1_1_90", -8, -391, 90) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_pin_1_1_2_90", 28, -391, 90) };
                d["1_3"] = System.Array.Empty<PixeliveTailorLayerPart>();
                t["f_pin_1"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_pin_2_1_0_90", -64, -391, 90) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_pin_2_1_1_90", -8, -391, 90) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_pin_2_1_2_90", 28, -391, 90) };
                d["1_3"] = System.Array.Empty<PixeliveTailorLayerPart>();
                t["f_pin_2"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_pin_3_1_0_90", -64, -391, 90) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_pin_3_1_1_90", -8, -391, 90) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_pin_3_1_2_90", 28, -391, 90) };
                d["1_3"] = System.Array.Empty<PixeliveTailorLayerPart>();
                t["f_pin_3"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_pin_4_1_0_90", -64, -391, 90) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_pin_4_1_1_90", -8, -391, 90) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_pin_4_1_2_90", 28, -391, 90) };
                d["1_3"] = System.Array.Empty<PixeliveTailorLayerPart>();
                t["f_pin_4"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_pin_5_1_0_90", -64, -391, 90) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_pin_5_1_1_90", -8, -391, 90) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_pin_5_1_2_90", 28, -391, 90) };
                d["1_3"] = System.Array.Empty<PixeliveTailorLayerPart>();
                t["f_pin_5"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_shoe_0_1_0_25", -38, -73, 25) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_shoe_0_1_1_25", -34, -73, 25) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_shoe_0_1_2_25", -40, -73, 25) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_shoe_0_1_3_25", -42, -73, 25) };
                t["f_shoe_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_shoe_1_1_0_25", -38, -73, 25) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_shoe_1_1_1_25", -34, -73, 25) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_shoe_1_1_2_25", -40, -73, 25) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_shoe_1_1_3_25", -42, -73, 25) };
                t["f_shoe_1"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_shoe_2_1_0_25", -38, -73, 25) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_shoe_2_1_1_25", -34, -73, 25) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_shoe_2_1_2_25", -40, -73, 25) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_shoe_2_1_3_25", -42, -73, 25) };
                t["f_shoe_2"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_shoe_3_1_0_25", -38, -73, 25) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_shoe_3_1_1_25", -34, -73, 25) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_shoe_3_1_2_25", -40, -73, 25) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_shoe_3_1_3_25", -42, -73, 25) };
                t["f_shoe_3"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_shoe_4_1_0_25", -38, -73, 25) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_shoe_4_1_1_25", -34, -73, 25) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_shoe_4_1_2_25", -40, -73, 25) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_shoe_4_1_3_25", -42, -73, 25) };
                t["f_shoe_4"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["1_0"] = new[] { new PixeliveTailorLayerPart("f_shoe_5_1_0_25", -38, -73, 25) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("f_shoe_5_1_1_25", -34, -73, 25) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("f_shoe_5_1_2_25", -40, -73, 25) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("f_shoe_5_1_3_25", -42, -73, 25) };
                t["f_shoe_5"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_body_0_0_0_20", -61, -451, 20) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_body_0_0_1_20", -62, -451, 20) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_body_0_0_2_20", -62, -451, 20) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_body_0_0_3_20", -54, -451, 20) };
                t["m_body_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_coat_0_0_0_30", -90, -347, 30) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_coat_0_0_1_30", -65, -347, 30) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_coat_0_0_2_30", -90, -347, 30) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_coat_0_0_3_30", -64, -347, 30) };
                t["m_coat_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_coat_1_0_0_30", -90, -345, 30) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_coat_1_0_1_30", -65, -345, 30) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_coat_1_0_2_30", -90, -345, 30) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_coat_1_0_3_30", -65, -345, 30) };
                t["m_coat_1"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_coat_2_0_0_30", -90, -347, 30) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_coat_2_0_1_30", -65, -347, 30) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_coat_2_0_2_30", -90, -347, 30) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_coat_2_0_3_30", -64, -347, 30) };
                t["m_coat_2"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_coat_3_0_0_30", -90, -345, 30) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_coat_3_0_1_30", -65, -345, 30) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_coat_3_0_2_30", -90, -345, 30) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_coat_3_0_3_30", -65, -345, 30) };
                t["m_coat_3"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_coat_4_0_0_30", -90, -345, 30) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_coat_4_0_1_30", -65, -345, 30) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_coat_4_0_2_30", -90, -345, 30) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_coat_4_0_3_30", -65, -345, 30) };
                t["m_coat_4"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_coat_5_0_0_30", -90, -347, 30) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_coat_5_0_1_30", -65, -347, 30) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_coat_5_0_2_30", -90, -347, 30) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_coat_5_0_3_30", -64, -347, 30) };
                t["m_coat_5"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_face_0_0_0_50", -59, -451, 50) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_face_0_0_1_50", -62, -451, 50) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_face_0_0_2_50", -62, -451, 50) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_face_0_0_3_50", -54, -451, 50) };
                t["m_face_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_0_0_0_60", -75, -472, 60) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_0_0_1_60", -84, -471, 60) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_0_0_2_60", -71, -471, 60) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_0_0_3_60", -62, -471, 60) };
                t["m_hair_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_1_0_0_60", -74, -471, 60) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_1_0_1_60", -81, -468, 60) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_1_0_2_60", -67, -468, 60) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_1_0_3_60", -61, -468, 60) };
                t["m_hair_1"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_2_0_0_60", -64, -459, 60) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_2_0_1_60", -66, -460, 60) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_2_0_2_60", -64, -460, 60) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_2_0_3_60", -54, -460, 60) };
                t["m_hair_2"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_3_0_0_60", -79, -477, 60) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_3_0_1_60", -84, -475, 60) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_3_0_2_60", -74, -475, 60) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_3_0_3_60", -64, -475, 60) };
                t["m_hair_3"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_4_0_0_60", -72, -471, 60) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_4_0_1_60", -81, -468, 60) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_4_0_2_60", -67, -468, 60) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_4_0_3_60", -61, -468, 60) };
                t["m_hair_4"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_5_0_0_60", -67, -468, 60) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_5_0_1_60", -79, -471, 60) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_5_0_2_60", -64, -471, 60) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_5_0_3_60", -59, -471, 60) };
                t["m_hair_5"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hat_0_0_0_80", -77, -498, 80) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hat_0_0_1_80", -82, -493, 80) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hat_0_0_2_80", -78, -493, 80) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hat_0_0_3_80", -90, -493, 80) };
                t["m_hat_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hat_1_0_0_80", -78, -513, 80) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hat_1_0_1_80", -78, -502, 80) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hat_1_0_2_80", -78, -502, 80) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hat_1_0_3_80", -94, -502, 80) };
                t["m_hat_1"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hat_2_0_0_80", -78, -497, 80) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hat_2_0_1_80", -82, -494, 80) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hat_2_0_2_80", -78, -494, 80) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hat_2_0_3_80", -78, -494, 80) };
                t["m_hat_2"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hat_3_0_0_80", -78, -536, 80) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hat_3_0_1_80", -82, -530, 80) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hat_3_0_2_80", -80, -530, 80) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hat_3_0_3_80", -78, -530, 80) };
                t["m_hat_3"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hat_4_0_0_80", -78, -540, 80) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hat_4_0_1_80", -84, -528, 80) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hat_4_0_2_80", -80, -528, 80) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hat_4_0_3_80", -80, -528, 80) };
                t["m_hat_4"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hat_5_0_0_80", -77, -508, 80) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hat_5_0_1_80", -80, -496, 80) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hat_5_0_2_80", -78, -494, 80) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hat_5_0_3_80", -92, -496, 80) };
                t["m_hat_5"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_pin_0_0_0_90", -64, -423, 90) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_pin_0_0_1_90", -6, -423, 90) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_pin_0_0_2_90", 31, -425, 90) };
                d["0_3"] = System.Array.Empty<PixeliveTailorLayerPart>();
                t["m_pin_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_pin_1_0_0_90", -64, -423, 90) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_pin_1_0_1_90", -6, -423, 90) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_pin_1_0_2_90", 31, -425, 90) };
                d["0_3"] = System.Array.Empty<PixeliveTailorLayerPart>();
                t["m_pin_1"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_pin_2_0_0_90", -64, -423, 90) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_pin_2_0_1_90", -6, -423, 90) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_pin_2_0_2_90", 31, -425, 90) };
                d["0_3"] = System.Array.Empty<PixeliveTailorLayerPart>();
                t["m_pin_2"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_pin_3_0_0_90", -64, -423, 90) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_pin_3_0_1_90", -6, -423, 90) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_pin_3_0_2_90", 31, -425, 90) };
                d["0_3"] = System.Array.Empty<PixeliveTailorLayerPart>();
                t["m_pin_3"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_pin_4_0_0_90", -64, -423, 90) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_pin_4_0_1_90", -6, -423, 90) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_pin_4_0_2_90", 31, -425, 90) };
                d["0_3"] = System.Array.Empty<PixeliveTailorLayerPart>();
                t["m_pin_4"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_pin_5_0_0_90", -64, -423, 90) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_pin_5_0_1_90", -6, -423, 90) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_pin_5_0_2_90", 31, -425, 90) };
                d["0_3"] = System.Array.Empty<PixeliveTailorLayerPart>();
                t["m_pin_5"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_shoe_0_0_0_25", -60, -108, 25) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_shoe_0_0_1_25", -41, -108, 25) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_shoe_0_0_2_25", -61, -108, 25) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_shoe_0_0_3_25", -50, -108, 25) };
                t["m_shoe_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_shoe_1_0_0_25", -60, -108, 25) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_shoe_1_0_1_25", -41, -108, 25) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_shoe_1_0_2_25", -61, -108, 25) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_shoe_1_0_3_25", -50, -108, 25) };
                t["m_shoe_1"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_shoe_2_0_0_25", -60, -108, 25) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_shoe_2_0_1_25", -41, -108, 25) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_shoe_2_0_2_25", -61, -108, 25) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_shoe_2_0_3_25", -50, -108, 25) };
                t["m_shoe_2"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_shoe_3_0_0_25", -60, -108, 25) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_shoe_3_0_1_25", -41, -108, 25) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_shoe_3_0_2_25", -61, -108, 25) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_shoe_3_0_3_25", -50, -108, 25) };
                t["m_shoe_3"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_shoe_4_0_0_25", -60, -108, 25) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_shoe_4_0_1_25", -41, -108, 25) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_shoe_4_0_2_25", -61, -108, 25) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_shoe_4_0_3_25", -50, -108, 25) };
                t["m_shoe_4"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("m_shoe_5_0_0_25", -60, -108, 25) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("m_shoe_5_0_1_25", -41, -108, 25) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("m_shoe_5_0_2_25", -61, -108, 25) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("m_shoe_5_0_3_25", -50, -108, 25) };
                t["m_shoe_5"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_bag_0_0_0_5", -71, -323, 5), new PixeliveTailorLayerPart("u_bag_0_0_0_38", -56, -346, 38) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_bag_0_0_1_5", -106, -323, 5), new PixeliveTailorLayerPart("u_bag_0_0_1_38", -40, -344, 38) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("u_bag_0_0_2_45", -71, -323, 45) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_bag_0_0_3_5", 24, -323, 5), new PixeliveTailorLayerPart("u_bag_0_0_3_38", -28, -344, 38) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_bag_0_1_0_5", -57, -289, 5), new PixeliveTailorLayerPart("u_bag_0_1_0_38", -46, -322, 38) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_bag_0_1_1_5", -91, -289, 5), new PixeliveTailorLayerPart("u_bag_0_1_1_38", -34, -320, 38) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("u_bag_0_1_2_45", -57, -289, 45) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_bag_0_1_3_5", 12, -289, 5), new PixeliveTailorLayerPart("u_bag_0_1_3_38", -26, -320, 38) };
                t["u_bag_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_bag_1_0_0_5", -71, -323, 5), new PixeliveTailorLayerPart("u_bag_1_0_0_38", -56, -346, 38) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_bag_1_0_1_5", -106, -323, 5), new PixeliveTailorLayerPart("u_bag_1_0_1_38", -40, -344, 38) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("u_bag_1_0_2_45", -71, -323, 45) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_bag_1_0_3_5", 24, -323, 5), new PixeliveTailorLayerPart("u_bag_1_0_3_38", -28, -344, 38) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_bag_1_1_0_5", -57, -289, 5), new PixeliveTailorLayerPart("u_bag_1_1_0_38", -46, -322, 38) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_bag_1_1_1_5", -91, -289, 5), new PixeliveTailorLayerPart("u_bag_1_1_1_38", -34, -320, 38) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("u_bag_1_1_2_45", -57, -289, 45) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_bag_1_1_3_5", 12, -289, 5), new PixeliveTailorLayerPart("u_bag_1_1_3_38", -26, -320, 38) };
                t["u_bag_1"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_bag_2_0_0_5", -71, -323, 5), new PixeliveTailorLayerPart("u_bag_2_0_0_38", -56, -346, 38) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_bag_2_0_1_5", -106, -323, 5), new PixeliveTailorLayerPart("u_bag_2_0_1_38", -40, -344, 38) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("u_bag_2_0_2_45", -71, -323, 45) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_bag_2_0_3_5", 24, -323, 5), new PixeliveTailorLayerPart("u_bag_2_0_3_38", -28, -344, 38) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_bag_2_1_0_5", -57, -289, 5), new PixeliveTailorLayerPart("u_bag_2_1_0_38", -46, -322, 38) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_bag_2_1_1_5", -91, -289, 5), new PixeliveTailorLayerPart("u_bag_2_1_1_38", -34, -320, 38) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("u_bag_2_1_2_45", -57, -289, 45) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_bag_2_1_3_5", 12, -289, 5), new PixeliveTailorLayerPart("u_bag_2_1_3_38", -26, -320, 38) };
                t["u_bag_2"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_bag_3_0_0_5", -71, -323, 5), new PixeliveTailorLayerPart("u_bag_3_0_0_38", -56, -346, 38) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_bag_3_0_1_5", -106, -323, 5), new PixeliveTailorLayerPart("u_bag_3_0_1_38", -40, -344, 38) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("u_bag_3_0_2_45", -71, -323, 45) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_bag_3_0_3_5", 24, -323, 5), new PixeliveTailorLayerPart("u_bag_3_0_3_38", -28, -344, 38) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_bag_3_1_0_5", -57, -289, 5), new PixeliveTailorLayerPart("u_bag_3_1_0_38", -46, -322, 38) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_bag_3_1_1_5", -91, -289, 5), new PixeliveTailorLayerPart("u_bag_3_1_1_38", -34, -320, 38) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("u_bag_3_1_2_45", -57, -289, 45) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_bag_3_1_3_5", 12, -289, 5), new PixeliveTailorLayerPart("u_bag_3_1_3_38", -26, -320, 38) };
                t["u_bag_3"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_bag_4_0_0_5", -71, -323, 5), new PixeliveTailorLayerPart("u_bag_4_0_0_38", -56, -346, 38) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_bag_4_0_1_5", -106, -323, 5), new PixeliveTailorLayerPart("u_bag_4_0_1_38", -40, -344, 38) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("u_bag_4_0_2_45", -71, -323, 45) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_bag_4_0_3_5", 24, -323, 5), new PixeliveTailorLayerPart("u_bag_4_0_3_38", -28, -344, 38) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_bag_4_1_0_5", -57, -289, 5), new PixeliveTailorLayerPart("u_bag_4_1_0_38", -46, -322, 38) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_bag_4_1_1_5", -91, -289, 5), new PixeliveTailorLayerPart("u_bag_4_1_1_38", -34, -320, 38) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("u_bag_4_1_2_45", -57, -289, 45) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_bag_4_1_3_5", 12, -289, 5), new PixeliveTailorLayerPart("u_bag_4_1_3_38", -26, -320, 38) };
                t["u_bag_4"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_bag_5_0_0_5", -129, -323, 5), new PixeliveTailorLayerPart("u_bag_5_0_0_38", -56, -346, 38) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_bag_5_0_1_5", -106, -323, 5), new PixeliveTailorLayerPart("u_bag_5_0_1_38", -40, -344, 38) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("u_bag_5_0_2_45", -129, -323, 45) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_bag_5_0_3_5", 24, -323, 5), new PixeliveTailorLayerPart("u_bag_5_0_3_38", -28, -344, 38) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_bag_5_1_0_5", -123, -289, 5), new PixeliveTailorLayerPart("u_bag_5_1_0_38", -46, -322, 38) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_bag_5_1_1_5", -91, -289, 5), new PixeliveTailorLayerPart("u_bag_5_1_1_38", -34, -320, 38) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("u_bag_5_1_2_45", -123, -289, 45) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_bag_5_1_3_5", 12, -289, 5), new PixeliveTailorLayerPart("u_bag_5_1_3_38", -26, -320, 38) };
                t["u_bag_5"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_glass_0_0_0_70", -51, -397, 70) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_glass_0_0_1_70", -24, -396, 70) };
                d["0_2"] = System.Array.Empty<PixeliveTailorLayerPart>();
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_glass_0_0_3_70", -57, -396, 70) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_glass_0_1_0_70", -49, -369, 70) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_glass_0_1_1_70", -22, -368, 70) };
                d["1_2"] = System.Array.Empty<PixeliveTailorLayerPart>();
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_glass_0_1_3_70", -57, -368, 70) };
                t["u_glass_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_glass_1_0_0_70", -51, -397, 70) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_glass_1_0_1_70", -24, -396, 70) };
                d["0_2"] = System.Array.Empty<PixeliveTailorLayerPart>();
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_glass_1_0_3_70", -57, -396, 70) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_glass_1_1_0_70", -49, -369, 70) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_glass_1_1_1_70", -22, -368, 70) };
                d["1_2"] = System.Array.Empty<PixeliveTailorLayerPart>();
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_glass_1_1_3_70", -57, -368, 70) };
                t["u_glass_1"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_glass_2_0_0_70", -51, -397, 70) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_glass_2_0_1_70", -24, -396, 70) };
                d["0_2"] = System.Array.Empty<PixeliveTailorLayerPart>();
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_glass_2_0_3_70", -57, -396, 70) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_glass_2_1_0_70", -49, -369, 70) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_glass_2_1_1_70", -22, -368, 70) };
                d["1_2"] = System.Array.Empty<PixeliveTailorLayerPart>();
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_glass_2_1_3_70", -57, -368, 70) };
                t["u_glass_2"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_glass_3_0_0_70", -51, -397, 70) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_glass_3_0_1_70", -24, -396, 70) };
                d["0_2"] = System.Array.Empty<PixeliveTailorLayerPart>();
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_glass_3_0_3_70", -57, -396, 70) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_glass_3_1_0_70", -49, -369, 70) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_glass_3_1_1_70", -22, -368, 70) };
                d["1_2"] = System.Array.Empty<PixeliveTailorLayerPart>();
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_glass_3_1_3_70", -57, -368, 70) };
                t["u_glass_3"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_glass_4_0_0_70", -51, -397, 70) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_glass_4_0_1_70", -24, -396, 70) };
                d["0_2"] = System.Array.Empty<PixeliveTailorLayerPart>();
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_glass_4_0_3_70", -57, -396, 70) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_glass_4_1_0_70", -49, -369, 70) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_glass_4_1_1_70", -22, -368, 70) };
                d["1_2"] = System.Array.Empty<PixeliveTailorLayerPart>();
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_glass_4_1_3_70", -57, -368, 70) };
                t["u_glass_4"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_glass_5_0_0_70", -51, -397, 70) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_glass_5_0_1_70", -24, -396, 70) };
                d["0_2"] = System.Array.Empty<PixeliveTailorLayerPart>();
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_glass_5_0_3_70", -57, -396, 70) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_glass_5_1_0_70", -49, -369, 70) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_glass_5_1_1_70", -22, -368, 70) };
                d["1_2"] = System.Array.Empty<PixeliveTailorLayerPart>();
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_glass_5_1_3_70", -57, -368, 70) };
                t["u_glass_5"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_scarf_0_0_0_48", -55, -350, 48), new PixeliveTailorLayerPart("u_scarf_0_0_0_4", -246, -355, 4) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_scarf_0_0_1_48", -55, -350, 48), new PixeliveTailorLayerPart("u_scarf_0_0_1_4", -246, -355, 4) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("u_scarf_0_0_2_44", 33, -351, 44), new PixeliveTailorLayerPart("u_scarf_0_0_2_48", -54, -350, 48) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_scarf_0_0_3_48", -48, -350, 48), new PixeliveTailorLayerPart("u_scarf_0_0_3_4", 33, -355, 4) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_scarf_0_1_0_48", -53, -325, 48), new PixeliveTailorLayerPart("u_scarf_0_1_0_4", -234, -330, 4) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_scarf_0_1_1_48", -53, -325, 48), new PixeliveTailorLayerPart("u_scarf_0_1_1_4", -234, -330, 4) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("u_scarf_0_1_2_44", 31, -326, 44), new PixeliveTailorLayerPart("u_scarf_0_1_2_48", -51, -325, 48) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_scarf_0_1_3_48", -45, -325, 48), new PixeliveTailorLayerPart("u_scarf_0_1_3_4", 31, -330, 4) };
                t["u_scarf_0"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_scarf_1_0_0_48", -55, -350, 48), new PixeliveTailorLayerPart("u_scarf_1_0_0_4", -246, -355, 4) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_scarf_1_0_1_48", -55, -350, 48), new PixeliveTailorLayerPart("u_scarf_1_0_1_4", -246, -355, 4) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("u_scarf_1_0_2_44", 33, -351, 44), new PixeliveTailorLayerPart("u_scarf_1_0_2_48", -54, -350, 48) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_scarf_1_0_3_48", -48, -350, 48), new PixeliveTailorLayerPart("u_scarf_1_0_3_4", 33, -355, 4) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_scarf_1_1_0_48", -53, -325, 48), new PixeliveTailorLayerPart("u_scarf_1_1_0_4", -234, -330, 4) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_scarf_1_1_1_48", -53, -325, 48), new PixeliveTailorLayerPart("u_scarf_1_1_1_4", -234, -330, 4) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("u_scarf_1_1_2_44", 31, -326, 44), new PixeliveTailorLayerPart("u_scarf_1_1_2_48", -51, -325, 48) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_scarf_1_1_3_48", -45, -325, 48), new PixeliveTailorLayerPart("u_scarf_1_1_3_4", 31, -330, 4) };
                t["u_scarf_1"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_scarf_2_0_0_48", -55, -350, 48), new PixeliveTailorLayerPart("u_scarf_2_0_0_4", -246, -355, 4) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_scarf_2_0_1_48", -55, -350, 48), new PixeliveTailorLayerPart("u_scarf_2_0_1_4", -246, -355, 4) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("u_scarf_2_0_2_44", 33, -351, 44), new PixeliveTailorLayerPart("u_scarf_2_0_2_48", -54, -350, 48) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_scarf_2_0_3_48", -48, -350, 48), new PixeliveTailorLayerPart("u_scarf_2_0_3_4", 33, -355, 4) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_scarf_2_1_0_48", -53, -325, 48), new PixeliveTailorLayerPart("u_scarf_2_1_0_4", -234, -330, 4) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_scarf_2_1_1_48", -53, -325, 48), new PixeliveTailorLayerPart("u_scarf_2_1_1_4", -234, -330, 4) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("u_scarf_2_1_2_44", 31, -326, 44), new PixeliveTailorLayerPart("u_scarf_2_1_2_48", -51, -325, 48) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_scarf_2_1_3_48", -45, -325, 48), new PixeliveTailorLayerPart("u_scarf_2_1_3_4", 31, -330, 4) };
                t["u_scarf_2"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_scarf_3_0_0_48", -55, -350, 48), new PixeliveTailorLayerPart("u_scarf_3_0_0_4", -246, -355, 4) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_scarf_3_0_1_48", -55, -350, 48), new PixeliveTailorLayerPart("u_scarf_3_0_1_4", -246, -355, 4) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("u_scarf_3_0_2_44", 33, -351, 44), new PixeliveTailorLayerPart("u_scarf_3_0_2_48", -54, -350, 48) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_scarf_3_0_3_48", -48, -350, 48), new PixeliveTailorLayerPart("u_scarf_3_0_3_4", 33, -355, 4) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_scarf_3_1_0_48", -53, -325, 48), new PixeliveTailorLayerPart("u_scarf_3_1_0_4", -234, -330, 4) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_scarf_3_1_1_48", -53, -325, 48), new PixeliveTailorLayerPart("u_scarf_3_1_1_4", -234, -330, 4) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("u_scarf_3_1_2_44", 31, -326, 44), new PixeliveTailorLayerPart("u_scarf_3_1_2_48", -51, -325, 48) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_scarf_3_1_3_48", -45, -325, 48), new PixeliveTailorLayerPart("u_scarf_3_1_3_4", 31, -330, 4) };
                t["u_scarf_3"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_scarf_4_0_0_48", -55, -350, 48), new PixeliveTailorLayerPart("u_scarf_4_0_0_4", -246, -355, 4) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_scarf_4_0_1_48", -55, -350, 48), new PixeliveTailorLayerPart("u_scarf_4_0_1_4", -246, -355, 4) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("u_scarf_4_0_2_44", 33, -351, 44), new PixeliveTailorLayerPart("u_scarf_4_0_2_48", -54, -350, 48) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_scarf_4_0_3_48", -48, -350, 48), new PixeliveTailorLayerPart("u_scarf_4_0_3_4", 33, -355, 4) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_scarf_4_1_0_48", -53, -325, 48), new PixeliveTailorLayerPart("u_scarf_4_1_0_4", -234, -330, 4) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_scarf_4_1_1_48", -53, -325, 48), new PixeliveTailorLayerPart("u_scarf_4_1_1_4", -234, -330, 4) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("u_scarf_4_1_2_44", 31, -326, 44), new PixeliveTailorLayerPart("u_scarf_4_1_2_48", -51, -325, 48) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_scarf_4_1_3_48", -45, -325, 48), new PixeliveTailorLayerPart("u_scarf_4_1_3_4", 31, -330, 4) };
                t["u_scarf_4"] = d;
            }
            {
                var d = new Dictionary<string, PixeliveTailorLayerPart[]>(8);
                d["0_0"] = new[] { new PixeliveTailorLayerPart("u_scarf_5_0_0_48", -55, -350, 48), new PixeliveTailorLayerPart("u_scarf_5_0_0_4", -246, -355, 4) };
                d["0_1"] = new[] { new PixeliveTailorLayerPart("u_scarf_5_0_1_48", -55, -350, 48), new PixeliveTailorLayerPart("u_scarf_5_0_1_4", -246, -355, 4) };
                d["0_2"] = new[] { new PixeliveTailorLayerPart("u_scarf_5_0_2_44", 33, -351, 44), new PixeliveTailorLayerPart("u_scarf_5_0_2_48", -54, -350, 48) };
                d["0_3"] = new[] { new PixeliveTailorLayerPart("u_scarf_5_0_3_48", -48, -350, 48), new PixeliveTailorLayerPart("u_scarf_5_0_3_4", 33, -355, 4) };
                d["1_0"] = new[] { new PixeliveTailorLayerPart("u_scarf_5_1_0_48", -53, -325, 48), new PixeliveTailorLayerPart("u_scarf_5_1_0_4", -234, -330, 4) };
                d["1_1"] = new[] { new PixeliveTailorLayerPart("u_scarf_5_1_1_48", -53, -325, 48), new PixeliveTailorLayerPart("u_scarf_5_1_1_4", -234, -330, 4) };
                d["1_2"] = new[] { new PixeliveTailorLayerPart("u_scarf_5_1_2_44", 31, -326, 44), new PixeliveTailorLayerPart("u_scarf_5_1_2_48", -51, -325, 48) };
                d["1_3"] = new[] { new PixeliveTailorLayerPart("u_scarf_5_1_3_48", -45, -325, 48), new PixeliveTailorLayerPart("u_scarf_5_1_3_4", 31, -330, 4) };
                t["u_scarf_5"] = d;
            }
            return t;
        }
    }
}
