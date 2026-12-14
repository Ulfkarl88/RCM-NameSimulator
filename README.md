# RCM Item Name Simulator

A web tool for **Realistic Combat Mod (RCM)** for *Mount & Blade II: Bannerlord*.

In RCM the **name** of an armor decides how it protects: words like *mail*, *bevor*,
*gambeson* or *visor* change the material, the layers and the covered zones. This page lets
you type a name and see, live:

- the in-game RCM tooltip (current name vs proposed name);
- what each word of the name does;
- word suggestions to reach a goal (e.g. make gloves hardened leather);
- a body map of a full kit (helmet, body, gloves, legs, cape) showing which material
  protects each zone in combat;
- the XSLT renamer template, ready to copy.

Everything is computed by RCM's own classifier code, compiled to WebAssembly.

- RCM on Nexus Mods: https://www.nexusmods.com/mountandblade2bannerlord/mods/11507

## How to build and run

Requires the .NET 9 SDK.

```
dotnet run --launch-profile http
```

Then open http://localhost:5044.

## Keeping it in sync with the mod

`RcmMod/`, `Sim/RcmFromDamagepatch.cs` and `Sim/RcmKeywords.cs` are generated from the mod's
source (the mod repository must sit next to this one, in `../RealisticCombatMod`):

```
python Tools/sync_from_mod.py
dotnet run --project Tools/ZoneCheck
```

`ZoneCheck` compares the web copy against the real `RealisticCombatMod.dll` installed in the
game, on random kits built from every armor of the installed mods.

## License

All rights reserved. Source published for transparency only. Do not copy, modify or
redistribute without permission.
