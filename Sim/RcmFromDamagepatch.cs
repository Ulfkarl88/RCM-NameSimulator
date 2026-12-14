// =====================================================================
// GENERADO por Tools/sync_from_mod.py — NO EDITAR A MANO.
// Copia literal de funciones de RealisticCombatMod/Patches/Damagepatch.cs
// (clase DamageCalculationPatch). Para actualizar: python Tools/sync_from_mod.py
// =====================================================================
using System;
using TaleWorlds.MountAndBlade;

namespace RCM
{
    internal static class RcmFromDamagepatch
    {
        internal enum LimbSegment { Unknown, Upper, Forearm, Hand, Calf, Foot }

        internal static float GetCutPen(RealArmorMaterial m)
        {
            switch (m)
            {
                case RealArmorMaterial.Cloth: return RCMConfig.CutVsCloth;
                case RealArmorMaterial.Gambeson: return RCMConfig.CutVsLeather * 0.8f;  // 0.45
                case RealArmorMaterial.LeatherLight: return RCMConfig.CutVsLeather;
                case RealArmorMaterial.LeatherHeavy: return RCMConfig.CutVsLeather * 0.8f;
                case RealArmorMaterial.Mail: return RCMConfig.CutVsMail;
                case RealArmorMaterial.MailPadded: return RCMConfig.CutVsMail * 0.85f;
                case RealArmorMaterial.Scale: return RCMConfig.CutVsLamellar * 1.1f;
                case RealArmorMaterial.Lamellar: return RCMConfig.CutVsLamellar;
                case RealArmorMaterial.PlateThin: return RCMConfig.CutVsPlate * 1.4f;
                case RealArmorMaterial.PlateMedium: return RCMConfig.CutVsPlate;
                case RealArmorMaterial.PlateThick: return RCMConfig.CutVsPlate * 0.6f;
                default: return 1f;
            }
        }

        internal static float GetPiercePen(RealArmorMaterial m)
        {
            switch (m)
            {
                case RealArmorMaterial.Cloth: return RCMConfig.PierceVsCloth;
                case RealArmorMaterial.Gambeson: return RCMConfig.PierceVsLeather * 0.85f; // ~0.60
                case RealArmorMaterial.LeatherLight: return RCMConfig.PierceVsLeather;
                case RealArmorMaterial.LeatherHeavy: return RCMConfig.PierceVsLeather * 0.85f;
                case RealArmorMaterial.Mail: return RCMConfig.PierceVsMail;
                case RealArmorMaterial.MailPadded: return RCMConfig.PierceVsMail * 0.85f;
                case RealArmorMaterial.Scale: return RCMConfig.PierceVsLamellar * 1.1f;
                case RealArmorMaterial.Lamellar: return RCMConfig.PierceVsLamellar;
                case RealArmorMaterial.PlateThin: return RCMConfig.PierceVsPlate * 1.4f;
                case RealArmorMaterial.PlateMedium: return RCMConfig.PierceVsPlate;
                case RealArmorMaterial.PlateThick: return RCMConfig.PierceVsPlate * 0.6f;
                default: return 1f;
            }
        }

        internal static float GetBluntPen(RealArmorMaterial m)
        {
            switch (m)
            {
                case RealArmorMaterial.Cloth: return RCMConfig.BluntVsCloth;
                case RealArmorMaterial.Gambeson: return RCMConfig.BluntVsLeather * 0.65f;  // ~0.55
                case RealArmorMaterial.LeatherLight: return RCMConfig.BluntVsLeather;
                case RealArmorMaterial.LeatherHeavy: return RCMConfig.BluntVsLeather * 0.9f;
                case RealArmorMaterial.Mail: return RCMConfig.BluntVsMail;
                case RealArmorMaterial.MailPadded: return RCMConfig.BluntVsMail * 0.85f;
                case RealArmorMaterial.Scale: return RCMConfig.BluntVsLamellar * 1.05f;
                case RealArmorMaterial.Lamellar: return RCMConfig.BluntVsLamellar;
                case RealArmorMaterial.PlateThin: return RCMConfig.BluntVsPlate * 1.15f;
                case RealArmorMaterial.PlateMedium: return RCMConfig.BluntVsPlate;
                case RealArmorMaterial.PlateThick: return RCMConfig.BluntVsPlate * 0.85f;
                default: return 1f;
            }
        }

