# Synth redesign verification — 2026-11-10

> Historical runtime report. Gen2/3 resurrection has since been removed and Gen3 newborn fabrication added. The revised mod and audit DLLs compile, but the updated runtime audit has not been run. The resurrection assertions and DLL hash below describe the earlier implementation.

Target: installed native RimWorld 1.7.5000 rev1275 with the user's full active mod configuration, in a separate savedata profile. User saves and the normal ModsConfig were not written by the audit.

## Passed assertions

- Gen1 generation as a tool-using mechanoid without human story or genes; mechanical needs only, fixed level 10 without XP gain, 26 non-Intellectual work types, normal weapon/apparel retention, render-tree setup and equip/wear menu eligibility.
- Gen2 and Gen3 through the actual fabrication bill's product method: correct xenotype, factory backgrounds, infertility, no passions, no starting weapon, full functions, zero bandwidth, pain factor 0.50 and health scale 1.10.
- Gen2 Intellectual restriction and absence of function loss.
- Gen3 loses exactly one of seven functions per forced event; the next event, after all seven are gone, awakens it without Courser promotion. Memory Reset, two distinct major passions, loss of factory infertility, retained adulthood and pain factor 0.75 were checked.
- Courser controller, zero pain, health scale 1.75, exactly doubled actual fist damage and absence of a normal Gen4 fabrication recipe.
- Hidden-synth revelation after a bleeding injury; pre-existing Gene objects are retained as xenogenes, not recreated.
- Matching Gen3 corpse accepted by the restoration bill; actual resurrection returns the same awakened pawn to Synthetic Mind, all seven functions and full factory conditioning.
- Full save followed by a new-process load: all six test pawns persist, including actual worn-apparel render nodes on Gen1, awakened Gen3 passions and the restored pawn's infertility, controller and passion lock.

Latest full functional run: `.scratch/synth-vision-release-functions.log`, four PASS groups, SAVE PREPARED, no audit failure, no active-child-background warning. Latest final-DLL load run: `.scratch/synth-vision-release-load.log`, COMPLETE, no audit failure. A final one-line cache invalidation for background-related work restrictions was compiled after the functional run and was included in the final load run.

All five XML files in the synth module and LoadFolders.xml parsed successfully during this run. Installed 1.7 content matches the workspace by SHA-256. Final DLL SHA-256: `924228C183BE53F1ADCF8A6848B221283A175020AC9F64311B4C717071C67FDF`.

The existing main RobCo/Harmony DLLs were preserved. Source files and the build script were synchronized to the active mod; the obsolete Gen1SynthComponents.cs source was removed after backup. Backup: project `.scratch/robco-synth-final-backup-20261110-150759`.

## Limits and separate log findings

These checks exercise game code, not a complete manual playthrough of every job, garment or mod interaction. They do not prove every third-party workgiver accepts Gen1. They exercise fabrication/restoration product creation and corpse matching, rather than waiting through every hauling and gestation cycle in real time.

The full mod configuration is not globally error-free:

- Eight existing VOEAdditionalOutposts references to removed VCE sushi definitions appear during startup.
- During the final load, HHToolsFactionPoliticsTracker.GenerateRepresentative triggers a relation-generation exception while World.FinalizeInit is running. The immediate failure is ParentRelationUtility.GetParent during sibling-relation generation. This occurs outside the synth audit and does not prevent its six-pawn persistence assertions from passing. It has not been repaired or proven independent of every interaction in the full mod configuration.
- An earlier full-load run also logged FCP weapon `/codedPawn` load-ID errors and faction relation warnings. Those did not recur in the final saved test world; this is not evidence that their underlying causes are fixed.
- The native runtime logs persistent-allocation warnings on shutdown. Earlier attempts to reload inside the same process also produced map-disposal/flood-fill errors; final verification uses a fresh process and waits for live play before checking and shutting down.

No claim of a clean full-mod-list release follows from the targeted synth PASS results. The isolated test module is removed from the active Mods directory after verification; its source, logs and saves remain in the project.

Folder correction: the synth files now reside in the existing LoadFolders/RobCo content folder. The original FIP loading configuration is restored; there is no separate synth load folder. The runtime results above describe the earlier recorded 1.7 test run; no additional runtime test was performed for the folder correction.
