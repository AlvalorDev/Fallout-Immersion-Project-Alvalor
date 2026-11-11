using HarmonyLib;
using RimWorld;
using Verse;

namespace FIP.Progression
{
    [HarmonyPatch(typeof(Game), nameof(Game.FinalizeInit))]
    public static class Game_FinalizeInit_Patch
    {
        public static void Postfix()
        {
            if (State.initialized) return;
            State.initialized = true;
            State.EnsureDefaultAnchors();
        }
    }
}
