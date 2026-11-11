using System;
using System.Reflection;
using Verse;

namespace FIP.Progression.Bubbles;

// This assembly is loaded only with Interaction Bubbles on RimWorld 1.7.
// Reflection keeps its native-game references outside Progression's 1.6 core.
[StaticConstructorOnStartup]
internal static class BubbleIntegration
{
    private static readonly Type Core = Type.GetType("FIP.Progression.FIPProgressionMod, FIP_Progression", true);
    private static object Settings => Core.GetField("settings").GetValue(null);
    private static FieldInfo SchemeField => Settings.GetType().GetField("bubbleColorScheme");
    private static int lastScheme = -1;

    static BubbleIntegration()
    {
        Core.GetField("BubbleSettingsDrawer").SetValue(null, (Action<Listing_Standard>)DrawSettings);
        Apply();
        Log.Message("[FIP Progression Bubbles] Optional Interaction Bubbles skin initialized; no item-text patches.");
    }

    private static void Apply()
    {
        int scheme = (int)SchemeField.GetValue(Settings) == 1 ? 1 : 0;
        if (lastScheme == scheme) return;
        BubbleTheme.Apply((BubbleColorScheme)scheme);
        lastScheme = scheme;
    }

    private static void DrawSettings(Listing_Standard listing)
    {
        Apply();
        listing.Gap();
        listing.Label("Interaction Bubbles — " + "FIP_Bubbles_ColorScheme".Translate());
        DrawOption(listing, 0, "EastCoast");
        DrawOption(listing, 1, "Mojave");
        listing.Label("FIP_Bubbles_ApplyHint".Translate());
    }

    private static void DrawOption(Listing_Standard listing, int scheme, string key)
    {
        if (!listing.RadioButton(("FIP_Bubbles_" + key).Translate(), lastScheme == scheme,
            0f, ("FIP_Bubbles_" + key + "Description").Translate())) return;
        SchemeField.SetValue(Settings, scheme);
        Apply();
        ((Mod)Core.GetField("instance").GetValue(null)).WriteSettings();
    }
}
