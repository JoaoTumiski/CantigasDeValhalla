using HarmonyLib;
using CantigasDeValhalla.Input;

namespace CantigasDeValhalla.Patches
{
    [HarmonyPatch(typeof(Player), "Update")]
    public static class PlayerInstrumentInputPatch
    {
        private static void Postfix(Player __instance)
        {
            if (__instance != Player.m_localPlayer)
                return;

            // Input global de instrumentos
            InstrumentNoteInput.Update(__instance);

            // Se tenho o bônus de barco e estou a bordo, o barco guarda o bônus
            Bard.ShipBoost.Tick(__instance);
        }
    }
}
