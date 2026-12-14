// COPIA de DamageCalculationPatch.GetCutPen / GetPiercePen / GetBluntPen
// (RealisticCombatMod/Patches/Damagepatch.cs). Damagepatch depende de medio juego y no
// se puede compilar en la web, asi que estas 3 funciones van copiadas tal cual.
// SI CAMBIAS LOS MULTIPLICADORES EN EL MOD, COPIALOS AQUI TAMBIEN.

namespace RCM
{
    internal static class RcmPenCopy
    {
        internal static float GetCutPen(RealArmorMaterial m)
        {
            switch (m)
            {
                case RealArmorMaterial.Cloth: return RCMConfig.CutVsCloth;
                case RealArmorMaterial.Gambeson: return RCMConfig.CutVsLeather * 0.8f;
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
                case RealArmorMaterial.Gambeson: return RCMConfig.PierceVsLeather * 0.85f;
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
                case RealArmorMaterial.Gambeson: return RCMConfig.BluntVsLeather * 0.65f;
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
    }
}
