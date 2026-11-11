using UnityEngine;
using Verse;

namespace FIP.ColorTextAndBubbles;

public sealed class FipColorTextAndBubblesMod : Mod
{
    private readonly FipBubbleSettings settings;

    public FipColorTextAndBubblesMod(ModContentPack content) : base(content)
    {
        settings = GetSettings<FipBubbleSettings>();
        BubbleTheme.Apply(settings.ColorScheme);
    }

    public override string SettingsCategory()
    {
        return "FIP - Color Text and Bubbles";
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        var listing = new Listing_Standard();
        listing.Begin(inRect);
        listing.Label("FIP_CTAB_ColorScheme".Translate());
        listing.Gap(4f);

        DrawSchemeOption(
            listing,
            BubbleColorScheme.EastCoast,
            "FIP_CTAB_EastCoast".Translate(),
            "FIP_CTAB_EastCoastDescription".Translate());

        DrawSchemeOption(
            listing,
            BubbleColorScheme.Mojave,
            "FIP_CTAB_Mojave".Translate(),
            "FIP_CTAB_MojaveDescription".Translate());

        listing.Gap();
        listing.Label("FIP_CTAB_ApplyHint".Translate());
        listing.End();
    }

    public override void WriteSettings()
    {
        base.WriteSettings();
        BubbleTheme.Apply(settings.ColorScheme);
    }

    private void DrawSchemeOption(Listing_Standard listing, BubbleColorScheme scheme, string label, string tooltip)
    {
        if (!listing.RadioButton(label, settings.ColorScheme == scheme, 0f, tooltip))
        {
            return;
        }

        settings.ColorScheme = scheme;
        BubbleTheme.Apply(scheme);
        WriteSettings();
    }
}
