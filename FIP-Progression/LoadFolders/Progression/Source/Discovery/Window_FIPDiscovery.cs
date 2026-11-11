using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace FIP.Progression.Discovery
{
    [HotSwappable]
    [StaticConstructorOnStartup]
    public class Window_FIPDiscovery : Window
    {
        private static Texture2D snoozeTex;
        private static Texture2D SnoozeTex => snoozeTex ??= ContentFinder<Texture2D>.Get("UI/Discovery/FIPProgression_Snooze");

        private readonly Def def;
        private readonly Thing thingContext;
        private readonly Pawn pawn;
        private readonly bool isHumanlike;
        private readonly DiscoveryDefType defType;
        private Vector2 scrollPosition = Vector2.zero;

        public Window_FIPDiscovery(Def def, Thing thingContext = null)
        {
            this.def = def;
            this.thingContext = thingContext;
            pawn = thingContext as Pawn;
            isHumanlike = pawn != null && pawn.RaceProps.Humanlike && pawn.genes != null;
            defType = def is FactionDef ? DiscoveryDefType.Faction : def is XenotypeDef ? DiscoveryDefType.Xenotype : DiscoveryDefType.Thing;
            forcePause = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            doCloseX = false;
        }

        public override Vector2 InitialSize => new Vector2(600f, 700f);

        public override void DoWindowContents(Rect inRect)
        {
            const float titleHeight = 40f;
            const float iconSize = 250f;
            const float labelWidth = 400f;
            const float labelHeight = 30f;
            const float descWidth = 375f;
            const float descHeight = 200f;
            const float buttonHeight = 30f;

            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.UpperCenter;
            var titleRect = new Rect(inRect.x, inRect.y, inRect.width, titleHeight);
            Widgets.Label(titleRect, "FIPProgression_Discovery_Title".Translate());

            var iconRect = new Rect(inRect.width / 2f - iconSize / 2f, titleRect.yMax + 50f, iconSize, iconSize);
            if (defType == DiscoveryDefType.Xenotype)
            {
                GUI.color = XenotypeDef.IconColor;
                GUI.DrawTexture(iconRect, ((XenotypeDef)def).Icon);
                GUI.color = Color.white;
            }
            else if (defType == DiscoveryDefType.Faction)
            {
                GUI.DrawTexture(iconRect, ((FactionDef)def).FactionIcon);
            }
            else
            {
                Widgets.DefIcon(iconRect, def as ThingDef);
            }

            if (thingContext != null) Widgets.InfoCardButton(iconRect.xMax, iconRect.y, thingContext);

            Text.Anchor = TextAnchor.UpperCenter;
            var labelRect = new Rect(inRect.width / 2f - labelWidth / 2f, iconRect.yMax + 10f, labelWidth, labelHeight);
            Widgets.Label(labelRect, def.LabelCap);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            var descRect = new Rect(inRect.width / 2f - descWidth / 2f, labelRect.yMax + 10f, descWidth, descHeight);
            string description = defType == DiscoveryDefType.Faction ? ((FactionDef)def).Description : def.description;
            Widgets.LabelScrollable(descRect, description, ref scrollPosition);

            if (isHumanlike && Widgets.ButtonText(new Rect(inRect.width / 2f - descWidth / 2f, inRect.height - buttonHeight * 2f - 10f, descWidth, buttonHeight), "FIPProgression_Discovery_ViewGenes".Translate()))
            {
                Find.WindowStack.Add(new Dialog_ViewGenes(pawn));
            }

            if (Widgets.ButtonText(new Rect(inRect.width / 2f - descWidth / 2f, inRect.height - buttonHeight, descWidth, buttonHeight), "FIPProgression_Discovery_GotIt".Translate()))
            {
                Close();
            }

            var snoozeRect = new Rect(inRect.width - 26f, 6f, 20f, 20f);
            if (Widgets.ButtonImage(snoozeRect, SnoozeTex)) ShowSnoozeMenu();
            TooltipHandler.TipRegion(snoozeRect, "FIPProgression_Discovery_SnoozeTooltip".Translate());
        }

        private void ShowSnoozeMenu()
        {
            var options = new List<FloatMenuOption>
            {
                new FloatMenuOption("FIPProgression_Discovery_SnoozeHalfDay".Translate(), () => Snooze(GenDate.TicksPerDay / 2)),
                new FloatMenuOption("FIPProgression_Discovery_SnoozeOneDay".Translate(), () => Snooze(GenDate.TicksPerDay)),
                new FloatMenuOption("FIPProgression_Discovery_SnoozeTwoDays".Translate(), () => Snooze(GenDate.TicksPerDay * 2)),
                new FloatMenuOption("FIPProgression_Discovery_SnoozeFiveDays".Translate(), () => Snooze(GenDate.TicksPerDay * 5)),
                new FloatMenuOption("FIPProgression_Discovery_SnoozeQuadrum".Translate(), () => Snooze(GenDate.TicksPerQuadrum)),
                new FloatMenuOption("FIPProgression_Discovery_SnoozeYear".Translate(), () => Snooze(GenDate.TicksPerYear))
            };
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void Snooze(int ticks)
        {
            FIPDiscoveryTracker.Snooze(ticks);
            FIPDiscoveryQueue.Clear();
            Close();
        }

        public override void Close(bool doCloseSound = true)
        {
            base.Close(doCloseSound);
            if (FIPProgressionMod.settings.discoveryPauseAfterClose && Current.ProgramState == ProgramState.Playing) Find.TickManager.Pause();
            FIPDiscoveryQueue.TryShowNext();
        }
    }

    internal enum DiscoveryDefType
    {
        Thing,
        Xenotype,
        Faction
    }
}