        internal static float GetMaterialHardness(RealArmorMaterial m)
        {
            switch (m)
            {
                case RealArmorMaterial.Cloth: return 0.3f;
                case RealArmorMaterial.Gambeson: return 0.6f;
                case RealArmorMaterial.LeatherLight: return 0.5f;
                case RealArmorMaterial.LeatherHeavy: return 0.7f;
                case RealArmorMaterial.Mail: return 1.0f;
                case RealArmorMaterial.MailPadded: return 1.2f;
                case RealArmorMaterial.Scale: return 1.3f;
                case RealArmorMaterial.Lamellar: return 1.4f;
                case RealArmorMaterial.PlateThin: return 1.6f;
                case RealArmorMaterial.PlateMedium: return 2.0f;
                case RealArmorMaterial.PlateThick: return 2.5f;
                default: return 1.0f;
            }
        }

        internal static bool IsRigidMaterial(RealArmorMaterial m)
            => m == RealArmorMaterial.PlateThin || m == RealArmorMaterial.PlateMedium
            || m == RealArmorMaterial.PlateThick || m == RealArmorMaterial.Scale
            || m == RealArmorMaterial.Lamellar;

        internal static void CombineLayers(
            RealArmorMaterial matA, float armorA, RealArmorMaterial matB, float armorB,
            out float armor, out RealArmorMaterial material)
        {
            bool hasA = armorA > 0f && matA != RealArmorMaterial.None;
            bool hasB = armorB > 0f && matB != RealArmorMaterial.None;

            if (!hasA && !hasB) { armor = 0f; material = matA != RealArmorMaterial.None ? matA : matB; return; }
            if (!hasA) { armor = armorB; material = matB; return; }
            if (!hasB) { armor = armorA; material = matA; return; }

            float hA = GetMaterialHardness(matA);
            float hB = GetMaterialHardness(matB);
            if (hB > hA)
            {
                armor = armorB + armorA * (hA / hB);
                material = matB;
            }
            else
            {
                armor = armorA + armorB * (hB / hA);
                material = matA;
            }
        }

        internal static void GetArmpitGap(MaterialClassifier.AgentArmorSet set,
            out float armor, out RealArmorMaterial material)
        {
            GetUnderLayer(set, out armor, out material);

            // Besagews: disco de placa delante de la axila. Una sola lámina fina, no el peto.
            if (set.Body.HasBesagews || set.Cape.HasBesagews)
            {
                armor = RCMConfig.PlateThinBaseArmor;
                material = RealArmorMaterial.PlateThin;
            }
        }

        internal static void GetUnderLayer(MaterialClassifier.AgentArmorSet set,
            out float armor, out RealArmorMaterial material)
        {
            var l = set.Body.Layers;
            var m = set.Body.Material;
            bool isPlateBody = m == RealArmorMaterial.PlateThin || m == RealArmorMaterial.PlateMedium
                || m == RealArmorMaterial.PlateThick;
            if (isPlateBody && (l & ArmorLayers.Plates) != 0)
            {
                // "Breastplate Over Brass Scale": la camisa de escamas va debajo
                armor = RCMConfig.ScaleBaseArmor;
                material = RealArmorMaterial.Scale;
            }
            else if ((l & (ArmorLayers.Mail | ArmorLayers.DoubleMail)) != 0)
            {
                armor = RCMConfig.MailBaseArmor;
                material = RealArmorMaterial.Mail;
            }
            else if (m == RealArmorMaterial.LeatherLight || m == RealArmorMaterial.LeatherHeavy)
            {
                // Chaleco/peto de cuero sobre ropa: tela, o acolchado si lo dice
                if ((l & ArmorLayers.Padding) != 0)
                {
                    armor = RCMConfig.GambesonBaseArmor;
                    material = RealArmorMaterial.Gambeson;
                }
                else
                {
                    armor = RCMConfig.ClothBaseArmor;
                    material = RealArmorMaterial.Cloth;
                }
            }
            else if ((l & ArmorLayers.Leather) != 0
                     && (l & (ArmorLayers.Padding | ArmorLayers.Fur | ArmorLayers.Wool)) == 0)
            {
                armor = RCMConfig.LeatherBaseArmor;
                material = RealArmorMaterial.LeatherLight;
            }
            else
            {
                armor = RCMConfig.GambesonBaseArmor;
                material = RealArmorMaterial.Gambeson;
            }
        }

