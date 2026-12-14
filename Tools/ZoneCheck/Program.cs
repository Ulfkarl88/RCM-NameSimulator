using System.Reflection;
using System.Xml.Linq;
using RCM;
using RcmSim;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

// Carpeta del juego (argumento opcional)
string game = args.Length > 0 ? args[0] : @"C:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord";
string gameBin = Path.Combine(game, "bin", "Win64_Shipping_Client");
string modDll = Path.Combine(game, "Modules", "Realistic Combat Mod", "bin", "Win64_Shipping_Client", "RealisticCombatMod.dll");

// Las dependencias del mod (DLL de TaleWorlds, Harmony) se buscan en el juego.
AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
{
    string file = new AssemblyName(e.Name).Name + ".dll";
    foreach (var dir in new[] { gameBin, Path.Combine(game, "Modules", "Bannerlord.Harmony", "bin", "Win64_Shipping_Client") })
    {
        string p = Path.Combine(dir, file);
        if (File.Exists(p)) return Assembly.LoadFrom(p);
    }
    return null;
};

Console.WriteLine($"Mod DLL: {modDll}  ({File.GetLastWriteTime(modDll):yyyy-MM-dd HH:mm})");
var mod = Assembly.LoadFrom(modDll);
var patch = mod.GetType("RCM.DamageCalculationPatch", true);
var setType = mod.GetType("RCM.MaterialClassifier+AgentArmorSet", true);
var profType = mod.GetType("RCM.ArmorProfile", true);
var bodyPartType = patch.GetMethod("LimbArmor", BindingFlags.Static | BindingFlags.NonPublic).GetParameters()[1].ParameterType;
var segType = mod.GetType("RCM.DamageCalculationPatch+LimbSegment", true);
const BindingFlags SF = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

// ---- Corpus: armaduras de todos los mods instalados ----
var items = new List<ItemInput>();
foreach (var file in Directory.EnumerateFiles(Path.Combine(game, "Modules"), "*.xml", SearchOption.AllDirectories))
{
    if (!file.Contains("ModuleData")) continue;
    string text;
    try { text = File.ReadAllText(file); } catch { continue; }
    if (!text.Contains("Armor")) continue;
    XDocument doc;
    try { doc = XDocument.Parse(text); } catch { continue; }
    foreach (var el in doc.Descendants().Where(e => e.Name.LocalName == "Item"))
    {
        var it = Simulator.ParseItemXml(el.ToString(), out _);
        if (it != null) items.Add(it);
    }
}
Console.WriteLine($"Armaduras leídas: {items.Count}");
var byType = items.GroupBy(i => i.Type).ToDictionary(g => g.Key, g => g.ToList());
ArmorProfile Pick(Random r, ItemObject.ItemTypeEnum t)
{
    if (!byType.TryGetValue(t, out var list) || r.NextDouble() < 0.2) return default;
    return Simulator.Classify(list[r.Next(list.Count)]);
}

// ---- Convertir el conjunto de la web al tipo del mod (mismos campos por nombre) ----
object ToMod(object local, Type modType)
{
    object o = Activator.CreateInstance(modType);
    foreach (var f in local.GetType().GetFields())
    {
        var mf = modType.GetField(f.Name);
        if (mf == null) throw new Exception($"Campo {f.Name} no existe en el mod ({modType.Name})");
        object v = f.GetValue(local);
        if (f.FieldType == typeof(ArmorProfile)) v = ToMod(v, profType);
        else if (f.FieldType.IsEnum) v = Enum.ToObject(mf.FieldType, Convert.ToInt32(v));
        mf.SetValue(o, v);
    }
    return o;
}

object CallMod(string name, params object[] a) => patch.GetMethod(name, SF).Invoke(null, a);
string Norm(object v) => v is float f ? f.ToString("F3") : v is Enum ? Convert.ToInt32(v).ToString() : v?.ToString();

int checks = 0, fails = 0;
void Same(string what, object local, object original, MaterialClassifier.AgentArmorSet set)
{
    checks++;
    if (Norm(local) == Norm(original)) return;
    if (++fails <= 15)
        Console.WriteLine($"DIFERENCIA {what}: web={local} mod={original}  body={set.Body.Material} cape={set.Cape.Material}");
}

