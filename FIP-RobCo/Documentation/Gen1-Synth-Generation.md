# Generation-1 synth generation fix (RimWorld 1.7)

> Historical report: superseded by [Synth-Vision-Implementation-2026-11-10.md](Synth-Vision-Implementation-2026-11-10.md). The current Gen1 is a tool-using mechanoid without human story/genes; the earlier humanlike relations/backstory workaround below is no longer active.

The original game log reported a real failed pawn generation, not merely a cosmetic warning. During ancient-shrine generation, RobCo_Gen1Synth was generated for the Mechanoid faction. PawnBioAndNameGenerator reported missing backstory categories, selected random human backgrounds, then PawnGenerator.GenerateTraits threw NullReferenceException.

The installed game code confirms the cause at IL_047e in GenerateTraits: it calls LovePartnerRelationUtility.HasAnyLovePartnerOfTheSameGender, which reads pawn.relations.DirectRelations. Vanilla creates story/skill trackers for Humanlike races, but creates relations for flesh races or player-controlled mechs. Gen-1 synths deliberately combine Humanlike intelligence/rendering with Mechanoid flesh. Enemy and factionless synths therefore have a story tracker but no relations tracker.

An isolated baseline against the unchanged active mod reproduced the crash for enemy and factionless synths. The player-faction control succeeded and already had a relations tracker. Log: .scratch/robco-synth-baseline.log.

## Repair

The shared, version-independent LoadFolders/RobCo folder supplies:

- A narrowly scoped Harmony postfix on PawnComponentsUtility.CreateInitialComponents. It initializes a missing Pawn_RelationsTracker only for the RobCo_Gen1Synth race. Existing trackers are preserved. Newly generated tracker data is retained by the ordinary Pawn social serialization; existing saved relationships are not rewritten.
- An exclusive backstory category with two neutral factory/service backgrounds. Only the Gen-1 synth PawnKind receives this override. Neither background grants skills, traits or work restrictions; unrelated human and mechanoid definitions remain unchanged.

Humanlike intelligence, Mechanoid flesh, weapon/apparel trackers, body/rendering definitions, recipes, research, combat values and overseer mechanics are retained. The existing RobCo main and Harmony assemblies are not rebuilt or replaced. The synth files are integrated into the existing shared RobCo content folder. The recorded build and runtime tests used the installed 1.7 runtime.

Source: Source/SynthGeneration/Gen1SynthComponents.cs. Build with Source/SynthGeneration/Build.ps1. The separate project-level Tools/RobCoSynthAudit test module is not normal mod content. Its isolated profiles do not alter normal ModsConfig or user saves.
## Observed verification

Targeted fixed-version test on RimWorld 1.7.5000 rev1275: 36 successful generations, zero failures (12 Mechanoid faction, 12 PlayerColony, 12 factionless). Every synth had the relations/story/equipment/apparel trackers and the dedicated factory backgrounds. Every generated pawn accepted an ordinary autopistol and cloth shirt. Reinitializing components preserved an existing relations tracker; clearing it and reinitializing repaired it. Humanlike intelligence and Mechanoid flesh were asserted unchanged.

The initial fixed-version run logged no missing synth backstory or synth-generation exceptions. It exposed a second, diagnostic-only vanilla assertion: Humanlike pawn added to non-humanlike faction. Faction.Notify_PawnJoined only logs this diagnostic after notifying ideology membership; it does not reject membership. For the intentionally humanlike/mechanoid Gen-1 robot this is a false positive. A scoped transpiler now exempts only that race with Mechanoid flesh from this one assertion, preserving the original notification and all checks for other pawns. No faction flags or global race properties are changed. Initial log: .scratch/robco-synth-fixed-initial.log.

Final verification after the scoped faction-assertion correction: 36/36 generation and equipment/component checks passed again. No Gen-1 synth exceptions, missing backgrounds or false faction diagnostics remain. The only eight ERROR entries are the existing VOEAdditionalOutposts sushi references. Final log: .scratch/robco-synth-fixed-passed.log. The normal mod configuration and saves were not changed. The temporary audit module was removed after testing.
