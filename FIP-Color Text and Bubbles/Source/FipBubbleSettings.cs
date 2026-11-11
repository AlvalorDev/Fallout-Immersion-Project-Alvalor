using Verse;

namespace FIP.ColorTextAndBubbles;

public sealed class FipBubbleSettings : ModSettings
{
    public BubbleColorScheme ColorScheme = BubbleColorScheme.EastCoast;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref ColorScheme, "colorScheme", BubbleColorScheme.EastCoast);
    }
}
