using System.Collections.Generic;
using RimWorld;
using Verse;

namespace FIP.Progression.Discovery
{
    [HotSwappable]
    public static class FIPDiscoveryTracker
    {
        private static HashSet<string> discoveredThingDefNames = new HashSet<string>();
        private static HashSet<string> discoveredXenotypeDefNames = new HashSet<string>();
        private static HashSet<string> discoveredCustomXenotypes = new HashSet<string>();
        private static HashSet<string> discoveredFactionDefNames = new HashSet<string>();
        private static int snoozeUntilTick;

        public static bool IsSnoozed => Current.ProgramState == ProgramState.Playing
            && Find.TickManager.TicksGame < snoozeUntilTick;

        public static bool IsMuted()
        {
            if (Current.ProgramState != ProgramState.Playing) return false;
            if (IsSnoozed) return true;
            int muteDays = FIPProgressionMod.settings.discoveryMuteDays;
            return muteDays > 0 && Find.TickManager.TicksGame < muteDays * GenDate.TicksPerDay;
        }

        public static void Snooze(int ticks)
        {
            snoozeUntilTick = Find.TickManager.TicksGame + ticks;
        }

        public static void CancelSnooze()
        {
            snoozeUntilTick = 0;
        }

        public static bool TryDiscover(Thing thing, bool selectAfter = false)
        {
            if (!FIPProgressionMod.settings.discoveryEnabled || thing == null) return false;

            bool popupQueued = false;
            Thing discoveryThing = GetDiscoveryThing(thing);
            if (discoveryThing != null && !IsDiscovered(discoveryThing) && !ShouldExcludeThing(discoveryThing))
            {
                Def targetDef = discoveryThing.def;
                if (discoveryThing is Pawn pawn && pawn.genes?.Xenotype != null)
                {
                    targetDef = pawn.genes.Xenotype;
                }

                MarkDiscovered(discoveryThing);
                if (!IsMuted())
                {
                    FIPDiscoveryQueue.Enqueue(targetDef, discoveryThing);
                    popupQueued = true;
                }
            }

            Faction faction = discoveryThing?.Faction;
            if (faction?.def != null && !faction.IsPlayer && !IsFactionDiscovered(faction.def))
            {
                MarkFactionDiscovered(faction.def);
                if (!faction.def.factionIconPath.NullOrEmpty() && !IsMuted())
                {
                    FIPDiscoveryQueue.Enqueue(faction.def, discoveryThing);
                    popupQueued = true;
                }
            }

            if (popupQueued && selectAfter)
            {
                FIPDiscoveryQueue.StartDiscoverySequence(discoveryThing);
            }
            return popupQueued;
        }

        public static void MarkStartingThingsDiscovered(List<Thing> startingThings)
        {
            if (!FIPProgressionMod.settings.discoveryExcludeStartingScenario || startingThings == null) return;

            if (Find.GameInitData?.startingAndOptionalPawns != null)
            {
                foreach (Pawn pawn in Find.GameInitData.startingAndOptionalPawns)
                {
                    if (!startingThings.Contains(pawn)) startingThings.Add(pawn);
                }
            }

            foreach (Thing thing in startingThings)
            {
                if (thing is Pawn pawn)
                {
                    if (pawn.RaceProps.Animal && !FIPProgressionMod.settings.discoveryExcludeStartingAnimals) continue;
                    if (pawn.RaceProps.Humanlike && !FIPProgressionMod.settings.discoveryExcludeStartingXenotypes) continue;
                }
                MarkDiscovered(GetDiscoveryThing(thing));
            }
        }

        public static void DiscoverHarvestedThing(Thing harvested)
        {
            if (harvested != null && TryDiscover(harvested)) FIPDiscoveryQueue.TryShowNext();
        }

        public static void DiscoverCraftedProduct(Thing product)
        {
            Thing discoveryThing = product is MinifiedThing minified ? minified.InnerThing : product;
            if (discoveryThing != null && TryDiscover(discoveryThing)) FIPDiscoveryQueue.TryShowNext();
        }

        public static void DiscoverBoughtItems(Tradeable tradeable)
        {
            if (tradeable == null || tradeable.ActionToDo != TradeAction.PlayerBuys) return;
            bool queued = false;
            foreach (Thing thing in tradeable.thingsTrader)
            {
                Thing discoveryThing = thing is MinifiedThing minified ? minified.InnerThing : thing;
                if (discoveryThing != null && TryDiscover(discoveryThing)) queued = true;
            }
            if (queued) FIPDiscoveryQueue.TryShowNext();
        }

