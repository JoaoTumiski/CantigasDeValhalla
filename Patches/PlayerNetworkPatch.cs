using HarmonyLib;

namespace CantigasDeValhalla.Patches
{
    [HarmonyPatch(typeof(Player), "Awake")]
    public static class PlayerNetworkPatch
    {
        private static void Postfix(Player __instance)
        {
            var znv = __instance.GetComponent<ZNetView>();
            if (znv == null)
                return;

            // TODOS os players registram o listener
            Network.InstrumentNoteNetwork.Register(znv);
        }
    }
}
