using System;
using System.IO;
using System.Xml.Linq;
using TaleWorlds.Library;

namespace RCM
{
    public static class RCMConfig
    {
        // --- Module toggles ---
        public static bool ArmorSystemEnabled { get; private set; } = true;
        public static bool HitboxSystemEnabled { get; private set; } = true;
        public static bool PenetrationSystemEnabled { get; private set; } = true;
        public static bool WeaponDamageSystemEnabled { get; private set; } = true;
        public static bool DebugMode { get; private set; } = false;

        public static bool TooltipSystemEnabled { get; private set; } = true;

        // true (default) = tooltip compacto con números: "Protection: 62", "Stops: Cut 99% · Pierce 94% · Blunt 81%".
        // false = solo texto: "Protection: Good", "vs Cut: Strong"...
        public static bool TooltipShowNumbers { get; private set; } = true;

        public static bool HandleHitEnabled { get; private set; } = true;

        // --- Realistic shield hitbox (missile collision) ---
        // Vanilla da a TODO escudo un cuerpo anti-flechas invisible más grande que su
        // modelo (adder = 0.3). true = encogerlo al modelo visual del escudo, para que
        // las lluvias de flechas rodeen el escudo o pasen por los huecos del muro de
        // escudos. El bonus del perk de escudo vanilla se conserva encima en ambos casos.
        public static bool RealisticShieldHitbox { get; private set; } = true;

        // true = una formación en muro de escudos (ShieldWall) conserva el hitbox vanilla
        // (más grande) contra proyectiles: los escudos solapados cubren los huecos.
        // Soldados fuera del muro siguen con el hitbox realista.
        public static bool ShieldWallVanillaHitbox { get; private set; } = true;

        // --- Armor material base protection values ---
        // These represent the INHERENT protection of the material itself.
        // Scale: 0-100 where 100 = maximum physically possible protection.
        // Bonuses from keywords (quality, layers) add on top of these.
        public static float ClothBaseArmor { get; private set; } = 8f;
        public static float GambesonBaseArmor { get; private set; } = 22f;
        public static float LeatherBaseArmor { get; private set; } = 15f;
        public static float LeatherPaddedBaseArmor { get; private set; } = 25f;
        public static float MailBaseArmor { get; private set; } = 25f;
        public static float MailPaddedBaseArmor { get; private set; } = 38f;
        public static float ScaleBaseArmor { get; private set; } = 38f;
        public static float LamellarBaseArmor { get; private set; } = 40f;
        public static float PlateThinBaseArmor { get; private set; } = 38f;
        public static float PlateMediumBaseArmor { get; private set; } = 53f;
        public static float PlateThickBaseArmor { get; private set; } = 83f;

        // --- Damage type vs material: DAMAGE MULTIPLIER (what % of damage gets through) ---
        // 1.0 = full damage passes through (no protection)
        // 0.0 = complete protection (impossible in reality)
        //
        // HISTORICAL BASIS:
        // Cut: swords/axes slash. Mail is near-immune, plate is immune. Cloth/leather partially resist.
        // Pierce: arrows/thrusts. Can find gaps in mail, partially stopped by plate.
        // Blunt: maces/hammers. Transfers through rigid armor as shock. Mail barely helps.

        // Cut vs materials — slashing attacks
        public static float CutVsCloth { get; private set; } = 0.85f;     // Cloth barely helps
        public static float CutVsLeather { get; private set; } = 0.60f;   // Leather reduces cuts well
        public static float CutVsMail { get; private set; } = 0.15f;      // Mail is excellent vs cut
        public static float CutVsLamellar { get; private set; } = 0.12f;  // Overlapping plates deflect cuts
        public static float CutVsPlate { get; private set; } = 0.05f;     // Plate is near-immune to cuts

        // Pierce vs materials — thrusting/arrows
        public static float PierceVsCloth { get; private set; } = 0.90f;  // Cloth does almost nothing
        public static float PierceVsLeather { get; private set; } = 0.70f; // Leather slows thrust
        public static float PierceVsMail { get; private set; } = 0.55f;   // Mail has gaps, rings can break
        public static float PierceVsLamellar { get; private set; } = 0.35f;// Overlapping plates resist better
        public static float PierceVsPlate { get; private set; } = 0.15f;  // Plate stops most thrusts

        // Blunt vs materials — impact/crushing
        public static float BluntVsCloth { get; private set; } = 0.90f;   // Cloth absorbs some shock (gambeson)
        public static float BluntVsLeather { get; private set; } = 0.85f;  // Leather is slightly better
        public static float BluntVsMail { get; private set; } = 0.80f;    // Mail is flexible, transfers shock
        public static float BluntVsLamellar { get; private set; } = 0.70f; // Rigid plates spread impact somewhat
        public static float BluntVsPlate { get; private set; } = 0.55f;   // Plate distributes impact, still hurts

        // --- Face weak-point detection ---
        public static float FaceExposureExponent { get; private set; } = 2.0f;

        // --- Blunt trauma transfer ---
        // Even weapons that can't penetrate armor transfer kinetic energy as blunt trauma.
        // A sword smashing into mail doesn't cut, but the impact bruises/breaks bones.
        // This is the MINIMUM % of attack power that always gets through as blunt force.
        public static float BluntTraumaPercent { get; private set; } = 0.12f;

        // --- Trauma concusivo por tipo de arma ---
        // Cuando un cut/pierce es frenado por la armadura, la energía residual
        // se transfiere como percusión. Armas pesadas y concentradas (hachas, mazas)
        // transfieren mucho más que las hojas. MULTIPLICAN a BluntTraumaPercent.
        public static float ConcussiveDagger { get; private set; } = 0.5f;
        public static float ConcussiveSword { get; private set; } = 1.0f;
        public static float ConcussivePolearm { get; private set; } = 1.1f;
        public static float ConcussiveOneHandedAxe { get; private set; } = 1.9f;
        public static float ConcussiveTwoHandedAxe { get; private set; } = 3.0f;
        public static float ConcussiveSwingPolearm { get; private set; } = 2.3f;

