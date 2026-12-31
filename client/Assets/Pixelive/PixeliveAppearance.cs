using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Pixelive
{
    public enum PixeliveItemFit
    {
        Male = 0,
        Female = 1,
        Universal = 2,
    }

    [Serializable]
    public sealed class PixeliveOutfitLoadout
    {
        public int Hair;
        public int Hat = -1;
        public int Pin = -1;
        public int Glass = -1;
        public int Coat;
        public int Bag = -1;
        public int Shoe;
        public int Scarf = -1;
        public int Color;

        public PixeliveOutfitLoadout Clone()
        {
            return new PixeliveOutfitLoadout
            {
                Hair = Hair,
                Hat = Hat,
                Pin = Pin,
                Glass = Glass,
                Coat = Coat,
                Bag = Bag,
                Shoe = Shoe,
                Scarf = Scarf,
                Color = Color,
            };
        }

        public int GetSlot(int slot)
        {
            return slot switch
            {
                0 => Hair,
                1 => Hat,
                2 => Pin,
                3 => Glass,
                4 => Coat,
                5 => Bag,
                6 => Shoe,
                7 => Scarf,
                _ => -1,
            };
        }

        public void SetSlot(int slot, int value)
        {
            switch (slot)
            {
                case 0: Hair = value; break;
                case 1: Hat = value; break;
                case 2: Pin = value; break;
                case 3: Glass = value; break;
                case 4: Coat = value; break;
                case 5: Bag = value; break;
                case 6: Shoe = value; break;
                case 7: Scarf = value; break;
            }
        }
    }

    [Serializable]
    public sealed class PixeliveCharacterProfile
    {
        public int Index;
        public string Name;
        public PixeliveOutfitLoadout Outfit = new PixeliveOutfitLoadout();
    }

    [Serializable]
    public sealed class PixeliveTailorCard
    {
        public int Version = PixeliveAppearanceCatalog.SaveVersion;
        public int Active;
        public string Nickname;
        public PixeliveCharacterProfile Boy = new PixeliveCharacterProfile();
        public PixeliveCharacterProfile Girl = new PixeliveCharacterProfile();
    }

    /// <summary>
    /// Tailor46 V2 applicability catalog. Hair/hat/pin/coat/shoe are cut-specific;
    /// hair color, glasses, scarf and back accessories are universal and aligned per body.
    /// </summary>
    public static class PixeliveAppearanceCatalog
    {
        public const int SaveVersion = 3;
        public const int SlotCount = 8;
        public const int StyleCount = 6;
        public const int ColorCount = 7;
        public const string SaveKey = "Pixelive.TailorCard.v3";
        public const string LegacySaveKey = "Pixelive.TailorCard.v2";
        public const string LegacyRoleKey = "Pixelive.RoleId";

        public static readonly string[] SlotKeys = { "hair", "hat", "pin", "glass", "coat", "bag", "shoe", "scarf" };
        public static readonly string[] SlotLabels = { "发型", "帽子", "发饰", "眼镜", "上装外套", "背包", "鞋靴", "围巾" };
        public static readonly string[] CategoryKeys = { "hair", "outfit", "headwear", "carry" };
        public static readonly string[] CategoryLabels = { "发型", "穿搭", "头饰", "随身" };
        public static readonly int[][] CategorySlots =
        {
            new[] { 0 },
            new[] { 4, 6 },
            new[] { 1, 2, 3 },
            new[] { 7, 5 },
        };
        public static readonly string[] CharacterNames = { "冬野", "小莓" };
        public static readonly string[] ColorNames = { "午夜紫黑", "暖栗红棕", "蜂蜜浅金", "霜雪银白", "樱花柔粉", "冰海青蓝", "紫罗兰魅" };
        public static readonly string[] DirNames = { "正面", "右侧", "背面", "左侧" };
        public static readonly string[] RandomNameParts = { "雪梨", "星野", "初霜", "莓果", "松露", "暖冬", "铃兰", "白露" };
        public static readonly string[] MaleHairNames = { "清爽碎发", "侧分", "短寸", "微卷", "中分", "背头" };
        public static readonly string[] FemaleHairNames = { "双马尾卷发", "双丸子头", "浪漫大波浪", "发箍梨花卷", "齐刘海长直", "双麻花辫" };
        public static readonly string[] MaleCoatNames = { "紫夜牛角大衣", "绯红雪花大衣", "暮棕毛领大衣", "米白针织毛衣", "海军双排风衣", "深蓝暖绒大衣" };
        public static readonly string[] FemaleCoatNames = { "绯红雪花冬裙", "冰蓝冬夜礼裙", "焦糖雪花冬裙", "星空紫罗兰裙", "松绿冬夜礼裙", "玫红暖绒冬裙" };
        public static readonly string[] MaleShoeNames = { "焦糖绑带雪靴", "冰蓝雪地靴", "苔绿雪地靴", "丁香紫雪靴", "松绿绑带靴", "暖棕基础靴" };
        public static readonly string[] FemaleShoeNames = { "绯红丝带短靴", "冰蓝丝带短靴", "栗棕蝴蝶结靴", "紫罗兰绒毛靴", "森林绿短靴", "樱粉基础短靴" };
        public static readonly string[] MaleHatNames = { "复古报童帽", "绯红棒球帽", "飞行员雷锋帽", "墨绿绒球针织帽", "绅士高礼帽", "星徽船长帽" };
        public static readonly string[] FemaleHatNames = { "红绒雪花贝雷帽", "蓝白雪花绒球帽", "暖棕毛绒雷锋帽", "星夜尖顶巫师帽", "软萌垂耳兔耳帽", "鎏金宝石小皇冠" };
        public static readonly string[] MalePinNames = { "雷光发夹", "银羽发夹", "蓝晶星芒夹", "鎏金五角星夹", "冬青浆果夹", "幻蓝蝶翼夹" };
        public static readonly string[] FemalePinNames = { "绯红格纹蝴蝶结", "冰晶雪花发夹", "粉玫花朵发夹", "鎏金五角星夹", "冬青浆果夹", "幻蓝蝶翼夹" };
        public static readonly string[] GlassNames = { "金丝复古圆镜", "暗褐方框眼镜", "绯红学院圆镜", "银蓝飞行员镜", "玫紫爱心眼镜", "蒸汽朋克护目镜" };
        public static readonly string[] ScarfNames = { "暖金流苏围巾", "冰蓝针织围巾", "嫩绿暖绒围巾", "樱粉流苏围巾", "薄荷青围巾", "珊瑚橘围巾" };
        public static readonly string[] BagNames = { "复古皮革双肩包", "圣诞雪花礼盒包", "蓝灰探险登山包", "软萌垂耳兔毛绒包", "星月魔法书包", "金羽天使小翅膀" };
        public static readonly Color32[] HairPalette =
        {
            new Color32(61, 43, 79, 255),
            new Color32(148, 64, 58, 255),
            new Color32(232, 166, 83, 255),
            new Color32(223, 205, 201, 255),
            new Color32(231, 122, 159, 255),
            new Color32(74, 147, 164, 255),
            new Color32(136, 74, 170, 255),
        };

        public static int CharacterIndex(string roleId)
        {
            return PixeliveRoles.Normalize(roleId) == PixeliveRoles.Girl ? 1 : 0;
        }

        public static string RoleIdFromIndex(int index)
        {
            return index == 1 ? PixeliveRoles.Girl : PixeliveRoles.Boy;
        }

        public static PixeliveItemFit SlotFit(int characterIndex, int slot)
        {
            if (slot == 3 || slot == 5 || slot == 7) return PixeliveItemFit.Universal;
            return characterIndex == 1 ? PixeliveItemFit.Female : PixeliveItemFit.Male;
        }

        public static string FitLabel(int characterIndex, int slot)
        {
            return SlotFit(characterIndex, slot) switch
            {
                PixeliveItemFit.Universal => "通用",
                PixeliveItemFit.Female => "女款",
                _ => "男款",
            };
        }

        public static bool SlotAllowsUnequip(int slot)
        {
            return slot != 0;
        }

        public static bool SlotUsesFallback(int slot)
        {
            return slot == 4 || slot == 6;
        }

        public static string ItemDisplayName(int characterIndex, int slot, int style)
        {
            if (!IsValidStyle(style) || slot < 0 || slot >= SlotCount) return string.Empty;
            bool female = characterIndex == 1;
            return slot switch
            {
                0 => female ? FemaleHairNames[style] : MaleHairNames[style],
                1 => female ? FemaleHatNames[style] : MaleHatNames[style],
                2 => female ? FemalePinNames[style] : MalePinNames[style],
                3 => GlassNames[style],
                4 => female ? FemaleCoatNames[style] : MaleCoatNames[style],
                5 => BagNames[style],
                6 => female ? FemaleShoeNames[style] : MaleShoeNames[style],
                7 => ScarfNames[style],
                _ => string.Empty,
            };
        }

        public static int FallbackStyle(int slot)
        {
            if (slot == 4) return 3;
            if (slot == 6) return 5;
            return -1;
        }

        public static bool IsValidStyle(int style)
        {
            return style >= 0 && style < StyleCount;
        }

        public static bool IsValidColor(int color)
        {
            return color >= 0 && color < ColorCount;
        }

        public static string ItemId(int characterIndex, int slot, int style)
        {
            if (!IsValidStyle(style) || slot < 0 || slot >= SlotCount) return null;
            string prefix = SlotFit(characterIndex, slot) == PixeliveItemFit.Universal
                ? "u"
                : (characterIndex == 1 ? "f" : "m");
            return prefix + "_" + SlotKeys[slot] + "_" + style.ToString(CultureInfo.InvariantCulture);
        }

        public static PixeliveOutfitLoadout DefaultOutfit(int characterIndex)
        {
            if (characterIndex == 1)
            {
                return new PixeliveOutfitLoadout
                {
                    Hair = 3,
                    Hat = 0,
                    Pin = -1,
                    Glass = -1,
                    Coat = 0,
                    Bag = -1,
                    Shoe = 0,
                    Scarf = -1,
                    Color = 1,
                };
            }

            return new PixeliveOutfitLoadout
            {
                Hair = 0,
                Hat = -1,
                Pin = -1,
                Glass = -1,
                Coat = 0,
                Bag = -1,
                Shoe = 0,
                Scarf = 0,
                Color = 0,
            };
        }

        public static PixeliveCharacterProfile DefaultProfile(int characterIndex)
        {
            return new PixeliveCharacterProfile
            {
                Index = characterIndex == 1 ? 1 : 0,
                Name = CharacterNames[characterIndex == 1 ? 1 : 0],
                Outfit = DefaultOutfit(characterIndex),
            };
        }

        public static PixeliveTailorCard DefaultCard()
        {
            return new PixeliveTailorCard
            {
                Version = SaveVersion,
                Active = 0,
                Nickname = string.Empty,
                Boy = DefaultProfile(0),
                Girl = DefaultProfile(1),
            };
        }

        public static PixeliveOutfitLoadout SanitizeOutfit(int characterIndex, PixeliveOutfitLoadout raw)
        {
            var fallback = DefaultOutfit(characterIndex);
            if (raw == null) return fallback;
            var outfit = raw.Clone();
            if (!IsValidStyle(outfit.Hair)) outfit.Hair = fallback.Hair;
            if (!IsValidColor(outfit.Color)) outfit.Color = fallback.Color;
            outfit.Hat = SanitizeOptional(outfit.Hat, fallback.Hat);
            outfit.Pin = SanitizeOptional(outfit.Pin, fallback.Pin);
            outfit.Glass = SanitizeOptional(outfit.Glass, fallback.Glass);
            outfit.Bag = SanitizeOptional(outfit.Bag, fallback.Bag);
            outfit.Scarf = SanitizeOptional(outfit.Scarf, fallback.Scarf);
            outfit.Coat = SanitizeOptional(outfit.Coat, fallback.Coat);
            outfit.Shoe = SanitizeOptional(outfit.Shoe, fallback.Shoe);
            return outfit;
        }

        public static PixeliveTailorCard SanitizeCard(PixeliveTailorCard raw)
        {
            var card = DefaultCard();
            if (raw == null) return card;
            card.Active = raw.Active == 1 ? 1 : 0;
            card.Boy = SanitizeProfile(0, raw.Boy);
            card.Girl = SanitizeProfile(1, raw.Girl);
            string nick = !string.IsNullOrWhiteSpace(raw.Nickname)
                ? raw.Nickname.Trim()
                : string.Empty;
            card.Nickname = TruncateName(nick);
            card.Version = SaveVersion;
            return card;
        }

        public static PixeliveCharacterProfile SanitizeProfile(int characterIndex, PixeliveCharacterProfile raw)
        {
            var profile = DefaultProfile(characterIndex);
            if (raw == null) return profile;
            if (!string.IsNullOrWhiteSpace(raw.Name)) profile.Name = TruncateName(raw.Name.Trim());
            profile.Outfit = SanitizeOutfit(characterIndex, raw.Outfit);
            return profile;
        }

        public static string TruncateName(string name)
        {
            if (string.IsNullOrEmpty(name)) return string.Empty;
            var info = new StringInfo(name);
            if (info.LengthInTextElements <= PixeliveProtocol.MaxNicknameLength) return name;
            return info.SubstringByTextElements(0, PixeliveProtocol.MaxNicknameLength);
        }

        public static string NextRandomName(string current)
        {
            string next;
            int guard = 0;
            do
            {
                next = RandomNameParts[UnityEngine.Random.Range(0, RandomNameParts.Length)]
                     + RandomNameParts[UnityEngine.Random.Range(0, RandomNameParts.Length)];
                guard++;
            } while (next == current && guard < 12);
            return next;
        }

        public static string EncodeCompact(string roleId, PixeliveOutfitLoadout outfit)
        {
            int character = CharacterIndex(roleId);
            var clean = SanitizeOutfit(character, outfit);
            var sb = new StringBuilder(32);
            sb.Append(character);
            AppendSlot(sb, clean.Hair);
            AppendSlot(sb, clean.Color);
            AppendSlot(sb, clean.Hat);
            AppendSlot(sb, clean.Pin);
            AppendSlot(sb, clean.Glass);
            AppendSlot(sb, clean.Coat);
            AppendSlot(sb, clean.Bag);
            AppendSlot(sb, clean.Shoe);
            AppendSlot(sb, clean.Scarf);
            return sb.ToString();
        }

        public static bool TryDecodeCompact(string compact, string roleIdHint, out string roleId, out PixeliveOutfitLoadout outfit)
        {
            roleId = PixeliveRoles.Normalize(roleIdHint);
            outfit = DefaultOutfit(CharacterIndex(roleId));
            if (string.IsNullOrEmpty(compact)) return false;
            string[] parts = compact.Split('.');
            if (parts.Length < 10) return false;
            if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int character))
                return false;
            character = character == 1 ? 1 : 0;
            roleId = RoleIdFromIndex(character);
            var parsed = new PixeliveOutfitLoadout
            {
                Hair = ParseSlot(parts[1], outfit.Hair),
                Color = ParseSlot(parts[2], outfit.Color),
                Hat = ParseSlot(parts[3], -1),
                Pin = ParseSlot(parts[4], -1),
                Glass = ParseSlot(parts[5], -1),
                Coat = ParseSlot(parts[6], outfit.Coat),
                Bag = ParseSlot(parts[7], -1),
                Shoe = ParseSlot(parts[8], outfit.Shoe),
                Scarf = ParseSlot(parts[9], -1),
            };
            outfit = SanitizeOutfit(character, parsed);
            return true;
        }

        public static PixeliveOutfitLoadout ResolveNetworkOutfit(string roleId, string compact)
        {
            if (TryDecodeCompact(compact, roleId, out string decodedRole, out var outfit))
            {
                if (PixeliveRoles.Normalize(decodedRole) == PixeliveRoles.Normalize(roleId))
                    return outfit;
            }
            return DefaultOutfit(CharacterIndex(roleId));
        }

        public static string UnderwearCoatId(int characterIndex)
        {
            return (characterIndex == 1 ? "f" : "m") + "_coat_3";
        }

        public static string UnderwearShoeId(int characterIndex)
        {
            return (characterIndex == 1 ? "f" : "m") + "_shoe_5";
        }

        public static string BodyId(int characterIndex)
        {
            return (characterIndex == 1 ? "f" : "m") + "_body_0";
        }

        public static string FaceId(int characterIndex)
        {
            return (characterIndex == 1 ? "f" : "m") + "_face_0";
        }

        public static int FacingToPrototypeDir(PixeliveFacing facing)
        {
            return facing switch
            {
                PixeliveFacing.SW => 1,
                PixeliveFacing.NE => 2,
                PixeliveFacing.NW => 3,
                _ => 0,
            };
        }

        private static int SanitizeOptional(int value, int fallback)
        {
            if (value < 0) return -1;
            return IsValidStyle(value) ? value : fallback;
        }

        private static void AppendSlot(StringBuilder sb, int value)
        {
            sb.Append('.');
            sb.Append(value < 0 ? "-" : value.ToString(CultureInfo.InvariantCulture));
        }

        private static int ParseSlot(string raw, int fallback)
        {
            if (raw == "-" || string.IsNullOrEmpty(raw)) return -1;
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : fallback;
        }
    }

    public static class PixeliveTailorSave
    {
        public static PixeliveTailorCard Load()
        {
            try
            {
                if (PlayerPrefs.HasKey(PixeliveAppearanceCatalog.SaveKey))
                {
                    string json = PlayerPrefs.GetString(PixeliveAppearanceCatalog.SaveKey, string.Empty);
                    if (!string.IsNullOrEmpty(json))
                    {
                        var parsed = JsonUtility.FromJson<PixeliveTailorCard>(json);
                        return PixeliveAppearanceCatalog.SanitizeCard(parsed);
                    }
                }

                if (PlayerPrefs.HasKey(PixeliveAppearanceCatalog.LegacySaveKey))
                {
                    string json = PlayerPrefs.GetString(PixeliveAppearanceCatalog.LegacySaveKey, string.Empty);
                    if (!string.IsNullOrEmpty(json))
                    {
                        var parsed = JsonUtility.FromJson<PixeliveTailorCard>(json);
                        return PixeliveAppearanceCatalog.SanitizeCard(parsed);
                    }
                }

                var migrated = PixeliveAppearanceCatalog.DefaultCard();
                if (PlayerPrefs.HasKey(PixeliveAppearanceCatalog.LegacyRoleKey))
                {
                    string role = PlayerPrefs.GetString(PixeliveAppearanceCatalog.LegacyRoleKey, PixeliveRoles.Boy);
                    migrated.Active = PixeliveAppearanceCatalog.CharacterIndex(role);
                }
                return migrated;
            }
            catch (Exception)
            {
                return PixeliveAppearanceCatalog.DefaultCard();
            }
        }

        public static void Save(PixeliveTailorCard card)
        {
            var clean = PixeliveAppearanceCatalog.SanitizeCard(card);
            PlayerPrefs.SetString(PixeliveAppearanceCatalog.SaveKey, JsonUtility.ToJson(clean));
            PlayerPrefs.SetString(PixeliveAppearanceCatalog.LegacyRoleKey, PixeliveAppearanceCatalog.RoleIdFromIndex(clean.Active));
            PlayerPrefs.Save();
        }
    }
}
