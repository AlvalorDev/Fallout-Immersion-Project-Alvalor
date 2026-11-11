# FIP - Combat Extended

Scoped Combat Extended compatibility for the current FIP Twitch collection and the local FCP/FIP modules.

- Combat Extended is the only hard dependency and is declared once in `About/About.xml`.
- `LoadFolders/FIPCombatExtended` is the common base folder and is always loaded.
- Every patched source mod has its own conditional `LoadFolders/<Mod>` folder selected through `IfModActive`.
- There are no version folders and no parallel version-specific definition sets.
- The published support target is RimWorld 1.7.
- Existing CE definitions are never overwritten.
- CE's global weapon and apparel autopatchers remain disabled.
- Progression: Ammunition and the old Progression: Arsenal are intentionally excluded.
- CE-side compatibility modules may live in this mini-mod while the collection is being assembled.
- Compatibility owned by an FIP module is temporary here and must later migrate into that FIP module. Shared or third-party compatibility can remain in this mini-mod.

The common assembly reads only patch-target definitions contributed by currently active conditional load folders and only touches ThingDefs actually owned by the matching source mod. It converts supported vanilla-style ranged verbs, melee tools and apparel after all defs and CE's own compatibility have loaded. Unsupported custom verb classes are left untouched and reported instead of being force-converted.
