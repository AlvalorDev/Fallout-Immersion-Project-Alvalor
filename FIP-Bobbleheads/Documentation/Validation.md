# Validation - FIP Bobbleheads

## RimWorld 1.7.5005 rev1082, 2026-11-11

- Startup with Core and Bobbleheads passed with no logged errors.
- The full mod profile loaded Museums and WestTek before Bobbleheads, and Arktos after Bobbleheads. The generated-map audit passed with no logged errors.
- All 19 types appeared in samples from the vanilla exotic orbital trader and standard quest reward generators. All 19 also passed the rubble and museum pedestal checks.
- The map audit passed all 216 skill uses and all seven permanent SPECIAL bonuses, including duplicate rejection and saving and loading the bonuses.

## Earlier RimWorld 1.7.5000 run

Tested on installed RimWorld 1.7.5000 rev1275, 2026-11-09.

- Both assemblies built and all XML parsed.
- Seven SPECIAL plus twelve skill PNGs: copied byte-for-byte from the supplied Downloads folders, all 256x256 RGBA. See Texture-QA.csv and Skill-Texture-QA.csv.
- Standalone Core/Harmony/Bobbleheads load without WestTek, Biotech, Museums or Rubble passed with zero ERROR entries: .scratch/bobbleheads-skills-standalone-passed.log.
- Full current-mod-list startup: all nineteen item definitions, skill references and available WestTek C-tier bonuses resolve.
- All twelve skill effects executed: 216 actual uses covering levels 0, 5 and 19; 1% and 99% starting progress; no/minor/major passion. Each use consumed its item, advanced one level and retained the exact pre-existing XP. Daily learning allowance remained unchanged. Repeated uses passed; level-20 use left the item intact. Disabled-skill rejection also passed.
- All seven SPECIAL effects still grant the correct permanent bonuses. Duplicate use is rejected without consuming another item; direct duplicate AddHediff cannot stack. Permanent hediff Scribe serialization passed.
- All nineteen bobblehead types and all 25 snow globes passed actual museum pedestal-container insertion: 44 successful display items.
- Rubble integration includes all nineteen bobbleheads, with uniform repeatable odds independent of snow-globe discovery history.
- Item use uses the vanilla artifact job. Skill learning uses vanilla SkillRecord.Learn, with a dynamic full-current-level XP dose and passion/learning multipliers bypassed. Normal skill decay remains active.

Full test log: .scratch/collectibles-skills-unique-fullmap-passed.log. The full mod list logged the eight known VOEAdditionalOutposts sushi cross-reference errors, plus an unrelated RobCo_Gen1Synth backstory/pawn-generation error during random ancient-ruin generation. All FIP collectible, use, serialization, pedestal and map checks nevertheless completed successfully. No normal ModsConfig or user save was modified.

The Endurance C-tier source still includes MentalBreakThreshold x1.1, which is disadvantageous. This existing value remains unchanged. See README.md and SPECIAL-Mapping.csv.

Standalone rubble Core/Harmony load without Bobbleheads also passed with zero ERROR entries: .scratch/rubble-unique-standalone-passed.log. Unique-history serialization and 100,000 rolls per recipe passed in this minimal profile.
