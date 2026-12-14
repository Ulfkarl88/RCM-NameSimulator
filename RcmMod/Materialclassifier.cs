using System;
using System.Collections.Generic;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace RCM
{
    /// <summary>
    /// Core armor classification — ALL values derived from material + keywords.
    /// ZERO XML dependency. Automatic compatibility with any armor mod.
    /// 
    /// Formula: (baseMaterial + applicableBonuses) × metalModifier ± variation
    /// 
    /// CRITICAL RULE: Bonuses only apply when they ADD a layer the base doesn't have.
    /// - Mail armor does NOT get mailBonus (it IS mail)
    /// - Padded mail does NOT get paddingBonus (it IS padded)
    /// - Plate does NOT get qualityBonus from "heavy" (it's already heavy by nature)
    /// - Leather with mail lining DOES get mailBonus (adds mail layer)
    /// - Mail with padding DOES get paddingBonus (adds padding layer)
    /// </summary>
    public static class MaterialClassifier
    {
        private static readonly Dictionary<int, ArmorProfile> _itemCache = new Dictionary<int, ArmorProfile>();
        private static readonly Dictionary<int, AgentArmorSet> _agentCache = new Dictionary<int, AgentArmorSet>();

        // Cascos irlandeses de DDG: el metal baja hasta la base del cuello por detrás
        // (revisado en el modelo). Por ID para no tocar cascos de otros mods.
        private static readonly HashSet<string> DdgIrishNapeHelmets = new HashSet<string>
        {
            "jerpoint_abbey", "jerpoint_abbey_clover",
            "irish_helmet_faceted", "irish_helmet_faceted_gilt", "irish_helmet_jeweled",
            "irish_helmet_lough_henney", "irish_helmet_nasal_square_cheeks",
            "irish_helmets_square_cheeks", "irish_helmet_triangle_cheeks",
            "irish_helmet_triangle_cheeks_nasal",
            "irish_bascinet_a", "irish_bascinet_a_opened", "irish_simple_bascinet_a",
            "irish_barbute",
            // Bacinetes de DDG: también bajan sobre la nuca.
            // Kettle hats NO (DDG ni Ben's): ala alrededor, cuello al aire debajo (revisado).
            "beachamp_bascinet_a", "beachamp_bascinet_b", "beachamp_bascinet_c", "beachamp_bascinet_d",
            "scottish_helmet", "scottish_helmet_fancy"
        };

        // Corazas sin espaldar aunque el nombre diga "cuirass" (revisado en el modelo).
        private static readonly HashSet<string> FrontOnlyCuirassIds = new HashSet<string>
        {
            "lubeckjack_shortmaillesleeves" // DDG German Cuirass: jubón rayado y malla por detrás
        };

        public struct AgentArmorSet
        {
            public ArmorProfile Head;
            public ArmorProfile Body;
            public ArmorProfile Hands;
            public ArmorProfile Legs;
            public ArmorProfile Cape;
            public bool IsValid;
        }

        public static void Initialize()
        {
            _itemCache.Clear();
            _agentCache.Clear();
            SubModule.Log(new TaleWorlds.Localization.TextObject("{=RCM_Msg_ClassifierReady}MaterialClassifier ready.").ToString());
        }

        /// <summary>
        /// Scales a base armor profile by the equipment element's quality modifier
        /// (Reinforced, Lordly, Rusty, Battered...). The modifier lives on the
        /// EquipmentElement, not the ItemObject, so it must be applied per-piece here.
        /// </summary>
        private static ArmorProfile ApplyModifier(ArmorProfile profile, EquipmentElement element)
        {
            if (!RCMConfig.ModifierSystemEnabled) return profile;

            var mod = element.ItemModifier;
            var armorComp = element.Item?.ArmorComponent;
            if (mod == null || armorComp == null) return profile;

            // Representative base armor for this piece (body, head, arm or leg)
            int baseArmor = Math.Max(Math.Max(armorComp.BodyArmor, armorComp.HeadArmor),
                                     Math.Max(armorComp.ArmArmor, armorComp.LegArmor));
            if (baseArmor <= 0) return profile;

            int modified = mod.ModifyArmor(baseArmor);
            if (modified <= 0) return profile;

            float ratio = (float)modified / baseArmor;
            ratio = Math.Max(RCMConfig.MinModifierMult, Math.Min(RCMConfig.MaxModifierMult, ratio));
            if (ratio == 1f) return profile;

            profile.HeadArmor *= ratio;
            profile.FaceArmor *= ratio;
            profile.NeckArmor *= ratio;
            profile.BodyArmor *= ratio;
            profile.ArmArmor *= ratio;
            profile.LegArmor *= ratio;

            SubModule.LogDebug($"Modifier '{element.ItemModifier?.Name?.ToString() ?? "?"}' on " +
                               $"{element.Item.StringId} → x{ratio:F2}");
            return profile;
        }


        public static ArmorProfile ClassifyItem(ItemObject item)
        {
            if (item == null) return default;
            int key = item.GetHashCode();
            if (_itemCache.TryGetValue(key, out var cached)) return cached;
            var profile = BuildProfile(item);
            _itemCache[key] = profile;
            SubModule.LogDebug($"Classified '{item.StringId}' → {profile}");
            return profile;
        }

        /// <summary>
        /// Classifies an EquipmentElement (item + quality modifier like Lordly/Rusty).
        /// Used by inventory UI to show RCM armor values without needing an Agent.
        /// </summary>
        public static ArmorProfile ClassifyEquipment(EquipmentElement element)
        {
            if (element.IsEmpty || element.Item == null) return default;
            return ApplyModifier(ClassifyItem(element.Item), element);
        }

        public static void CacheAgentArmor(Agent agent)
        {
            if (agent?.SpawnEquipment == null) return;
            var set = new AgentArmorSet { IsValid = true };

            if (agent.IsHuman)
            {
                for (var slot = EquipmentIndex.Head; slot <= EquipmentIndex.Cape; slot++)
                {
                    var element = agent.SpawnEquipment[slot];
                    if (element.IsEmpty || element.Item == null) continue;
                    var profile = ApplyModifier(ClassifyItem(element.Item), element);
                    switch (slot)
                    {
                        case EquipmentIndex.Head: set.Head = profile; break;
                        case EquipmentIndex.Body: set.Body = profile; break;
                        case EquipmentIndex.Leg: set.Legs = profile; break;
                        case EquipmentIndex.Gloves: set.Hands = profile; break;
                        case EquipmentIndex.Cape: set.Cape = profile; break;
                    }
                }
            }
            else if (agent.IsMount)
            {
                // Horses have a single armor piece: HorseHarness
                var harness = agent.SpawnEquipment[EquipmentIndex.HorseHarness];
                if (!harness.IsEmpty && harness.Item != null)
                {
                    var profile = ApplyModifier(ClassifyItem(harness.Item), harness);
                    // Horse uses Body as the main armor profile
                    set.Body = profile;
                }
            }

            _agentCache[agent.Index] = set;
        }

        public static AgentArmorSet GetAgentArmor(Agent agent)
        {
            if (agent != null && _agentCache.TryGetValue(agent.Index, out var set)) return set;
            return default;
        }

        public static void RemoveAgentCache(Agent agent)
        {
            if (agent != null) _agentCache.Remove(agent.Index);
        }

        public static void RemoveAgentCacheByIndex(int agentIndex)
        {
            _agentCache.Remove(agentIndex);
        }

        // =====================================================================
        // CORE BUILD
        // =====================================================================

        private static ArmorProfile BuildProfile(ItemObject item)
        {
            var armorComp = item.ArmorComponent;
            if (armorComp == null) return default;

            string lowerName = GetDefaultName(item).ToLowerInvariant();
            string lowerId = (item.StringId ?? "").ToLowerInvariant();
            string combined = lowerName + " " + lowerId;
            // "Jack chains" = tira de placas unidas con anillas por fuera de la manga de un jack,
            // no una cota: se quita "chain" (tambien del id, bb_gambeson_breastplate_chains).
            if (Contains(lowerName, "jack chain"))
                combined = combined.Replace("chain", "");

            bool isHelmet = item.ItemType == ItemObject.ItemTypeEnum.HeadArmor;
            bool isBody = item.ItemType == ItemObject.ItemTypeEnum.BodyArmor;
            bool isHands = item.ItemType == ItemObject.ItemTypeEnum.HandArmor;
            bool isLegs = item.ItemType == ItemObject.ItemTypeEnum.LegArmor;
            bool isCape = item.ItemType == ItemObject.ItemTypeEnum.Cape;
            bool isHorseHarness = item.ItemType == ItemObject.ItemTypeEnum.HorseHarness;

            // Step 1: Material from engine + keywords
            var realMaterial = DetectMaterial(armorComp.MaterialType, combined, isHelmet, isCape, isHorseHarness);

            // Step 2: Metal modifier (multiplicative)
            float metalMod = DetectMetalModifier(combined);

            // Step 3: Base armor for material
            float baseArmor = GetMaterialBaseArmor(realMaterial);

            // Step 4: Variation
            baseArmor += ComputeVariation(item.StringId, RCMConfig.ArmorVariationRange);

            // Step 5: Additive bonuses — ONLY if they add a layer the base doesn't have
            float bonuses = ComputeBonuses(combined, realMaterial);

            // Step 6: Final armor value
            float totalArmor = Math.Max((baseArmor + bonuses) * metalMod, 0f);

            // Step 7: Quality for display
            var quality = DetectQuality(combined);

            // Step 8: Build per-piece profile
            var profile = new ArmorProfile
            {
                Material = realMaterial,
                Quality = quality,
                QualityModifier = metalMod,
                VanillaHeadArmor = armorComp.HeadArmor,
                VanillaBodyArmor = armorComp.BodyArmor,
                VanillaArmArmor = armorComp.ArmArmor,
                VanillaLegArmor = armorComp.LegArmor
            };

            if (isHelmet)
            {
                BuildHelmetProfile(ref profile, combined, realMaterial, metalMod, item.StringId);
                // Solo cambia el material (tooltip + multiplicadores de daño), NO los números
                // de armadura: se aplica después de construir el perfil del casco.
                if (profile.Material == RealArmorMaterial.PlateMedium
                    && IsLateMedievalPlateHelmet(combined, lowerId))
                    profile.Material = RealArmorMaterial.PlateThick;
            }
            else if (isBody)
            {
                BuildBodyProfile(ref profile, combined, realMaterial, metalMod, item.StringId, lowerName);
                // Peto/coraza de placa: BuildBodyProfile ya les da la base de placa gruesa;
                // aquí solo se iguala el material (como los cascos bajomedievales).
                // "munition" = calidad barata de producción en masa: se queda en Plate.
                if (profile.Material == RealArmorMaterial.PlateMedium
                    && IsFullPlateCuirassOrBreastplate(combined)
                    && !Contains(combined, "munition"))
                    profile.Material = RealArmorMaterial.PlateThick;

                // Peto sin espaldar: "breastplate" en el NOMBRE (el id no: "Cuirass with Mail"
                // de DDG es breastplate_with_mail) o coraza revisada sin espaldar.
                // Solo Heavy Plate y munition (revisado en DDG: breastplate = solo frente,
                // cuirass = frente y espalda). Arneses completos no.
                bool heavyOrMunition = profile.Material == RealArmorMaterial.PlateThick
                    || (profile.Material == RealArmorMaterial.PlateMedium && Contains(combined, "munition"));
                if (heavyOrMunition
                    && (Contains(lowerName, "breastplate") || FrontOnlyCuirassIds.Contains(lowerId))
                    && !Contains(lowerName, "full plate", "harness", "churburg", "backplate"))
                    profile.FrontOnly = true;
            }
            else if (isHands)
            {
                BuildHandProfile(ref profile, combined, realMaterial, metalMod, item.StringId);
                // covers_hands="false" (o ausente) → el juego marca HandsVisible y dibuja la
                // mano desnuda: bracers/vambraces protegen el antebrazo, pero NO la mano.
                profile.CoversHands = (armorComp.MeshesMask & SkinMask.HandsVisible) == 0;
            }
            else if (isLegs) BuildLegProfile(ref profile, combined, realMaterial, metalMod, item.StringId);
            else if (isCape) BuildCapeProfile(ref profile, combined, realMaterial, metalMod, item.StringId);
            else if (isHorseHarness) BuildHorseHarnessProfile(ref profile, combined, totalArmor);

            // Besagews: rondelas que cubren la axila. Las de codo y rodilla no cuentan.
            if ((isBody || isCape)
                && (Contains(combined, "besagew")
                    || (Contains(combined, "rondel") && !Contains(combined, "elbow", "poleyn", "knee"))))
                profile.HasBesagews = true;

            return profile;
        }

        /// <summary>
        /// Computes additive bonuses with anti-stacking logic.
        /// Each bonus only applies if it adds something the base material doesn't already have.
        /// </summary>
        private static float ComputeBonuses(string combined, RealArmorMaterial baseMat)
        {
            float total = 0f;

            // QUALITY: reinforced, lordly, elite, etc. — applies to everything
            if (HasQualityKeywords(combined))
                total += RCMConfig.QualityBonusValue;

            // BAD QUALITY: worn, rusty, battered — applies to everything
            if (HasBadKeywords(combined))
                total += RCMConfig.BadPenaltyValue;

            // MAIL LAYER: only if base is NOT already mail
            // Example: leather + mail lining = yes. Mail hauberk = no (it IS mail)
            bool baseIsMail = baseMat == RealArmorMaterial.Mail
                           || baseMat == RealArmorMaterial.MailPadded;
            if (!baseIsMail && HasMailLayerKeywords(combined))
                total += RCMConfig.MailLayerBonusValue;

            // PADDING: only if base is NOT already padded/cloth
            // Example: mail + gambeson underneath = yes. Gambeson alone = no.
            bool baseIsPadded = baseMat == RealArmorMaterial.Cloth
                             || baseMat == RealArmorMaterial.MailPadded
                             || baseMat == RealArmorMaterial.LeatherHeavy
                             || baseMat == RealArmorMaterial.Gambeson;
            if (!baseIsPadded && HasPaddingKeywords(combined))
                total += RCMConfig.PaddingBonusValue;

            // FUR/LINING: only if base is NOT already leather/padded
            bool baseIsLined = baseMat == RealArmorMaterial.LeatherLight
                            || baseMat == RealArmorMaterial.LeatherHeavy
                            || baseMat == RealArmorMaterial.Cloth;
            if (!baseIsLined && HasFurKeywords(combined))
                total += RCMConfig.FurBonusValue;

            // DOUBLE: double mail, double layer — always applies if present
            if (Contains(combined, "double mail", "double_mail"))
                total += RCMConfig.DoubleBonusValue;

            return total;
        }

        // =====================================================================
        // KEYWORD DETECTORS
        // =====================================================================

        private static bool HasQualityKeywords(string c)
        {
            return Contains(c, "reinforced", "lordly", "legendary", "elite", "fian",
                              "sturdy", "thick", "blackened", "gilded", "noble",
                              "warlord", "royal", "fine", "mastercrafted", "champion",
                              "decorated", "ornate", "guarded", "woven");
        }

        private static bool HasBadKeywords(string c)
        {
            return Contains(c, "battered", "poor", "worn", "rust", "rusty",
                              "corroded", "tattered", "crude", "cheap");
        }

        // internal: el tooltip (ArmorTooltipPatch) usa estas mismas listas para "Layers",
        // así nunca vuelven a divergir.
        internal static bool HasMailLayerKeywords(string c)
        {
            return Contains(c, "mail", "mailed", "chain", "aventail",
                              "churburgh",  "chausses", "sabatons");
        }

        internal static bool HasPaddingKeywords(string c)
        {
            return Contains(c, "padded", "quilted", "padding", "gambeson", "jupon", "waffenrock",
                              "aketon", "kavadion");
        }

        internal static bool HasFurKeywords(string c)
        {
            return Contains(c, "fur", "furred", "wolf", "bear", "pelt",
                              "warmlined", "wool", "lined");
        }

        /// <summary>
        /// Doble malla de verdad. Antes se buscaba solo "double", y eso activaba el
        /// bonus en "doublet" (jubón), "double tunic" y ids "tunic_double".
        /// </summary>
        private static bool HasDoubleMailKeywords(string c)
        {
            return Contains(c, "double mail", "double_mail", "double hauberk",
                              "double iron hauberk", "double chain", "double byrnie");
        }

        /// <summary>
        /// Cuando un builder aplica un bonus de forro (pad/fur/leath), dice de QUÉ es
        /// ese forro según las palabras del nombre. Si ninguna encaja → acolchado.
        /// Solo afecta a la etiqueta "Layers" del tooltip, nunca al valor de armadura.
        /// </summary>
        /// <summary>True si el texto nombra un forro de verdad (las mismas palabras que LiningLayers).</summary>
        private static bool HasRealLiningKeyword(string c)
        {
            return Contains(c, "fur", "wolf", "bear", "pelt", "skin", "lion", "winter",
                               "warmlined", "berserker", "ulfhednar", "wool",
                               "leather", "hide", "suede", "studded",
                               "padded", "quilted", "padding", "gambeson", "gambesson", "aketon",
                               "kavadion", "arming", "lined", "cushioned", "jupon", "waffenrock",
                               "epilorikion", "scaramangion", "skaramangion");
        }

        private static ArmorLayers LiningLayers(string c)
        {
            var l = ArmorLayers.None;
            if (Contains(c, "fur", "wolf", "bear", "pelt", "skin", "lion", "winter",
                            "warmlined", "berserker", "ulfhednar"))
                l |= ArmorLayers.Fur;
            if (Contains(c, "wool"))
                l |= ArmorLayers.Wool;
            if (Contains(c, "leather", "hide", "suede", "studded"))
                l |= ArmorLayers.Leather;
            if (Contains(c, "padded", "quilted", "padding", "gambeson", "gambesson", "aketon",
                            "kavadion", "arming", "lined", "cushioned", "jupon", "waffenrock",
                            "epilorikion", "scaramangion", "skaramangion"))
                l |= ArmorLayers.Padding;
            return l == ArmorLayers.None ? ArmorLayers.Padding : l;
        }

        // --- CAPE SLOT: qué zona cubre la pieza ---
        // Hombreras: protegen el hombro.
        private static bool HasCapeShoulderKeywords(string c)
        {
            return Contains(c, "shoulder", "pauldron", "spaulder", "epaulet");
        }

        // Cuello dedicado (cubre el cuello de verdad) → 60% de la pieza.
        private static bool HasCapeNeckDedicatedKeywords(string c)
        {
            return Contains(c, "collar", "neckguard", "neck guard", "neck-guard", "neck_guard",
                              "gorget", "bevor", "aventail", "hood", "cowl", "mantle", "scarf",
                              "coif", "focale");
        }

        // Prenda que cae sobre cuello y espalda alta → 30% de la pieza.
        private static bool HasCapeNeckDrapeKeywords(string c)
        {
            return Contains(c, "cloak", "cape", "pelt", "skin", "shawl", "fur");
        }

        // =====================================================================
        // PER-PIECE BUILDERS
        // =====================================================================

        private static void BuildHelmetProfile(ref ArmorProfile p, string combined,
                    RealArmorMaterial baseMat, float metalMod, string stringId)
        {
            // nameOnly = solo el nombre visible, SIN el StringId.
            // Para keywords genericas ("full") que aparecen dentro de IDs
            // tipo "full_helm_over_cloth_headwrap" y dan falso positivo.
            string sidLower = (stringId ?? "").ToLowerInvariant();
            string nameOnly = (sidLower.Length > 0 && combined.EndsWith(sidLower))
                ? combined.Substring(0, combined.Length - sidLower.Length)
                : combined;

            // Cascos de placa bajomedievales (armet, sallet, bascinet...): llevaban forro
            // acolchado remachado o se usaban sobre gorro acolchado. Acolchado por defecto
            // aunque el nombre no lo diga (no se suma dos veces si ya lo dice).
            bool lateLining = (baseMat == RealArmorMaterial.PlateThin
                               || baseMat == RealArmorMaterial.PlateMedium
                               || baseMat == RealArmorMaterial.PlateThick)
                              && IsLateMedievalPlateHelmet(combined, sidLower);

            // Heavy plate: el camal (aventail) cuelga del borde del casco y protege el cuello,
            // no el craneo. En estos cascos no cuenta para el bonus de malla de la cabeza.
            // Los demas cascos no cambian (headMailText == combined).
            string headMailText = lateLining
                ? combined.Replace("mail aventail", "").Replace("mail_aventail", "").Replace("aventail", "")
                : combined;

            // HEAD ARMOR — full XSLT bonus system per helmet type
            float headArmor;

            // true si el casco cae en la rama GREAT HELMS / ENCLOSED PLATE (base 83).
            // Se usa abajo para que "mail" / "aventail" cuenten como coif completa,
            // porque un yelmo cerrado sobre malla si cubre el cuello.
            bool isEnclosedPlate = false;


            // GREAT HELMS / ENCLOSED PLATE — base 83 (PlateThick 2mm), XSLT exact port
            if (Contains(combined,
                "great", "great_helm", "greathelm", "full helm", "full plate", "full_plate",
                "visored", "visor", "pigface", "armet", "hounskull", "sallet", "joust", "full_helm",
                "klappvisor", "sallet", "sugarloaf", "barrel", "tournament", "klappvisor",
                "bolzano", "maciekowski", "dargen", "burgonet", "burgundian", "mordhau", "einsenhut", "eisenhut",
                "heaume", "topfhelm", "roundtop", "bascinet", "barbute",
                "faceplate", "bevor", "flat top", "flat_top", "flattop", "crusader",
                "heavy_helm", "heavy helm", "tophelm", "grand"))
            {

                isEnclosedPlate = true;
                float b = 83f + ComputeVariation(stringId, 3);
                float qual = Contains(combined, "noble", "lordly", "royal", "champion",
                    "decorated", "gold", "jewel", "crown", "ornate", "gilded",
                    "warlord", "elite", "lord", "mastercrafted", "legendary") ? 5f : 0f;
                float reinf = Contains(combined, "reinforced", "heavy", "scale",
                    "roughscale", "plated") ? 8f : 0f;
                float guard = (Contains(combined, "guards", "guarded", "armet", "closed",
                                    "close", "pigface", "full plate", "full_plate", "bretache",
                                    "greathelm", "great", "sallet", "maciekowski", "sugarloaf", "klappvisor",
                                    "bolzano", "hounskull", "barbute", "cheek",
                                    "cheek guards") || Contains(nameOnly, "full")) ? 12f : 0f;
                float dmail = Contains(combined, "double mail", "double_mail") ? 20f : 0f;
                float mail = (Contains(headMailText, "mail", "cataphract", "closed", "close",
                                    "great helm", "great_helm", "pigface", "bolzano", "maciekowski",
                                    "armet", "hounskull", "full plate", "full_plate", "greathelm", "klappvisor",
                                    "sugarloaf", "chain", "veiled", "aventail", "mailed",
                                    "mail coif", "maille coif", "mail_coif", "veil")
                                    && !Contains(combined, "bare")) ? 20f : 0f;
                float pad = Contains(combined, "leather", "padded", "lined", "banded",
                    "coif", "band", "suede", "arming", "hood", "headwrap", "wrap",
                    "quilted", "clothed", "scarf", "clothes", "gambeson", "gambesson",
                    "kavadion", "padding", "turban", "tuareg", "tailed", "cloth",
                    "berserker", "ulfhednar", "skin", "pelt", "wolf", "bear",
                    "furred", "lion", "fur", "cushioned", "cap", "wrapped") || lateLining ? 8f : 0f;
                float bad = Contains(combined, "battered", "worn", "poor", "rust") ? -5f : 0f;
                float nasal = Contains(combined, "nasal", "bretache", "nasalhelm", "nose guard",
                    "nose_guard", "noseguard") ? 8f : 0f;
                headArmor = (b + qual + reinf + guard + dmail + mail + bad + pad + nasal) * metalMod;
                if (mail > 0f) p.Layers |= ArmorLayers.Mail;
                if (dmail > 0f) p.Layers |= ArmorLayers.DoubleMail;
                if (pad > 0f) p.Layers |= LiningLayers(combined);
            }
            // CHAINMAIL HELMET → treated as light plate
            else if (baseMat == RealArmorMaterial.Mail && Contains(combined, "helmet"))
            {
                float b = 53f + ComputeVariation(stringId, 3);
                float heavy = Contains(combined, "heavy") ? 10f : 0f;
                float qual = Contains(combined, "champion", "noble", "elite", "lord", "lordly",
                    "legendary", "royal") ? 5f : 0f;
                headArmor = (b + heavy + qual + 25f) * metalMod; // 25 = integrated mail
            }
            // MAIL COIF
            else if (Contains(combined, "mail coif")
                                 && baseMat != RealArmorMaterial.PlateMedium
                                 && baseMat != RealArmorMaterial.PlateThin
                                 && baseMat != RealArmorMaterial.PlateThick)
            {
                float b = 28f + ComputeVariation(stringId, 3);
                float helm = Contains(combined, "helmet", "heavy") ? 8f : 0f;
                float pad = Contains(combined, "padded", "arming", "cap", "padding", "quilted") ? 10f : 0f;
                float qual = Contains(combined, "strapped", "reinforced", "noble") ? 8f : 0f;
                headArmor = (b + helm + pad + qual) * metalMod;
                if (pad > 0f) p.Layers |= LiningLayers(combined);
            }
            // REGULAR PLATE (nasal, casque, kettle, etc.) — base 53 (PlateMedium 1.5mm), XSLT exact port
            else if (baseMat == RealArmorMaterial.PlateMedium || baseMat == RealArmorMaterial.PlateThin
                  || baseMat == RealArmorMaterial.PlateThick
                  || Contains(combined, "nasal", "casque", "kettle", "gate"))
            {
                float b = 53f + ComputeVariation(stringId, 3);
                float qual = Contains(combined, "noble", "lordly", "royal", "champion",
                    "decorated", "warlord", "ornate", "gold", "gilded", "elite", "lord",
                    "legendary", "optio", "pilus", "legatus", "griffon", "ebony",
                    "ivory", "pfrondorf", "bird", "embossed", "ambaxtoi", "restitutor",
                    "expensive", "officer", "jewel", "crown", "weisenau", "centurion",
                    "archon", "evocatus") ? 5f : 0f;
                float reinf = Contains(combined, "reinforced", "heavy", "plated", "plates",
                    "metal", "scale", "chichak", "scales", "roughscale",
                    "crowned") ? 8f : 0f;
                float guard = Contains(combined, "guards", "guarded", "intercisa", "auxilia",
                    "italic", "boeotian", "gallic", "kanic", "thracian", "chichak",
                    "chalcidian", "cavalry_officer", "peretu", "restitutor", "attic",
                    "ambaxtoi", "gladiator", "agen port", "agen_port", "coolus",
                    "embossed", "cotofenesti", "cucuteni", "chieftan", "iatrus", "galea",
                    "pfrondorf", "weisenau", "augsburg", "jarak", "montefortino",
                    "niederbieber", "heteny", "haditha", "florence", "kalkhni",
                    "budapest", "boar", "ballistarios", "pioneer", "ridge", "cheek",
                    "lamellar", "cheek guards", "evocatus", "dryatic",
                    "coppergate") ? 12f : 0f;
                float spec = (Contains(combined, "faceguard", "face guard", "face_guard",
                                    "spectacle", "gjermundbu", "cataphract", "closed", "close",
                                    "gladiator", "raised bib", "raised_bib", "beard", "slonim",
                                    "veiled", "veil", "mask", "lokrume", "raised ventail", "raised_ventail",
                                    "warlord", "lendman", "goggled", "tjele", "googled",
                                    "vendel") || Contains(nameOnly, "full")) ? 10f : 0f;
                float nasal = Contains(combined, "nasal", "bretache", "nasalhelm", "coppergate",
                    "pioneer", "evocatus", "olmutz", "wencheslav", "wenceslaus",
                    "wencheslau", "concesti", "tarasovsky", "suvorov", "chichak",
                    "jarak", "burgh", "serpenthide", "wenceslas", "berkasovo",
                    "heteny", "budapest", "orchowski", "neckguard", "maas",
                    "ballistarios", "dryatic", "boar", "ridge", "nose guard",
                    "nose_guard", "noseguard") ? 8f : 0f;
                float mail = (Contains(headMailText, "mail", "cataphract", "chain", "closed",
                                    "close", "mask", "raised ventail", "raised_ventail",
                                    "raised bib", "raised_bib", "veiled", "veil",
                                    "aventail") || Contains(nameOnly, "full")) ? 15f : 0f;
                float dmail = Contains(combined, "double mail", "double_mail") ? 8f : 0f;
                float leath = Contains(combined, "leather", "studded", "ulfhednar", "skin",
                    "wolf", "bear", "fur", "furred", "pelt", "lion", "hide",
                    "berserker") ? 10f : 0f;
                float pad = Contains(combined, "padded", "lined", "banded", "coif", "band",
                    "suede", "arming", "hood", "headwrap", "wrap", "quilted",
                    "clothed", "scarf", "clothes", "gambeson", "gambesson",
                    "kavadion", "padding", "turban", "tuareg", "tailed",
                    "cloth") || lateLining ? 8f : 0f;
                float bad = Contains(combined, "battered", "worn", "poor", "rust") ? -5f : 0f;
                headArmor = (b + qual + reinf + guard + spec + nasal + mail + dmail + leath + pad + bad) * metalMod;
                if (mail > 0f) p.Layers |= ArmorLayers.Mail;
                if (dmail > 0f) p.Layers |= ArmorLayers.DoubleMail;
                if (leath > 0f || pad > 0f) p.Layers |= LiningLayers(combined);
            }
            // CHAINMAIL GENERAL
            else if (baseMat == RealArmorMaterial.Mail || baseMat == RealArmorMaterial.MailPadded)
            {
                float b = 28f + ComputeVariation(stringId, 3);
                float qual = Contains(combined, "noble", "elite", "lord", "legendary", "royal") ? 5f : 0f;
                float pad = Contains(combined, "padded", "arming", "cap", "padding", "quilted") ? 10f : 0f;
                headArmor = (b + qual + pad) * metalMod;
                if (pad > 0f) p.Layers |= LiningLayers(combined);
            }
            // LEATHER
            else if (baseMat == RealArmorMaterial.LeatherLight || baseMat == RealArmorMaterial.LeatherHeavy)
            {
                float b = 22f + ComputeVariation(stringId, 2);
                float reinf = Contains(combined, "reinforced", "hardened", "banded", "rough", "studded",
                    "heavy", "thick", "strapped", "plated") ? 8f : 0f;
                float dec = Contains(combined, "noble", "elite", "expensive", "decorated", "lord",
                    "royal", "mastercrafted") ? 5f : 0f;
                float fur = Contains(combined, "fur", "bear", "wolf", "lined", "pelt", "winter",
                    "cap", "padded", "quilted") ? 3f : 0f;
                float mail = Contains(combined, "mail", "chain", "aventail") ? 25f : 0f;
                headArmor = b + reinf + dec + fur + mail;
                if (mail > 0f) p.Layers |= ArmorLayers.Mail;
                if (fur > 0f) p.Layers |= LiningLayers(combined);
            }
            // CLOTH
            else
            {
                float b = 8f + ComputeVariation(stringId, 2);
                if (Contains(combined, "padded", "quilted", "laced", "turban", "band", "corsair",
                    "fur", "tuareg", "heavy", "arming cap", "lined"))
                    b = 15f + ComputeVariation(stringId, 2);
                headArmor = b;
            }

            headArmor = Math.Max(0f, headArmor);
            p.HeadArmor = headArmor;

            // FACE COVERAGE — exact XSLT port (6 tiers)
            float fc = 0f;
            // Carrilleras. Sin "cheeks" suelto: "nocheeks" (casco SIN carrilleras) daría falso positivo.
            bool hasCheeks = Contains(combined, "cheekguard", "cheek guard", "cheek plate", "cheekplate",
                "cheek piece", "cheekpiece", "square cheeks", "triangle cheeks", "_cheek");
            // OPEN FACE — cara descubierta, sin protección (antes de todos los demás para que gane)
            if (Contains(combined, "open face", "raised visor", "raised_visor", "open_face"))
            { fc = 0f; }
            else if (Contains(combined, "kettle") && Contains(combined, "visor")
                && !Contains(combined, "bevor", "full", "closed", "close"))
                fc = 0.5f;
            // Medio visor (ojos y nariz, sin bevor): el "visor" de abajo daba 90%.
            // Un medio visor levantado ya cae en "raised visor" arriba (0%).
            else if (Contains(combined, "half visor", "half_visor"))
                fc = 0.5f;
            else if (Contains(combined, "great", "closed", "close", "visor", "bevor", "faceplate",
                "maciekowski", "greathelm", "pigface", "armet", "gladiator", "sugarloaf", "joust",
                "bolzano", "facemask", "mask", "veiled turban", "veiled_turban", "klappvisor",
"raised ventail", "raised_ventail", "archon",
                "cataphract", "hounskull", "visored")
                || Contains(nameOnly, "full"))
                fc = 0.9f;
            // "faceted" (casco de gajos) contiene "face": se quita "facet" solo para esta comprobación.
            else if (Contains(combined.Replace("facet", ""), "face", "faceguard", "face guard", "face_guard",
                "spectacle", "gjermundbu",
                "lokrume", "lendman", "goggled", "tjele", "beard", "veil", "barbute", "t-shape", "slonim",
                "tshape", "veiled", "pilgrim", "bib", "googled", "warlord", "vendel")
                || (Contains(combined, "sallet") && !Contains(combined, "open", "raised")))
                fc = 0.5f;
            // Nasal + carrilleras: nariz y mejillas cubiertas, más que un nasal solo (0.3)
            // y menos que una abertura en T (0.5). Solo con nasal nombrado explícitamente.
            else if (hasCheeks && Contains(combined, "nasal", "nose guard", "nose_guard", "noseguard"))
                fc = 0.4f;
            else if (Contains(combined, "nasal", "olmutz", "nasalhelm", "chichak",
                "nose guard", "nose_guard", "noseguard", "bretache",
                "wencheslav", "concesti", "evocatus", "serpenthide", "dryatic",
                "boar", "pioneer", "ballistarios", "berkasovo", "jarak", "coppergate", "tarasovsky",
                "budapest", "heteny", "burgh", "suvorov", "ridge", "wenceslaus", "wencheslau",
                "wenceslas", "orchowski", "maas"))
                fc = 0.3f;
            else if (Contains(combined, "champion", "guards", "guarded", "montefortino", "auxilia",
                "gallic", "peretu", "galea", "kanic", "pfrondorf", "weisenau", "chalcidian",
                "cucuteni", "agen port", "agen_port", "restitutor", "coolus", "cavalry_officer",
                "cotofenesti", "attic", "embossed", "thracian", "ambaxtoi", "boeotian",
                "open", "open sallet", "open_sallet",
                "italic", "chieftan", "intercisa", "augsburg", "niederbieber", "kalkhni",
                "florence", "haditha", "iatrus", "neckguard") || hasCheeks)
                fc = 0.2f;
            else if (Contains(combined, "mail", "coif"))
                fc = 0.1f;

            p.HasFaceProtection = fc > 0f;
            p.FaceCoverage = fc;
            p.FaceArmor = headArmor * fc;   // (lo dejas para referencia/log)


            // NECK PROTECTION — exact XSLT port (independent values)
            // nm = material de la pieza del cuello (cofia, camal...). None = el del casco.
            float na = 0f; bool hn = false;
            RealArmorMaterial nm = RealArmorMaterial.None;
            // Gran bacinete y armet: babera/carrilleras y nuca de placa unidas al casco (todo el cuello).
            if (Contains(combined, "bevor", "gorget", "plate aventail", "plate_aventail",
                                   "great bascinet", "great_bascinet", "armet"))
            { na = 55f + ComputeVariation(combined, 3); hn = true; }
            else if (Contains(combined, "scale aventail", "scale_aventail", "lamellar aventail",
                "scale coif", "scale_coif", "scale guard",
                "scaled guards", "scaled_guards", "lamellar neck guards",
                "scale neck guard", "neck covering",
                "scale guards", "lamellar guards", "lamellar_guards",
                "lamellar coif", "lamellar_coif",
                "scale neckguard", "lamellar neckguard"))
            {
                na = 38f + ComputeVariation(combined, 3); hn = true;
                nm = Contains(combined, "lamellar") ? RealArmorMaterial.Lamellar : RealArmorMaterial.Scale;
            }
            // Heavy plate con camal: el camal protege el cuello aunque el nombre diga
            // "open" (visor abierto) o "bare" (sin malla en la cabeza). Mismo valor que la malla.
            else if (lateLining && Contains(combined, "aventail"))
            { na = 28f + ComputeVariation(combined, 3); hn = true; nm = RealArmorMaterial.Mail; }
            // OPEN — cuello descubierto, sin protección
            else if (Contains(combined, "open", "bare") && !Contains(combined, "over", "open face", "open_face"))
            { na = 0f; hn = false; }
            else if ((Contains(combined, "mail coif", "maille coif", "mail_coif",
                                        "closed", "close",
                                        "cataphract", "bib", "veiled mail", "veiled_mail",
                                        "chain coif", "chain_coif", "great helm", "great_helm",
                                        "pigface", "armet", "hounskull", "klappvisor",
                                        "full plate", "full_plate", "greathelm", "sugarloaf")
                            || Contains(nameOnly, "full")
                            || (isEnclosedPlate && Contains(combined, "mail", "aventail"))
                            // Neckguard que cubre el cuello por delante. Los que solo cubren
                            // la nuca se renombran a "Nape Guard" en los renamers.
                            || Contains(combined, "neckguard", "neck guard", "neck-guard", "neck_guard"))
                            && !Contains(combined, "bare"))
            {
                na = 28f + ComputeVariation(combined, 3); hn = true;
                // Cofia/camal de malla bajo un casco de metal: el cuello es malla.
                // Yelmos cerrados sin malla (armet, great helm...) se quedan con su material.
                // Solo cofia de malla: neckguard/cataphract/bib/closed pueden ser placa o tiras.
                if (Contains(combined, "mail coif", "maille coif", "mail_coif",
                                       "chain coif", "chain_coif", "veiled mail", "veiled_mail")
                    || (isEnclosedPlate && Contains(combined, "mail", "aventail")))
                    nm = RealArmorMaterial.Mail;
            }
            else if (Contains(combined, "leather coif", "leather_coif",
                "leather aventail", "leather_aventail",
                "leather neck", "leather_neck"))
            { na = 15f + ComputeVariation(combined, 2); hn = true; nm = RealArmorMaterial.LeatherLight; }
            else if (Contains(combined, "padded coif", "padded_coif",
                "gambeson", "gambesson",
                "gambeson hood", "gambeson_hood", "quilted"))
            { na = 15f + ComputeVariation(combined, 2); hn = true; nm = RealArmorMaterial.Gambeson; }
            else if (Contains(combined, "cloth coif", "cloth_coif",
                "linen coif", "linen_coif", "scarf", "litham", "coif", "headwrap",
                "tagelmust", "hood", "tuareg", "veil", "wrapped",
                "fabric coif", "fabric_coif"))
            { na = 8f + ComputeVariation(combined, 2); hn = true; nm = RealArmorMaterial.Cloth; }

            p.NeckArmor = na; p.HasNeckProtection = hn;
            // NUCA (solo por detrás, se suma al cuello de arriba):
            // - Cola/cubrenuca de metal: sallet, barbuta, lobster-tail, borgoñota, Sutton Hoo
            //   y los cascos de DDG revisados en el modelo → 55, material del casco.
            // - Bonus de malla (mail, chain, aventail...) sin cuello metálico de frente
            //   (mail coif, closed, bevor...) = malla a los lados y atrás → 28 de malla.
            //   Así el aventail de casco temprano cubre solo nuca; el tardío ya es cuello completo.
            // Si el cuello ya es de placa (bevor, gorget, armet...) la cola es esa misma
            // capa de placa: no se suma otra vez.
            bool napeTail = na < 50f   // placa = 55 ±3; escamas 38 ±3
                && (Contains(combined, "sallet", "barbute", "lobster", "burgonet",
                                       "sutton hoo", "suttonhoo")
                    || DdgIrishNapeHelmets.Contains(stringId));
            bool frontMetalNeck = hn && na >= 20f;
            // Misma detección que el bonus de capa de malla (HasMailLayerKeywords sobre combined).
            float napeMail = (!frontMetalNeck && HasMailLayerKeywords(combined))
                ? 28f + ComputeVariation(combined, 3) : 0f;
            p.NapeArmor = (napeTail ? 55f : 0f) + napeMail;
            p.NapeMaterial = napeTail ? RealArmorMaterial.None
                           : (napeMail > 0f ? RealArmorMaterial.Mail : RealArmorMaterial.None);
            // Solo si es distinto del casco (cofia de malla bajo yelmo de placa...).
            p.NeckMaterial = (nm != p.Material) ? nm : RealArmorMaterial.None;
            p.BodyArmor = 0f; p.ArmArmor = 0f; p.LegArmor = 0f;
        }

        private static void BuildBodyProfile(ref ArmorProfile p, string combined,
                    RealArmorMaterial baseMat, float metalMod, string stringId, string lowerName)
        {
            if (IsBare(combined))
            {
                p.BodyArmor = 0f; p.ArmArmor = 0f; p.NeckArmor = 0f;
                p.LegArmor = RCMConfig.ClothBaseArmor + ComputeVariation(stringId, 2);
                return;
            }

            float bodyArmor;
            // Prenda de tela/gambeson con esclavina de malla: la malla cubre cuello y hombros,
            // no el torso. Ver rama CLOTH / GAMBESON y el bloque de cuello.
            bool clothMailCollar = false;

            switch (baseMat)
            {
                // ============ CLOTH / GAMBESON — XSLT exact port, no metalMod ============
                case RealArmorMaterial.Cloth:
                case RealArmorMaterial.Gambeson:
                    {
                        float b = (baseMat == RealArmorMaterial.Gambeson)
                            ? RCMConfig.GambesonBaseArmor + ComputeVariation(stringId, 2)
                            : RCMConfig.ClothBaseArmor + ComputeVariation(stringId, 2);
                        float qual = Contains(combined, "mastercrafted", "noble", "elite", "lord",
                            "rich", "luxury", "legendary", "merchant", "royal", "fine") ? 5f : 0f;
                        float reinf = Contains(combined, "heavy", "reinforced", "hardened", "rough",
                            "douplet", "doublet", "double", "mirror", "iron", "plate", "arming",
                            "woodland", "militar", "thick", "layered", "stitched",
                            "fortified") ? 8f : 0f;
                        float light = Contains(combined, "coat", "robes", "bisht",
                            "toga with", "toga_with", "over") ? 5f : 0f;
                        // "Mail collar" = esclavina de malla: no suma malla al torso (da cuello abajo).
                        // Si el nombre dice que la malla es una esclavina, un "mail" suelto (p.ej. en el
                        // id "padded_jack_mail") es esa misma esclavina: al torso solo cuenta una cota explicita.
                        clothMailCollar = Contains(combined, "mail collar", "mail_collar", "maille collar");
                        float mail = (clothMailCollar
                                ? Contains(combined, "chainmail", "hauberk", "byrnie", "mail shirt", "mailshirt")
                                : Contains(combined, "mail", "chainmail", "chain", "hauberk", "byrnie", "mailed"))
                            ? 25f : 0f;
                        float leath = Contains(combined, "leather", "woodland", "hide") ? 5f : 0f;
                        float fur = Contains(combined, "fur", "skin", "bear", "pelt", "winter",
                            "wolf", "furred") ? 8f : 0f;
                        bodyArmor = Math.Max(b + qual + reinf + light + mail + leath + fur, 0f);
                        if (mail > 0f || clothMailCollar) p.Layers |= ArmorLayers.Mail;
                        if (leath > 0f || fur > 0f) p.Layers |= LiningLayers(combined);
                        break;
                    }

                // ============ LEATHER — XSLT exact port, no metalMod ============
                case RealArmorMaterial.LeatherLight:
                case RealArmorMaterial.LeatherHeavy:
                    {
                        float b = (baseMat == RealArmorMaterial.LeatherHeavy)
                            ? RCMConfig.LeatherPaddedBaseArmor + ComputeVariation(stringId, 2)
                            : RCMConfig.LeatherBaseArmor + ComputeVariation(stringId, 2);
                        float qual = Contains(combined, "mastercrafted", "noble", "elite", "lord",
                            "legendary") ? 5f : 0f;
                        bool isReinf = Contains(combined, "heavy", "reinforced", "hardened", "studded",
                            "linothorax", "musculata", "blackened", "militar", "rugged", "rough",
                            "stitched", "fortified");
                        if (!isReinf && Contains(combined, "mirror") && !Contains(combined, "belt"))
                            isReinf = true;
                        float reinf = isReinf ? 8f : 0f;
                        float plated = (Contains(combined, "plated", "brigandine", "iron", "plates")
                            && !Contains(combined, "breastplate")) ? 20f : 0f;
                        float lamellar = Contains(combined, "lamellar", "scale", "scales", "lam",
                            "scaled", "brigandine") ? 5f : 0f;
                        float mail = Contains(combined, "mail", "chainmail", "chain", "hauberk", "byrnie",
                            "mailed") ? 10f : 0f;
                        float fur = Contains(combined, "fur", "skin", "bear", "hide", "woodland",
                            "pelt", "winter", "wolf", "furred") ? 8f : 0f;
                        float light = Contains(combined, "tabard", "over", "surcoat",
                            "overcoat") ? 3f : 0f;
                        bodyArmor = Math.Max(b + qual + reinf + plated + lamellar + mail + fur + light, 0f);
                        if (plated > 0f || lamellar > 0f) p.Layers |= ArmorLayers.Plates;
                        if (mail > 0f) p.Layers |= ArmorLayers.Mail;
                        if (fur > 0f) p.Layers |= LiningLayers(combined);
                        // Ropa acolchada debajo ("Leather Vest Over Padded Cloth"): brazos acolchados.
                        if (Contains(combined, "padded", "quilted", "gambeson", "aketon"))
                            p.Layers |= ArmorLayers.Padding;
                        break;
                    }

                // ============ CHAINMAIL — XSLT exact port, uses metalMod ============
                case RealArmorMaterial.Mail:
                case RealArmorMaterial.MailPadded:
                    {
                        float b = (baseMat == RealArmorMaterial.MailPadded)
                            ? RCMConfig.MailPaddedBaseArmor + ComputeVariation(stringId, 3)
                            : RCMConfig.MailBaseArmor + ComputeVariation(stringId, 3);
                        float master = Contains(combined, "mastercrafted", "heavy", "noble",
                            "highborn", "rivet", "studded", "douplet", "doublet", "phalera",
                            "sturdy", "elite", "decorated", "lord", "legendary", "reinforced",
                            "fortified") ? 8f : 0f;
                        float doub = HasDoubleMailKeywords(combined) ? 25f : 0f;
                        float plated = Contains(combined, "plated", "plate", "plates") ? 28f : 0f;
                        float lamellar = Contains(combined, "lamellar", "scale", "scales",
                            "squamata", "scaled", "brigandine") ? 30f : 0f;
                        float leath = Contains(combined, "leather", "fur", "sloven", "rugged",
                            "hide", "furred") ? 10f : 0f;
                        float light = Contains(combined, "coat", "tabard", "over", "collared",
                            "surcoat", "habit", "scaramangion", "skaramangion", "kaftan",
                            "robe") ? 3f : 0f;
                        float bad = Contains(combined, "battered", "worn", "poor",
                            "rust") ? -5f : 0f;
                        bodyArmor = Math.Max((b + master + doub + plated + lamellar + leath
                            + bad + light) * metalMod, 0f);
                        if (doub > 0f) p.Layers |= ArmorLayers.DoubleMail;
                        if (plated > 0f || lamellar > 0f) p.Layers |= ArmorLayers.Plates;
                        if (leath > 0f) p.Layers |= LiningLayers(combined);
                        break;
                    }

                // ============ PLATE — XSLT exact port, uses metalMod ============
                case RealArmorMaterial.Scale:
                case RealArmorMaterial.Lamellar:
                case RealArmorMaterial.PlateThin:
                case RealArmorMaterial.PlateMedium:
                case RealArmorMaterial.PlateThick:
                    {
                        // Sub-type base — full plate detection per XSLT
                        float b;
                        bool isFullPlate = baseMat == RealArmorMaterial.PlateThick
                            || IsFullPlateCuirassOrBreastplate(combined)
                            || Contains(combined, "full plate", "full_plate",
                                "plate armor", "plate_armor", "harness", "mordhau",
                                "plated armor", "plated_armor", "field armor",  "field_armor",
                                "tournament", "knight", "bhurger", "gothic", "jupon",
                                "churburg", "churburgh", "hussar", "lorrain");
                        // Brigantina: nunca base de full plate ("cuirass"/"harness" en el id o
                        // el nombre de Ben's: bb_covered_cuirass, "with Arm Harness").
                        if (baseMat == RealArmorMaterial.Lamellar
                            && Contains(combined, "brigandine", "coat of plates", "coat_of_plates"))
                            isFullPlate = false;

                        if (isFullPlate)
                            b = RCMConfig.PlateThickBaseArmor + ComputeVariation(stringId, 3);
                        else if (baseMat == RealArmorMaterial.Scale)
                            b = RCMConfig.ScaleBaseArmor + ComputeVariation(stringId, 3);
                        // Brigantina / coat of plates: placas de acero remachadas a tela, mejor
                        // que el lamelar pero por debajo del peto de placa: base a medio camino.
                        else if (baseMat == RealArmorMaterial.Lamellar
                                 && Contains(combined, "brigandine", "coat of plates", "coat_of_plates"))
                            b = (RCMConfig.LamellarBaseArmor + RCMConfig.PlateMediumBaseArmor) * 0.5f
                                + ComputeVariation(stringId, 3);
                        else if (baseMat == RealArmorMaterial.Lamellar)
                            b = RCMConfig.LamellarBaseArmor + ComputeVariation(stringId, 3);
                        else
                            b = RCMConfig.PlateMediumBaseArmor + ComputeVariation(stringId, 3);

                        // Common plate bonuses — XSLT exact keywords
                        float master = Contains(combined, "mastercrafted", "fine",
                            "fortified") ? 8f : 0f;
                        // Un faldar de malla es defensa de pierna, no malla de torso.
                        // Se borra del texto antes de buscar hauberk debajo.
                        string torsoText = combined.Replace("mail skirt", "").Replace("mail_skirt", "")
                                                   .Replace("mail fauld", "").Replace("mail_fauld", "");
                        // "Scale mail" = escamas. Sin mangas no cabe una cota debajo
                        // (id cla_iberian_body_scale_mail_*: chaleco de escamas sobre túnica).
                        if (Contains(combined, "sleeveless", "vest"))
                            torsoText = torsoText.Replace("scale mail", "scale").Replace("scale_mail", "scale");
                        float mail = Contains(torsoText, "mail", "hauberk", "full plate", "chain",
                            "byrnie", "mailtunic", "mailed") ? 25f : 0f;
                        float doub = HasDoubleMailKeywords(combined) ? 15f : 0f;
                        float reinf = Contains(combined, "reinforced", "sturdy", "phalera",
                            "armoured", "rugged", "full", "heavy") ? 8f : 0f;
                        float kliv = Contains(combined, "klivanion", "coat of plates",
                            "coat_of_plates", "kliba") ? 5f : 0f;
                        // Escamas debajo de un peto, de cualquier metal ("over brass scale").
                        string plateOverUnder = PlateOverScaleUnder(combined);
                        float scaleOver = (Contains(combined, "over scale", "over_scale",
                            "over steel scale", "over_steel_scale")
                            || (plateOverUnder != null && Contains(plateOverUnder, "scale"))) ? 15f : 0f;
                        float lamOver = Contains(combined, "over lamellar",
                            "over_lamellar") ? 15f : 0f;
                        float qual = Contains(combined, "noble", "elite", "warlord", "ornate",
                            "luxury", "decorated", "gold", "lord", "legendary", "lordly",
                            "royal") ? 5f : 0f;
                        float pad = Contains(combined, "padded", "lined", "quilted", "gambeson",
                            "padding", "gambesson", "fur", "kavadion", "epilorikion", "jupon", "waffenrock",
                            "alternating", "scaramangion", "skaramangion", "aketon",
                            "cushioned", "leather") ? 15f : 0f;
                        float light = Contains(combined, "lined", "coat", "over", "pteruges",
                            "tabard", "full", "douplet", "doublet", "tunic", "kaftan",
                            "robe") ? 3f : 0f;
                        float bad = Contains(combined, "battered", "worn", "poor",
                            "rust") ? -5f : 0f;
                        bodyArmor = Math.Max((b + master + doub + mail + reinf + qual + pad
                            + kliv + scaleOver + lamOver + bad + light) * metalMod, 0f);
                        if (mail > 0f) p.Layers |= ArmorLayers.Mail;
                        if (doub > 0f) p.Layers |= ArmorLayers.DoubleMail;
                        if (kliv > 0f || scaleOver > 0f || lamOver > 0f) p.Layers |= ArmorLayers.Plates;
                        if (pad > 0f) p.Layers |= LiningLayers(combined);
                        break;
                    }

                default:
                    bodyArmor = RCMConfig.ClothBaseArmor + ComputeVariation(stringId, 2);
                    break;
            }

            p.BodyArmor = bodyArmor;

            // Arm coverage (sin cambios)
            if (Contains(combined, "bracers", "vambraces", "vambrace", "arm guards",
                         "armguards", "rerebrace", "couter", "arm harness", "full plate",
                         "plate arms", "plate_arms"))
                p.ArmCoverage = RCMConfig.FullArmCoverage;
            else if (Contains(combined, "shoulder", "pauldron", "spaulder"))
                p.ArmCoverage = 0.8f;
            else if (Contains(combined, "shortsleeved", "short sleeve", "half sleeve",
                              "lorica", "breastplate", "cuirass", "musculata"))
                p.ArmCoverage = RCMConfig.ShortSleeveArmCoverage;
            else if (Contains(combined, "sleeveless", "vest", "jerkin", "toga",
                              "linothorax", "subarmalis", "triplate"))
                p.ArmCoverage = RCMConfig.SleevelessArmCoverage;
            else
            {
                p.ArmCoverage = RCMConfig.DefaultArmCoverage;
                // Respaldo: ninguna palabra dice nada del brazo. Pieza rígida (XML Plate:
                // placa, lamelar, escamas) y el autor puso en su XML el brazo por debajo
                // del 20% del cuerpo → el modelo no tiene mangas. Malla/cuero/tela no.
                bool isRigid = baseMat == RealArmorMaterial.PlateThin || baseMat == RealArmorMaterial.PlateMedium
                    || baseMat == RealArmorMaterial.PlateThick || baseMat == RealArmorMaterial.Scale
                    || baseMat == RealArmorMaterial.Lamellar;
                if (isRigid && p.VanillaBodyArmor > 0f && p.VanillaArmArmor < p.VanillaBodyArmor * 0.2f)
                    p.ArmCoverage = RCMConfig.SleevelessArmCoverage;
            }
            // El NOMBRE manda: "sleeveless"/"vest" en el nombre = sin mangas aunque el id diga
            // "lorica" o "shoulders" (tim_lorica_squamata, ..._no_shoulders). No si el nombre
            // también habla de brazales, hombreras o manga corta.
            if (Contains(lowerName, "sleeveless", "vest")
                && !Contains(lowerName, "bracers", "vambraces", "vambrace", "arm guards", "armguards",
                    "rerebrace", "couter", "arm harness", "full plate", "plate arms",
                    "shoulder", "pauldron", "spaulder", "shortsleeved", "short sleeve", "half sleeve"))
                p.ArmCoverage = RCMConfig.SleevelessArmCoverage;
            // Peto/coraza de cuero: sin mangas (las mangas son de la ropa de debajo).
            if ((baseMat == RealArmorMaterial.LeatherLight || baseMat == RealArmorMaterial.LeatherHeavy)
                && p.ArmCoverage == RCMConfig.ShortSleeveArmCoverage
                && Contains(combined, "breastplate", "cuirass")
                && !Contains(combined, "shortsleeved", "short sleeve", "half sleeve"))
                p.ArmCoverage = RCMConfig.SleevelessArmCoverage;
            // Brigantina con "medias mangas" solo por "cuirass" (id bb_covered_cuirass): no tiene
            // mangas de placas; el brazo es lo que va debajo.
            if (baseMat == RealArmorMaterial.Lamellar
                && p.ArmCoverage == RCMConfig.ShortSleeveArmCoverage
                && Contains(combined, "brigandine", "coat of plates", "coat_of_plates")
                && !Contains(combined, "shortsleeved", "short sleeve", "half sleeve"))
                p.ArmCoverage = RCMConfig.SleevelessArmCoverage;

            // Solo brazales (vambraces/bracers): placa en el antebrazo, no en el brazo superior
            // ni el hombro. Con rerebraces/couters/arm harness/hombreras = brazo completo.
            p.ForearmOnly = Contains(combined, "vambrace", "bracers")
                && !Contains(combined, "rerebrace", "couter", "arm harness", "plate arms", "plate_arms",
                    "full plate", "full_plate", "arm guards", "armguards",
                    "shoulder", "pauldron", "spaulder");
            // Cota larga debajo ("over hauberk"): sus mangas de malla llegan a la muñeca.
            // Solo se usa si la pieza del cuerpo deja el brazo desnudo (Damagepatch).
            p.LongMailUnder = Contains(combined, "hauberk")
                && !Contains(combined, "shortsleeved", "short sleeve", "half sleeve");
            float armPlateBonus = Contains(combined, "couter", "arm harness", "rerebrace", "arm plates",
    "arm_plates", "elbow guard", "elbow_guard", "elbow") ? 15f : 0f;
            p.ArmArmor = bodyArmor * p.ArmCoverage + armPlateBonus;

            // Leg coverage. Un full plate tiene faldar/escarcelas: "cuirass" en el id
            // (p.ej. irish_full_cuirass) no debe darle cobertura corta.
            if (!Contains(combined, "full plate", "full_plate")
                && Contains(combined, "short", "doublet", "jerkin", "cuirass",
                         "musculata", "crop", "mini", "douplet"))
                p.LegCoverage = RCMConfig.ShortLegCoverage;
            else if (Contains(combined, "long", "full", "extended", "dress", "suit", "fauld",
                              "coat", "gown", "robe", "kaftan", "caftan", "ankle",
                              "floor", "thighguard"))
                p.LegCoverage = RCMConfig.LongLegCoverage;
            else
                p.LegCoverage = RCMConfig.DefaultLegCoverage;
            float legPlateBonus = Contains(combined, "greaves", "cuisses", "poleyns", "leg guard", "schynbalds",
    "knee guard", "knee_guard", "knee", "leg plates", "leg_plates",
    "shin guard", "shin_guard", "shinguard") ? 15f : 0f;
            float legMailBonus = Contains(combined, "mail skirt", "mail_skirt",
    "mail fauld", "mail_fauld") ? 10f : 0f;
            p.LegArmor = bodyArmor * p.LegCoverage + legPlateBonus + legMailBonus;

            // Neck from body piece
            if (Contains(combined, "gorget", "collar", "high collar", "bevor", "coif",
                       "sobody", "neckguard", "neck guard", "harness", "full plate", "gothic", "gothic", "maximilia", "dragon", "elizabethan", "florentine",
                        "fluted", "churburg", "churburgh", "milanese", "field armor", "field_armor"))
            {
                // Dedicated neck protection — 50%
                p.NeckArmor = bodyArmor * 0.5f;
                p.HasNeckProtection = true;
            }
            else if (bodyArmor > 0f)
            {
                // Any body armor covers the base of the neck/upper chest — 20%
                p.NeckArmor = bodyArmor * 0.2f;
                p.HasNeckProtection = true;
            }

            // Esclavina / cuello de malla: el cuello lo protege la malla, no la prenda de debajo
            // -> nivel malla fijo (como una cofia, 28), no el 50% del torso. Si ademas nombra
            // gorguera o bevor (placa), se queda el valor mayor.
            if (clothMailCollar || Contains(combined, "mail collar", "mail_collar", "maille collar"))
            {
                float mailNeck = 28f + ComputeVariation(stringId, 3);
                p.NeckArmor = Contains(combined, "gorget", "bevor") ? Math.Max(p.NeckArmor, mailNeck) : mailNeck;
                if (p.NeckArmor == mailNeck)
                    p.NeckMaterial = RealArmorMaterial.Mail; // la esclavina es de malla, no de la prenda
                p.HasNeckProtection = true;
            }

            p.HeadArmor = 0f; p.FaceArmor = 0f;
        }

        /// <summary>
        /// Hand armor — XSLT exact port.
        /// Special: "plate gauntlets" → PlateThick base.
        /// "gauntlet"/"churburgh" + Plate (not lamellar/scale) → PlateMedium base.
        /// </summary>
        private static void BuildHandProfile(ref ArmorProfile p, string combined,
            RealArmorMaterial baseMat, float metalMod, string stringId)
        {
            // --- Base per material (XSLT values) ---
            float b;
            bool isPlateGauntlet = false;
            bool isPlate = baseMat == RealArmorMaterial.PlateThin
                || baseMat == RealArmorMaterial.PlateMedium
                || baseMat == RealArmorMaterial.PlateThick
                || baseMat == RealArmorMaterial.Scale
                || baseMat == RealArmorMaterial.Lamellar;

            if (isPlate && Contains(combined, "plate gauntlets"))
            {
                b = RCMConfig.PlateThickBaseArmor + ComputeVariation(stringId, 3);
                isPlateGauntlet = true;
            }
            else if (isPlate && (Contains(combined, "gauntlet", "churburgh"))
                            && baseMat != RealArmorMaterial.Lamellar && baseMat != RealArmorMaterial.Scale)
            {
                b = RCMConfig.PlateMediumBaseArmor + ComputeVariation(stringId, 3);
            }
            else if (isPlate)
            {
                b = RCMConfig.PlateThinBaseArmor + ComputeVariation(stringId, 3);
            }
            else if (baseMat == RealArmorMaterial.Mail || baseMat == RealArmorMaterial.MailPadded)
            {
                b = RCMConfig.MailBaseArmor + ComputeVariation(stringId, 3);
            }
            else if (baseMat == RealArmorMaterial.LeatherLight || baseMat == RealArmorMaterial.LeatherHeavy)
            {
                b = RCMConfig.LeatherBaseArmor + ComputeVariation(stringId, 2);
            }
            else
            {
                b = RCMConfig.ClothBaseArmor + ComputeVariation(stringId, 2);
            }

            // --- Bonuses (common to all materials, XSLT keywords) ---
            float qual = Contains(combined, "reinforced", "lordly", "lord", "legendary",
                "elite", "fian", "guarded", "hardened", "woven", "heavy", "gold",
                "sturdy", "blackened", "thick", "warlord", "studded", "gilded",
                "noble", "hourglass") ? 8f : 0f;
            float mail = Contains(combined, "mail", "churburgh",  "chain", "hauberk", "byrnie",
                "mailed") ? 25f : 0f;
            float doub = HasDoubleMailKeywords(combined) ? 15f : 0f;
            float leath = Contains(combined, "leather", "hide") ? 15f : 0f;
            float fur = Contains(combined, "fur", "furred", "wolf", "bear", "pelt",
                "padding", "warmlined", "padded", "quilted", "wool") ? 8f : 0f;
            float coverage = Contains(combined, "fingerless") ? -10f : 0f;
            float bad = Contains(combined, "battered", "poor", "worn", "rust") ? -5f : 0f;

            // --- Formula varies by material type (XSLT exact) ---
            float armor;
            bool isLeather = baseMat == RealArmorMaterial.LeatherLight
                || baseMat == RealArmorMaterial.LeatherHeavy
                || Contains(combined, "leather", "hide");

            bool usesMail = false, usesLeath = false;
            if (isPlateGauntlet)
            {
                // Plate gauntlets: no metalMod per XSLT
                armor = b + qual + mail + doub + coverage + bad + fur;
                usesMail = true;
            }
            else if (isLeather)
            {
                // Leather: no metalMod, no leather bonus (it IS leather)
                armor = b + qual + mail + doub + coverage + bad + fur;
                usesMail = true;
            }
            else if (isPlate || Contains(combined, "plate", "plated", "splinted"))
            {
                // Plate: includes leather bonus, uses metalMod
                armor = (b + qual + mail + doub + leath + coverage + bad + fur) * metalMod;
                usesMail = true; usesLeath = true;
            }
            else
            {
                // Cloth/Chainmail: fewer bonuses, uses metalMod
                armor = (b + qual + coverage + leath + fur) * metalMod;
                usesLeath = true;
            }
            if (usesMail && mail > 0f) p.Layers |= ArmorLayers.Mail;
            if (usesMail && doub > 0f) p.Layers |= ArmorLayers.DoubleMail;
            if ((usesLeath && leath > 0f) || fur > 0f) p.Layers |= LiningLayers(combined);

            p.ArmArmor = Math.Max(armor, 0f);
            p.ArmCoverage = 1f;
        }

        /// <summary>
        /// Leg armor — XSLT exact port.
        /// Special: sabatons/churburgh → PlateMedium base (53).
        /// </summary>
        private static void BuildLegProfile(ref ArmorProfile p, string combined,
            RealArmorMaterial baseMat, float metalMod, string stringId)
        {
            // --- Base per material ---
            float b;
            bool isPlate = baseMat == RealArmorMaterial.PlateThin
                || baseMat == RealArmorMaterial.PlateMedium
                || baseMat == RealArmorMaterial.PlateThick
                || baseMat == RealArmorMaterial.Scale
                || baseMat == RealArmorMaterial.Lamellar;

            if (isPlate)
                b = RCMConfig.PlateThinBaseArmor + ComputeVariation(stringId, 3);
            else if (baseMat == RealArmorMaterial.Mail || baseMat == RealArmorMaterial.MailPadded)
                b = RCMConfig.MailBaseArmor + ComputeVariation(stringId, 3);
            else if (baseMat == RealArmorMaterial.LeatherLight || baseMat == RealArmorMaterial.LeatherHeavy)
                b = RCMConfig.LeatherBaseArmor + ComputeVariation(stringId, 2);
            else if (baseMat == RealArmorMaterial.Gambeson || baseMat == RealArmorMaterial.Cloth)
                b = RCMConfig.ClothBaseArmor + ComputeVariation(stringId, 2);
            else
                b = RCMConfig.ClothBaseArmor + ComputeVariation(stringId, 2);

            // --- Bonuses (XSLT keywords) ---
            float qual = Contains(combined, "reinforced", "chasseus",
                "chausses", "legendary", "lordly", "heavy",
                "royal", "gold", "fine", "militar", "warlord", "sturdy", "elite",
                "noble") ? 8f : 0f;
            float mail = Contains(combined, "mail", "mailed", "sabatons", "chasseus",
                "chausses") ? 25f : 0f;
            float doub = Contains(combined, "double mail", "double_mail") ? 25f : 0f;
            float fur = Contains(combined, "fur", "furred", "wolf", "bear", "padded",
                "padding", "quilted", "hosen", "hide", "wrap", "boot", "socks",
                "wraps", "legwraps", "skin", "leather", "pelt", "wrapped",
                "strapped", "wool") ? 8f : 0f;
            float height = Contains(combined, "slippers", "bare", "lady", "moccasins",
                "campagi", "legeneer", "sandals", "short") ? -8f : 0f;
            float bad = Contains(combined, "battered", "worn", "bare", "poor",
                "rust") ? -5f : 0f;

            // --- Formula varies by material (XSLT exact) ---
            float armor;
            bool isSabatons = Contains(combined, "sabatons", "churburgh");

            bool legUsesMail = true;
            if (isSabatons)
            {
                // Sabatons/churburgh: PlateMedium base (53)
                float sb = RCMConfig.PlateMediumBaseArmor + ComputeVariation(stringId, 3);
                armor = Math.Max((sb + qual + mail + doub + height + bad + fur) * metalMod, 0f);
            }
            else if (isPlate || Contains(combined, "plate", "lamellar", "greaves", "splint", "splinted"))
            {
                // Plate: all bonuses, uses metalMod
                armor = Math.Max((b + qual + mail + doub + height + bad + fur) * metalMod, 0f);
            }
            else
            {
                // Leather/Cloth/Chainmail: fewer bonuses, uses metalMod
                armor = Math.Max((b + qual + height + bad + fur) * metalMod, 0f);
                legUsesMail = false;
            }
            if (legUsesMail && mail > 0f) p.Layers |= ArmorLayers.Mail;
            if (legUsesMail && doub > 0f) p.Layers |= ArmorLayers.DoubleMail;
            // Solo etiqueta del tooltip: "hosen", "boots", "socks", "wraps", "strapped" suman
            // el +8 pero no son un forro; sin palabra de forro real no se inventa "Padding".
            if (fur > 0f && HasRealLiningKeyword(combined)) p.Layers |= LiningLayers(combined);

            p.LegArmor = armor;
            p.LegCoverage = 1f;
        }

        /// <summary>
        /// Cape/mantle armor — XSLT exact port.
        /// Necklaces/jewelry → 1 armor. Neckguard penalty on body, neck protection kept.
        /// </summary>
        private static void BuildCapeProfile(ref ArmorProfile p, string combined,
            RealArmorMaterial baseMat, float metalMod, string stringId)
        {
            // --- Necklaces/jewelry: decorative only ---
            if (Contains(combined, "necklace", "mjolnir", "pendant", "amulet",
                "medallion", "talisman", "charm", "torc", "torque"))
            {
                p.BodyArmor = 1f;
                p.ArmArmor = 0f;
                return;
            }

            // --- Base per material ---
            float b;
            bool isPlate = baseMat == RealArmorMaterial.PlateThin
                || baseMat == RealArmorMaterial.PlateMedium
                || baseMat == RealArmorMaterial.PlateThick
                || baseMat == RealArmorMaterial.Scale
                || baseMat == RealArmorMaterial.Lamellar;

            if (isPlate)
                b = RCMConfig.PlateMediumBaseArmor + ComputeVariation(stringId, 3);
            else if (baseMat == RealArmorMaterial.Mail || baseMat == RealArmorMaterial.MailPadded)
                b = RCMConfig.MailBaseArmor + ComputeVariation(stringId, 3);
            else if (baseMat == RealArmorMaterial.LeatherLight || baseMat == RealArmorMaterial.LeatherHeavy)
                b = RCMConfig.LeatherBaseArmor + ComputeVariation(stringId, 2);
            else
                b = RCMConfig.ClothBaseArmor + ComputeVariation(stringId, 2);

            // --- Bonuses (XSLT keywords) ---
            float qual = Contains(combined, "reinforced", "lordly", "heavy", "plate",
                "long", "large", "lord", "warlord", "gold", "studded", "sturdy",
                "fine", "legendary", "elite", "noble", "royal") ? 8f : 0f;
            float mail = Contains(combined, "mail", "mailed", "hauberk", "byrnie", "chain") ? 25f : 0f;
            float fur = Contains(combined, "fur", "furred", "wolf", "bear", "pelt",
                "leather", "skin", "hide", "warmlined", "wool", "lined") ? 8f : 0f;
            float shoulder = Contains(combined, "pauldron", "shoulder guard",
                "shoulders") ? 5f : 0f;
            float neckPen = Contains(combined, "neckguard", "neck guard", "neck-guard",
                            "neck_guard") ? -6f : 0f;
            float bad = Contains(combined, "battered", "worn", "poor", "rust") ? -5f : 0f;
            float pad = Contains(combined, "padded", "quilted", "padding", "kavadion",
                "gambeson", "waffenrock", "jupon", "gambesson", "aketon") ? 8f : 0f;

            // --- Formula varies by material (XSLT exact) ---
            float capeArmor;
            bool mailUnderPlate = false; // hombreras de placa/escamas con malla (al cuello)
            if (isPlate || Contains(combined, "plate", "scale", "lamellar"))
            {
                // Plate/Scale/Lamellar: all bonuses, uses metalMod
                capeArmor = Math.Max((b + qual + mail + shoulder + neckPen + bad + fur
                    + pad) * metalMod, 0f);
                if (mail > 0f) p.Layers |= ArmorLayers.Mail;
                mailUnderPlate = mail > 0f;
            }
            else
            {
                // Leather/Cloth/Chainmail: no mail bonus
                capeArmor = Math.Max((b + qual + fur + shoulder + neckPen + bad
                    + pad) * metalMod, 0f);
            }
            if (fur > 0f || pad > 0f) p.Layers |= LiningLayers(combined);

            p.BodyArmor = capeArmor;

            // Hombro: hombreras, y también capas/pieles/mantos/hoods grandes que caen
            // sobre los hombros. La pieza cubre el hombro entero → 100%.
            // Si hay armadura más dura debajo, Damagepatch.CombineLayers convierte esta
            // capa a su equivalente en el material duro (tela sobre placa aporta poco).
            // Un arnés de correas también va sobre los hombros.
            bool coversShoulder = HasCapeShoulderKeywords(combined)
                || HasCapeNeckDrapeKeywords(combined)
                || Contains(combined, "mantle", "hood", "harness");
            p.ArmArmor = coversShoulder ? capeArmor : 0f;
            // Hombrera de verdad (no correas de arnés): baja por arriba/fuera del brazo superior
            p.ShoulderPiece = HasCapeShoulderKeywords(combined) && !Contains(combined, "harness");

            // Bevor (babera) en el slot de capa: cubre boca y barbilla → 30% de la cara.
            // Damagepatch lo suma a la cobertura facial del casco (tope 90%).
            if (Contains(combined, "bevor"))
            {
                p.FaceCoverage = 0.3f;
                p.HasFaceProtection = true;
                p.FaceArmor = capeArmor * 0.3f;
            }

            // Arnés de correas o piezas sueltas de hombro: no rodean el cuello. La capa o la piel
            // cuelga detrás y no lo cubre; una focale o bufanda de tela encima da cuello de tela,
            // y el acolchado del arnés cuello acolchado, no el 60% de la pieza.
            bool looseStraps = Contains(combined, "harness", "shoulder pieces");

            // Cuello: SOLO piezas que lo cubren. Unas hombreras solas no.
            if (looseStraps && Contains(combined, "focale", "scarf"))
            {
                SetNeck(ref p, RCMConfig.ClothBaseArmor + ComputeVariation(stringId, 2), RealArmorMaterial.Cloth);
            }
            else if (looseStraps && Contains(combined, "padded", "padding", "quilted"))
            {
                // Acolchado bajo el arnés: nivel padded coif (15)
                SetNeck(ref p, 15f + ComputeVariation(stringId, 2), RealArmorMaterial.Gambeson);
            }
            else if (HasCapeNeckDedicatedKeywords(combined))
            {
                // Cubre el cuello de verdad (collar, neckguard, hood...) — 60%
                p.NeckArmor = capeArmor * 0.6f;
                p.HasNeckProtection = true;
            }
            else if (HasCapeNeckDrapeKeywords(combined) && !looseStraps)
            {
                // Capa/manto/piel que cae sobre cuello y espalda alta — 30%
                p.NeckArmor = capeArmor * 0.3f;
                p.HasNeckProtection = true;
            }

            // Bevor (placa): cuello minimo de placa, igual que un casco "with Bevor" (55),
            // no el 60% de la capa. Va al final para que el calculo de arriba no lo pise.
            if (Contains(combined, "bevor"))
            {
                p.NeckArmor = Math.Max(p.NeckArmor, 55f + ComputeVariation(combined, 3));
                p.HasNeckProtection = true;
            }

            // Malla en el slot de capa = esclavina/manto, hood o cofia: la malla no se sostiene
            // sola en el hombro, siempre rodea el cuello. Cuello a nivel malla fijo (28), igual
            // que la cofia y el 'mail collar' del cuerpo, no el 60% de la pieza.
            // (Collares/joyas de material malla salen antes, en el bloque de necklace.)
            // Hombreras de placa/escamas con malla: la malla es la que va al cuello → igual.
            // Excepciones (malla que NO rodea el cuello): "Shoulder Pieces" = dos piezas sueltas,
            // "Open" = abierta por delante. Se marcan en los renamers.
            if ((baseMat == RealArmorMaterial.Mail || baseMat == RealArmorMaterial.MailPadded || mailUnderPlate)
                && !Contains(combined, "shoulder pieces", "open"))
            {
                RaiseNeck(ref p, 28f + ComputeVariation(stringId, 3),
                    baseMat == RealArmorMaterial.MailPadded ? RealArmorMaterial.MailPadded : RealArmorMaterial.Mail);
            }

            // Collar de escamas/lamelar alrededor del cuello: cuello a nivel escamas fijo (38),
            // igual que el 'scale neckguard' de los cascos. Fijo, no el 60% de "collar"
            // (en piezas de escamas sobre malla eso daria ~60).
            if (Contains(combined, "scale collar", "lamellar collar"))
            {
                SetNeck(ref p, 38f + ComputeVariation(stringId, 3),
                    Contains(combined, "lamellar collar") ? RealArmorMaterial.Lamellar : RealArmorMaterial.Scale);
            }

            // Collar de placa: cuello a nivel placa fijo (55), igual que el bevor/gorget.
            if (Contains(combined, "plate collar"))
            {
                SetNeck(ref p, 55f + ComputeVariation(stringId, 3), RealArmorMaterial.PlateMedium);
            }

            // Cuero alrededor del cuello bajo las hombreras ("... Over Leather"): cuello minimo
            // a nivel cuero (15), igual que la leather coif. No en arneses ni en una hombrera sola.
            if (Contains(combined, "over leather") && !Contains(combined, "harness", "single"))
            {
                RaiseNeck(ref p, 15f + ComputeVariation(stringId, 2), RealArmorMaterial.LeatherLight);
            }

            // Arnés/hombreras sobre otra defensa que sube al cuello: el cuello es de esa capa.
            // Escamas/lamelar = 38, malla = 28, cuero reforzado/con placas = 22.
            if (Contains(combined, "over scale", "over lamellar"))
            {
                RaiseNeck(ref p, 38f + ComputeVariation(stringId, 3),
                    Contains(combined, "over lamellar") ? RealArmorMaterial.Lamellar : RealArmorMaterial.Scale);
            }
            if (Contains(combined, "over mail"))
            {
                RaiseNeck(ref p, 28f + ComputeVariation(stringId, 3), RealArmorMaterial.Mail);
            }
            if (Contains(combined, "over plated leather", "over reinforced leather"))
            {
                RaiseNeck(ref p, 22f + ComputeVariation(stringId, 2), RealArmorMaterial.LeatherHeavy);
            }

            // Collar de cuero (solo cuello): cuello a nivel cuero fijo (15). Si el nombre visible
            // no nombra hombros, la pieza no protege el hombro (el id puede decir "shoulders").
            if (Contains(combined, "leather collar"))
            {
                SetNeck(ref p, 15f + ComputeVariation(stringId, 2), RealArmorMaterial.LeatherLight);
                string sid = (stringId ?? "").ToLowerInvariant();
                string nameOnly = (sid.Length > 0 && combined.EndsWith(sid))
                    ? combined.Substring(0, combined.Length - sid.Length) : combined;
                if (!Contains(nameOnly, "shoulder", "pauldron", "spaulder", "epaulet")
                    && !HasCapeNeckDrapeKeywords(nameOnly))
                    p.ArmArmor = 0f;
            }

            // Hood/cofia/cowl en el slot de capa: cuello minimo segun material, igual que las
            // cofias de casco (cuero/acolchado 15, tela 8). La malla ya tiene su 28 arriba.
            if (Contains(combined, "hood", "coif", "cowl"))
            {
                float hoodNeck;
                bool paddedHood = Contains(combined, "padded", "padding", "quilted", "gambeson");
                if (baseMat == RealArmorMaterial.LeatherLight || baseMat == RealArmorMaterial.LeatherHeavy
                    || baseMat == RealArmorMaterial.Gambeson || paddedHood)
                    hoodNeck = 15f + ComputeVariation(stringId, 2);
                else if (baseMat == RealArmorMaterial.Cloth)
                    hoodNeck = RCMConfig.ClothBaseArmor + ComputeVariation(stringId, 2);
                else
                    hoodNeck = 0f;
                if (hoodNeck > p.NeckArmor)
                {
                    // Hood de tela acolchada = acolchado; si no, el material de la pieza.
                    SetNeck(ref p, hoodNeck, (paddedHood && baseMat == RealArmorMaterial.Cloth)
                        ? RealArmorMaterial.Gambeson : baseMat);
                }
            }
        }

        /// <summary>Fija el cuello de la pieza y de qué material es esa protección.</summary>
        private static void SetNeck(ref ArmorProfile p, float value, RealArmorMaterial neckMat)
        {
            p.NeckArmor = value;
            p.NeckMaterial = neckMat;
            p.HasNeckProtection = true;
        }

        /// <summary>Sube el cuello si este valor es mayor; si gana, el cuello es de ese material.</summary>
        private static void RaiseNeck(ref ArmorProfile p, float value, RealArmorMaterial neckMat)
        {
            if (value >= p.NeckArmor)
            {
                p.NeckArmor = value;
                p.NeckMaterial = neckMat;
            }
            p.HasNeckProtection = true;
        }

        /// <summary>
        /// Horse harness: covers body, partial head, partial legs.
        /// Keywords like "full", "heavy", "plate" increase coverage.
        /// Horse barding historically covers flanks well, head/legs less.
        /// </summary>
        private static void BuildHorseHarnessProfile(ref ArmorProfile p, string combined, float baseArmor)
        {
            p.BodyArmor = baseArmor;

            // Head coverage — chanfron/head armor for horse
            if (Contains(combined, "chanfron", "chamfron", "full", "heavy", "head",
                         "face", "plated", "cataphract"))
                p.HeadArmor = baseArmor * 0.8f;
            else
                p.HeadArmor = baseArmor * 0.3f; // Minimal head cover

            // Leg coverage — crinet/leg armor for horse
            if (Contains(combined, "full", "heavy", "cataphract", "barded",
                         "leg", "crinet"))
                p.LegArmor = baseArmor * 0.7f;
            else
                p.LegArmor = baseArmor * 0.4f; // Legs less covered

            p.ArmArmor = p.LegArmor; // Horses don't have separate arm/leg distinction
        }

        // =====================================================================
        // MATERIAL DETECTION
        // =====================================================================

        private static RealArmorMaterial DetectMaterial(ArmorComponent.ArmorMaterialTypes engineMat, string combined, bool isHelmet = false, bool isCape = false, bool isHorseHarness = false)
        {
            // RULE: Engine material_type is the AUTHORITATIVE base.
            // Keywords only REFINE within the same category or detect
            // subcategories the engine can't distinguish (lamellar vs plate).
            //
            // A "Plate Helm with Mail Coif" has material_type=Plate → it's PLATE.
            // The "mail coif" part adds a mailBonus via the bonus system, not here.

            switch (engineMat)
            {
                case ArmorComponent.ArmorMaterialTypes.Plate:

                    // True plate — what thickness?
                    // Peto/coraza antigua (bronce, lorica...): nunca gruesa, aunque el id diga
                    // "plate_armor" (battania_brass_plate_armor = coraza de bronce).
                    bool ancientCuirass = Contains(combined, "breastplate", "cuirass")
                        && HasAncientPlateKeywords(combined);
                    if (!ancientCuirass && Contains(combined, "full plate", "heavy plate", "thick plate",
                                                     "gothic", "jupon", "churburg", "churburgh", "milanese",
                                                     "field armor", "field_armor", "plate armor", "plate_armor",
                                                     "plated armor", "plated_armor", "tournament", "knight",
                                                     "hussar", "lorrain", "bhurger"))
                        return RealArmorMaterial.PlateThick;
                    // "harness" = arnés de placa humano. En bardas de caballo el ID suele
                    // llevar "horse_harness" (p.ej. battania_horse_harness_scaled) y no es placa gruesa.
                    // Brigantina "with Arm Harness": el arnés es de los brazos, el torso es brigantina.
                    if (!isCape && !isHorseHarness && Contains(combined, "harness")
                        && !Contains(combined, "brigandine", "coat of plates", "coat_of_plates"))
                        return RealArmorMaterial.PlateThick;

                    // Peto encima de escamas/lamelar: manda la capa de fuera (placa normal).
                    if (!isHelmet && PlateOverScaleUnder(combined) != null)
                        return RealArmorMaterial.PlateMedium;

                    if (Contains(combined, "thin", "light plate"))
                        return RealArmorMaterial.PlateThin;



                    if (!isHelmet && Contains(combined, "lamellar", "lamella", "lamellated", "klivanion",
                "kliba", "birka", "plated vest", "laced", "segmentata",
                "brigandine", "coat of plates", "splint", "plates", "plated"))
                        return RealArmorMaterial.Lamellar;

                    // Engine says Plate — but is it actually lamellar/scale/brigandine?
                    // These are often misclassified as Plate by TaleWorlds
                    if (!isHelmet && Contains(combined, "scale", "scales", "scaled", "serpentine",
                                                                         "dragonscale", "lames", "squamata", "laminar", "fish", "fishscale"))
                        return RealArmorMaterial.Scale;


                    return RealArmorMaterial.PlateMedium;


                case ArmorComponent.ArmorMaterialTypes.Chainmail:
                    // Engine says Chainmail — padded underneath?
                    if (Contains(combined, "padded", "gambeson", "jupon", "lined", "kavadion"))
                        return RealArmorMaterial.MailPadded;
                    return RealArmorMaterial.Mail;

                case ArmorComponent.ArmorMaterialTypes.Leather:
                    // Engine says Leather — hardened/reinforced?
                    if (Contains(combined, "padded", "heavy", "reinforced", "hardened",
                                 "boiled", "studded", "plated"))
                        return RealArmorMaterial.LeatherHeavy;
                    return RealArmorMaterial.LeatherLight;

                case ArmorComponent.ArmorMaterialTypes.Cloth:
                    if (Contains(combined, "gambeson", "jupon", "waffenrock", "aketon", "padded", "quilted",
                                 "arming", "kavadion", "pourpoint"))
                        return RealArmorMaterial.Gambeson;
                    return RealArmorMaterial.Cloth;

                default:
                    // No engine material — fall back to keyword detection
                    // This handles modded items that don't set material_type
                    return DetectMaterialFromKeywords(combined, isHelmet);
            }
        }


        /// <summary>
        /// Fallback: detect material purely from keywords.
        /// Only used when engine material_type is None or missing.
        /// </summary>
        private static RealArmorMaterial DetectMaterialFromKeywords(string combined, bool isHelmet = false)
        {
            if (Contains(combined, "full plate", "heavy plate", "thick plate",
                                             "harness", "gothic", "jupon", "churburg", "churburgh", "milanese", "mordhau",
                                             "field armor", "field_armor", "plate armor", "plate_armor",
                                             "plated armor", "plated_armor", "tournament", "knight",
                                             "hussar", "lorrain", "bhurger"))
                return RealArmorMaterial.PlateThick;
            if (Contains(combined, "plate", "breastplate",  "cuirass", "gauntlet",
                         "greaves", "churburgh"))
                return RealArmorMaterial.PlateMedium;
            if (!isHelmet && Contains(combined, "scale", "scales", "scaled", "serpentine",
                                                 "dragonscale", "lames", "squamata", "laminar", "fish", "fishscale"))
                return RealArmorMaterial.Scale;
            if (!isHelmet && Contains(combined, "lamellar", "lamella", "lamellated", "klivanion",
                                     "kliba", "birka", "plated vest", "laced","segmentata",
                                     "brigandine", "coat of plates", "splint", "plates", "plated"))
                return RealArmorMaterial.Lamellar;
            if (Contains(combined, "mail", "hauberk", "haubergeon", "maille",
                         "chain", "riveted", "chausses", "sabatons"))
                return RealArmorMaterial.Mail;
            if (Contains(combined, "leather", "hide", "rawhide", "boiled"))
                return RealArmorMaterial.LeatherLight;
            if (Contains(combined, "gambeson", "jupon", "waffenrock", "aketon", "padded", "quilted",
                         "arming", "kavadion", "pourpoint"))
                return RealArmorMaterial.Gambeson;
            if (Contains(combined, "cloth", "tunic", "robe", "kaftan",
                         "linen", "wool", "cotton", "silk"))
                return RealArmorMaterial.Cloth;
            return RealArmorMaterial.Cloth;
        }

        private static float DetectMetalModifier(string combined)
        {
            if (Contains(combined, "steel")) return 1.1f;
            if (Contains(combined, "iron")) return 1.0f;
            if (Contains(combined, "bronze")) return 0.95f;
            if (Contains(combined, "brass")) return 0.95f;
            return 1.0f;
        }

        private static float GetMaterialBaseArmor(RealArmorMaterial mat)
        {
            switch (mat)
            {
                case RealArmorMaterial.Cloth: return RCMConfig.ClothBaseArmor;
                case RealArmorMaterial.Gambeson: return RCMConfig.GambesonBaseArmor;
                case RealArmorMaterial.LeatherLight: return RCMConfig.LeatherBaseArmor;
                case RealArmorMaterial.LeatherHeavy: return RCMConfig.LeatherPaddedBaseArmor;
                case RealArmorMaterial.Mail: return RCMConfig.MailBaseArmor;
                case RealArmorMaterial.MailPadded: return RCMConfig.MailPaddedBaseArmor;
                case RealArmorMaterial.Scale: return RCMConfig.ScaleBaseArmor;
                case RealArmorMaterial.Lamellar: return RCMConfig.LamellarBaseArmor;
                case RealArmorMaterial.PlateThin: return RCMConfig.PlateThinBaseArmor;
                case RealArmorMaterial.PlateMedium: return RCMConfig.PlateMediumBaseArmor;
                case RealArmorMaterial.PlateThick: return RCMConfig.PlateThickBaseArmor;
                default: return RCMConfig.ClothBaseArmor;
            }
        }

        private static ArmorQuality DetectQuality(string combined)
        {
            if (HasBadKeywords(combined)) return ArmorQuality.Low;
            if (Contains(combined, "lordly", "legendary", "masterwork", "elite",
                         "fian", "warlord", "royal")) return ArmorQuality.Elite;
            if (HasQualityKeywords(combined)) return ArmorQuality.High;
            return ArmorQuality.Normal;
        }

        // =====================================================================
        // UTILITY
        // =====================================================================

        /// <summary>
        /// Cascos de placa bajomedievales (s. XIV-XV, acero más duro) → Heavy Plate.
        /// La lista de DetectMaterial es de armaduras de cuerpo y no los detecta.
        /// Solo tipos que no existen antes de ~1330: NO usar palabras genéricas
        /// (great helm, visor, faceplate, flat top, kettle...) que también nombran
        /// cascos más antiguos en vanilla y otros mods. La cobertura de cara se
        /// calcula aparte (FaceCoverage) y no influye en el material.
        /// </summary>
        private static bool IsLateMedievalPlateHelmet(string combined, string lowerId)
        {
            // munition = calidad barata de producción en masa; scale/tegulated = escamas
            // o placas solapadas; skullcap = casquete simple. Se revisa ANTES que los tipos.
            if (Contains(combined, "munition", "scale", "tegulated", "skullcap"))
                return false;

            if (Contains(combined, "bascinet", "barbute", "armet", "sallet", "hounskull",
                                   "klappvisor", "pigface", "eisenhut", "einsenhut", "burgonet",
                                   "bevor", "frogmouth", "sugarloaf"))
                return true;

            // Ben's Armory (prefijo "bb_", ningún otro mod lo usa): todo es s. XIV-XV,
            // incluye greathelms y kettles cuyos nombres genéricos no se pueden usar arriba.
            return lowerId.StartsWith("bb_", StringComparison.Ordinal);
        }

        /// <summary>
        /// Coraza o peto de placa que cuenta como full plate (base de placa gruesa).
        /// Excluye cuirasses antiguas (helénica, romana, musculata...) y las de lamelar/escamas.
        /// Un peto "over scale/lamellar" es estilo imperial antiguo: placa normal, no gruesa.
        /// </summary>
        private static bool IsFullPlateCuirassOrBreastplate(string combined)
        {
            // Estilo antiguo (sirve para "cuirass" y "breastplate"): placa normal, no gruesa.
            // El bronce siempre es antigüedad; "brass" no (EBA lo usa en adornos de petos del s. XV).
            if (HasAncientPlateKeywords(combined))
                return false;
            bool isCuirassFullPlate = Contains(combined, "cuirass")
                && !Contains(combined, "lamellar", "scale");
            bool isBreastplateFullPlate = Contains(combined, "breastplate")
                && !Contains(combined, "lamellar", "birka", "scale");
            return isCuirassFullPlate || isBreastplateFullPlate;
        }

        private static bool HasAncientPlateKeywords(string c)
        {
            return Contains(c, "hellenic", "italic", "roman", "segmentata", "musculata", "muscle",
                "lorica", "thorax", "hoplite", "greek", "legion", "bronze", "archaic");
        }

        /// <summary>
        /// Peto/coraza ENCIMA de escamas o lamelar ("Imperial Breastplate Over Brass Scale"):
        /// lo de antes de " over " es la capa de fuera. Devuelve lo de debajo, o null.
        /// </summary>
        private static string PlateOverScaleUnder(string combined)
        {
            int i = combined.IndexOf(" over ", StringComparison.Ordinal);
            if (i < 0) return null;
            string top = combined.Substring(0, i);
            string under = combined.Substring(i + 6);
            if (Contains(top, "breastplate", "cuirass")
                && !Contains(top, "scale", "lamellar", "lamella")
                && Contains(under, "scale", "lamellar", "lamella"))
                return under;
            return null;
        }

        private static bool IsBare(string combined)
        {
            return Contains(combined, "bare_torso", "bare torso", "bare chest",
                            "naked", "topless", "shirtless", "bikini", "trunks",
                            "braccae", "trews");
        }

        private static int ComputeVariation(string stringId, int range)
        {
            if (string.IsNullOrEmpty(stringId) || range <= 0) return 0;
            int hash = 0;
            for (int i = 0; i < stringId.Length; i++)
                hash = hash * 31 + stringId[i];
            return (Math.Abs(hash) % (2 * range + 1)) - range;
        }

        internal static string GetDefaultName(ItemObject item)
        {
            if (item?.Name == null) return "";
            string raw = item.Name.Value;
            if (string.IsNullOrEmpty(raw)) return "";
            // Strip localization prefix: "{=abc123}English Name" → "English Name"
            if (raw.Length > 2 && raw[0] == '{' && raw[1] == '=')
            {
                int close = raw.IndexOf('}');
                if (close >= 0 && close + 1 < raw.Length)
                    return raw.Substring(close + 1);
            }
            return raw;
        }

        private static bool Contains(string text, params string[] keywords)
        {
            for (int i = 0; i < keywords.Length; i++)
                if (text.IndexOf(keywords[i], StringComparison.Ordinal) >= 0)
                    return true;
            return false;
        }
    }
}