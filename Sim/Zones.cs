using System.Globalization;
using RCM;
using TaleWorlds.MountAndBlade;
using Seg = RCM.RcmFromDamagepatch.LimbSegment;

namespace RcmSim
{
    /// <summary>Una zona del cuerpo con lo que la protege en combate.</summary>
    public record Zone(string Id, string Label, float Armor, RealArmorMaterial Material, string Note);

    /// <summary>
    /// Que protege cada zona del cuerpo con un conjunto completo (casco, cuerpo, guantes,
    /// piernas, capa). Usa las funciones copiadas de Damagepatch (RcmFromDamagepatch,
    /// verificadas con Tools/ZoneCheck). Cara y cuello estan escritos DENTRO del Prefix
    /// de Damagepatch (rama HEAD / NECK), no en funciones aparte: aqui van copiados a mano
    /// (marcados "COPIA DEL PREFIX"): si cambias esas ramas en el mod, revisalos.
    /// </summary>
    public static class Zones
    {
        public static Dictionary<string, Zone> Compute(MaterialClassifier.AgentArmorSet set)
        {
            var z = new Dictionary<string, Zone>();
            void Add(string id, string label, float armor, RealArmorMaterial mat, string note = null)
                => z[id] = new Zone(id, label, armor, armor > 0f ? mat : RealArmorMaterial.None, note);

            // --- CABEZA ---
            Add("head", "Head", set.Head.HeadArmor, set.Head.Material);

            // --- CARA (COPIA DEL PREFIX, rama HEAD con isFaceShot) ---
            {
                float helmFace = set.Head.HasFaceProtection ? set.Head.FaceCoverage : 0f;
                float bevorFace = set.Cape.HasFaceProtection ? set.Cape.FaceCoverage : 0f;
                float cov = Math.Min(helmFace + bevorFace, 0.9f);
                float armor = 0f; var mat = RealArmorMaterial.None;
                if (cov > 0f)
                {
                    if (helmFace > 0f) { armor = set.Head.HeadArmor; mat = set.Head.Material; }
                    else { armor = set.Cape.BodyArmor; mat = set.Cape.Material; }
                }
                string note = cov <= 0f
                    ? "Face fully exposed."
                    : $"Covers {Pct(cov)} of the face" + (bevorFace > 0f && helmFace > 0f ? " (helmet + bevor)" : bevorFace > 0f ? " (bevor)" : "")
                      + ". A face hit lands on the covered part that often; otherwise it hits flesh."
                      + (cov <= 0.1f ? " Coverage this small (coif, loose mail) stops only swings: thrusts and arrows go straight through." : "");
                Add("face", "Face", armor, mat, note);
                FaceCoverage = cov;
                FaceFromHelmet = helmFace;
                FaceFromBevor = bevorFace;
            }

            // --- CUELLO de frente o lado (COPIA DEL PREFIX, rama NECK, no por detras) ---
            {
                bool capeCovers = set.Cape.HasNeckProtection;
                float neckH = set.Head.HasNeckProtection ? set.Head.NeckArmor : 0f;
                float neckB = set.Body.HasNeckProtection ? set.Body.NeckArmor : 0f;
                float neckC = capeCovers ? set.Cape.NeckArmor : 0f;
                float armor = neckH + neckB + neckC;
                var mat = RcmFromDamagepatch.NeckHitMaterial(set, false, false);
                string note = "Helmet + body + cape neck protection added together.";
                if (armor <= 0f && set.Body.BodyArmor > 0f)
                {
                    armor = set.Body.BodyArmor * 0.35f;
                    note = "Nothing covers the neck: the collar of the body armor gives a little (35% of its value).";
                }
                if (set.Head.NapeArmor > 0f && !set.Head.HasNeckProtection)
                    note += " This helmet's mail hangs only at the sides and back (see the back of the neck), not in front of the throat.";
                Add("neck", "Neck (front/side)", armor, mat, note);
            }

            // --- NUCA: proyectil por detras (COPIA DEL PREFIX) ---
            {
                bool capeCovers = set.Cape.HasNeckProtection && !set.Cape.HasFaceProtection; // bevor: solo frente
                float neckH = set.Head.HasNeckProtection ? set.Head.NeckArmor : 0f;
                float neckB = set.Body.HasNeckProtection ? set.Body.NeckArmor : 0f;
                float neckC = capeCovers ? set.Cape.NeckArmor : 0f;
                float neckT = set.Head.NapeArmor;
                float armor = neckH + neckB + neckC + neckT;
                var mat = RcmFromDamagepatch.NeckHitMaterial(set, true, true);
                if (armor <= 0f && set.Body.BodyArmor > 0f) armor = set.Body.BodyArmor * 0.35f;
                Add("nape", "Back of the neck (arrows)", armor, mat,
                    "Arrows and bolts from behind. Includes the helmet's nape (sallet tail, mail at the back)." +
                    (set.Cape.HasFaceProtection ? " A bevor only protects the front." : ""));
            }

            // --- ESPALDA ALTA: melee por detras al "cuello" (COPIA DEL PREFIX) ---
            {
                bool capeCovers = set.Cape.HasNeckProtection && !set.Cape.HasFaceProtection;
                float capeBack = capeCovers ? set.Cape.NeckArmor : 0f;
                RcmFromDamagepatch.TorsoLayer(set, true, out float backArmor, out var backMat);
                RcmFromDamagepatch.CombineLayers(backMat, backArmor, RcmFromDamagepatch.NeckMaterialOf(set.Cape), capeBack,
                    out float armor, out var mat);
                Add("upperback", "Upper back (melee from behind)", armor, mat,
                    "A melee blow to the neck from behind lands on the upper back: torso armor + cape.");
            }

            // --- TORSO ---
            RcmFromDamagepatch.TorsoLayer(set, false, out float chest, out var chestMat);
            Add("chest", "Chest", chest, chestMat);
            Add("belly", "Belly", chest * 0.9f, chestMat);
            RcmFromDamagepatch.TorsoLayer(set, true, out float back, out var backMat2);
            Add("back", "Back", back, backMat2,
                set.Body.FrontOnly ? "Breastplate without backplate: from behind only what is worn under it protects. " + UnderNote(set) : null);
            Add("lowerback", "Lower back", back * 0.9f, backMat2, z["back"].Note);

            // --- HOMBRO / AXILA / BRAZO ---
            Add("shoulder", "Shoulder", RcmFromDamagepatch.ShoulderArmor(set), RcmFromDamagepatch.ShoulderMaterial(set),
                set.Cape.ArmArmor > 0f ? "Body armor + shoulder piece/cape: the harder layer counts most." : null);

            RcmFromDamagepatch.BodyArmLayer(set, out float pitMelee, out var pitMeleeMat);
            bool rigid = IsRigid(set.Body.Material);
            RcmFromDamagepatch.GetArmpitGap(set, out float pitArrow, out var pitArrowMat);
            Add("armpit", "Armpit", pitMelee, pitMeleeMat,
                rigid ? $"Arrows into the armpit find the gap in the rigid armor: {Mat(pitArrowMat)} {F0(pitArrow)}"
                        + (set.Body.HasBesagews || set.Cape.HasBesagews ? " (besagews cover it)." : ". " + UnderNote(set))
                      : null);

            float upper = RcmFromDamagepatch.LimbArmor(set, BoneBodyPartType.ArmLeft, Seg.Upper);
            var upperMat = RcmFromDamagepatch.LimbMaterial(set, BoneBodyPartType.ArmLeft, Seg.Upper);
            string upperNote = ArmNote(set);
            if (set.Cape.ShoulderPiece)
                upperNote = $"The shoulder piece covers the outside of the upper arm. Inner side (armpit side): {Mat(pitMeleeMat)} {F0(pitMelee)}.";
            Add("upperarm", "Upper arm", upper, upperMat, upperNote);

            Add("forearm", "Forearm", RcmFromDamagepatch.LimbArmor(set, BoneBodyPartType.ArmLeft, Seg.Forearm),
                RcmFromDamagepatch.LimbMaterial(set, BoneBodyPartType.ArmLeft, Seg.Forearm), ForearmNote(set));
            Add("hand", "Hand", RcmFromDamagepatch.LimbArmor(set, BoneBodyPartType.ArmLeft, Seg.Hand),
                RcmFromDamagepatch.LimbMaterial(set, BoneBodyPartType.ArmLeft, Seg.Hand),
                set.Hands.Material != RealArmorMaterial.None && !set.Hands.CoversHands ? "These gloves leave the hand bare (covers_hands not set): bracers protect only the forearm." : null);

            // --- PIERNAS ---
            Add("thigh", "Thigh", RcmFromDamagepatch.LimbArmor(set, BoneBodyPartType.Legs, Seg.Upper),
                RcmFromDamagepatch.LimbMaterial(set, BoneBodyPartType.Legs, Seg.Upper), "Covered by the body armor's skirt only.");
            Add("calf", "Lower leg", RcmFromDamagepatch.LimbArmor(set, BoneBodyPartType.Legs, Seg.Calf),
                RcmFromDamagepatch.LimbMaterial(set, BoneBodyPartType.Legs, Seg.Calf),
                set.Body.LegCoverage >= RCMConfig.LongLegCoverage ? "Long body armor (robe, long coat) also covers the lower leg." : null);
            Add("foot", "Foot", RcmFromDamagepatch.LimbArmor(set, BoneBodyPartType.Legs, Seg.Foot),
                RcmFromDamagepatch.LimbMaterial(set, BoneBodyPartType.Legs, Seg.Foot));
            return z;
        }

