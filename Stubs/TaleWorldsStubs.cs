// Sustitutos MINIMOS de los tipos de TaleWorlds que usa el clasificador de RCM.
// Los DLL del juego no se pueden publicar en una web: aqui solo estan los campos
// que el clasificador lee, sin logica. Enums con los mismos valores que el juego
// (verificados con ilspycmd en TaleWorlds.Core.dll).

namespace TaleWorlds.Localization
{
    public class TextObject
    {
        public string Value { get; }

        public TextObject(string value, object attributes = null)
        {
            Value = value ?? "";
        }

        // "{=id}Texto" -> "Texto", como hace el juego en ingles
        public override string ToString()
        {
            if (Value.Length > 2 && Value[0] == '{' && Value[1] == '=')
            {
                int close = Value.IndexOf('}');
                if (close >= 0)
                    return Value.Substring(close + 1);
            }
            return Value;
        }
    }
}

namespace TaleWorlds.Library
{
    public static class BasePath
    {
        public static string Name => "";
    }

    public static class Debug
    {
        public static void Print(string message) { }
    }
}

namespace TaleWorlds.Core
{
    using TaleWorlds.Localization;

    public enum EquipmentIndex
    {
        None = -1,
        Head = 5,
        Body = 6,
        Leg = 7,
        Gloves = 8,
        Cape = 9,
        Horse = 10,
        HorseHarness = 11
    }

    [System.Flags]
    public enum SkinMask
    {
        NoneVisible = 0,
        HeadVisible = 1,
        BodyVisible = 0x20,
        UnderwearVisible = 0x40,
        HandsVisible = 0x80,
        LegsVisible = 0x100,
        AllVisible = 0x1E1
    }

    public class ArmorComponent
    {
        public enum ArmorMaterialTypes : sbyte
        {
            None,
            Cloth,
            Leather,
            Chainmail,
            Plate
        }

        public int HeadArmor { get; set; }
        public int BodyArmor { get; set; }
        public int LegArmor { get; set; }
        public int ArmArmor { get; set; }
        public ArmorMaterialTypes MaterialType { get; set; }
        public SkinMask MeshesMask { get; set; }
    }

    public class ItemObject
    {
        public enum ItemTypeEnum
        {
            Invalid,
            Horse,
            OneHandedWeapon,
            TwoHandedWeapon,
            Polearm,
            Arrows,
            Bolts,
            SlingStones,
            Shield,
            Bow,
            Crossbow,
            Sling,
            Thrown,
            Goods,
            HeadArmor,
            BodyArmor,
            LegArmor,
            HandArmor,
            Pistol,
            Musket,
            Bullets,
            Animal,
            Book,
            ChestArmor,
            Cape,
            HorseHarness,
            Banner
        }

        public string StringId { get; set; }
        public TextObject Name { get; set; }
        public ItemTypeEnum ItemType { get; set; }
        public ArmorComponent ArmorComponent { get; set; }
    }

    public class ItemModifier
    {
        public TextObject Name { get; set; }
        public int ModifyArmor(int armorValue) => armorValue;
    }

    public struct EquipmentElement
    {
        public ItemObject Item { get; set; }
        public ItemModifier ItemModifier { get; set; }
        public bool IsEmpty => Item == null;
    }

    public class Equipment
    {
        private readonly EquipmentElement[] _slots = new EquipmentElement[12];
        public EquipmentElement this[EquipmentIndex index] => _slots[(int)index];
    }
}

namespace TaleWorlds.MountAndBlade
{
    using TaleWorlds.Core;

    // Mismos valores que el juego (TaleWorlds.MountAndBlade.dll, verificado con ilspycmd).
    public enum BoneBodyPartType : sbyte
    {
        None = -1,
        Head = 0,
        Neck = 1,
        Chest = 2,
        Abdomen = 3,
        ShoulderLeft = 4,
        ShoulderRight = 5,
        ArmLeft = 6,
        ArmRight = 7,
        Legs = 8
    }

    // Solo para compilar: la pagina nunca crea agentes.
    public class Agent
    {
        public int Index { get; set; }
        public bool IsHuman { get; set; }
        public bool IsMount { get; set; }
        public Equipment SpawnEquipment { get; set; }
    }
}

namespace RCM
{
    // El clasificador escribe en el log del juego; aqui no hace nada.
    public static class SubModule
    {
        public static void Log(string message) { }
        public static void LogDebug(string message) { }
    }
}