        public static float ConcussiveMace { get; private set; } = 2.0f;
        public static float ConcussiveTwoHandedMace { get; private set; } = 3.2f;
        public static float ConcussiveDefault { get; private set; } = 1.0f;
        public static float ConcussiveThrowingAxe { get; private set; } = 3.0f;
        public static float ConcussiveThrowingKnife { get; private set; } = 0.5f;
        public static float ConcussiveStone { get; private set; } = 4.0f;
        // Honda: 40-100 g concentrados en un punto a alta velocidad. No penetra,
        // pero la conmoción atraviesa el yelmo. Vegecio la prefería a la flecha
        // precisamente contra tropa con casco.
        public static float ConcussiveSlingStone { get; private set; } = 6.5f;
        // Piso del penMult aplicado SOLO al trauma concusivo. Un proyectil que no
        // penetra igual entrega su energía como impacto. En melee penMult ya es 1f.
        public static float MissileBluntPenFloor { get; private set; } = 0.85f;
        // Extra concusivo por kg de peso por encima de 1kg (momento). 0 lo desactiva.
        public static float ConcussiveWeightCoefficient { get; private set; } = 0.15f;


        // --- Coverage defaults ---
        public static float DefaultLegCoverage { get; private set; } = 0.6f;
        public static float LongLegCoverage { get; private set; } = 0.8f;
        public static float ShortLegCoverage { get; private set; } = 0.2f;
        public static float DefaultArmCoverage { get; private set; } = 0.7f;
        public static float FullArmCoverage { get; private set; } = 0.9f;
        public static float ShortSleeveArmCoverage { get; private set; } = 0.4f;
        public static float SleevelessArmCoverage { get; private set; } = 0.2f;

        // cabeza/cara/cuello (0 = el blunt ignora la armadura, 1 = igual que cut/pierce)
        public static float BluntArmorEffectiveness { get; private set; } = 0.4f;

        // Maza/martillo a la cabeza: cuánto frena un casco rígido el golpe que atraviesa
        // (flexible = ×0.25). Más alto = el casco protege más.
        // 1 mano 0.8: maza t5 ~36 vs yelmo (3 golpes), debajo del hacha de 2 manos (~55).
        // 2 manos 0.55 (maza 2M, martillo de asta): ~55-65, lo más letal vs casco.
        public static float MaceVsHelmet { get; private set; } = 0.8f;
        public static float MaceTwoHandedVsHelmet { get; private set; } = 0.55f;

        // Igual que arriba pero para golpes al CUERPO/extremidades. Más alto = el peto
        // absorbe mejor el impacto. El blunt fuerte se reserva para cabeza/cuello/cara.
        public static float BluntArmorEffectivenessBody { get; private set; } = 1.0f;

        // --- Arrow penetration ---
        public static float BasePenetrationThreshold { get; private set; } = 20f;
        public static float ArrowPenetrationMultiplier { get; private set; } = 1.0f;
        public static float BoltPenetrationMultiplier { get; private set; } = 1.3f;
        public static float JavelinPenetrationMultiplier { get; private set; } = 1.3f;

        // --- Skill scaling (trained warriors hit harder) ---
        public static bool SkillScalingEnabled { get; private set; } = true;
        public static float MinSkillMult { get; private set; } = 0.85f;  // skill 0 (peasant)
        public static float MaxSkillMult { get; private set; } = 1.25f;  // skill >= SkillReference
        public static float SkillReference { get; private set; } = 200f; // skill al que llega al máximo

        // --- Penetración por energía cinética (KE = masa × velocidad²) ---
        public static float PenetrationKEReference { get; private set; } = 7f;  // was 10 (placeholder)
        public static float MinPenetrationMult { get; private set; } = 0.15f;    // piso: deflexión dura
        public static float MaxPenetrationMult { get; private set; } = 2.5f;     // techo: sobrepenetración
        // Proyectiles de filo (hacha lanzada): no sobrepenetran, cortan o rebotan.
        public static float CuttingMissileMaxPenetrationMult { get; private set; } = 1.0f;

        // --- Item quality modifiers (Rusty/Reinforced/Lordly scale armor) ---
        public static bool ModifierSystemEnabled { get; private set; } = true;
        public static float MinModifierMult { get; private set; } = 0.7f;
        public static float MaxModifierMult { get; private set; } = 1.3f;

        // --- Keyword bonus values ---
        public static float QualityBonusValue { get; private set; } = 5f;
        public static float MailLayerBonusValue { get; private set; } = 25f;
        public static float PaddingBonusValue { get; private set; } = 4f;
        public static float FurBonusValue { get; private set; } = 3f;
        public static float DoubleBonusValue { get; private set; } = 8f;
        public static float BadPenaltyValue { get; private set; } = -4f;

        // --- Variation ---
        public static int ArmorVariationRange { get; private set; } = 2;

        // --- Concussive stagger (visual head-hit reactions, no damage) ---
        public static bool StaggerSystemEnabled { get; private set; } = true;
        public static int StaggerDamageThreshold { get; private set; } = 3;    // only stagger if dmg ≤ this
        public static float StaggerShockThreshold { get; private set; } = 5f;  // min BaseMagnitude to trigger
        public static float StaggerCooldown { get; private set; } = 1.5f;      // seconds between staggers
        public static float StaggerAnimSpeed { get; private set; } = 1.3f;     // >1 = faster/lighter flinch

        // --- Weapon bounce on hard armor ---
        public static bool WeaponBounceEnabled { get; private set; } = true;
        public static int CutBounceMaxDamage { get; private set; } = 3;      // cut ≤3 dmg vs plate = deflect
        public static int PierceBounceMaxDamage { get; private set; } = 2;    // thrust ≤2 dmg vs plate = deflect
        public static float AxeBounceMultiplier { get; private set; } = 0.3f; // axes rarely bounce (threshold × 0.3)

        // --- Combat feedback (subtle hit location messages for player) ---
        public static bool CombatFeedbackEnabled { get; private set; } = true;

        // --- Cavalry charge (momentum-based trample damage) ---
        public static bool CavalryChargeEnabled { get; private set; } = true;
        public static float ChargeBaseMult { get; private set; } = 3.5f;
        public static float ChargeBardingMult { get; private set; } = 1.3f;
        public static float ChargeKnockbackMinSpeed { get; private set; } = 1.5f;
        // Cuánto protege la armadura contra la carga (0 = nada, 1 = igual que contra armas).
        // Sin factor por material: el acolchado no amortigua 600kg de caballo.
        public static float ChargeArmorEffectiveness { get; private set; } = 0.8f;

