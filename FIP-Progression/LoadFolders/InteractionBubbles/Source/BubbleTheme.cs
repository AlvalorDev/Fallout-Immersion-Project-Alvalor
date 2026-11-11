using System;
using System.Reflection;
using Verse;

namespace FIP.Progression.Bubbles;

public enum BubbleColorScheme
{
    EastCoast,
    Mojave
}

internal static class BubbleTheme
{
    private const int HorizontalPadding = 3;
    private const int VerticalPadding = 2;

    internal static void Apply(BubbleColorScheme scheme)
    {
        global::Bubbles.Settings.PaddingX.Value = HorizontalPadding;
        global::Bubbles.Settings.PaddingY.Value = VerticalPadding;
        SetColor("Background", 0f, 0f, 0f, 1f);
        SetColor("SelectedBackground", 0f, 0f, 0f, 1f);

        if (scheme == BubbleColorScheme.Mojave)
        {
            // Sampled from the supplied Fallout: New Vegas dialogue reference.
            SetColor("Foreground", 0.906f, 0.722f, 0.4f, 1f);       // #E7B866
            SetColor("SelectedForeground", 1f, 0.8f, 0.439f, 1f);  // #FFCC70
        }
        else
        {
            SetColor("Foreground", 0.4f, 1f, 0.6f, 1f);            // #66FF99
            SetColor("SelectedForeground", 0.541f, 1f, 0.69f, 1f); // #8AFFB0
        }

        global::Bubbles.Settings.OpacityStart.Value = 0.9f;
        global::Bubbles.Settings.DoTextColors.Value = false;
    }

    private static void SetColor(string settingName, float red, float green, float blue, float alpha)
    {
        var settingField = typeof(global::Bubbles.Settings).GetField(settingName, BindingFlags.Public | BindingFlags.Static);
        var setting = settingField?.GetValue(null);
        var valueField = setting?.GetType().GetField("Value", BindingFlags.Public | BindingFlags.Instance);

        if (setting == null || valueField == null)
        {
            Log.Error($"[FIP Progression Bubbles] Could not find Interaction Bubbles color setting '{settingName}'.");
            return;
        }

        var color = Activator.CreateInstance(valueField.FieldType, red, green, blue, alpha);
        valueField.SetValue(setting, color);
    }
}
