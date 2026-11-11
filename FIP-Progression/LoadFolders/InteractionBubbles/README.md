# Optional Interaction Bubbles skin

Activated by `Jaxe.Bubbles` through LoadFolders.xml. This is the speech-bubble
portion of the former FIP - Color Text and Bubbles prototype. No item-label,
resource-color, research-gating or Pre-War Relics changes are included.

The original FIP `Bubbles/Inner` and `Bubbles/Outer` textures supply the black
terminal panel, open sides and short corner caps. Interaction Bubbles still
owns text measurement, wrapping, placement and social interactions.

RimWorld 1.7 additionally loads `InteractionBubbles17/Assemblies`. Its startup
class applies the original tight padding and East Coast green theme. The
Progression Interface settings offer East Coast and Mojave amber; the choice
is saved in Progression's settings. The core assembly has no Bubbles reference.
RimWorld 1.6 uses the original texture-only fallback.

Rebuild the runtime module with `Source/Build-1.7.ps1`. Rebuild the Progression
core separately after editing its optional UI delegate or persisted scheme.
Do not enable the old standalone FIP - Color Text and Bubbles alongside this
integration, since it applies a second palette and overrides the same textures.