        public static void ExposeData()
        {
            Scribe_Collections.Look(ref discoveredThingDefNames, "FIPProgression_DiscoveredThingDefNames", LookMode.Value);
            Scribe_Collections.Look(ref discoveredXenotypeDefNames, "FIPProgression_DiscoveredXenotypeDefNames", LookMode.Value);
            Scribe_Collections.Look(ref discoveredCustomXenotypes, "FIPProgression_DiscoveredCustomXenotypes", LookMode.Value);
            Scribe_Collections.Look(ref discoveredFactionDefNames, "FIPProgression_DiscoveredFactionDefNames", LookMode.Value);
            Scribe_Values.Look(ref snoozeUntilTick, "FIPProgression_DiscoverySnoozeUntilTick", 0);

            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                HashSet<string> legacyThings = null;
                HashSet<string> legacyXenotypes = null;
                HashSet<string> legacyCustomXenotypes = null;
                HashSet<string> legacyFactions = null;
                Scribe_Collections.Look(ref legacyThings, "discoveredThingDefNames", LookMode.Value);
                Scribe_Collections.Look(ref legacyXenotypes, "discoveredXenotypeDefNames", LookMode.Value);
                Scribe_Collections.Look(ref legacyCustomXenotypes, "discoveredCustomXenotypes", LookMode.Value);
                Scribe_Collections.Look(ref legacyFactions, "discoveredFactionDefNames", LookMode.Value);
                EnsureNotNull();
                if (legacyThings != null) discoveredThingDefNames.UnionWith(legacyThings);
                if (legacyXenotypes != null) discoveredXenotypeDefNames.UnionWith(legacyXenotypes);
                if (legacyCustomXenotypes != null) discoveredCustomXenotypes.UnionWith(legacyCustomXenotypes);
                if (legacyFactions != null) discoveredFactionDefNames.UnionWith(legacyFactions);
            }

            EnsureNotNull();
        }

        public static void Reset()
        {
            EnsureNotNull();
            discoveredThingDefNames.Clear();
            discoveredXenotypeDefNames.Clear();
            discoveredCustomXenotypes.Clear();
            discoveredFactionDefNames.Clear();
            snoozeUntilTick = 0;
            FIPDiscoveryQueue.Clear();
        }

        private static Thing GetDiscoveryThing(Thing thing)
        {
            return thing is Corpse corpse && corpse.InnerPawn != null ? corpse.InnerPawn : thing;
        }

        private static bool ShouldExcludeThing(Thing thing)
        {
            if (thing == null || thing is Blueprint || thing is Frame || thing is MinifiedThing) return true;
            if (thing is Pawn) return !FIPProgressionMod.settings.discoveryForPawns;
            return !FIPProgressionMod.settings.discoveryForThings;
        }

        private static bool IsDiscovered(Thing thing)
        {
            EnsureNotNull();
            if (thing is Pawn pawn && pawn.RaceProps.Humanlike)
            {
                if (pawn.genes == null) return true;
                if (pawn.genes.Xenotype != null) return discoveredXenotypeDefNames.Contains(pawn.genes.Xenotype.defName);
                if (!pawn.genes.xenotypeName.NullOrEmpty()) return discoveredCustomXenotypes.Contains(pawn.genes.xenotypeName);
                return true;
            }
            return discoveredThingDefNames.Contains(thing.def.defName);
        }

        private static void MarkDiscovered(Thing thing)
        {
            if (thing == null) return;
            EnsureNotNull();
            if (thing is Pawn pawn && pawn.RaceProps.Humanlike)
            {
                if (pawn.genes?.Xenotype != null) discoveredXenotypeDefNames.Add(pawn.genes.Xenotype.defName);
                else if (!pawn.genes?.xenotypeName.NullOrEmpty() ?? false) discoveredCustomXenotypes.Add(pawn.genes.xenotypeName);
                return;
            }
            discoveredThingDefNames.Add(thing.def.defName);
        }

        private static bool IsFactionDiscovered(FactionDef factionDef)
        {
            EnsureNotNull();
            return discoveredFactionDefNames.Contains(factionDef.defName);
        }

        private static void MarkFactionDiscovered(FactionDef factionDef)
        {
            EnsureNotNull();
            discoveredFactionDefNames.Add(factionDef.defName);
        }

        private static void EnsureNotNull()
        {
            discoveredThingDefNames ??= new HashSet<string>();
            discoveredXenotypeDefNames ??= new HashSet<string>();
            discoveredCustomXenotypes ??= new HashSet<string>();
            discoveredFactionDefNames ??= new HashSet<string>();
        }
    }
}