using System.Xml;
using UnityEngine;
using Verse;

namespace FIP.BigEmpty;

public sealed class BigEmptyModSettings : ModSettings
{
    public bool onlyImmersiveEntities = true;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref onlyImmersiveEntities, "onlyImmersiveEntities", true);
    }
}

[StaticConstructorOnStartup]
public sealed class BigEmptyMod : Mod
{
    internal static BigEmptyModSettings Settings;

    public BigEmptyMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<BigEmptyModSettings>();
    }

    public override string SettingsCategory()
    {
        return "FIP - Big Empty";
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        Listing_Standard listing = new Listing_Standard();
        listing.Begin(inRect);

        Text.Font = GameFont.Medium;
        listing.Label("Immersive entities");
        Text.Font = GameFont.Small;
        listing.Label("This option removes selected original Anomaly entities from normal encounters while keeping their defs available for compatibility. It is enabled by default.");
        listing.GapLine(12f);

        bool value = Settings.onlyImmersiveEntities;
        Rect row = listing.GetRect(28f);
        Widgets.CheckboxLabeled(row, "Only immersive entities", ref value);
        TooltipHandler.TipRegion(row, "Removes shamblers, sightstealers, metalhorrors, gorehulks, devourers, noctols, chimeras, revenants and the nociosphere from normal encounters. Their defs remain available for compatibility. Enabled by default. Restart required.");

        if (value != Settings.onlyImmersiveEntities)
        {
            Settings.onlyImmersiveEntities = value;
        }

        listing.End();
    }
}

public class PatchOperationRemoveWhenOnlyImmersiveEntities : PatchOperationRemove
{
    protected override bool ApplyWorker(XmlDocument xml)
    {
        return OnlyImmersiveEntitiesRequested() ? base.ApplyWorker(xml) : true;
    }

    internal static bool OnlyImmersiveEntitiesRequested()
    {
        return BigEmptyMod.Settings?.onlyImmersiveEntities ?? true;
    }
}

public class PatchOperationReplaceWhenOnlyImmersiveEntities : PatchOperationReplace
{
    protected override bool ApplyWorker(XmlDocument xml)
    {
        return PatchOperationRemoveWhenOnlyImmersiveEntities.OnlyImmersiveEntitiesRequested()
            ? base.ApplyWorker(xml)
            : true;
    }
}

public class PatchOperationAddWhenOnlyImmersiveEntities : PatchOperationAdd
{
    protected override bool ApplyWorker(XmlDocument xml)
    {
        return PatchOperationRemoveWhenOnlyImmersiveEntities.OnlyImmersiveEntitiesRequested()
            ? base.ApplyWorker(xml)
            : true;
    }
}