        // Datos de la cara del ultimo calculo (para dibujar la forma)
        public static float FaceCoverage { get; private set; }
        public static float FaceFromHelmet { get; private set; }
        public static float FaceFromBevor { get; private set; }

        // --- Explicaciones (salen del RESULTADO de las funciones copiadas, no repiten reglas) ---

        private static string UnderNote(MaterialClassifier.AgentArmorSet set)
        {
            RcmFromDamagepatch.GetUnderLayer(set, out _, out var under);
            return under switch
            {
                RealArmorMaterial.Mail => "Underneath: mail (a mail layer is named, e.g. \"over mail\", \"hauberk\").",
                RealArmorMaterial.Scale => "Underneath: scale (plate worn over a scale shirt).",
                RealArmorMaterial.Cloth => "Underneath: plain clothes (leather vest with no padding named).",
                RealArmorMaterial.LeatherLight => "Underneath: leather (a leather layer is named).",
                RealArmorMaterial.Gambeson => "Underneath: padded arming doublet (default when no other layer is named).",
                _ => ""
            };
        }

        private static string ArmNote(MaterialClassifier.AgentArmorSet set)
        {
            var b = set.Body;
            if (b.Material == RealArmorMaterial.None) return null;
            RcmFromDamagepatch.BodyArmLayer(set, out _, out var m);
            if (m != b.Material)
                return "The body armor has no sleeves of its own material (sleeveless, vest or breastplate): the arm gets what is worn under it. " + UnderNote(set);
            return $"Sleeves of the body armor (arm coverage {Pct(b.ArmCoverage)}).";
        }

        private static string ForearmNote(MaterialClassifier.AgentArmorSet set)
        {
            if (set.Hands.Material != RealArmorMaterial.None) return "Gloves/bracers protect the forearm.";
            float f = RcmFromDamagepatch.LimbArmor(set, BoneBodyPartType.ArmLeft, Seg.Forearm);
            if (f > 0f && set.Body.LongMailUnder) return "Long mail sleeves (hauberk) under the armor reach the forearm.";
            if (f > 0f) return "Long sleeves of the body armor.";
            return "Bare forearm: short or no sleeves, and no gloves/bracers.";
        }

        private static bool IsRigid(RealArmorMaterial m)
            => m == RealArmorMaterial.PlateThin || m == RealArmorMaterial.PlateMedium || m == RealArmorMaterial.PlateThick
            || m == RealArmorMaterial.Scale || m == RealArmorMaterial.Lamellar;

        public static string Mat(RealArmorMaterial m) => m == RealArmorMaterial.None ? "Flesh" : Simulator.MaterialName(m);
        private static string F0(float v) => v.ToString("F0", CultureInfo.InvariantCulture);
        private static string Pct(float v) => (v * 100f).ToString("F0", CultureInfo.InvariantCulture) + "%";
    }
}