        internal static bool HasBareArmsUnderRigid(MaterialClassifier.AgentArmorSet set)
        {
            var m = set.Body.Material;
            bool isPlate = m == RealArmorMaterial.PlateThin || m == RealArmorMaterial.PlateMedium
                || m == RealArmorMaterial.PlateThick;
            return (isPlate && set.Body.ArmCoverage <= RCMConfig.ShortSleeveArmCoverage)
                || (IsRigidMaterial(m) && set.Body.ArmCoverage <= RCMConfig.SleevelessArmCoverage)
                || (IsRigidMaterial(m) && set.Body.ForearmOnly) // brazales: antebrazo sí (LimbArmor)
                // Chaleco/peto de cuero sin mangas: las mangas son de la ropa de debajo
                || ((m == RealArmorMaterial.LeatherLight || m == RealArmorMaterial.LeatherHeavy)
                    && set.Body.ArmCoverage <= RCMConfig.SleevelessArmCoverage);
        }

        internal static void TorsoLayer(MaterialClassifier.AgentArmorSet set, bool rearHit,
            out float armor, out RealArmorMaterial material)
        {
            if (rearHit && set.Body.FrontOnly)
                GetUnderLayer(set, out armor, out material);
            else
            {
                armor = set.Body.BodyArmor;
                material = set.Body.Material;
            }
        }

        internal static void BodyArmLayer(MaterialClassifier.AgentArmorSet set,
            out float armor, out RealArmorMaterial material)
        {
            if (HasBareArmsUnderRigid(set))
                GetUnderLayer(set, out armor, out material);
            else
            {
                armor = set.Body.ArmArmor;
                material = set.Body.Material;
            }
        }

        internal static RealArmorMaterial NeckMaterialOf(ArmorProfile p)
            => p.NeckMaterial != RealArmorMaterial.None ? p.NeckMaterial : p.Material;

        internal static RealArmorMaterial NeckHitMaterial(MaterialClassifier.AgentArmorSet set, bool rearHit, bool isMissile)
        {
            bool capeCoversNeck = set.Cape.HasNeckProtection
                && !(rearHit && set.Cape.HasFaceProtection);

            if (rearHit && !isMissile)
            {
                float capeBack = capeCoversNeck ? set.Cape.NeckArmor : 0f;
                TorsoLayer(set, true, out float backArmor, out RealArmorMaterial backMat);
                CombineLayers(backMat, backArmor, NeckMaterialOf(set.Cape), capeBack,
                              out _, out RealArmorMaterial backHit);
                return backHit;
            }

            float neckH = set.Head.HasNeckProtection ? set.Head.NeckArmor : 0f;
            float neckB = set.Body.HasNeckProtection ? set.Body.NeckArmor : 0f;
            float neckC = capeCoversNeck ? set.Cape.NeckArmor : 0f;
            float neckT = rearHit ? set.Head.NapeArmor : 0f;

            if (neckH + neckB + neckC + neckT <= 0f && set.Body.BodyArmor > 0f)
                return set.Body.Material;
            if (neckT > 0f && neckT >= neckH && neckT >= neckB && neckT >= neckC)
                return set.Head.NapeMaterial != RealArmorMaterial.None
                    ? set.Head.NapeMaterial : set.Head.Material;
            if (neckH >= neckB && neckH >= neckC && set.Head.HasNeckProtection)
                return NeckMaterialOf(set.Head);
            if (neckB >= neckC && set.Body.HasNeckProtection)
                return NeckMaterialOf(set.Body);
            if (capeCoversNeck)
                return NeckMaterialOf(set.Cape);
            return RealArmorMaterial.None;
        }

        internal static void CombineShoulder(MaterialClassifier.AgentArmorSet set,
            out float armor, out RealArmorMaterial material)
        {
            BodyArmLayer(set, out float bodyArm, out RealArmorMaterial bodyMat);
            CombineLayers(bodyMat, bodyArm,
                          set.Cape.Material, set.Cape.ArmArmor,
                          out armor, out material);
        }

        internal static float ShoulderArmor(MaterialClassifier.AgentArmorSet set)
        {
            CombineShoulder(set, out float armor, out _);
            return armor;
        }

