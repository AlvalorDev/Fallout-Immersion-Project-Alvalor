# FIP Progression: integrated production tree

FIP Progression includes the complete production research tree, grouped research unlocks, Fallout era assignments, staged agriculture and seed discovery, research-completion compatibility, and the research interface. The separate Production Tech Tree prototype is no longer required.

Install the complete FIP-Progression folder. Required mods: Harmony and Vanilla Factions Expanded - Tribals. Existing optional compatibility folders remain selected by LoadFolders.xml. The Interaction Bubbles reskin is optional; Color Text and Pre-War Relics are not included.

LoadFolders/Progression contains the interface and framework. LoadFolders/ProductionTree contains the integrated research and agriculture module, including its definitions, English language data, assets and source. Both are included for RimWorld 1.6 and 1.7.

Existing research DefNames, agriculture namespaces, component types, assembly names, research progress migration and layout state remain compatible. The internal legacy assembly name is retained intentionally; it does not represent an external mod dependency. Only FIP Progression supplies the Mod entry point; it initializes both modules once.

The old local prototype package is removed from the active mod list. An empty compatibility load folder prevents it from loading duplicate definitions if an old profile enables it again. Do not distribute the old prototype with this release.

Build the two projects under the respective Source folders. Tools/Deploy-FIPProgression.ps1 installs the combined mod with backups. Tools/Package-FIPProgression.ps1 creates a clean upload folder and ZIP, excluding old layouts, compiler intermediates and local audit exports. No Workshop upload is performed automatically.

Validation: isolated RimWorld load with the old prototype absent from the active mod list; identical research catalogue (685 technologies, 1,143 buildable buildings, 2,040 recipes, 89 supplementary projects). Production, maximum-ten-children, Tribal electricity, Settler batteries, crop and research-progress migration checks pass. Thirty migrated content files were hash-verified. No new load errors; eight pre-existing Sushi/Outposts cross-references remain. No player save was loaded or changed.
