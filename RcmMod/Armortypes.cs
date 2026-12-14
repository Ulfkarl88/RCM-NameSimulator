namespace RCM
{
    /// <summary>
    /// Extended material classification.
    /// Bannerlord vanilla only has: Cloth, Leather, Chainmail, Plate.
    /// We add Lamellar/Scale as a distinct category and quality tiers for plate.
    /// </summary>
    public enum RealArmorMaterial
    {
        None = 0,
        Cloth,
        Gambeson,
        LeatherLight,
        LeatherHeavy,
        Mail,
        MailPadded,
        Scale,
        Lamellar,
        PlateThin,
        PlateMedium,
        PlateThick
    }

    /// <summary>
    /// Quality tier detected from item keywords.
    /// </summary>
    public enum ArmorQuality
    {
        Rusted,     // rusty, worn, tattered, crude
        Low,        // old, battered, cheap, simple
        Normal,     // default — no keyword match
        High,       // reinforced, heavy, sturdy, thick
        Elite       // lordly, legendary, masterwork, elite
    }

    /// <summary>
    /// Capas extra que el cálculo de armadura REALMENTE sumó a la pieza.
    /// Las marca el propio builder de MaterialClassifier en el mismo sitio donde
    /// aplica el bonus, así el tooltip ("Layers") nunca se desincroniza del combate.
    /// </summary>
    [System.Flags]
    public enum ArmorLayers
    {
        None = 0,
        Mail = 1,
        DoubleMail = 2,
        Plates = 4,     // placas / escamas / lamelar añadidas (plated, coat of plates, over scale...)
        Padding = 8,
        Leather = 16,
        Fur = 32,
        Wool = 64
    }

    /// <summary>
    /// Full armor profile for an item, computed once and cached.
    /// </summary>
    public struct ArmorProfile
    {
        public RealArmorMaterial Material;
        public ArmorQuality Quality;
        public float QualityModifier;

        // Effective armor per body zone (already adjusted for material + quality + coverage)
        public float HeadArmor;
        public float FaceArmor;      // Keyword-detected: visor, closed helm, nasal, etc.
        public float NeckArmor;      // Keyword-detected: aventail, coif, mail, gorget, etc.
        public float BodyArmor;
        public float ArmArmor;
        public float LegArmor;


        // Coverage ratios (0-1) — how much of each zone this piece covers
        public float ArmCoverage;
        public float LegCoverage;
        public bool HasNeckProtection;
        public bool HasFaceProtection;
        public float FaceCoverage;   // 0-1: fracción de la cara que cubre el casco
        public bool CoversHands;     // guantes: XML covers_hands="true" (el juego no dibuja la mano desnuda)
        public ArmorLayers Layers;   // capas que el cálculo sumó (para el tooltip)
        public bool HasBesagews;     // rondelas de axila (besagews): refuerzan un poco el hueco de la axila
        public bool FrontOnly;       // peto sin espaldar: por detrás protege lo que va debajo
        public bool ForearmOnly;     // solo brazales (vambraces): el brazo superior es lo que va debajo
        public bool LongMailUnder;   // cota larga (hauberk) bajo chaleco rígido: su malla llega al antebrazo
        public bool ShoulderPiece;   // capa: hombrera (pauldron/shoulder) que también baja por el brazo superior
        // Material de la pieza que protege el cuello cuando no es el de la prenda
        // (collar de cuero en capa de tela, malla bajo hombreras de placa...).
        // None = el cuello usa Material.
        public RealArmorMaterial NeckMaterial;
        // Nuca: protección extra SOLO por detrás (cola del sallet/barbuta = placa,
        // "mail" sola en el nombre = malla a los lados y atrás). None = material del casco.
        public float NapeArmor;
        public RealArmorMaterial NapeMaterial;

        // Original vanilla values for reference/fallback
        public float VanillaHeadArmor;
        public float VanillaBodyArmor;
        public float VanillaArmArmor;
        public float VanillaLegArmor;

        public override string ToString()
        {
            return $"[{Material}/{Quality}] Body:{BodyArmor:F0} Head:{HeadArmor:F0} " +
                   $"Face:{FaceArmor:F0} Neck:{NeckArmor:F0} " +
                   $"Arm:{ArmArmor:F0}({ArmCoverage:P0}) Leg:{LegArmor:F0}({LegCoverage:P0}) " +
                   $"Q:{QualityModifier:F2}";
        }
    }
}