        internal static RealArmorMaterial ShoulderMaterial(MaterialClassifier.AgentArmorSet set)
        {
            CombineShoulder(set, out _, out RealArmorMaterial material);
            return material;
        }

        internal static bool HasLongSleeves(MaterialClassifier.AgentArmorSet set)
            => set.Body.ArmCoverage > RCMConfig.ShortSleeveArmCoverage;

        internal static bool LongMailUnderBareArms(MaterialClassifier.AgentArmorSet set)
        {
            if (!set.Body.LongMailUnder || set.Body.ForearmOnly || !HasBareArmsUnderRigid(set)) return false;
            GetUnderLayer(set, out _, out RealArmorMaterial m);
            return m == RealArmorMaterial.Mail;
        }

        internal static bool HasLongSkirt(MaterialClassifier.AgentArmorSet set)
            => set.Body.LegCoverage >= RCMConfig.LongLegCoverage;

        internal static float LimbArmor(MaterialClassifier.AgentArmorSet set, BoneBodyPartType bodyPart, LimbSegment segment)
        {
            if (bodyPart == BoneBodyPartType.Legs)
            {
                switch (segment)
                {
                    case LimbSegment.Foot: return set.Legs.LegArmor;
                    case LimbSegment.Calf: return set.Legs.LegArmor + (HasLongSkirt(set) ? set.Body.LegArmor : 0f);
                    case LimbSegment.Upper: return set.Body.LegArmor;
                    default: return set.Legs.LegArmor + set.Body.LegArmor;
                }
            }
            switch (segment)
            {
                case LimbSegment.Hand: return set.Hands.CoversHands ? set.Hands.ArmArmor : 0f; // bracers: mano desnuda
                case LimbSegment.Forearm:
                    if (HasLongSleeves(set)) return set.Hands.ArmArmor + set.Body.ArmArmor * 0.4f;
                    if (LongMailUnderBareArms(set))
                    {
                        GetUnderLayer(set, out float under, out _);
                        return set.Hands.ArmArmor + under * 0.4f;
                    }
                    return set.Hands.ArmArmor;
                case LimbSegment.Upper:
                    {
                        // Hombrera del slot de capa: también cubre el brazo superior
                        if (set.Cape.ShoulderPiece) return ShoulderArmor(set);
                        BodyArmLayer(set, out float upper, out _);
                        return upper;
                    }
                default:
                    {
                        BodyArmLayer(set, out float sleeve, out _);
                        return set.Hands.ArmArmor + sleeve * 0.4f;
                    }
            }
        }

        internal static RealArmorMaterial LimbMaterial(MaterialClassifier.AgentArmorSet set, BoneBodyPartType bodyPart, LimbSegment segment)
        {
            if (bodyPart == BoneBodyPartType.Legs)
            {
                switch (segment)
                {
                    case LimbSegment.Foot: return set.Legs.Material;
                    case LimbSegment.Calf:
                        if (set.Legs.Material != RealArmorMaterial.None) return set.Legs.Material;
                        return HasLongSkirt(set) ? set.Body.Material : RealArmorMaterial.None;
                    case LimbSegment.Upper: return set.Body.Material;
                    default: return set.Legs.Material != RealArmorMaterial.None ? set.Legs.Material : set.Body.Material;
                }
            }
            switch (segment)
            {
                case LimbSegment.Hand: return set.Hands.CoversHands ? set.Hands.Material : RealArmorMaterial.None;
                case LimbSegment.Forearm:
                    if (set.Hands.Material != RealArmorMaterial.None) return set.Hands.Material;
                    if (HasLongSleeves(set)) return set.Body.Material;
                    return LongMailUnderBareArms(set) ? RealArmorMaterial.Mail : RealArmorMaterial.None;
                case LimbSegment.Upper:
                    {
                        if (set.Cape.ShoulderPiece) return ShoulderMaterial(set);
                        BodyArmLayer(set, out _, out RealArmorMaterial upperMat);
                        return upperMat;
                    }
                default:
                    {
                        if (set.Hands.Material != RealArmorMaterial.None) return set.Hands.Material;
                        BodyArmLayer(set, out _, out RealArmorMaterial sleeveMat);
                        return sleeveMat;
                    }
            }
        }

    }
}
