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

            InstrumentNoteInput.Update(__instance);

            Bard.ShipBoost.Tick(__instance);
        }
    }
}
