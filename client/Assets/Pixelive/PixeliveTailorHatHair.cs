using System.Collections.Generic;

namespace Pixelive
{
    public static class PixeliveTailorHatHair
    {
        public static readonly Dictionary<string, Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>>> Table = Build();
        private static Dictionary<string, Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>>> Build()
        {
            var t = new Dictionary<string, Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>>>(12);
            {
                var hairs = new Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>>(6);
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_0_0_0_60", -75, -422, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_0_0_1_60", -84, -432, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_0_0_2_60", -71, -420, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_0_0_3_60", -61, -432, 60) };
                    hairs["m_hair_0"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_0_0_0_60", -74, -422, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_0_0_1_60", -81, -432, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_0_0_2_60", -67, -420, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_0_0_3_60", -61, -432, 60) };
                    hairs["m_hair_1"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_0_0_0_60", -64, -422, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_0_0_1_60", -66, -432, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_0_0_2_60", -63, -420, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_0_0_3_60", -54, -432, 60) };
                    hairs["m_hair_2"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_0_0_0_60", -79, -422, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_0_0_1_60", -84, -432, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_0_0_2_60", -74, -420, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_0_0_3_60", -64, -432, 60) };
                    hairs["m_hair_3"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_0_0_0_60", -72, -422, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_0_0_1_60", -81, -432, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_0_0_2_60", -67, -420, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_0_0_3_60", -61, -432, 60) };
                    hairs["m_hair_4"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_0_0_0_60", -67, -422, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_0_0_1_60", -79, -432, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_0_0_2_60", -64, -420, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_0_0_3_60", -59, -432, 60) };
                    hairs["m_hair_5"] = d;
                }
                t["m_hat_0"] = hairs;
            }
            {
                var hairs = new Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>>(6);
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_1_0_0_60", -75, -426, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_1_0_1_60", -84, -425, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_1_0_2_60", -71, -423, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_1_0_3_60", -61, -425, 60) };
                    hairs["m_hair_0"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_1_0_0_60", -74, -426, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_1_0_1_60", -81, -425, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_1_0_2_60", -67, -423, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_1_0_3_60", -61, -425, 60) };
                    hairs["m_hair_1"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_1_0_0_60", -64, -426, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_1_0_1_60", -66, -425, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_1_0_2_60", -63, -423, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_1_0_3_60", -54, -425, 60) };
                    hairs["m_hair_2"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_1_0_0_60", -79, -426, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_1_0_1_60", -84, -425, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_1_0_2_60", -74, -423, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_1_0_3_60", -64, -425, 60) };
                    hairs["m_hair_3"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_1_0_0_60", -72, -426, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_1_0_1_60", -81, -425, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_1_0_2_60", -67, -423, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_1_0_3_60", -61, -425, 60) };
                    hairs["m_hair_4"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_1_0_0_60", -67, -426, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_1_0_1_60", -79, -425, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_1_0_2_60", -64, -423, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_1_0_3_60", -57, -425, 60) };
                    hairs["m_hair_5"] = d;
                }
                t["m_hat_1"] = hairs;
            }
            {
                var hairs = new Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>>(6);
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_2_0_0_60", -75, -415, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_2_0_1_60", -72, -415, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_2_0_2_60", -66, -407, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_2_0_3_60", -12, -415, 60) };
                    hairs["m_hair_0"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_2_0_0_60", -74, -415, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_2_0_1_60", -72, -415, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_2_0_2_60", -65, -407, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_2_0_3_60", -12, -415, 60) };
                    hairs["m_hair_1"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_2_0_0_60", -64, -415, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_2_0_1_60", -66, -415, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_2_0_2_60", -63, -407, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_2_0_3_60", -12, -415, 60) };
                    hairs["m_hair_2"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_2_0_0_60", -78, -415, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_2_0_1_60", -72, -415, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_2_0_2_60", -66, -407, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_2_0_3_60", -12, -415, 60) };
                    hairs["m_hair_3"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_2_0_0_60", -72, -415, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_2_0_1_60", -72, -415, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_2_0_2_60", -66, -407, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_2_0_3_60", -12, -415, 60) };
                    hairs["m_hair_4"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_2_0_0_60", -67, -415, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_2_0_1_60", -72, -415, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_2_0_2_60", -60, -407, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_2_0_3_60", -8, -415, 60) };
                    hairs["m_hair_5"] = d;
                }
                t["m_hat_2"] = hairs;
            }
            {
                var hairs = new Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>>(6);
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_3_0_0_60", -75, -417, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_3_0_1_60", -84, -417, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_3_0_2_60", -71, -413, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_3_0_3_60", -61, -417, 60) };
                    hairs["m_hair_0"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_3_0_0_60", -74, -417, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_3_0_1_60", -81, -417, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_3_0_2_60", -67, -413, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_3_0_3_60", -61, -417, 60) };
                    hairs["m_hair_1"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_3_0_0_60", -64, -417, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_3_0_1_60", -66, -417, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_3_0_2_60", -63, -413, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_3_0_3_60", -53, -417, 60) };
                    hairs["m_hair_2"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_3_0_0_60", -79, -417, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_3_0_1_60", -84, -417, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_3_0_2_60", -74, -413, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_3_0_3_60", -64, -417, 60) };
                    hairs["m_hair_3"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_3_0_0_60", -72, -417, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_3_0_1_60", -81, -417, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_3_0_2_60", -67, -413, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_3_0_3_60", -61, -417, 60) };
                    hairs["m_hair_4"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_3_0_0_60", -67, -417, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_3_0_1_60", -79, -417, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_3_0_2_60", -64, -413, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_3_0_3_60", -9, -417, 60) };
                    hairs["m_hair_5"] = d;
                }
                t["m_hat_3"] = hairs;
            }
            {
                var hairs = new Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>>(6);
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_4_0_0_60", -75, -420, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_4_0_1_60", -84, -421, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_4_0_2_60", -71, -419, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_4_0_3_60", -61, -421, 60) };
                    hairs["m_hair_0"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_4_0_0_60", -74, -420, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_4_0_1_60", -81, -421, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_4_0_2_60", -67, -419, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_4_0_3_60", -61, -421, 60) };
                    hairs["m_hair_1"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_4_0_0_60", -64, -420, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_4_0_1_60", -66, -421, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_4_0_2_60", -63, -419, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_4_0_3_60", -54, -421, 60) };
                    hairs["m_hair_2"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_4_0_0_60", -79, -420, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_4_0_1_60", -84, -421, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_4_0_2_60", -74, -419, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_4_0_3_60", -64, -421, 60) };
                    hairs["m_hair_3"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_4_0_0_60", -72, -420, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_4_0_1_60", -81, -421, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_4_0_2_60", -67, -419, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_4_0_3_60", -61, -421, 60) };
                    hairs["m_hair_4"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_4_0_0_60", -67, -420, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_4_0_1_60", -79, -421, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_4_0_2_60", -64, -419, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_4_0_3_60", -54, -421, 60) };
                    hairs["m_hair_5"] = d;
                }
                t["m_hat_4"] = hairs;
            }
            {
                var hairs = new Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>>(6);
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_5_0_0_60", -75, -416, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_5_0_1_60", -84, -423, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_5_0_2_60", -71, -415, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_0__under_m_hat_5_0_3_60", -61, -417, 60) };
                    hairs["m_hair_0"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_5_0_0_60", -73, -416, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_5_0_1_60", -81, -423, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_5_0_2_60", -67, -415, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_1__under_m_hat_5_0_3_60", -61, -417, 60) };
                    hairs["m_hair_1"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_5_0_0_60", -64, -416, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_5_0_1_60", -66, -423, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_5_0_2_60", -63, -415, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_2__under_m_hat_5_0_3_60", -53, -417, 60) };
                    hairs["m_hair_2"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_5_0_0_60", -79, -416, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_5_0_1_60", -84, -423, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_5_0_2_60", -74, -415, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_3__under_m_hat_5_0_3_60", -64, -417, 60) };
                    hairs["m_hair_3"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_5_0_0_60", -72, -416, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_5_0_1_60", -81, -423, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_5_0_2_60", -67, -415, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_4__under_m_hat_5_0_3_60", -61, -417, 60) };
                    hairs["m_hair_4"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["0_0"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_5_0_0_60", -67, -416, 60) };
                    d["0_1"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_5_0_1_60", -79, -423, 60) };
                    d["0_2"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_5_0_2_60", -64, -415, 60) };
                    d["0_3"] = new[] { new PixeliveTailorLayerPart("m_hair_5__under_m_hat_5_0_3_60", -9, -417, 60) };
                    hairs["m_hair_5"] = d;
                }
                t["m_hat_5"] = hairs;
            }
            {
                var hairs = new Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>>(6);
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_0_1_0_60", -119, -393, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_0_1_1_60", -101, -379, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_0_1_2_60", -109, -377, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_0_1_3_60", -62, -377, 60) };
                    hairs["f_hair_0"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_0_1_0_60", -87, -393, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_0_1_1_60", -77, -379, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_0_1_2_60", -69, -377, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_0_1_3_60", -52, -377, 60) };
                    hairs["f_hair_1"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_0_1_0_60", -101, -393, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_0_1_1_60", -97, -379, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_0_1_2_60", -87, -377, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_0_1_3_60", -59, -377, 60) };
                    hairs["f_hair_2"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_0_1_0_60", -85, -393, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_0_1_1_60", -93, -379, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_0_1_2_60", -76, -377, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_0_1_3_60", -57, -377, 60) };
                    hairs["f_hair_3"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_0_1_0_60", -88, -393, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_0_1_1_60", -89, -379, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_0_1_2_60", -78, -377, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_0_1_3_60", -52, -377, 60) };
                    hairs["f_hair_4"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_0_1_0_60", -81, -393, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_0_1_1_60", -91, -379, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_0_1_2_60", -72, -377, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_0_1_3_60", -54, -377, 60) };
                    hairs["f_hair_5"] = d;
                }
                t["f_hat_0"] = hairs;
            }
            {
                var hairs = new Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>>(6);
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_1_1_0_60", -119, -389, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_1_1_1_60", -101, -389, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_1_1_2_60", -109, -387, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_1_1_3_60", -65, -389, 60) };
                    hairs["f_hair_0"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_1_1_0_60", -87, -389, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_1_1_1_60", -81, -389, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_1_1_2_60", -69, -387, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_1_1_3_60", -54, -389, 60) };
                    hairs["f_hair_1"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_1_1_0_60", -101, -389, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_1_1_1_60", -97, -389, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_1_1_2_60", -87, -387, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_1_1_3_60", -61, -389, 60) };
                    hairs["f_hair_2"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_1_1_0_60", -85, -389, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_1_1_1_60", -93, -389, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_1_1_2_60", -76, -387, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_1_1_3_60", -57, -389, 60) };
                    hairs["f_hair_3"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_1_1_0_60", -88, -389, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_1_1_1_60", -89, -389, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_1_1_2_60", -78, -387, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_1_1_3_60", -54, -389, 60) };
                    hairs["f_hair_4"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_1_1_0_60", -81, -389, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_1_1_1_60", -91, -389, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_1_1_2_60", -72, -387, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_1_1_3_60", -55, -389, 60) };
                    hairs["f_hair_5"] = d;
                }
                t["f_hat_1"] = hairs;
            }
            {
                var hairs = new Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>>(6);
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_2_1_0_60", -119, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_2_1_1_60", -101, -391, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_2_1_2_60", -109, -381, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_2_1_3_60", -65, -391, 60) };
                    hairs["f_hair_0"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_2_1_0_60", -87, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_2_1_1_60", -81, -391, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_2_1_2_60", -69, -381, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_2_1_3_60", -54, -391, 60) };
                    hairs["f_hair_1"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_2_1_0_60", -101, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_2_1_1_60", -97, -391, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_2_1_2_60", -87, -381, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_2_1_3_60", -61, -391, 60) };
                    hairs["f_hair_2"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_2_1_0_60", -85, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_2_1_1_60", -93, -391, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_2_1_2_60", -76, -381, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_2_1_3_60", -57, -391, 60) };
                    hairs["f_hair_3"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_2_1_0_60", -88, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_2_1_1_60", -89, -391, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_2_1_2_60", -78, -381, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_2_1_3_60", -54, -391, 60) };
                    hairs["f_hair_4"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_2_1_0_60", -81, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_2_1_1_60", -91, -391, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_2_1_2_60", -72, -381, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_2_1_3_60", -55, -391, 60) };
                    hairs["f_hair_5"] = d;
                }
                t["f_hat_2"] = hairs;
            }
            {
                var hairs = new Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>>(6);
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_3_1_0_60", -119, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_3_1_1_60", -101, -391, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_3_1_2_60", -109, -389, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_3_1_3_60", -65, -391, 60) };
                    hairs["f_hair_0"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_3_1_0_60", -87, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_3_1_1_60", -81, -391, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_3_1_2_60", -70, -389, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_3_1_3_60", -55, -391, 60) };
                    hairs["f_hair_1"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_3_1_0_60", -101, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_3_1_1_60", -97, -391, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_3_1_2_60", -87, -389, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_3_1_3_60", -61, -391, 60) };
                    hairs["f_hair_2"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_3_1_0_60", -85, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_3_1_1_60", -93, -391, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_3_1_2_60", -76, -389, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_3_1_3_60", -57, -391, 60) };
                    hairs["f_hair_3"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_3_1_0_60", -88, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_3_1_1_60", -89, -391, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_3_1_2_60", -78, -389, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_3_1_3_60", -54, -391, 60) };
                    hairs["f_hair_4"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_3_1_0_60", -81, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_3_1_1_60", -91, -391, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_3_1_2_60", -72, -389, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_3_1_3_60", -55, -391, 60) };
                    hairs["f_hair_5"] = d;
                }
                t["f_hat_3"] = hairs;
            }
            {
                var hairs = new Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>>(6);
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_4_1_0_60", -119, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_4_1_1_60", -101, -387, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_4_1_2_60", -109, -381, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_4_1_3_60", -65, -387, 60) };
                    hairs["f_hair_0"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_4_1_0_60", -87, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_4_1_1_60", -80, -387, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_4_1_2_60", -69, -381, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_4_1_3_60", -54, -387, 60) };
                    hairs["f_hair_1"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_4_1_0_60", -101, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_4_1_1_60", -97, -387, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_4_1_2_60", -87, -381, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_4_1_3_60", -61, -387, 60) };
                    hairs["f_hair_2"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_4_1_0_60", -85, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_4_1_1_60", -93, -387, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_4_1_2_60", -76, -381, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_4_1_3_60", -57, -387, 60) };
                    hairs["f_hair_3"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_4_1_0_60", -88, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_4_1_1_60", -89, -387, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_4_1_2_60", -78, -381, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_4_1_3_60", -54, -387, 60) };
                    hairs["f_hair_4"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_4_1_0_60", -81, -387, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_4_1_1_60", -91, -387, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_4_1_2_60", -72, -381, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_4_1_3_60", -55, -387, 60) };
                    hairs["f_hair_5"] = d;
                }
                t["f_hat_4"] = hairs;
            }
            {
                var hairs = new Dictionary<string, Dictionary<string, PixeliveTailorLayerPart[]>>(6);
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_5_1_0_60", -119, -406, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_5_1_1_60", -101, -406, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_5_1_2_60", -109, -406, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_0__under_f_hat_5_1_3_60", -65, -406, 60) };
                    hairs["f_hair_0"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_5_1_0_60", -87, -406, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_5_1_1_60", -81, -406, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_5_1_2_60", -75, -406, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_1__under_f_hat_5_1_3_60", -55, -406, 60) };
                    hairs["f_hair_1"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_5_1_0_60", -101, -406, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_5_1_1_60", -97, -406, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_5_1_2_60", -87, -406, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_2__under_f_hat_5_1_3_60", -61, -406, 60) };
                    hairs["f_hair_2"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_5_1_0_60", -85, -406, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_5_1_1_60", -93, -406, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_5_1_2_60", -76, -406, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_3__under_f_hat_5_1_3_60", -57, -406, 60) };
                    hairs["f_hair_3"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_5_1_0_60", -88, -406, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_5_1_1_60", -89, -406, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_5_1_2_60", -78, -406, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_4__under_f_hat_5_1_3_60", -54, -406, 60) };
                    hairs["f_hair_4"] = d;
                }
                {
                    var d = new Dictionary<string, PixeliveTailorLayerPart[]>(4);
                    d["1_0"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_5_1_0_60", -81, -406, 60) };
                    d["1_1"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_5_1_1_60", -91, -406, 60) };
                    d["1_2"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_5_1_2_60", -72, -406, 60) };
                    d["1_3"] = new[] { new PixeliveTailorLayerPart("f_hair_5__under_f_hat_5_1_3_60", -55, -406, 60) };
                    hairs["f_hair_5"] = d;
                }
                t["f_hat_5"] = hairs;
            }
            return t;
        }

        public static bool TryGet(string hatId, string hairId, string dirKey, out PixeliveTailorLayerPart[] parts)
        {
            parts = null;
            if (string.IsNullOrEmpty(hatId) || string.IsNullOrEmpty(hairId) || string.IsNullOrEmpty(dirKey)) return false;
            if (!Table.TryGetValue(hatId, out var hairs) || hairs == null) return false;
            if (!hairs.TryGetValue(hairId, out var dirs) || dirs == null) return false;
            return dirs.TryGetValue(dirKey, out parts) && parts != null;
        }
    }
}
