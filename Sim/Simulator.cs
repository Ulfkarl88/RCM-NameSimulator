using System.Globalization;
using System.Text;
using System.Xml.Linq;
using RCM;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace RcmSim
{
    /// <summary>Datos de entrada de un item, como en su XML.</summary>
    public class ItemInput
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public ItemObject.ItemTypeEnum Type { get; set; } = ItemObject.ItemTypeEnum.BodyArmor;
        public ArmorComponent.ArmorMaterialTypes Material { get; set; } = ArmorComponent.ArmorMaterialTypes.Chainmail;
        public int HeadArmor { get; set; }
        public int BodyArmor { get; set; }
        public int ArmArmor { get; set; }
        public int LegArmor { get; set; }
        public bool CoversHands { get; set; }

        public ItemInput Clone() => (ItemInput)MemberwiseClone();
    }

    public record TooltipLine(string Label, string Value, string Hint);

    /// <summary>Un dato del perfil, para comparar dos perfiles.</summary>
    public record Fact(string Label, string Text, float? Num);

    public record FactChange(string Label, string Before, string After, int Direction);

    /// <param name="AlsoInOther">La palabra tambien esta en el id (o en el nombre, si es del id):
    /// quitarla de un sitio no cambia nada porque el otro ya la aporta.</param>
    public record WordEffect(string Word, bool FromId, List<FactChange> Changes, bool AlsoInOther);

    public static class Simulator
    {
        public static readonly ItemObject.ItemTypeEnum[] ArmorTypes =
        {
            ItemObject.ItemTypeEnum.HeadArmor,
            ItemObject.ItemTypeEnum.BodyArmor,
            ItemObject.ItemTypeEnum.HandArmor,
            ItemObject.ItemTypeEnum.LegArmor,
            ItemObject.ItemTypeEnum.Cape,
            ItemObject.ItemTypeEnum.HorseHarness
        };

        public static string TypeLabel(ItemObject.ItemTypeEnum t) => t switch
        {
            ItemObject.ItemTypeEnum.HeadArmor => "Helmet (HeadArmor)",
            ItemObject.ItemTypeEnum.BodyArmor => "Body (BodyArmor)",
            ItemObject.ItemTypeEnum.HandArmor => "Gloves (HandArmor)",
            ItemObject.ItemTypeEnum.LegArmor => "Legs (LegArmor)",
            ItemObject.ItemTypeEnum.Cape => "Cape / shoulders (Cape)",
            ItemObject.ItemTypeEnum.HorseHarness => "Horse barding (HorseHarness)",
            _ => t.ToString()
        };

        // =================================================================
        // CLASIFICACION (clasificador real del mod)
        // =================================================================

        public static ArmorProfile Classify(ItemInput input)
        {
            var mask = SkinMask.NoneVisible;
            if (!input.CoversHands) mask |= SkinMask.HandsVisible;

            var item = new ItemObject
            {
                StringId = input.Id ?? "",
                Name = new TextObject(input.Name ?? ""),
                ItemType = input.Type,
                ArmorComponent = new ArmorComponent
                {
                    HeadArmor = input.HeadArmor,
                    BodyArmor = input.BodyArmor,
                    ArmArmor = input.ArmArmor,
                    LegArmor = input.LegArmor,
                    MaterialType = input.Material,
                    MeshesMask = mask
                }
            };
            // La cache del clasificador usa GetHashCode del item: se vacia antes de
            // cada calculo para que un objeto nuevo nunca reciba un perfil viejo.
            MaterialClassifier.Initialize();
            return MaterialClassifier.ClassifyItem(item);
        }

        // =================================================================
        // TOOLTIP (mismas lineas que ArmorTooltipPatch, modo numeros = el defecto)
        // =================================================================

        public static List<TooltipLine> Tooltip(ItemInput input, ArmorProfile p)
        {
            var lines = new List<TooltipLine>();
            lines.Add(new TooltipLine("Armor Type:", MaterialName(p.Material), null));
            string layers = string.Join(", ", Layers(p));
            if (layers.Length > 0)
                lines.Add(new TooltipLine("Layers:", layers, null));

            switch (input.Type)
            {
                case ItemObject.ItemTypeEnum.HeadArmor:
                    lines.Add(Rated("Protection:", p.HeadArmor));
                    lines.Add(FaceLine(p));
                    lines.Add(NeckLine(p));
                    lines.Add(StopsLine(input, p));
                    break;
                case ItemObject.ItemTypeEnum.BodyArmor:
                    lines.Add(Rated("Protection:", p.BodyArmor));
                    lines.Add(StopsLine(input, p));
                    break;
                case ItemObject.ItemTypeEnum.HandArmor:
                    lines.Add(Rated("Protection:", p.ArmArmor));
                    lines.Add(StopsLine(input, p));
                    break;
                case ItemObject.ItemTypeEnum.LegArmor:
                    lines.Add(Rated("Protection:", p.LegArmor));
                    lines.Add(StopsLine(input, p));
                    break;
                case ItemObject.ItemTypeEnum.Cape:
                    lines.Add(p.ArmArmor <= 0f
                        ? new TooltipLine("Shoulder Defense:", "None", null)
                        : Rated("Shoulder Defense:", p.BodyArmor));
                    lines.Add(NeckLine(p));
                    if (p.FaceCoverage > 0f) lines.Add(FaceLine(p));
                    lines.Add(StopsLine(input, p));
                    break;
                case ItemObject.ItemTypeEnum.HorseHarness:
                    lines.Add(Rated("Protection:", p.BodyArmor));
                    break;
            }
            return lines;
        }

        private static TooltipLine Rated(string label, float v)
            => new TooltipLine(label, F0(v), ProtectionRating(v));

        private static TooltipLine FaceLine(ArmorProfile p)
        {
            float fc = p.FaceCoverage;
            return new TooltipLine("Face Defense:", fc > 0f ? $"{F0(fc * 100f)}%" : "None", FaceCoverageDesc(fc));
        }

        private static TooltipLine NeckLine(ArmorProfile p)
        {
            bool exposed = !p.HasNeckProtection || p.NeckArmor <= 0f;
            return new TooltipLine("Neck Defense:", exposed ? "None" : F0(p.NeckArmor), NeckCoverageDesc(p));
        }

        private static TooltipLine StopsLine(ItemInput input, ArmorProfile p)
        {
            int cut = BlockedPercent(input, p, DamageTypes.Cut);
            int pierce = BlockedPercent(input, p, DamageTypes.Pierce);
            int blunt = BlockedPercent(input, p, DamageTypes.Blunt);
            return new TooltipLine("Stops:", $"Cut {cut}% · Pierce {pierce}% · Blunt {blunt}%", null);
        }

        private enum DamageTypes { Cut, Pierce, Blunt }

        private static float MainZoneArmor(ItemInput input, ArmorProfile p)
        {
            switch (input.Type)
            {
                case ItemObject.ItemTypeEnum.HeadArmor: return p.HeadArmor;
                case ItemObject.ItemTypeEnum.BodyArmor: return p.BodyArmor;
                case ItemObject.ItemTypeEnum.HandArmor: return p.ArmArmor;
                case ItemObject.ItemTypeEnum.LegArmor: return p.LegArmor;
                case ItemObject.ItemTypeEnum.Cape: return p.ArmArmor > 0f ? p.ArmArmor : p.NeckArmor;
                default: return 0f;
            }
        }

        // Misma formula que ArmorTooltipPatch.BlockedFraction.
        private static float BlockedFraction(ItemInput input, ArmorProfile p, DamageTypes dt)
        {
            float armor = MainZoneArmor(input, p);
            if (armor <= 0f || p.Material == RealArmorMaterial.None) return 0f;

            float pen = dt switch
            {
                DamageTypes.Cut => RcmFromDamagepatch.GetCutPen(p.Material),
                DamageTypes.Pierce => RcmFromDamagepatch.GetPiercePen(p.Material),
                _ => RcmFromDamagepatch.GetBluntPen(p.Material)
            };
            float armorEfficiency = Math.Min(armor / (armor + 20f), 0.85f);
            if (dt == DamageTypes.Blunt && input.Type == ItemObject.ItemTypeEnum.HeadArmor)
            {
                bool isRigid = p.Material == RealArmorMaterial.PlateThin
                    || p.Material == RealArmorMaterial.PlateMedium
                    || p.Material == RealArmorMaterial.PlateThick
                    || p.Material == RealArmorMaterial.Scale
                    || p.Material == RealArmorMaterial.Lamellar;
                armorEfficiency *= isRigid ? RCMConfig.MaceVsHelmet : RCMConfig.MaceVsHelmet * 0.25f;
            }
            float blocked = 1f - pen * (1f - armorEfficiency);
            return Math.Max(0f, Math.Min(1f, blocked));
        }

        private static int BlockedPercent(ItemInput input, ArmorProfile p, DamageTypes dt)
            => (int)Math.Floor(BlockedFraction(input, p, dt) * 100f);

        // --- Textos (copias de ArmorTooltipPatch) ---

        public static string MaterialName(RealArmorMaterial mat) => mat switch
        {
            RealArmorMaterial.Cloth => "Cloth",
            RealArmorMaterial.Gambeson => "Gambeson",
            RealArmorMaterial.LeatherLight => "Leather",
            RealArmorMaterial.LeatherHeavy => "Hardened Leather",
            RealArmorMaterial.Mail => "Chainmail",
            RealArmorMaterial.MailPadded => "Padded Chainmail",
            RealArmorMaterial.Scale => "Scale",
            RealArmorMaterial.Lamellar => "Lamellar",
            RealArmorMaterial.PlateThin => "Light Plate",
            RealArmorMaterial.PlateMedium => "Plate",
            RealArmorMaterial.PlateThick => "Heavy Plate",
            _ => "Unknown"
        };

        public static List<string> Layers(ArmorProfile p)
        {
            var flags = p.Layers;
            var layers = new List<string>();
            if ((flags & ArmorLayers.DoubleMail) != 0) layers.Add("Double Mail");
            else if ((flags & ArmorLayers.Mail) != 0) layers.Add("Mail Lining");
            if ((flags & ArmorLayers.Plates) != 0) layers.Add("Plates");
            if ((flags & ArmorLayers.Padding) != 0) layers.Add("Padding");
            if ((flags & ArmorLayers.Leather) != 0) layers.Add("Leather");
            if ((flags & ArmorLayers.Fur) != 0) layers.Add("Fur");
            if ((flags & ArmorLayers.Wool) != 0) layers.Add("Wool");
            return layers;
        }

        private static string ProtectionRating(float armor)
        {
            if (armor <= 15f) return "Minimal";
            if (armor <= 30f) return "Light";
            if (armor <= 50f) return "Moderate";
            if (armor <= 75f) return "Good";
            if (armor <= 100f) return "Strong";
            if (armor <= 135f) return "Heavy";
            return "Exceptional";
        }

        private static string FaceCoverageDesc(float fc)
        {
            if (fc >= 0.85f) return "Excellent";
            if (fc >= 0.45f) return "Good";
            if (fc >= 0.25f) return "Moderate";
            if (fc >= 0.15f) return "Light";
            if (fc > 0f) return "Minimal";
            return "Exposed";
        }

        private static string NeckCoverageDesc(ArmorProfile p)
        {
            if (!p.HasNeckProtection || p.NeckArmor <= 0f) return "Exposed";
            if (p.NeckArmor >= 45f) return "Excellent";
            if (p.NeckArmor >= 28f) return "Good";
            if (p.NeckArmor >= 15f) return "Moderate";
            if (p.NeckArmor >= 8f) return "Light";
            return "Minimal";
        }

        private static string F0(float v) => v.ToString("F0", CultureInfo.InvariantCulture);

        // =================================================================
        // DATOS DE COMBATE (lo que el tooltip no muestra pero el combate usa)
        // =================================================================

        public static List<Fact> Facts(ItemInput input, ArmorProfile p)
        {
            var f = new List<Fact>();
            void Num(string label, float v) => f.Add(new Fact(label, F0(v), v));
            void Pct(string label, float v) => f.Add(new Fact(label, F0(v * 100f) + "%", v * 100f));
            void Flag(string label, bool v) => f.Add(new Fact(label, v ? "Yes" : "No", null));
            void Text(string label, string v) => f.Add(new Fact(label, v, null));

            Text("Material", MaterialName(p.Material));
            Text("Layers", Layers(p).Count > 0 ? string.Join(", ", Layers(p)) : "None");

            switch (input.Type)
            {
                case ItemObject.ItemTypeEnum.HeadArmor:
                    Num("Head", p.HeadArmor);
                    Pct("Face coverage", p.FaceCoverage);
                    Num("Face", p.FaceArmor);
                    Num("Neck", p.HasNeckProtection ? p.NeckArmor : 0f);
                    Text("Neck material", NeckMat(p));
                    Num("Nape (from behind)", p.NapeArmor);
                    Text("Nape material", p.NapeMaterial == RealArmorMaterial.None ? "Same as helmet" : MaterialName(p.NapeMaterial));
                    break;
                case ItemObject.ItemTypeEnum.BodyArmor:
                    Num("Body", p.BodyArmor);
                    Num("Arms", p.ArmArmor);
                    Pct("Arm coverage", p.ArmCoverage);
                    Num("Legs", p.LegArmor);
                    Pct("Leg coverage", p.LegCoverage);
                    Num("Neck", p.HasNeckProtection ? p.NeckArmor : 0f);
                    Flag("Front only (no backplate)", p.FrontOnly);
                    Flag("Long mail under (reaches forearm)", p.LongMailUnder);
                    Flag("Besagews (armpit)", p.HasBesagews);
                    break;
                case ItemObject.ItemTypeEnum.HandArmor:
                    Num("Arms", p.ArmArmor);
                    Pct("Arm coverage", p.ArmCoverage);
                    Flag("Covers hands", p.CoversHands);
                    Flag("Forearm only (vambraces)", p.ForearmOnly);
                    break;
                case ItemObject.ItemTypeEnum.LegArmor:
                    Num("Legs", p.LegArmor);
                    Pct("Leg coverage", p.LegCoverage);
                    break;
                case ItemObject.ItemTypeEnum.Cape:
                    Num("Shoulder piece armor", p.BodyArmor);
                    Num("Upper arm", p.ArmArmor);
                    Flag("Shoulder piece (pauldron)", p.ShoulderPiece);
                    Num("Neck", p.HasNeckProtection ? p.NeckArmor : 0f);
                    Text("Neck material", NeckMat(p));
                    Pct("Face coverage", p.FaceCoverage);
                    Flag("Besagews (armpit)", p.HasBesagews);
                    break;
                case ItemObject.ItemTypeEnum.HorseHarness:
                    Num("Barding", p.BodyArmor);
                    break;
            }
            return f;
        }

        private static string NeckMat(ArmorProfile p)
        {
            if (!p.HasNeckProtection || p.NeckArmor <= 0f) return "—";
            return MaterialName(p.NeckMaterial == RealArmorMaterial.None ? p.Material : p.NeckMaterial);
        }

        /// <summary>Diferencias entre dos listas de datos (antes → despues).</summary>
        public static List<FactChange> Diff(List<Fact> before, List<Fact> after)
        {
            var changes = new List<FactChange>();
            foreach (var a in after)
            {
                var b = before.FirstOrDefault(x => x.Label == a.Label);
                if (b == null || b.Text == a.Text) continue;
                int dir = 0;
                if (a.Num.HasValue && b.Num.HasValue) dir = Math.Sign(a.Num.Value - b.Num.Value);
                changes.Add(new FactChange(a.Label, b.Text, a.Text, dir));
            }
            return changes;
        }

        // =================================================================
        // EFECTO DE CADA PALABRA
        // El clasificador mira el texto "nombre + id". Para saber que hace una palabra,
        // se cambia por relleno sin significado y se recalcula. Parte de los numeros
        // (variacion aleatoria fija por item) dependen del texto exacto: varios rellenos
        // distintos dan el margen de esa variacion, y solo se cuenta lo que sale de el.
        // =================================================================

        // "qx1".."qx16": sin significado para el clasificador, y el numero final hace que la
        // variacion (hash del texto) recorra todos sus valores posibles.
        private static readonly string[] Fillers =
            Enumerable.Range(1, 16).Select(n => "qx" + n).ToArray();

        public static List<WordEffect> WordEffects(ItemInput input)
        {
            var result = new List<WordEffect>();
            var baseFacts = Facts(input, Classify(input));

            string[] nameWords = (input.Name ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < nameWords.Length; i++)
            {
                int idx = i;
                var changes = EffectOf(baseFacts, f =>
                {
                    var copy = input.Clone();
                    var w = (string[])nameWords.Clone();
                    w[idx] = f;
                    copy.Name = string.Join(" ", w);
                    return copy;
                }, input);
                result.Add(new WordEffect(nameWords[i], false, changes,
                    Contains(input.Id, nameWords[i])));
            }

            string[] idParts = (input.Id ?? "").Split('_', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < idParts.Length; i++)
            {
                int idx = i;
                var changes = EffectOf(baseFacts, f =>
                {
                    var copy = input.Clone();
                    var w = (string[])idParts.Clone();
                    w[idx] = f;
                    copy.Id = string.Join("_", w);
                    return copy;
                }, input);
                result.Add(new WordEffect(idParts[i], true, changes,
                    Contains(input.Name, idParts[i])));
            }
            return result;
        }

        private static bool Contains(string text, string word)
            => word.Length > 2 && (text ?? "").IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;

        private static List<FactChange> EffectOf(List<Fact> withWord, Func<string, ItemInput> replace, ItemInput input)
        {
            var samples = Fillers.Select(f => Facts(input, Classify(replace(f)))).ToList();
            return Compare(withWord, samples);
        }

        /// <summary>Lo que cambia "withWord" respecto a las muestras de relleno, fuera del margen de variacion.</summary>
        private static List<FactChange> Compare(List<Fact> withWord, List<List<Fact>> samples)
        {
            var changes = new List<FactChange>();
            foreach (var w in withWord)
            {
                var vals = samples.Select(s => s.FirstOrDefault(x => x.Label == w.Label)).Where(x => x != null).ToList();
                if (vals.Count == 0) continue;

                if (w.Num.HasValue && vals.All(v => v.Num.HasValue))
                {
                    float min = vals.Min(v => v.Num.Value), max = vals.Max(v => v.Num.Value);
                    if (w.Num.Value >= min - 1.5f && w.Num.Value <= max + 1.5f) continue;
                    var sorted = vals.Select(v => v.Num.Value).OrderBy(v => v).ToList();
                    float median = sorted[sorted.Count / 2];
                    string before = Math.Abs(max - min) < 0.5f ? F0(median) : $"~{F0(median)}";
                    // Porcentajes conservan el simbolo
                    if (w.Text.EndsWith("%")) before += "%";
                    if (before.TrimStart('~') == w.Text) continue; // mismo numero redondeado
                    changes.Add(new FactChange(w.Label, before, w.Text, Math.Sign(w.Num.Value - median)));
                }
                else
                {
                    // Texto: solo cuenta si todos los rellenos coinciden entre si y difieren de la palabra
                    string first = vals[0].Text;
                    if (vals.All(v => v.Text == first) && first != w.Text)
                        changes.Add(new FactChange(w.Label, first, w.Text, 0));
                }
            }
            return changes;
        }

        // =================================================================
        // BUSCADOR DE PALABRAS
        // Prueba cada palabra clave del clasificador (RcmKeywords, generada del codigo del
        // mod) AÑADIDA al nombre actual, y agrupa lo que consigue. Todo se calcula con el
        // clasificador real: si una palabra aparece, es porque de verdad lo hace.
        // =================================================================

        public record Suggestion(string Word, string Value);
        public record Goal(string Label, string Target, List<Suggestion> Words);

        /// <summary>
        /// Donde va una palabra nueva en el nombre: "over ..."/"with ..." al final, el resto
        /// delante (adjetivos: "Boiled Leather Gloves"). Suggest prueba cada palabra en esta
        /// misma posicion, asi la sugerencia mostrada es exactamente lo que pasa al pulsarla.
        /// </summary>
        public static string PlaceWord(string name, string word)
        {
            name = (name ?? "").Trim();
            var nice = string.Join(" ", word.Split(' ').Select(p => p.Length > 0 ? char.ToUpperInvariant(p[0]) + p[1..] : p));
            bool atEnd = word.StartsWith("over ") || word.StartsWith("with ") || word.StartsWith("and ");
            return (atEnd ? name + " " + nice : nice + " " + name).Trim();
        }

        public static List<Goal> Suggest(ItemInput input)
        {
            ItemInput With(string extra)
            {
                var c = input.Clone();
                c.Name = PlaceWord(input.Name, extra);
                return c;
            }
            var samples = Fillers.Select(f => Facts(input, Classify(With(f)))).ToList();
            var current = (input.Name ?? "").ToLowerInvariant();
            var goals = new Dictionary<string, Goal>();

            foreach (var word in RcmKeywords.All)
            {
                if (current.Contains(word)) continue; // ya esta en el nombre
                var changes = Compare(Facts(input, Classify(With(word))), samples);
                foreach (var c in changes)
                {
                    // Texto y porcentajes: objetivo = valor final. Numeros: mas / menos.
                    bool byValue = !c.After.Any(char.IsDigit) || c.After.EndsWith("%");
                    string target = byValue ? c.After : (c.Direction > 0 ? "more" : "less");
                    string key = c.Label + "|" + target;
                    if (!goals.TryGetValue(key, out var g))
                        goals[key] = g = new Goal(c.Label, target, new List<Suggestion>());
                    g.Words.Add(new Suggestion(word, byValue ? null : c.After));
                }
            }
            foreach (var g in goals.Values)
            {
                // Frases que solo funcionan por contener otra palabra de la lista sobran
                // ("heavy plate" ya funciona por "heavy").
                g.Words.RemoveAll(w => g.Words.Any(o => o != w && o.Word.Length < w.Word.Length && w.Word.Contains(o.Word)));
                g.Words.Sort((a, b) => a.Word.Length.CompareTo(b.Word.Length));
            }
            return goals.Values.OrderBy(g => g.Label).ThenBy(g => g.Target).ToList();
        }

        // =================================================================
        // XML: leer un <Item> pegado y generar la plantilla del renombrador
        // =================================================================

        public static ItemInput ParseItemXml(string xml, out string error)
        {
            error = null;
            try
            {
                var el = XElement.Parse(xml.Trim());
                if (el.Name.LocalName != "Item")
                    el = el.Descendants().FirstOrDefault(e => e.Name.LocalName == "Item");
                if (el == null) { error = "No <Item> element found."; return null; }

                var input = new ItemInput
                {
                    Id = (string)el.Attribute("id") ?? "",
                    Name = new TextObject((string)el.Attribute("name") ?? "").ToString()
                };
                string type = (string)el.Attribute("Type") ?? "";
                if (!Enum.TryParse(type, out ItemObject.ItemTypeEnum t) || !ArmorTypes.Contains(t))
                { error = $"Type=\"{type}\" is not an armor type."; return null; }
                input.Type = t;

                var armor = el.Descendants().FirstOrDefault(e => e.Name.LocalName == "Armor");
                if (armor == null) { error = "No <Armor> element found inside the item."; return null; }

                int Int(string attr) => int.TryParse((string)armor.Attribute(attr), out int v) ? v : 0;
                input.HeadArmor = Int("head_armor");
                input.BodyArmor = Int("body_armor");
                input.ArmArmor = Int("arm_armor");
                input.LegArmor = Int("leg_armor");

                // Igual que el juego: material_type ausente = None; covers_hands ausente = false
                string mat = (string)armor.Attribute("material_type");
                input.Material = mat != null && Enum.TryParse(mat, out ArmorComponent.ArmorMaterialTypes m)
                    ? m : ArmorComponent.ArmorMaterialTypes.None;
                input.CoversHands = bool.TryParse((string)armor.Attribute("covers_hands"), out bool ch) && ch;
                return input;
            }
            catch (Exception ex)
            {
                error = "Could not read the XML: " + ex.Message;
                return null;
            }
        }

        /// <summary>Plantilla con el mismo formato que los renombradores de RCM.</summary>
        public static string XsltTemplate(string id, string name)
        {
            var sb = new StringBuilder();
            sb.Append("\t<xsl:template match=\"Item[@id='").Append(id).Append("']/@name\">\n");
            sb.Append("\t\t<xsl:attribute name=\"name\">").Append(EscapeText(name)).Append("</xsl:attribute>\n");
            sb.Append("\t</xsl:template>");
            return sb.ToString();
        }

        private static string EscapeText(string s) => (s ?? "")
            .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

        /// <summary>Ids de Bannerlord: letras, numeros, _ - . (nada que rompa el XPath).</summary>
        public static bool IsValidId(string id)
            => !string.IsNullOrEmpty(id) && id.All(c => char.IsAsciiLetterOrDigit(c) || c == '_' || c == '-' || c == '.');
    }
}