        // --- Firearms (balas de plomo: handgonnes, arcabuces...) ---
        // Energía de la bala = ½ × BallMass × velocidad². Bola de plomo de 15-18 mm ≈ 30 g.
        public static float FirearmBallMass { get; private set; } = 0.03f;
        // Julios para perforar = armadura × dureza × esto. 4.3 → placa gruesa base (83, ~2 mm de
        // acero templado) ≈ 900 J (Williams: 2 mm acero dulce ≈ 750 J con bala de plomo).
        public static float FirearmJoulesPerArmorPoint { get; private set; } = 4.3f;
        // Trauma contundente detrás de la armadura: fuerza × StoppedTrauma × min(ratio, 1).
        public static float FirearmStoppedTrauma { get; private set; } = 0.25f;
        // --- Melee thrust boost (spears/polearm thrusts are undervalued by engine DamageFactor) ---
        public static float MeleeThrustBoost { get; private set; } = 2.3f;
        public static float FaceThrustBoost { get; private set; } = 1.3f;
        public static float ThrustBoostPlateReduction { get; private set; } = 0.25f;
        public static float RangedFaceBoost { get; private set; } = 1.3f;

        // --- Shield bash & punch (realistic unarmed/bash damage through material system) ---
        public static bool ShieldBashEnabled { get; private set; } = true;
        public static float ShieldBashMult { get; private set; } = 35f;
        public static float ShieldBashWeightRef { get; private set; } = 5.0f;  // reference weight (kg); heavier shields hit harder
        public static bool PunchEnabled { get; private set; } = true;
        public static float PunchBaseMult { get; private set; } = 1.3f;        // bare fist multiplier
        public static float PunchGauntletMaxMult { get; private set; } = 6.0f; // max multiplier with plate gauntlets
        public static float PunchGauntletArmorRef { get; private set; } = 40f; // gauntlet armor at which max bonus is reached

        // --- Blunt face knockout (probability-based knockdown on blunt face hits) ---
        public static bool BluntKnockoutEnabled { get; private set; } = true;
        public static int KnockoutMinDamage { get; private set; } = 15;      // minimum inflicted damage to roll
        public static float KnockoutChanceScale { get; private set; } = 1.5f; // multiplier on damage/HP ratio
        public static float KnockoutMaxChance { get; private set; } = 0.5f;  // cap at 50%

        // Multiplicador TOTAL del daño de bash con el perk Basher (reemplaza el +50% vanilla).
        // 1.0 = sin bonus, 1.15 = +15%. Nunca < 1.0: menos castigaría por tener el perk
        // (0 = el bash hace 0 de daño y el motor descarta el golpe).
        public static float BasherPerkMult { get; private set; } = 1.15f;
        public static bool KickEnabled { get; private set; } = true;
        public static float KickBaseMult { get; private set; } = 1.0f;
        public static float KickLeatherMult { get; private set; } = 1.3f;
        public static float KickMailMult { get; private set; } = 1.5f;
        public static float KickPlateMult { get; private set; } = 2.0f;

        public static bool WeaponBashEnabled { get; private set; } = true;
        public static float PommelStrikeMult { get; private set; } = 20f;
        public static float ShaftBashMult { get; private set; } = 5f;



        // --- File path ---
        private static string _configPath;
        private static string ConfigPath
        {
            get
            {
                if (_configPath == null)
                    _configPath = Path.Combine(BasePath.Name, "Modules", "Realistic Combat Mod", "config", "rcm_config.xml");
                return _configPath;
            }
        }

