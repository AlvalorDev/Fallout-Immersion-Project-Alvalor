# FIP Color Text and Bubbles – scope

## Implemented prototype

The first playable prototype is intentionally limited to the Interaction Bubbles skin. It supplies original FIP `Bubbles/Inner` and `Bubbles/Outer` masks and relies on the original mod for behavior and color settings.

## Colored Deep Resources assessment

`Colored deep resources` does not recolor normal items or their names. At startup it finds every loaded `ThingDef` whose `deepCommonality` is greater than zero. For each discovered deep-drill resource it adds or updates Vanilla Expanded Framework's `ThingDefExtension.deepColor`, stores a per-def color in its settings, and dirties the current map's deep-resource drawer after a change.

This already discovers modded deep resources dynamically. A manual list of every FIP item would therefore be the wrong model for that feature. The only curation problem is choosing meaningful defaults: resources with `stuffProps` inherit their material color, while resources without it fall back to green unless another extension or compatibility patch supplies a color.

Recommendation: keep `Colored deep resources` separate for now. If FIP later needs a consistent preset, add only explicit colors for the comparatively small set of FIP resources that actually have `deepCommonality > 0`.

## Possible category-colored text system

Coloring ordinary item names is a separate UI project. It should not recolor the item graphics and should not patch every text label globally.

A safe resolver would use this priority:

1. explicit per-ThingDef override,
2. most specific recognized ThingCategoryDef,
3. controlled fallbacks such as ingestible type, apparel, weapon, medicine, raw resource or manufactured resource,
4. no color when classification is ambiguous.

The system must also define exactly where colors appear. Sensible first targets are storage filters, bill ingredient lists, trade lists and selected inventory lists. Global label colorization could leak markup or colors into logs, tooltips, search results, letters and mod UIs.

Thing categories are useful but not sufficient by themselves:

- a ThingDef can belong to several nested categories,
- many mods use only broad parent categories,
- food is divided among raw plants, raw meat, meals, ingredients and manufactured products,
- some important FIP distinctions are lore roles rather than RimWorld categories.

Therefore the eventual color system should be dynamic but conservative, with a small FIP override table rather than a hand-authored color for every loaded item.