void Out2(string name, MaterialClassifier.AgentArmorSet set, object modSet, Func<(float, RealArmorMaterial)> local, params object[] extra)
{
    var (la, lm) = local();
    var a = new object[] { modSet }.Concat(extra).Concat(new object[] { 0f, null }).ToArray();
    patch.GetMethod(name, SF).Invoke(null, a);
    Same(name + " armor", la, a[^2], set);
    Same(name + " material", lm, a[^1], set);
}

var rnd = new Random(12345);
int sets = 20000;
for (int n = 0; n < sets; n++)
{
    var set = new MaterialClassifier.AgentArmorSet
    {
        Head = Pick(rnd, ItemObject.ItemTypeEnum.HeadArmor),
        Body = Pick(rnd, ItemObject.ItemTypeEnum.BodyArmor),
        Hands = Pick(rnd, ItemObject.ItemTypeEnum.HandArmor),
        Legs = Pick(rnd, ItemObject.ItemTypeEnum.LegArmor),
        Cape = Pick(rnd, ItemObject.ItemTypeEnum.Cape),
        IsValid = true
    };
    object m = ToMod(set, setType);

    foreach (var (bp, segs) in new[] {
        (BoneBodyPartType.ArmLeft, new[] { RcmFromDamagepatch.LimbSegment.Upper, RcmFromDamagepatch.LimbSegment.Forearm, RcmFromDamagepatch.LimbSegment.Hand, RcmFromDamagepatch.LimbSegment.Unknown }),
        (BoneBodyPartType.Legs, new[] { RcmFromDamagepatch.LimbSegment.Upper, RcmFromDamagepatch.LimbSegment.Calf, RcmFromDamagepatch.LimbSegment.Foot, RcmFromDamagepatch.LimbSegment.Unknown }) })
    {
        foreach (var seg in segs)
        {
            object mbp = Enum.ToObject(bodyPartType, (int)bp), mseg = Enum.ToObject(segType, (int)seg);
            Same($"LimbArmor {bp}/{seg}", RcmFromDamagepatch.LimbArmor(set, bp, seg), CallMod("LimbArmor", m, mbp, mseg), set);
            Same($"LimbMaterial {bp}/{seg}", RcmFromDamagepatch.LimbMaterial(set, bp, seg), CallMod("LimbMaterial", m, mbp, mseg), set);
        }
    }
    Same("ShoulderArmor", RcmFromDamagepatch.ShoulderArmor(set), CallMod("ShoulderArmor", m), set);
    Same("ShoulderMaterial", RcmFromDamagepatch.ShoulderMaterial(set), CallMod("ShoulderMaterial", m), set);
    foreach (bool rear in new[] { false, true })
    {
        Out2("TorsoLayer", set, m, () => { RcmFromDamagepatch.TorsoLayer(set, rear, out float a, out var mt); return (a, mt); }, rear);
        foreach (bool missile in new[] { false, true })
            Same($"NeckHitMaterial rear={rear} missile={missile}", RcmFromDamagepatch.NeckHitMaterial(set, rear, missile), CallMod("NeckHitMaterial", m, rear, missile), set);
    }
    Out2("BodyArmLayer", set, m, () => { RcmFromDamagepatch.BodyArmLayer(set, out float a, out var mt); return (a, mt); });
    Out2("GetUnderLayer", set, m, () => { RcmFromDamagepatch.GetUnderLayer(set, out float a, out var mt); return (a, mt); });
    Out2("GetArmpitGap", set, m, () => { RcmFromDamagepatch.GetArmpitGap(set, out float a, out var mt); return (a, mt); });
}

Console.WriteLine($"{sets} conjuntos al azar, {checks} comparaciones, {fails} diferencias.");
Console.WriteLine(fails == 0 ? "OK: la web calcula igual que el mod." : "ATENCION: la web NO coincide con el mod. Ejecuta Tools/sync_from_mod.py y vuelve a probar.");
return fails == 0 ? 0 : 1;