        public static void Load()
        {
            TaleWorlds.Library.Debug.Print($"[RCM] Config path: {ConfigPath}");

            if (!File.Exists(ConfigPath))
            {
                TaleWorlds.Library.Debug.Print("[RCM] No config found, generating defaults...");
                GenerateDefaultConfig();
                return;
            }

            try
            {
                var doc = XDocument.Load(ConfigPath);
                var root = doc.Root;

                ArmorSystemEnabled = ReadBool(root, "ArmorSystemEnabled", true);
                HitboxSystemEnabled = ReadBool(root, "HitboxSystemEnabled", true);
                PenetrationSystemEnabled = ReadBool(root, "PenetrationSystemEnabled", true);
                WeaponDamageSystemEnabled = ReadBool(root, "WeaponDamageSystemEnabled", true);
                DebugMode = ReadBool(root, "DebugMode", false);
                TooltipSystemEnabled = ReadBool(root, "TooltipSystemEnabled", true);
                TooltipShowNumbers = ReadBool(root, "TooltipShowNumbers", TooltipShowNumbers);
                HandleHitEnabled = ReadBool(root, "HandleHitEnabled", true);


                CombatFeedbackEnabled = ReadBool(root, "CombatFeedbackEnabled", true);

                var armorSection = root.Element("ArmorBaseValues");
                if (armorSection != null)
                {
                    ClothBaseArmor = ReadFloat(armorSection, "Cloth", ClothBaseArmor);
                    GambesonBaseArmor = ReadFloat(armorSection, "Gambeson", GambesonBaseArmor);
                    LeatherBaseArmor = ReadFloat(armorSection, "Leather", LeatherBaseArmor);
                    LeatherPaddedBaseArmor = ReadFloat(armorSection, "LeatherPadded", LeatherPaddedBaseArmor);
                    MailBaseArmor = ReadFloat(armorSection, "Mail", MailBaseArmor);
                    MailPaddedBaseArmor = ReadFloat(armorSection, "MailPadded", MailPaddedBaseArmor);
                    ScaleBaseArmor = ReadFloat(armorSection, "Scale", ScaleBaseArmor);
                    LamellarBaseArmor = ReadFloat(armorSection, "Lamellar", LamellarBaseArmor);
                    PlateThinBaseArmor = ReadFloat(armorSection, "PlateThin", PlateThinBaseArmor);
                    PlateMediumBaseArmor = ReadFloat(armorSection, "PlateMedium", PlateMediumBaseArmor);
                    PlateThickBaseArmor = ReadFloat(armorSection, "PlateThick", PlateThickBaseArmor);
                }

                

                var damageSection = root.Element("DamageVsMaterial");
                if (damageSection != null)
                {
                    CutVsCloth = ReadFloat(damageSection, "CutVsCloth", CutVsCloth);
                    CutVsLeather = ReadFloat(damageSection, "CutVsLeather", CutVsLeather);
                    CutVsMail = ReadFloat(damageSection, "CutVsMail", CutVsMail);
                    CutVsLamellar = ReadFloat(damageSection, "CutVsLamellar", CutVsLamellar);
                    CutVsPlate = ReadFloat(damageSection, "CutVsPlate", CutVsPlate);
                    PierceVsCloth = ReadFloat(damageSection, "PierceVsCloth", PierceVsCloth);
                    PierceVsLeather = ReadFloat(damageSection, "PierceVsLeather", PierceVsLeather);
                    PierceVsMail = ReadFloat(damageSection, "PierceVsMail", PierceVsMail);
                    PierceVsLamellar = ReadFloat(damageSection, "PierceVsLamellar", PierceVsLamellar);
                    PierceVsPlate = ReadFloat(damageSection, "PierceVsPlate", PierceVsPlate);
                    BluntVsCloth = ReadFloat(damageSection, "BluntVsCloth", BluntVsCloth);
                    BluntVsLeather = ReadFloat(damageSection, "BluntVsLeather", BluntVsLeather);
                    BluntVsMail = ReadFloat(damageSection, "BluntVsMail", BluntVsMail);
                    BluntVsLamellar = ReadFloat(damageSection, "BluntVsLamellar", BluntVsLamellar);
                    BluntVsPlate = ReadFloat(damageSection, "BluntVsPlate", BluntVsPlate);
                }

                BluntTraumaPercent = ReadFloat(root, "BluntTraumaPercent", BluntTraumaPercent);

                BluntArmorEffectiveness = ReadFloat(root, "BluntArmorEffectiveness", BluntArmorEffectiveness);
                MaceVsHelmet = ReadFloat(root, "MaceVsHelmet", MaceVsHelmet);
                MaceTwoHandedVsHelmet = ReadFloat(root, "MaceTwoHandedVsHelmet", MaceTwoHandedVsHelmet);

                // Configs viejos lo generaban por error dentro de <DamageVsMaterial>:
                // se busca en la raíz y, si no está, ahí dentro.
                float bluntBodyLegacy = damageSection != null
                    ? ReadFloat(damageSection, "BluntArmorEffectivenessBody", BluntArmorEffectivenessBody)
                    : BluntArmorEffectivenessBody;
                BluntArmorEffectivenessBody = ReadFloat(root, "BluntArmorEffectivenessBody", bluntBodyLegacy);

                var concSection = root.Element("ConcussiveFactors");
                if (concSection != null)
                {
                    ConcussiveDagger = ReadFloat(concSection, "Dagger", ConcussiveDagger);
                    ConcussiveSword = ReadFloat(concSection, "Sword", ConcussiveSword);
                    ConcussivePolearm = ReadFloat(concSection, "Polearm", ConcussivePolearm);
                    ConcussiveOneHandedAxe = ReadFloat(concSection, "OneHandedAxe", ConcussiveOneHandedAxe);
                    ConcussiveTwoHandedAxe = ReadFloat(concSection, "TwoHandedAxe", ConcussiveTwoHandedAxe);
                    ConcussiveSwingPolearm = ReadFloat(concSection, "SwingPolearm", ConcussiveSwingPolearm);
                    ConcussiveMace = ReadFloat(concSection, "Mace", ConcussiveMace);
                    ConcussiveTwoHandedMace = ReadFloat(concSection, "TwoHandedMace", ConcussiveTwoHandedMace);
                    ConcussiveDefault = ReadFloat(concSection, "Default", ConcussiveDefault);
                    ConcussiveThrowingAxe = ReadFloat(concSection, "ThrowingAxe", ConcussiveThrowingAxe);
                    ConcussiveThrowingKnife = ReadFloat(concSection, "ThrowingKnife", ConcussiveThrowingKnife);
                    ConcussiveStone = ReadFloat(concSection, "Stone", ConcussiveStone);
                    ConcussiveSlingStone = ReadFloat(concSection, "SlingStone", ConcussiveSlingStone);
                    MissileBluntPenFloor = ReadFloat(concSection, "MissileBluntPenFloor", MissileBluntPenFloor);
                    ConcussiveWeightCoefficient = ReadFloat(concSection, "WeightCoefficient", ConcussiveWeightCoefficient);
                }

                SkillScalingEnabled = ReadBool(root, "SkillScalingEnabled", true);
                var skillSection = root.Element("SkillScaling");
                if (skillSection != null)
                {
                    MinSkillMult = ReadFloat(skillSection, "MinMult", MinSkillMult);
                    MaxSkillMult = ReadFloat(skillSection, "MaxMult", MaxSkillMult);
                    SkillReference = ReadFloat(skillSection, "Reference", SkillReference);
                }



                var coverageSection = root.Element("CoverageDefaults");
                if (coverageSection != null)
                {
                    DefaultLegCoverage = ReadFloat(coverageSection, "DefaultLeg", DefaultLegCoverage);
                    LongLegCoverage = ReadFloat(coverageSection, "LongLeg", LongLegCoverage);
                    ShortLegCoverage = ReadFloat(coverageSection, "ShortLeg", ShortLegCoverage);
                    DefaultArmCoverage = ReadFloat(coverageSection, "DefaultArm", DefaultArmCoverage);
                    FullArmCoverage = ReadFloat(coverageSection, "FullArm", FullArmCoverage);
                    ShortSleeveArmCoverage = ReadFloat(coverageSection, "ShortSleeveArm", ShortSleeveArmCoverage);
                    SleevelessArmCoverage = ReadFloat(coverageSection, "SleevelessArm", SleevelessArmCoverage);
                }

                var penSection = root.Element("Penetration");
                if (penSection != null)
                {
                    BasePenetrationThreshold = ReadFloat(penSection, "BaseThreshold", BasePenetrationThreshold);
                    ArrowPenetrationMultiplier = ReadFloat(penSection, "ArrowMultiplier", ArrowPenetrationMultiplier);
                    BoltPenetrationMultiplier = ReadFloat(penSection, "BoltMultiplier", BoltPenetrationMultiplier);
                    JavelinPenetrationMultiplier = ReadFloat(penSection, "JavelinMultiplier", JavelinPenetrationMultiplier);
                    PenetrationKEReference = ReadFloat(penSection, "KEReference", PenetrationKEReference);
                    MinPenetrationMult = ReadFloat(penSection, "MinMult", MinPenetrationMult);
                    MaxPenetrationMult = ReadFloat(penSection, "MaxMult", MaxPenetrationMult);
                    CuttingMissileMaxPenetrationMult = ReadFloat(penSection, "CuttingMaxMult", CuttingMissileMaxPenetrationMult);
                }

                ModifierSystemEnabled = ReadBool(root, "ModifierSystemEnabled", true);
                var modSection = root.Element("ItemModifiers");
                if (modSection != null)
                {
                    MinModifierMult = ReadFloat(modSection, "MinMult", MinModifierMult);
                    MaxModifierMult = ReadFloat(modSection, "MaxMult", MaxModifierMult);
                }

                var bonusSection = root.Element("KeywordBonuses");
                if (bonusSection != null)
                {
                    QualityBonusValue = ReadFloat(bonusSection, "Quality", QualityBonusValue);
                    MailLayerBonusValue = ReadFloat(bonusSection, "MailLayer", MailLayerBonusValue);
                    PaddingBonusValue = ReadFloat(bonusSection, "Padding", PaddingBonusValue);
                    FurBonusValue = ReadFloat(bonusSection, "Fur", FurBonusValue);
                    DoubleBonusValue = ReadFloat(bonusSection, "Double", DoubleBonusValue);
                    BadPenaltyValue = ReadFloat(bonusSection, "BadPenalty", BadPenaltyValue);
                }

                FaceExposureExponent = ReadFloat(root, "FaceExposureExponent", FaceExposureExponent);

                ArmorVariationRange = ReadInt(root, "ArmorVariationRange", ArmorVariationRange);
                TaleWorlds.Library.Debug.Print("[RCM] Config loaded successfully.");

                var staggerSection = root.Element("ConcussiveStagger");
                if (staggerSection != null)
                {
                    StaggerSystemEnabled = ReadBool(staggerSection, "Enabled", StaggerSystemEnabled);
                    StaggerDamageThreshold = ReadInt(staggerSection, "DamageThreshold", StaggerDamageThreshold);
                    StaggerShockThreshold = ReadFloat(staggerSection, "ShockThreshold", StaggerShockThreshold);
                    StaggerCooldown = ReadFloat(staggerSection, "Cooldown", StaggerCooldown);
                    StaggerAnimSpeed = ReadFloat(staggerSection, "AnimSpeed", StaggerAnimSpeed);
                }

                var bounceSection = root.Element("WeaponBounce");
                if (bounceSection != null)
                {
                    WeaponBounceEnabled = ReadBool(bounceSection, "Enabled", WeaponBounceEnabled);
                    CutBounceMaxDamage = ReadInt(bounceSection, "CutMaxDamage", CutBounceMaxDamage);
                    PierceBounceMaxDamage = ReadInt(bounceSection, "PierceMaxDamage", PierceBounceMaxDamage);
                    AxeBounceMultiplier = ReadFloat(bounceSection, "AxeMultiplier", AxeBounceMultiplier);
                }


                MeleeThrustBoost = ReadFloat(root, "MeleeThrustBoost", MeleeThrustBoost);
                FaceThrustBoost = ReadFloat(root, "FaceThrustBoost", FaceThrustBoost);
                RangedFaceBoost = ReadFloat(root, "RangedFaceBoost", RangedFaceBoost);
                ThrustBoostPlateReduction = ReadFloat(root, "ThrustBoostPlateReduction", ThrustBoostPlateReduction);
                RealisticShieldHitbox = ReadBool(root, "RealisticShieldHitbox", RealisticShieldHitbox);
                ShieldWallVanillaHitbox = ReadBool(root, "ShieldWallVanillaHitbox", ShieldWallVanillaHitbox);

                var chargeSection = root.Element("CavalryCharge");
                if (chargeSection != null)
                {
                    CavalryChargeEnabled = ReadBool(chargeSection, "Enabled", CavalryChargeEnabled);
                    ChargeBaseMult = ReadFloat(chargeSection, "BaseMult", ChargeBaseMult);
                    ChargeBardingMult = ReadFloat(chargeSection, "BardingMult", ChargeBardingMult);
                    ChargeKnockbackMinSpeed = ReadFloat(chargeSection, "KnockbackMinSpeed", ChargeKnockbackMinSpeed);
                    ChargeArmorEffectiveness = ReadFloat(chargeSection, "ArmorEffectiveness", ChargeArmorEffectiveness);
                }

                var firearmSection = root.Element("Firearms");
                if (firearmSection != null)
                {
                    FirearmBallMass = ReadFloat(firearmSection, "BallMass", FirearmBallMass);
                    FirearmJoulesPerArmorPoint = ReadFloat(firearmSection, "JoulesPerArmorPoint", FirearmJoulesPerArmorPoint);
                    FirearmStoppedTrauma = ReadFloat(firearmSection, "StoppedTrauma", FirearmStoppedTrauma);
                }

                var bashSection = root.Element("ShieldBashAndPunch");
                if (bashSection != null)
                {
                    ShieldBashEnabled = ReadBool(bashSection, "ShieldBashEnabled", ShieldBashEnabled);
                    ShieldBashMult = ReadFloat(bashSection, "ShieldBashMult", ShieldBashMult);
                    ShieldBashWeightRef = ReadFloat(bashSection, "ShieldBashWeightRef", ShieldBashWeightRef);
                    PunchEnabled = ReadBool(bashSection, "PunchEnabled", PunchEnabled);
                    PunchBaseMult = ReadFloat(bashSection, "PunchBaseMult", PunchBaseMult);
                    PunchGauntletMaxMult = ReadFloat(bashSection, "PunchGauntletMaxMult", PunchGauntletMaxMult);
                    PunchGauntletArmorRef = ReadFloat(bashSection, "PunchGauntletArmorRef", PunchGauntletArmorRef);
                    BasherPerkMult = Math.Max(1f, ReadFloat(bashSection, "BasherPerkMult", BasherPerkMult));
                    KickEnabled = ReadBool(bashSection, "KickEnabled", KickEnabled);
                    KickBaseMult = ReadFloat(bashSection, "KickBaseMult", KickBaseMult);
                    KickLeatherMult = ReadFloat(bashSection, "KickLeatherMult", KickLeatherMult);
                    KickMailMult = ReadFloat(bashSection, "KickMailMult", KickMailMult);
                    KickPlateMult = ReadFloat(bashSection, "KickPlateMult", KickPlateMult);
                    WeaponBashEnabled = ReadBool(bashSection, "WeaponBashEnabled", WeaponBashEnabled);
                    PommelStrikeMult = ReadFloat(bashSection, "PommelStrikeMult", PommelStrikeMult);
                    ShaftBashMult = ReadFloat(bashSection, "ShaftBashMult", ShaftBashMult);
                    BluntKnockoutEnabled = ReadBool(bashSection, "BluntKnockoutEnabled", BluntKnockoutEnabled);
                    KnockoutMinDamage = ReadInt(bashSection, "KnockoutMinDamage", KnockoutMinDamage);
                    KnockoutChanceScale = ReadFloat(bashSection, "KnockoutChanceScale", KnockoutChanceScale);
                    KnockoutMaxChance = ReadFloat(bashSection, "KnockoutMaxChance", KnockoutMaxChance);
                }


            }
            catch (Exception ex)
            {
                TaleWorlds.Library.Debug.Print($"[RCM ERROR] Config load error: {ex.Message}");
                // Se muestra en pantalla desde SubModule (aquí la UI todavía no existe).
                LoadError = ex.Message;
            }
        }

