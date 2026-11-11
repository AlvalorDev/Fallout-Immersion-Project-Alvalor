# FIP - Color Text and Bubbles

Local test module for RimWorld 1.6/1.7.

## Current prototype

- Requires and loads after `Interaction Bubbles` (`Jaxe.Bubbles`).
- Overrides `Bubbles/Inner` and `Bubbles/Outer`.
- Uses a black rectangular terminal panel with a thin line along its top and bottom edge. Very short corner caps form a shallow inverted U above and a shallow U below; the long sides remain open.
- On RimWorld 1.7, keeps the original centered text and fixes runtime padding to 3 pixels horizontally and 2 pixels vertically at normal zoom. The 1.6 fallback remains a texture-only skin until a matching 1.6 reference build is available.
- On RimWorld 1.7, offers two saved color schemes in the mod settings: **East Coast** (terminal green) and **Mojave** (New Vegas amber). A selection is applied immediately to every bubble.
- Contains no copied Interaction Bubbles code or artwork.
- Does not yet recolor item labels or deep resources.

RimWorld resolves content paths from the end of the active mod list. Because this mod loads after Interaction Bubbles, Interaction Bubbles receives these replacement textures when it requests `Bubbles/Inner` and `Bubbles/Outer`.

## Included color schemes

- **East Coast:** foreground `#66FF99`, selected foreground `#8AFFB0`
- **Mojave:** foreground `#E7B866`, selected foreground `#FFCC70`

Both use a black background, `0.90` starting opacity, centered text, 3-pixel horizontal padding and 2-pixel vertical padding. Colored interaction text is disabled so that the chosen Fallout palette remains consistent. Interaction Bubbles' default font size and maximum width remain unchanged.

Interaction Bubbles owns the underlying settings, but the FIP prototype now applies its intended color, opacity and padding values while active. Interaction Bubbles applies one common opacity to the panel, frame and text; independent background transparency would require a larger draw-method patch.

The replacement textures do not determine bubble dimensions. Interaction Bubbles still measures each generated string: a short word creates a short box, longer text grows up to the configured maximum width, and additional text wraps into more lines. The tighter padding makes each box six pixels narrower and six pixels shorter than the original at normal scale, while preserving its dynamic sizing and maximum width.

## Source asset generation

`Source/Generate-BubbleTextures.ps1` creates the two original FIP mask textures. They are white alpha masks because Interaction Bubbles applies the configured colors at runtime.
