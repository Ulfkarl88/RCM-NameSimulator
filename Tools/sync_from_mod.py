"""
Genera Sim/RcmFromDamagepatch.cs copiando TAL CUAL funciones de
RealisticCombatMod/Patches/Damagepatch.cs (solo lectura: el mod no se toca).

Uso (desde la carpeta RCM-NameSimulator):  python Tools/sync_from_mod.py
Ejecutalo cada vez que cambies estas reglas en el mod.
"""
import io, os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
SRC = os.path.join(ROOT, "..", "RealisticCombatMod", "Patches", "Damagepatch.cs")
OUT = os.path.join(ROOT, "Sim", "RcmFromDamagepatch.cs")
CLASSIFIER = os.path.join(ROOT, "..", "RealisticCombatMod", "Materialclassifier.cs")
OUT_WORDS = os.path.join(ROOT, "Sim", "RcmKeywords.cs")

# Funciones que usa la web (tooltip + dibujo de zonas)
MEMBERS = [
    "GetCutPen", "GetPiercePen", "GetBluntPen",
    "GetMaterialHardness", "IsRigidMaterial", "CombineLayers",
    "GetArmpitGap", "GetUnderLayer", "HasBareArmsUnderRigid",
    "TorsoLayer", "BodyArmLayer", "NeckMaterialOf", "NeckHitMaterial",
    "CombineShoulder", "ShoulderArmor", "ShoulderMaterial",
    "HasLongSleeves", "LongMailUnderBareArms", "HasLongSkirt",
    "LimbArmor", "LimbMaterial",
]


def extract(lines, name):
    sig = re.compile(r"^\s+(?:internal|private|public)\s+static\s+[\w<>\[\],. ]+\s" + re.escape(name) + r"\s*\(")
    starts = [i for i, l in enumerate(lines) if sig.match(l)]
    if len(starts) != 1:
        sys.exit(f"ERROR: '{name}' encontrado {len(starts)} veces en Damagepatch.cs")
    i = starts[0]
    out = []
    depth = 0
    seen_brace = False
    j = i
    while j < len(lines):
        l = lines[j]
        out.append(l)
        depth += l.count("{") - l.count("}")
        if "{" in l:
            seen_brace = True
        # funcion de expresion (=>) sin llaves: termina en ';'
        if not seen_brace and l.rstrip().endswith(";"):
            break
        if seen_brace and depth == 0:
            break
        j += 1
    out[0] = re.sub(r"^(\s+)(?:private|public)\s+static", r"\1internal static", out[0])
    return out


def main():
    with io.open(SRC, encoding="utf-8-sig") as f:
        lines = f.read().splitlines()

    enum_line = [l for l in lines if re.match(r"^\s+internal enum LimbSegment\b", l)]
    if len(enum_line) != 1:
        sys.exit("ERROR: enum LimbSegment no encontrado")

    body = []
    for name in MEMBERS:
        body.extend(extract(lines, name))
        body.append("")

    header = [
        "// =====================================================================",
        "// GENERADO por Tools/sync_from_mod.py — NO EDITAR A MANO.",
        "// Copia literal de funciones de RealisticCombatMod/Patches/Damagepatch.cs",
        "// (clase DamageCalculationPatch). Para actualizar: python Tools/sync_from_mod.py",
        "// =====================================================================",
        "using System;",
        "using TaleWorlds.MountAndBlade;",
        "",
        "namespace RCM",
        "{",
        "    internal static class RcmFromDamagepatch",
        "    {",
        enum_line[0],
        "",
    ]
    footer = ["    }", "}", ""]
    with io.open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(header + body + footer))
    print(f"OK: {len(MEMBERS)} funciones copiadas a {os.path.relpath(OUT, ROOT)}")
    write_keywords()


def write_keywords():
    """Palabras candidatas para el buscador: todos los textos en minusculas que aparecen
    en Materialclassifier.cs. La web PRUEBA cada una con el clasificador real, asi que
    una palabra que no sirva simplemente no aparece como sugerencia."""
    with io.open(CLASSIFIER, encoding="utf-8-sig") as f:
        lits = re.findall(r'"([^"\\]*)"', f.read())
    words = sorted({w for w in lits if re.fullmatch(r"[a-z][a-z \-']{2,}", w)})
    lines = [
        "// GENERADO por Tools/sync_from_mod.py desde Materialclassifier.cs — NO EDITAR A MANO.",
        "namespace RcmSim",
        "{",
        "    public static class RcmKeywords",
        "    {",
        "        public static readonly string[] All =",
        "        {",
    ] + [f'            "{w}",' for w in words] + ["        };", "    }", "}", ""]
    with io.open(OUT_WORDS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))
    print(f"OK: {len(words)} palabras clave en {os.path.relpath(OUT_WORDS, ROOT)}")


if __name__ == "__main__":
    main()