        /// <summary>Error al leer rcm_config.xml (null = sin error). Lo muestra SubModule al llegar al menú.</summary>
        internal static string LoadError { get; private set; }

        private static void GenerateDefaultConfig()
        {
            var doc = new XDocument(
                new XElement("RCMConfig",
                    new XComment("=== MODULE TOGGLES ==="),
                    new XElement("ArmorSystemEnabled", true),
                    new XElement("HitboxSystemEnabled", true),
                    new XElement("PenetrationSystemEnabled", true),
                    new XElement("WeaponDamageSystemEnabled", true),
                    new XElement("DebugMode", false),
                    new XComment("Show RCM armor classification in inventory tooltips (material, layers, protection rating)."),
new XElement("TooltipSystemEnabled", true),
                    new XComment("true = compact tooltip with numbers ('Protection: 62', 'Stops: Cut 99% · Pierce 94% · Blunt 81%'). false = text ratings only ('Protection: Good', 'vs Cut: Strong'). default: true"),
                    new XElement("TooltipShowNumbers", TooltipShowNumbers),
                    new XComment("Handle/pommel hits (swinging with shaft or grip instead of the blade) deal reduced blunt damage. Set false to disable. default: true"),
                    new XElement("HandleHitEnabled", HandleHitEnabled),
                    new XElement("SkillScalingEnabled", true),

                    new XComment("=== ARMOR BASE VALUES (inherent material protection, 0-100 scale) ==="),
                   new XElement("ArmorBaseValues",
    new XElement("Cloth", ClothBaseArmor), new XComment("default: 8"),
    new XElement("Gambeson", GambesonBaseArmor), new XComment("default: 22"),
    new XElement("Leather", LeatherBaseArmor), new XComment("default: 15"),
    new XElement("LeatherPadded", LeatherPaddedBaseArmor), new XComment("default: 25"),
    new XElement("Mail", MailBaseArmor), new XComment("default: 25"),
    new XElement("MailPadded", MailPaddedBaseArmor), new XComment("default: 38"),
    new XElement("Scale", ScaleBaseArmor), new XComment("default: 38"),
    new XElement("Lamellar", LamellarBaseArmor), new XComment("default: 40"),
    new XElement("PlateThin", PlateThinBaseArmor), new XComment("default: 38"),
    new XElement("PlateMedium", PlateMediumBaseArmor), new XComment("default: 53"),
    new XElement("PlateThick", PlateThickBaseArmor), new XComment("default: 83")
),

                   new XComment("Show subtle hit location messages during combat (Face, Neck, Armpit). Only for player hits."),
                    new XElement("CombatFeedbackEnabled", CombatFeedbackEnabled),

                    new XComment("=== DAMAGE VS MATERIAL (% of damage that passes through, 0.0-1.0) ==="),
                    new XComment("Lower = better protection. Based on historical effectiveness."),
                    new XElement("DamageVsMaterial",
                        new XComment("Cut: swords/axes. Mail near-immune, plate immune."),
                        new XElement("CutVsCloth", CutVsCloth),
                        new XElement("CutVsLeather", CutVsLeather),
                        new XElement("CutVsMail", CutVsMail),
                        new XElement("CutVsLamellar", CutVsLamellar),
                        new XElement("CutVsPlate", CutVsPlate),
                        new XComment("Pierce: thrusts/arrows. Can find gaps in mail."),
                        new XElement("PierceVsCloth", PierceVsCloth),
                        new XElement("PierceVsLeather", PierceVsLeather),
                        new XElement("PierceVsMail", PierceVsMail),
                        new XElement("PierceVsLamellar", PierceVsLamellar),
                        new XElement("PierceVsPlate", PierceVsPlate),
                        new XComment("Blunt: maces/hammers. Transfers shock through rigid armor."),
                        new XElement("BluntVsCloth", BluntVsCloth),
                        new XElement("BluntVsLeather", BluntVsLeather),
                        new XElement("BluntVsMail", BluntVsMail),
                        new XElement("BluntVsLamellar", BluntVsLamellar),
                        new XElement("BluntVsPlate", BluntVsPlate)
                    ),

                    new XComment("How effective armor is against blunt (0 = blunt ignores armor, 1 = same as cut/pierce). Lower = heavy weapons concuss through plate."),
                    new XElement("BluntArmorEffectiveness", BluntArmorEffectiveness),
                    new XComment("Mace/hammer to the head: how well a rigid helmet stops the blow (flexible helmets x0.25). Higher = maces weaker vs helmets."),
                    new XElement("MaceVsHelmet", MaceVsHelmet),
                    new XComment("Same for two-handed blunt weapons (two-handed maces, pole hammers)."),
                    new XElement("MaceTwoHandedVsHelmet", MaceTwoHandedVsHelmet),
                    new XComment("Same as above but for body/limb hits. Higher = torso armor absorbs impact; heavy concussion is reserved for head/neck."),
                    new XElement("BluntArmorEffectivenessBody", BluntArmorEffectivenessBody),

                    new XComment("=== BLUNT TRAUMA: min % of attack that always passes as impact ==="),
                    new XElement("BluntTraumaPercent", BluntTraumaPercent),

                    new XComment("=== CONCUSSIVE TRAUMA BY WEAPON (multiplies BluntTraumaPercent for cut/pierce stopped by armor) ==="),
                    new XElement("ConcussiveFactors",
                        new XElement("Dagger", ConcussiveDagger),
                        new XElement("Sword", ConcussiveSword),
                        new XElement("Polearm", ConcussivePolearm),
                        new XElement("OneHandedAxe", ConcussiveOneHandedAxe),
                        new XElement("TwoHandedAxe", ConcussiveTwoHandedAxe),
                        new XElement("SwingPolearm", ConcussiveSwingPolearm),
                        new XElement("Mace", ConcussiveMace),
                        new XElement("TwoHandedMace", ConcussiveTwoHandedMace),
                        new XElement("Default", ConcussiveDefault),
                        new XElement("ThrowingAxe", ConcussiveThrowingAxe),
                        new XElement("ThrowingKnife", ConcussiveThrowingKnife),
                        new XElement("Stone", ConcussiveStone),
                        new XElement("SlingStone", ConcussiveSlingStone),
                        new XElement("MissileBluntPenFloor", MissileBluntPenFloor),
                        new XElement("WeightCoefficient", ConcussiveWeightCoefficient)
                    ),


                    new XComment("=== COVERAGE MULTIPLIERS ==="),
                    new XElement("CoverageDefaults",
                        new XElement("DefaultLeg", DefaultLegCoverage),
                        new XElement("LongLeg", LongLegCoverage),
                        new XElement("ShortLeg", ShortLegCoverage),
                        new XElement("DefaultArm", DefaultArmCoverage),
                        new XElement("FullArm", FullArmCoverage),
                        new XElement("ShortSleeveArm", ShortSleeveArmCoverage),
                        new XElement("SleevelessArm", SleevelessArmCoverage)
                    ),

                    new XComment("=== ARROW PENETRATION ==="),
                    new XElement("Penetration",
                        new XElement("BaseThreshold", BasePenetrationThreshold),
                        new XElement("ArrowMultiplier", ArrowPenetrationMultiplier),
                        new XElement("BoltMultiplier", BoltPenetrationMultiplier),
                        new XElement("JavelinMultiplier", JavelinPenetrationMultiplier),
                        new XElement("KEReference", PenetrationKEReference),
                        new XElement("MinMult", MinPenetrationMult),
                        new XElement("MaxMult", MaxPenetrationMult),
                        new XElement("CuttingMaxMult", CuttingMissileMaxPenetrationMult)

                    ),

                    new XComment("=== ITEM QUALITY MODIFIERS (Rusty/Reinforced/Lordly scale armor) ==="),
                    new XElement("ItemModifiers",
                        new XElement("MinMult", MinModifierMult),
                        new XElement("MaxMult", MaxModifierMult)
                    ),

                    new XComment("=== SKILL SCALING (trained warriors hit harder; multiplies attack power) ==="),
                    new XElement("SkillScaling",
                        new XElement("MinMult", MinSkillMult),
                        new XElement("MaxMult", MaxSkillMult),
                        new XElement("Reference", SkillReference)
                    ),

                    new XComment("=== KEYWORD BONUS VALUES (additive, added to base armor) ==="),
                    new XElement("KeywordBonuses",
                        new XElement("Quality", QualityBonusValue),
                        new XElement("MailLayer", MailLayerBonusValue),
                        new XElement("Padding", PaddingBonusValue),
                        new XElement("Fur", FurBonusValue),
                        new XElement("Double", DoubleBonusValue),
                        new XElement("BadPenalty", BadPenaltyValue)
                    ),

                    new XComment("Open-helmet face exposure curve. Higher = closed helmets stay safer, only very open helmets expose face."),
                    new XElement("FaceExposureExponent", FaceExposureExponent),

                    new XElement("ArmorVariationRange", ArmorVariationRange),

                    new XComment("=== CONCUSSIVE STAGGER (visual flinch on armored head hits, no damage) ==="),
                    new XComment("When a head/neck hit deals 0-threshold damage but had enough force, the agent flinches."),
                    new XElement("ConcussiveStagger",
                        new XElement("Enabled", StaggerSystemEnabled),
                        new XComment("Only trigger stagger when inflicted damage is at or below this value."),
                        new XElement("DamageThreshold", StaggerDamageThreshold),
                        new XComment("Minimum BaseMagnitude (engine impact force) to trigger. Higher = only hard hits stagger."),
                        new XElement("ShockThreshold", StaggerShockThreshold),
                        new XComment("Seconds before same agent can be staggered again. Prevents stagger-lock."),
                        new XElement("Cooldown", StaggerCooldown),
                        new XComment("Animation speed multiplier. Higher = faster/lighter flinch. 1.0 = full dramatic stagger."),
                        new XElement("AnimSpeed", StaggerAnimSpeed)
                    ),

                    new XComment("=== WEAPON BOUNCE ON ARMOR (cut/thrust deflection off rigid metal) ==="),
                    new XComment("When cut/pierce damage is at or below threshold vs plate/scale/lamellar, weapon bounces."),
                    new XComment("Blunt weapons (maces, hammers) and picks NEVER bounce."),
                    new XElement("WeaponBounce",
                        new XElement("Enabled", WeaponBounceEnabled),
                        new XComment("Max damage for cut to still bounce. Higher = more bounces. default: 3"),
                        new XElement("CutMaxDamage", CutBounceMaxDamage),
                        new XComment("Max damage for pierce to still bounce. Lower than cut because thrusts are harder to deflect. default: 2"),
                        new XElement("PierceMaxDamage", PierceBounceMaxDamage),
                        new XComment("Threshold multiplier for axes. 0.3 = axes only bounce at near-zero damage. default: 0.3"),
                        new XElement("AxeMultiplier", AxeBounceMultiplier)
                    ),

                    new XComment("=== MELEE THRUST BOOST ==="),
                    new XComment("Multiplier for melee thrust weaponFactor. Spears have low ThrustDamageFactor in engine data, making thrusts weak. 1.0 = no change, 1.5 = 50% stronger thrusts. Does NOT affect missiles (arrows/bolts/javelins)."),
                    new XElement("MeleeThrustBoost", MeleeThrustBoost),
                    new XComment("Thrust boost for face shots against helmets with face protection. Lower = nasal/visor protects more. 1.0 = no boost. default: 1.3"),
                    new XElement("FaceThrustBoost", FaceThrustBoost),
                    new XComment("How much of the thrust boost applies vs Plate armor (0.0 = no boost vs plate, 1.0 = full boost). Scale/Lamellar keep full boost (they have gaps). default: 0.25"),
new XElement("ThrustBoostPlateReduction", ThrustBoostPlateReduction),
                    new XElement("RangedFaceBoost", RangedFaceBoost),

                    new XComment("=== REALISTIC SHIELD HITBOX (missile collision) ==="),
                    new XComment("Vanilla shields have an invisible collision body larger than the visual shield that catches arrows. true = shrink it to the shield model so volleys can go around a shield or through gaps in a shieldwall. The vanilla shield perk still adds its small bonus on top."),
                    new XElement("RealisticShieldHitbox", RealisticShieldHitbox),
                    new XComment("true = a formation in Shield Wall keeps the vanilla (larger) shield missile hitbox, since overlapping shields cover the gaps. Units outside a shield wall keep the realistic hitbox."),
                    new XElement("ShieldWallVanillaHitbox", ShieldWallVanillaHitbox),

new XComment("=== CAVALRY CHARGE (momentum trample damage; feeds into material system as Blunt) ==="),
                    new XComment("Vanilla charge damage is 1-15. This multiplies the engine magnitude so charges are historically devastating."),
                    new XElement("CavalryCharge",
                        new XElement("Enabled", CavalryChargeEnabled),
                        new XComment("Base magnitude multiplier for all cavalry charges. Higher = deadlier. default: 3.5"),
                        new XElement("BaseMult", ChargeBaseMult),
                        new XComment("Extra multiplier when horse has barding (armored = heavier = more momentum). default: 1.3"),
                        new XElement("BardingMult", ChargeBardingMult),
                        new XComment("Minimum ChargeVelocity to trigger knockback. Vanilla requires 0.7 alignment instead. Lower = easier knockback. default: 1.5"),
                        new XElement("KnockbackMinSpeed", ChargeKnockbackMinSpeed),
                        new XComment("How much armor protects against a horse charge (0 = none, 1 = same as against weapons). No per-material factor: padding does not cushion a 600kg horse. default: 0.8"),
                        new XElement("ArmorEffectiveness", ChargeArmorEffectiveness)
                    ),

                    new XComment("=== FIREARMS (lead shot: handgonnes, arquebuses; e.g. Dell'Arte Della Guerra) ==="),
                    new XComment("Bullet energy (0.5 x mass x speed^2, joules) vs the energy the armor needs to be pierced (Williams: ~750 J for 2 mm mild steel)."),
                    new XElement("Firearms",
                        new XComment("Lead ball mass in kg. 15-18 mm ball = ~0.03. default: 0.03"),
                        new XElement("BallMass", FirearmBallMass),
                        new XComment("Joules to pierce = armor x material hardness x this. Base heavy plate (~2 mm hardened steel) = ~900 J. Lower = bullets pierce more. default: 4.3"),
                        new XElement("JoulesPerArmorPoint", FirearmJoulesPerArmorPoint),
                        new XComment("Behind-armor blunt trauma: force x this x min(ratio, 1). default: 0.25"),
                        new XElement("StoppedTrauma", FirearmStoppedTrauma)
                    ),

                      new XComment("=== SHIELD BASH & PUNCH (realistic bash/fist damage through material system) ==="),
                    new XComment("Shield bashes and punches are processed as Blunt through the material pipeline instead of vanilla."),
                    new XElement("ShieldBashAndPunch",
                        new XElement("ShieldBashEnabled", ShieldBashEnabled),
                        new XComment("Magnitude multiplier for shield bashes. Higher = deadlier. default: 35"),
                        new XElement("ShieldBashMult", ShieldBashMult),
                        new XComment("Reference shield weight in kg. Shields heavier than this hit harder, lighter hit softer. default: 5.0"),
                        new XElement("ShieldBashWeightRef", ShieldBashWeightRef),
                        new XElement("PunchEnabled", PunchEnabled),
                        new XComment("Bare fist magnitude multiplier. default: 1.3"),
                        new XElement("PunchBaseMult", PunchBaseMult),
                        new XComment("Max magnitude multiplier with best gauntlets. Scales linearly from BaseMult to this. default: 6.0"),
                        new XElement("PunchGauntletMaxMult", PunchGauntletMaxMult),
                        new XComment("Gauntlet armor value at which you get the full GauntletMaxMult bonus. default: 40"),
                        new XElement("PunchGauntletArmorRef", PunchGauntletArmorRef),
                        new XComment("Shield bash damage multiplier with the Basher perk (replaces vanilla +50%, which is OP with RCM). 1.0 = no bonus, 1.15 = +15%. Values below 1.0 are treated as 1.0. default: 1.15"),
                        new XElement("BasherPerkMult", BasherPerkMult),
                        new XElement("KickEnabled", KickEnabled),
                        new XComment("Kick damage multiplier with bare feet / cloth boots. default: 1.0"),
                        new XElement("KickBaseMult", KickBaseMult),
                        new XComment("Kick damage multiplier with leather boots. default: 1.3"),
                        new XElement("KickLeatherMult", KickLeatherMult),
                        new XComment("Kick damage multiplier with mail sabatons. default: 1.5"),
                        new XElement("KickMailMult", KickMailMult),
                        new XComment("Kick damage multiplier with plate sabatons. Steel toe to the gut. default: 2.0"),
                        new XElement("KickPlateMult", KickPlateMult),
                        new XElement("WeaponBashEnabled", WeaponBashEnabled),
                        new XComment("Pommel/butt strike multiplier for swords, axes, maces. Pommel = concentrated steel knob. default: 20"),
                        new XElement("PommelStrikeMult", PommelStrikeMult),
                        new XComment("Shaft bash multiplier for polearms/spears. Just a shove with a stick. default: 5"),
                        new XElement("ShaftBashMult", ShaftBashMult),
                        new XElement("BluntKnockoutEnabled", BluntKnockoutEnabled),
                        new XComment("Minimum inflicted damage for knockout roll. Below this = no chance. default: 15"),
                        new XElement("KnockoutMinDamage", KnockoutMinDamage),
                        new XComment("Knockout probability = (damage / victimMaxHP) × this value. Higher = more knockouts. default: 1.5"),
                        new XElement("KnockoutChanceScale", KnockoutChanceScale),
                        new XComment("Maximum knockout probability cap (0.0-1.0). default: 0.5 (50%)"),
                        new XElement("KnockoutMaxChance", KnockoutMaxChance)
                    )

                )
            );

            try
            {
                var dir = Path.GetDirectoryName(ConfigPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                doc.Save(ConfigPath);
                TaleWorlds.Library.Debug.Print("[RCM] Default config generated.");
            }
            catch (Exception ex)
            {
                TaleWorlds.Library.Debug.Print($"[RCM ERROR] Could not save config: {ex.Message}");
            }
        }

        private static float ReadFloat(XElement parent, string name, float fallback)
        {
            var el = parent.Element(name);
            return el != null && float.TryParse(el.Value, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float val) ? val : fallback;
        }

        private static bool ReadBool(XElement parent, string name, bool fallback)
        {
            var el = parent.Element(name);
            return el != null && bool.TryParse(el.Value, out bool val) ? val : fallback;
        }

        private static int ReadInt(XElement parent, string name, int fallback)
        {
            var el = parent.Element(name);
            return el != null && int.TryParse(el.Value, out int val) ? val : fallback;
        }
    }
}