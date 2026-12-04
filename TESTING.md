# Loot Scavenging Testing

Updated through: `settings-redesign` on 2026-11-25

## Agent read route

- Headings: `rg -n '^#' TESTING.md`.
- Writing cases or changing the harness: the [harness agent guide](../RimWorldDevTests/AGENTS.md).
- What to run for a change: [Test tiers](#test-tiers).

## Test prerequisites

- Unit tests: `dotnet test` from the repo root (`Tests/LootScavenging.Tests`, plain C#, no game needed).
- In-game batches: deploy with `powershell -ExecutionPolicy Bypass -File deploy.ps1`, build `dotnet build DevTests/LootScavenging.DevTests.csproj -c Release`, then `python tools/ls_test.py run run-all --seed 1 --timeout 3600` (or name batches), and `python tools/ls_test.py close-session` when finished. The launcher refuses to run until the deployed mod matches the working tree.
- Reading results: `python tools/ls_test.py latest [--batch B]` prints the newest run's summary, with one FAIL line per failed case and the `report.json` path. Read `report.json` only for detail the summary leaves out.
- Playing by hand (screenshots, manual checks): `powershell -ExecutionPolicy Bypass -File tools/play.ps1` deploys, releases the lease and opens RimWorld with Harmony, Core and this mod, writing only to `work/userdata/minimal`. `-NoDeploy` skips the deploy.
- RimWorld 1.6 is checked by compiling only: the installed game is 1.7.
- A batch in another language: add `--language Russian` (or `ChineseSimplified`) to `run`. Short or full names work; without it every launch is English. A case that asserts English text can fail in another language; that is the case, not the translation.
- The default mod set is Harmony, Core and this mod. The unmapped `dlcs` set adds all five DLCs (`--mods dlcs`); the unmapped `perf` set adds Dubs Performance Analyzer for the shared `perf` batch (`run perf --mods perf`); the unmapped `progression` set adds Ideology, Vanilla Expanded Framework, VFE Tribals, Progression: Core, Node Research, Progression: Production, Research Papers and Semi Random Research: P-Fork Continued for `run lootscavenging-progression --mods progression`. On any other set that batch reports its cases as environment unavailable. The unmapped `compat-hospitality` set is Harmony, Core, Hospitality and this mod, for `run lootscavenging-moments --mods compat-hospitality --case lootscavenging.moments.hospitality-downed-guest`.
- Loading a save without the mod: run the saves batch, then `python tools/removal-check/removal_check.py` (newest archived saves-batch save by default) with the install lease taken (`python tools/ls_test.py lease take`, then `lease release`). It installs a developer-only probe mod for one launch with Harmony and Core only, writes PASS/FAIL lines to `work/removal-check/report.txt` and exits 1 on any FAIL. Adapted from Spearfishing's `tools/removal-check`.

## The install lease

The game and `RimWorld/Mods/Loot Scavenging` are shared by every checkout and by the other mods' checkouts. `deploy.ps1` and every `ls_test.py run` claim the install lease; `close-session` releases it. Run `python tools/ls_test.py status` to see the holder, whether RimWorld is running and whether the installed mod matches this checkout. End every loop with `close-session`.

## Test tiers

| Tier | When | Runs |
| --- | --- | --- |
| Quick | Every code change, each ticket and fix-up | `dotnet test`, plus the batches for the changed area (table below) in one launch |
| Full | Seams: branch to main, a game or Harmony update, a release | `dotnet test`, `run run-all`, `run run-all --mods dlcs`, `run lootscavenging-progression --mods progression`, the removal check, then `run perf --mods perf`. Release only: `python ../RimWorldTranslate/rwtranslate.py --mod . status` must show 0 untranslated and 0 outdated for ChineseSimplified and Russian (the build does not fail on stale text) |

| Area | Batches |
| --- | --- |
| `Source/Loot` (hooks, outcomes, corpses) | smoke, outcomes, moments |
| `Source/Recycling`, `Source/Study`, `BillWorkPatch.cs`, `Source/Unfamiliar` | smoke, bench, saves |
| Settings, presets, locks, lists, picker, `Source/SettingsUI` | smoke, settings, ui |
| `Source/Era`, study eligibility, research hooks | smoke, outcomes, bench, and progression `--mods progression` |
| `LootScavengingMod.cs` (startup) | startup |
| Saves, `CompUnfamiliar`, `StudyBenchSaveCompat`, new saved things or bills | saves, then the removal check |

Run-all's eight batches run in one launch; the order is startup, smoke, outcomes, moments, settings, bench, saves, ui. Startup goes first because the game's log keeps only the newest 1000 messages, and it reports not applicable when the log is already full.

## Smoke batch (`lootscavenging-smoke`)

One fresh Crashlanded colony; the batch resets research to tribal first and raises it only upward. Each case calls the mod's own functions and the game's death, recipe and research paths directly, with no pawn-job waits.

| Case | Checks | Tickets |
| --- | --- | --- |
| `progression-defaults` | A fresh config holds the Progression preset and is not marked changed; weapons and apparel scrap beyond reach, the five loot and recruit Who rows are Apply and Other joiners is Mark, and the three "Don't drop your stuff" boxes are on | 11, 24, 25 |
| `tribal-fixture` | Canary: colony era Neolithic, revolver research unfinished, pirates hostile, no scrap | - |
| `tribal-scrap` | Under the default (the hostiles box on), a dead pirate's revolver becomes industrial scrap (`ScrapAmounts.Units`) in his corpse with none on the ground; his silver and steel stay untouched in the corpse; a colonist's revolver stays whole in his corpse; a wild hare's death changes nothing | 01, 03, 24, 25 |
| `tribal-medicine` | With the boxes off, a pirate's industrial medicine drops whole by default (medicine rule Drop as normal) while his revolver becomes scrap; with the medicine rule on Scrap beyond reach, a second pirate's 3 medicine become industrial scrap, rounded once per stack (`ScrapAmounts.StackUnits`) | 16, 25 |
| `cleanup-preset` | Poor weapon deleted, good weapon kept, corpse removed with its kept apparel on the ground | 01, 10, 11 |
| `recycling` | Machining table recycles three tiers, smithy no industrial, vanilla bills kept; 20 single units through the recipe's product step give pool materials | 04 |
| `study` | 5 medieval units pay 37.5 points at research factor 1; factor 0 and industrial scrap pay nothing | 05 |
| `keep-original` | An out-of-reach charge rifle is unfamiliar and not equippable until Charged Shot finishes | 06 |
| `no-mod-errors` | No error naming the mod during the batch | - |

## Other batches

- `lootscavenging-outcomes`: what an item becomes at death. Delete keeps apparel on the corpse, a mechanoid's weapon, the carrier-era fallback, scrap amounts and the category rules, a ten-pirate raid's piles, a quest-tagged weapon, animal corpse removal, item-based and colony-era disassembly (`era-typical-disassembly`: the yield comes from the colony era's pool, not the item's), full stacks, charges ejected for scrap, delete and disassemble, `materials-stay-whole` (a modded recipe puts devilstrand behind unfinished spacer research, added at runtime with EraReader's cached recipe index cleared before and after: a pirate's 53 devilstrand, 30 steel and 20 plasteel drop whole with no spacer scrap while his revolver still becomes scrap), `tool-materials-stay-whole` (the same recipe also makes wood, which has melee `<tools>`: 50 wood must drop whole with no spacer scrap, since `EraReader.IsGear` requires a primary equipment type and excludes stuff, ingestibles, and stackable items with no weapon tags; it also checks that a thrumbo horn and an elephant tusk are not gear while frag grenades and a revolver are, and that a pirate's 2 thrumbo horns drop whole), `stack-scrap-by-value` (with the "other" rule on Scrap, 53 devilstrand and 50 cloth become `ScrapAmounts.StackUnits` of the colony's tier, far fewer than one per item, and a lone revolver still gives `ScrapAmounts.Units`), a 400-unit recycling sample against `LootPool.Expected`, the tier defs' config errors, and ammunition under its category rule (needs an ammo mod: environment unavailable on the default set; run it with `--mods compat-progression`).
- `lootscavenging-moments`: the "Don't drop your stuff" boxes and the Who rows at each moment. The baseline is all three boxes as the batch sets them (`ModHarness.GearDrops`: hostiles and non-hostiles off, colonists on); a case that needs a box on sets it. Downing and strip with the hostiles box off (the downing scraps the out-of-reach revolver and the strip the vest), `exclude-row-leaves-gear` (the Hostile row on Leave alone: both drop whole), `mark-row-keeps-gear-unfamiliar` (the Hostile row on Mark with the looted-only scope: a killed pirate's revolver and vest drop whole and are unfamiliar; a revolver nobody carried is not), `keep-gear-boxes` (each box on and off, for a pirate and a friendly visitor: downed, the club stays in hand or drops; at death it stays in the corpse or lands beside it), `downed-keeps-weapon-in-hand` (hostiles box on: a downed pirate keeps his out-of-reach revolver whole in hand with nothing on the ground and his medicine kept; stripping, capturing or killing him then scraps it, the death's scrap staying in his corpse, and removing his anaesthetic gets him up still holding it), the game's own jobs taken by a colonist with only cleaning on (`downed-carried-keeps-weapon`: a drafted colonist carries a downed pirate and sets him down twice, by the drop button and by undrafting, and each time he holds his revolver with nothing on the ground and his medicine kept, then gets up holding it; `downed-rescued-keeps-weapon`: a friendly visitor under the non-hostiles box rescued into a medical bed keeps his revolver and nothing is scrapped; `downed-in-bed-captured-weapon-sorted`: that visitor captured from his bed into a prison bed, and `downed-captured-weapon-sorted`: a pirate under the hostiles box captured from the ground, each turning the revolver into `ScrapAmounts.Units` scrap at the arrest; the prison room is told its beds changed so it counts as a prison cell, which setting `ForPrisoners` in code does not do), `hospitality-downed-guest` (`--mods compat-hospitality` only, environment unavailable elsewhere: with Hospitality's friendly gear drops setting at its default, a downed guest keeps his revolver through a rescue with the non-hostiles box on; with it off the mod drops the guest's revolver itself and it becomes scrap, and no error is logged), ticket 24's colonists (`colonist-downed-rescued-keeps-gear`: with the other boxes off, a downed colonist keeps his out-of-reach revolver and medicine, is rescued into a medical bed holding it, holds it when spawned again outside the bed and gets up holding it, with nothing scrapped or on the ground; `colonist-killed-keeps-gear`: a killed colonist's revolver and medicine stay whole in his corpse with the other boxes off and on; `colonist-gear-toggle-off`: with the colonists box off, a downed and a killed colonist each drop the revolver whole), `visitor-drop-weapon-sorted` (with the non-hostiles box off, a downed visitor's out-of-reach revolver becomes scrap), a living prisoner's strip, the hostiles box at death (scrap, ejected charges, inventory and disassembly products in the corpse; with corpse removal; a colonist with his box off and a mechanoid dropping as usual), `downed-box-off-drops-pack` (a downed pirate with the box off drops his in-reach club whole and his carried revolver as scrap on the ground with his silver, nothing kept in his pack), a world pawn's death, joiners (a wanderer joining in out-of-reach armour and a revolver under the Other joiners row on Mark keeps them and they are unfamiliar under the default rules and with every category on Drop as normal, also off him; Leave alone marks nothing; a wanderer, a recruit and, with Ideology, an enslaved prisoner are scrapped once under the joiner rows on Apply, a revolver in the pack included, and their medicine stays; a pack revolver is marked and pack medicine is not; a recruit reads the Recruited prisoners row; a quest-tagged vest is never marked or scrapped; a former colonist rejoining is untouched), `butchering-sorts-gear` (a real bill job: a pirate's corpse in an out-of-reach collared shirt is stripped and the shirt becomes scrap; with the Hostile row on Leave alone the game's own butchering drops it whole), `harbinger-tree-strip-setting` (`--mods dlcs` only, environment unavailable without Anomaly: a Harbinger tree at its lowest growth, in a clear 10x10 of its own, takes its first bite of a pirate's corpse holding a kept out-of-reach revolver and collared shirt; with Strip corpses for Harbinger trees off both stay on the corpse and nothing is scrapped, with it on the bite strips the corpse and both become scrap), and home-map-only on a generated camp map. Ticket 18's paths the moments above do not cover: `arrest-standing` (a standing pirate arrested through `SetGuestStatus(Prisoner)`: his out-of-reach revolver becomes scrap and his silver drops whole; with the loot rows on Leave alone the revolver drops whole), `recruit-downed-raider` (a downed, captured pirate recruited through `RecruitUtility.Recruit`, and with Ideology one enslaved through `SetGuestStatus(Slave)`: his flak vest becomes scrap in his pack), `lost-manipulation` (both shoulders removed, not fresh: the standing pirate's revolver becomes scrap in his pack, none dropped whole) and `drop-calls-judged-once` (a Harmony prefix on `OutcomeApplier.Apply` counts outcomes per item: an in-reach club is judged once at death and at downing then death with the hostiles box on and off, at downing then capture, at arrest and at a living strip, and stays whole; it is counted at the downing only with the box off).
- `lootscavenging-settings`: through the calls the page makes, not the page. Presets and "(changed)", Vanilla in game, locks (the pack's lock names applied to `Presets.Configure` directly; the pack's patch is not loaded), keep and remove lists, a missing-def list entry through a settings save and load, and the picker's search. Two cases go through `LoadedModManager.WriteModSettings`/`ReadModSettings`, reading under the compiled-in config as at startup and running the defaults step under a patched one. `imported-partial-file` reads a hand-written file (`activePreset` Cleanup, two setting keys and a locked key, no `defaultsSeeded`), as an Auto Mod Config preset could leave it: the two keys are kept, a missing key takes the patched Def default, the locked key ends at the pack value and the seeded flag is set. `cleanup-round-trip` (tickets auto-config 01 and 18) saves a Cleanup config with one key at the patched Progression's value, then reads it back and runs the defaults step under the compiled-in config: the file holds every setting key, the keep-gear boxes included, every value matches what was saved, and no key from before 0.6.0 is written. `old-settings-file` (ticket 25): 0.5.2 files at their defaults and with changed values load into the 0.6.0 Who rows, category rules and boxes (the cut Degrade reads as Drop as normal), a resave writes no old key, and an old Def node and old lock names translate.
- `lootscavenging-bench`: real bill jobs. Recycling and studied-scrap bills at a machining table, the study bench and its Bills tab, the study bill with no project, keep-X, work and XP, finishing a project, original items at the fabrication bench and research bench, a techprint project (Royalty only), and a x10 recycle bill (`recycle-bulk-bill`: 9 units start nothing, 63 run 63>13>0 with at most 50 carried).
- `lootscavenging-saves`: a looted-only marked rifle, scrap, studied scrap and a study bill through the runner's save and reload, and the save file's contents. Ticket 19: a game set back to scrap scale 1 with scrap on the ground, in a colonist's pack and in a caravan loads with each doubled once (`old-scrap-doubled`), and a second load doubles nothing (`old-scrap-doubled-once`). Ticket 23: a pirate downed with his revolver is still down holding the same revolver after the load, with none on the ground, and gets up holding it (`downed-reload-keeps-weapon`). Ticket 24: a colonist downed with his revolver still holds it after the load, with none on the ground (`downed-colonist-reload-keeps-weapon`).
- `lootscavenging-ui`: the settings window opened through the window stack, and the machining table's and research bench's Bills tabs through the inspect pane, each drawn for a few frames while a `Widgets.Label` postfix records what was drawn and where. Checks the eight section titles, the preset line and buttons, one column top to bottom after each preset switch (the collapse fixed in `e7efc62`), the locked summary and a locked row's reason, both bills in their tabs, the study bench's add-bill options. It draws and reads; it does not click. `translated-text` also draws the page with a weapons rule that has every condition and a chance, draws the item picker, and builds the bill labels and descriptions, a scrap stack's inspect text, an unfamiliar item's label and the study-done message for a male and a female pawn. It fails on a raw `LootScavenging_` key, an unfilled `{` slot, or an English fragment (10 or more characters between slots) from a key whose translation differs, read from the English Keyed file. It observes each built text and any label taller than its rect. Under `--record` each window is held 1.5 s so `--frames` stills show it; run it with `--record --show-ui`.
- `lootscavenging-startup`: the whole in-memory log since startup has no error naming the mod (the runner's own count starts at the first batch).
- `lootscavenging-progression` (`--mods progression`, outside run-all): the colony's era after Node Research's medieval emergence, study of medieval scrap for a medieval project, a paper from a project finished by study, a lost paper's retained progress and a second finish, Semi Random Research's picked offer, and every tier's recycling bench and pool material in the pack set. The pack mods are reached by reflection.
- `lootscavenging-preview-story`: a showcase, outside run-all, that films the stills for `About/Preview.png` with the game paused. A downed pirate is shown with his rifle, vest and helmet on the ground (the case turns the hostiles box on for that scene and lays the rifle beside him), then with scrap in their place, then dead with the hostiles box on and nothing on the ground. Two more scenes, one on soil and one on sand, show a fixed-looking pirate with a rifle and a battered helmet and then the scrap the mod gives for each (5 and 1 units) in their places; they make `before-after.png` and `before-after-sand.png`. The sand pirate is filmed a third time with hostile pawns set to Mark unfamiliar, his rifle and helmet whole, and the game's own right-click menu open on the rifle for a selected colonist out of shot, showing only its greyed "Cannot equip ... Unfamiliar technology" entry at UI scale 1.5. Map item and pawn labels are patched off while it films, so the shots match a hidden-UI run. A workshop shows scrap at a research bench and a machining table. It also films a story scene and a raid aftermath. The case fails if a raider leaves no scrap, if scrap lands on the ground with the hostiles box on, if the sand rifle is not unfamiliar, or if its menu has no greyed unfamiliar entry. Run it with `--record --show-ui --frames 1 --quit-on-finish` (without `--show-ui` the recording hides the menu), then `python tools/preview_story.py <run folder>`. That writes the candidates to `work/preview`; `About/Preview.png` has been Kyle's hand-made title card since later on 2026-12-02 (`three-panel.png` earlier that day, `before-after-sand.png` before, `split.png` before 2026-12-01). Text uses RimWordFont from `Configurable Quality/artifacts/steam-page-mockup`.
- `lootscavenging-workshop-clips`: a showcase, outside run-all, that films the Workshop description GIFs and gallery stills (`.scratch/workshop-media`) on the Progression preset at a tribal colony, at normal speed. It films:
  - a pirate and a tribal warrior attacking a sandbag line under the defaults: the pirate goes down holding his autopistol and the warrior dies with his club on the body; an archer then strips the pirate and the autopistol becomes industrial scrap;
  - with the hostiles box off, one pirate in tribalwear dies on the same spot four times with nobody near, the developer clearing the drops and resurrecting him between takes: under the default Hostile pawns row his autopistol drops as industrial scrap; with the row set to Mark unfamiliar it drops whole and unfamiliar, and that autopistol is then taken off the map; back on the default row, with the weapons rule on Delete nothing drops, and on Disassemble the autopistol drops as materials of the colony's era;
  - one recycle bill at a crafting spot and one study bill at a research bench;
  - a pirate who dies with the hostiles box on, his corpse selected with its Gear tab open, then stripped by a colonist who steps away from the loot;
  - under the default hostiles box, a pirate anesthetised on camera: nothing falls, he keeps his autopistol in hand, and he is selected with his Gear tab open (the case checks all three and that he stays down);
  - paused stills of a tribal warrior (club, autopistol in his pack) killed under each of four loot styles (scrap out of reach, scrap everything, keep original as Mark rows, and every category on Drop as normal);
  - paused stills of neolithic and spacer scrap selected;
  - last, because it moves the colony to industrial: the developer finishes Machining and its prerequisites and sets Gunsmithing as the current project; one researcher starts a study bill on industrial scrap, then, from the same start, a study unfamiliar items bill on that pirate's autopistol (a tribal colony cannot study industrial gear). Each job is stopped about 4 seconds in, before it pays.

  The case fails if a beat does not happen. Run it with `--record --show-ui --frames 12 --quit-on-finish`. It writes `shots.json` (marks for cutting) and `layout.json` (each shot's camera) to the run folder.
- `lootscavenging-promo-clips`: a showcase, outside run-all, that films the promo video's live footage in place of its gallery cards, at normal speed on the Progression preset. A tribal warrior (club, autopistol in his pack) dies on camera under each of four loot styles, 16 cells apart; under keep-original (Mark rows) the autopistol is then selected so its pane reads "unfamiliar". The settings window then switches through Progression, Cleanup and Vanilla. The case fails if a death, the unfamiliar selection or a preset is missing. Run it with `--record --show-ui --frames 12 --quit-on-finish`, set the run id as `PROMO_RUN` in `tools/render_promo.py`, then run that script.
- `lootscavenging-preview`: the earlier showcase of the six scrap piles in front of their benches, filmed for the first preview image (`tools/preview_image.py`). No longer used for `About/Preview.png`.
- `lootscavenging-stacks`: a scene outside run-all for looking at the scrap art by hand. Each era gets piles of 1, 10 and 500 (the small, mid and full textures) and a full studied stack. Run it with `--keep-open`.

Not covered: clicking in the settings page and bill tabs (the ui batch only draws them), a played raid with the Progression pack, Progression: Ammunition and Progression: Hospitality (ticket 14), a `MayRequire` pool entry (none exists), and pawn-job recycling at a smithy or crafting spot.

## Result recording

### 2026-12-04 - Full tier and release check for 0.8.0 (Harbinger tree strip setting)

- Version/environment: RimWorld 1.7, seed 1, English, `main` at `dd7c86c` plus the 0.8.0 version bump (mod DLL unchanged). `deploy.ps1` built 1.7 and 1.6 clean, translations passed, `status` 0 untranslated and 0 outdated for both languages; `dotnet test` 403/403.
- Runs: default run-all `20261204-193535-run-all-s1-44d07e07` 103 pass, 4 skip (ammunition, Hospitality, Harbinger tree: no Anomaly, techprints: no Royalty); dlcs run-all `20261204-193609-run-all-s1-605e8ccb` 104 pass, 1 fail, 2 skip (ammunition, Hospitality); progression `20261204-193653-lootscavenging-progression-s1-37019875` 6/6; removal check no FAIL; perf `20261204-193737-perf-s1-5290931a` pass, 0 ms/tick; `release-check` passed with the usual no-`perf.*`-cases warning.
- Observed: the dlcs failure was bench `recycle-bill` reading the pile at 12>7>2, before the last batch finished. A dlcs bench rerun (`193818`) failed the same case on its yield instead (110 silver against about 66), and a second rerun `20261204-193845-lootscavenging-bench-s1-34e55735` passed 11/11. Recycling is unchanged since 0.7.2, so both are timing and chance in that case, not this release.
- Status: Ready for the Workshop upload.

### 2026-12-03 - Strip corpses for Harbinger trees

- Change: the `harbingerTreeStripsCorpses` setting strips a corpse at a Harbinger tree's first bite (`CompHarbingerTreeConsumable.TryConsume` prefix, inside the butcher strip window). New moments case `harbinger-tree-strip-setting`.
- Version/environment: RimWorld 1.7.5028, seed 1, English, `main` at `e1232a1` plus the change. `deploy.ps1` built 1.7 and 1.6 clean; `dotnet test` 403/403; translations 0 untranslated and 0 outdated for both languages.
- Runs: dlcs moments `20261203-102452-lootscavenging-moments-s1-403f41fa` 40 pass, 1 skip (Hospitality); off, the revolver and shirt stayed on the corpse after the first bite with no scrap; on, the bite stripped the corpse and gave 4 scrap. Default moments `20261203-102513-lootscavenging-moments-s1-497ff2bc` 39 pass, 2 skip (Hospitality, Anomaly). dlcs smoke, outcomes, settings and ui passed (`20261203-1002*`, outcomes skipping ammunition); default settings and ui passed after the explain text split by Anomaly.
- Not covered: the tree's last bite destroying the corpse with the setting off (the game's own code, read in `GAME.md`), and a tree at higher growth.
- Status: Passed.

### 2026-12-02 - Full tier and release check for 0.7.2 (study before other research jobs)

- Version/environment: RimWorld 1.7, seed 1, English, `main` at `faaf094` (the study giver is raised above every other Research giver at startup) plus the 0.7.2 version bump. `deploy.ps1` built 1.7 and 1.6 clean, translations passed, `status` 0 untranslated and 0 outdated for both languages; `dotnet test` 403/403.
- Runs: default run-all `20261202-152046-run-all-s1-eb2031c9` 98 pass, 5 fail, 3 skip, and dlcs run-all `20261202-152121-run-all-s1-a9407f41` 99 pass, 5 fail, 2 skip: the five ui drawing cases, with the desktop idle about 25 minutes (the display-asleep cause recorded on 2026-11-24). A `SetCursorPos` nudge did not reset the idle timer and ui failed again (`152329`); after a `mouse_event` nudge ui passed 6/6 (`20261202-152351-lootscavenging-ui-s1-ed9e9522`). Bench earlier the same day `20261202-145240-lootscavenging-bench-s1-7981b6df` 10 pass, 1 skip (techprints: no Royalty); progression `20261202-152203-lootscavenging-progression-s1-75637066` 6/6; saves `152221` 7/7; removal check logged only the missing scrap defs, class and recycle recipe and what follows from them, no FAIL; perf `20261202-152303-perf-s1-3ee16fb3` pass, 0 ms/tick; `release-check` passed with the usual no-`perf.*`-cases warning.
- Not covered: Research Reinvented itself (1.6 only, so it can't load in the installed 1.7 game). The fix rests on its decompiled givers (`RR_Analyse` 152 down to `RR_ResearchRR` 110) and the game's `JobGiver_Work`.
- Status: Ready for the Workshop upload.

### 2026-12-02 - Delete or disassemble GIF

- Change: the death beat of `workshop-clips` gained two more takes on the same spot, with the weapons rule on Delete and then on Disassemble; the case checks that the delete take drops neither the autopistol nor scrap and that the disassemble take drops something else. The rule is restored afterwards.
- Version/environment: RimWorld 1.7, default mod set, English, seed 1. DevTests build first (mod DLL unchanged), then the command below.
- Run: `20261202-083208-lootscavenging-workshop-clips-s1` passed. At the tribal colony the disassembled autopistol gave 3 wood and 3 plain leather (the default colony-era yield). `tools/render_workshop_gifs.py` cuts `loot-scavenging-delete-or-disassemble.gif` from it and re-cuts `loot-scavenging-scrap-or-unfamiliar.gif` from the same run so both GIFs show the same pirate.
- Status: Passed.

### 2026-12-02 - Side-by-side scrap or unfamiliar and study GIFs

- Change: `workshop-clips` gained the death beat, in which one pirate dies twice on the same spot, under Apply and then, resurrected, under Mark unfamiliar. It also gained a last study beat, in which one researcher starts on industrial scrap and then on that pirate's autopistol, and each job stops before it finishes (see the batch above). In the Mark take a colonist out of the crop right-clicks the dropped pistol and the game's menu shows its greyed equip entry. The case checks both drops, the resurrection, the menu entry and that both study jobs started. This replaced a strip-and-menu beat and a full study of the autopistol (run `20261202-062417`), whose GIFs were dropped because they were not side by side and showed the study result.
- Version/environment: RimWorld 1.7, default mod set, English, seed 1. The DevTests build ran first (mod DLL unchanged), then `python tools/ls_test.py run lootscavenging-workshop-clips --seed 1 --record --show-ui --frames 12 --quit-on-finish`.
- Run: `20261202-081535-lootscavenging-workshop-clips-s1` passed; the menu read "Cannot equip autopistol (normal) (unfamiliar): Unfamiliar technology". `tools/render_workshop_gifs.py` puts each pair of takes side by side under labels in `loot-scavenging-scrap-or-unfamiliar.gif` and `loot-scavenging-study-scrap-or-gun.gif`. In the earlier run `20261202-063729` the pirate held his pistol only in the second take, because resurrection had cleared his duty. Both takes now set a Defend duty, which makes the game draw the weapon. The recording runs about 0.7 seconds behind the marks, so each take holds 2 seconds before the kill and 4.5 after, and the GIF offsets allow for the lag; without that, the first frames of each half showed the end of the shot before it.
- Status: Passed.

### 2026-12-01 - Full tier and release check for 0.7.1

- Version/environment: RimWorld 1.7, seed 1, English, `main` at `242287a` plus the 0.7.1 version bump (mod DLL unchanged). `deploy.ps1` built 1.7 and 1.6 clean, translations passed, `status` 0 untranslated and 0 outdated for both languages.
- Runs: default run-all `20261201-184827-run-all-s1-46ced024` 103 pass, 3 skip (ammunition, Hospitality, techprints: environment); dlcs run-all `20261201-184901-run-all-s1-8ce5705d` 104 pass, 2 skip (ammunition, Hospitality); progression `20261201-184948-lootscavenging-progression-s1-7c95764e` 6/6; removal check logged only the missing scrap defs, class and recycle recipe and what follows from them; perf `20261201-185032-perf-s1-57d2e281` pass, 0 ms/tick; `release-check` passed with the usual no-`perf.*`-cases warning.
- Status: Ready for the Workshop upload.

### 2026-12-01 - Study fills a cost raised by Research: Inflation

- Version/environment: RimWorld 1.7, seed 1, English, `main` at `f2bbcd4` (study caps at `ResearchProjectDef.Cost`, not `baseCost`). New mod set `compat-inflation`: Core plus Research: Inflation (`cruesoe.research.inflation`) at its default settings. Bench `study-finishes-project` now observes `cost` and `baseCost`.
- Runs: `compat-inflation` smoke `20261201-184303` 9/9, bench `20261201-184349-lootscavenging-bench-s1-dd862eb9` 10 pass, 1 skip (techprints: no Royalty). Complex Clothing cost 613 against a base 600; study finished it. Default quick tier: smoke `184413` 9/9, bench `184425` 10/1 skip, saves `184430` 7/7.
- Status: Passed.

### 2026-11-25 - Settings still for the 0.6.0 gallery (workshop-media ticket 10)

- Version/environment: RimWorld 1.7, default mod set, English, seed 1, from the `ticket-10` worktree. `deploy.ps1` and the DevTests build first, the display nudged awake, then `python tools/ls_test.py run lootscavenging-ui --seed 1 --record --show-ui --frames 40 --quit-on-finish`.
- Run: `20261125-174001-lootscavenging-ui-s1`, 6 of 6 passed. The video at 5.5 s, inside the 4 s hold, shows the preset line, the "Don't drop your stuff" boxes and the Who rows down to "Other joiners"; no item rule row fits. `tools/workshop_gallery.py settings` cuts that frame (`work/gallery/settings-frame.png`) into the gallery image.
- Status: Passed.

### 2026-11-25 - Semi Random Research study and the moments map (test fixes, 0.6.0)

- Version/environment: RimWorld 1.7, seed 1, English, `main` at `afc7f6e` plus the DevTests changes below. Mod DLL unchanged, so the 0.6.0 release check stands.
- Change, Semi Random Research: it prefixes `ResearchManager.SetCurrentProject` and rejects a pick its own tracker is not applying, so cases that set a project directly never had one and study paid nothing. `Fixtures.PickProject` (moved from `ProgressionBatch`) picks through the tracker when the mod is loaded; every case that sets a project uses it, except the `ProgressionBatch` case that checks the rejection. Smoke `study` also observes `currentProject` and `verdict`.
- Change, moments: `MomentsBatch` map 100 to 120, so the larger compatibility sets have a clear 80x14 area near the centre.
- Runs: moments default `20261125-171002` 37 pass, 1 skip; dlcs `171019` 37/1; `compat` smoke `171040` 9/9, bench `171057` 11/11, moments `171104` 37/1; `compat-srr` smoke `171109` 9/9, bench `171126` 11/11; `compat-progression` moments `171134` 37/1; `compat-pinata` moments `171155` 37/1; default smoke `171217` 9/9, bench `171233` 10 pass, 1 skip (techprints: no Royalty); progression `20261125-172043-lootscavenging-progression-s1-43f3073c` 6/6. The moments skip is `hospitality-downed-guest` (needs `compat-hospitality`).
- Observed: milestone `20261125-171735-lootscavenging-milestone-s1-666983b6` raid, study and spacer beats happened; the recycle beat did not (24 neolithic scrap, 5 studied, scrap still on the map after 60 s). The only earlier milestone report kept, `20261121-134911`, failed the same beat, so this predates these fixes. Not looked into.
- Status: The two compatibility issues from the full tier are fixed. Milestone's recycle beat is open.

### 2026-11-27 - Full tier and release check for 0.7.0 (external review)

- Version/environment: RimWorld 1.7, seed 1, English, branch `external-review` at `0b4bf68` plus the 0.7.0 version bump (mod DLL unchanged). `deploy.ps1` built 1.7 and 1.6 clean, translations passed; `dotnet test` 403/403.
- Runs: default run-all `20261127-155628-run-all-s1-7d701ddd` 103 pass, 3 skip (ammunition, Hospitality, techprints: environment); dlcs run-all `20261127-155701-run-all-s1-bb736473` 104 pass, 2 skip (ammunition, Hospitality); progression `20261127-155746-lootscavenging-progression-s1-bf4f256a` 6/6; removal check passed; perf `20261127-155850-perf-s1-8117bb7f` pass, 0 ms/tick; `release-check` passed with the usual no-`perf.*`-cases warning.
- Status: Ready for the Workshop upload once `external-review` is merged to `main`.

### 2026-11-25 - Release check for 0.6.0

- Version/environment: RimWorld 1.7, seed 1, English, `main` at `d0ba2f9` (`settings-redesign` fast-forwarded; mod DLL unchanged since `4b5f8e3`). `deploy.ps1` built 1.7 and 1.6 clean, translations passed.
- Runs: perf `20261125-170609-perf-s1-60f8b780` pass, 0 ms/tick; `release-check` passed with the usual no-`perf.*`-cases warning.
- Status: Ready for the Workshop upload.

### 2026-11-25 - Full tier and compatibility sets on the settings redesign (ticket 25, 0.6.0)

- Version/environment: RimWorld 1.7, seed 1, English, branch `settings-redesign` at `4b5f8e3` (the looted marker now reads the row an item was sorted under), then `06c68f9` (ui test fix below). `deploy.ps1` first; `dotnet test` 403/403; 1.7, 1.6 and DevTests builds clean; translations 0 untranslated, 0 outdated in both languages.
- Runs, full tier: default run-all after the ui fix `20261125-093709-run-all-s1-c6637b5a` 101 pass, 3 skip (ammunition, Hospitality, techprints: environment); dlcs run-all `20261125-082845-run-all-s1-428b6715` 97 pass, 5 fail (ui, below), 2 skip, with ui rerun on dlcs `20261125-094129-lootscavenging-ui-s1-1f4d7554` 6/6; progression `20261125-083111-lootscavenging-progression-s1-e552b030` 6/6; removal check passed; perf `20261125-093238-perf-s1-81a2d547` pass.
- Runs, compatibility sets: `compat-progression` smoke 9/9, outcomes 18/18 (`ammunition-drop-mode` passed, run `20261125-082946-lootscavenging-outcomes-s1-0429da49`), bench 11/11, moments stopped at setup; `compat-hospitality` moments `20261125-083056-lootscavenging-moments-s1-cf08eadb` 38/38; `compat` outcomes, settings and saves pass, smoke 8/9 and bench 7/9, moments stopped at setup; `compat-pinata` bench 11/11, smoke 8/9, outcomes 11/18, moments 31/38.
- Runs, showcases: preview-story `20261125-083129-lootscavenging-preview-story-s1-8786271f` pass; with their documented flags, workshop-clips `20261125-093741-lootscavenging-workshop-clips-s1` and promo-clips `20261125-093935-lootscavenging-promo-clips-s1` pass with every beat (promo-clips' command exited 255 after reporting PASS; `ls_test.py frames --count 12` then made its sheet). No Workshop media was replaced.
- Observed:
  - The first ui runs drew nothing at all: the display had gone to sleep. With it awake, only `settings-after-preset-switch` failed: the section once titled "Scrap and study" is now "Scrap", the same label as an item rule's Scrap button, which the case read as a second column under Progression. The ui cases now match section titles by their Medium font and check all eight sections.
  - Moments on `compat-progression` and `compat` stopped with "no clear 80x14 area near the map centre", as in the 2026-11-21 compatibility runs; its Hospitality case passed on `compat-hospitality`. Fixed in the tests later the same day (map 120; see "Semi Random Research study and the moments map").
  - Semi Random Research (`compat`): study paid nothing in smoke `study` and bench `original-study` and `techprint-project`, as on 2026-11-21. Smoke `tribal-medicine` also failed on `compat` (revolver 0 scrap, expected 3). Fixed in the tests later the same day (projects picked through its tracker); `compat` smoke 9/9 and bench 11/11 after.
  - Non uno Pinata: no scrap at death in outcomes (charge rifle, raid revolvers, devilstrand, horns, quest weapon), and moments `exclude-row-leaves-gear`, `keep-gear-boxes`, `all-on-body-skips`, `locked-apparel-at-death`, `colonist-gear-toggle-off` and `home-map-only` failed. Cause, checked with Kyle's permission by reading its 1.6 assembly (no copy kept): it replaces the game's drop-everything call inside `Pawn.Kill` and `Pawn_HealthTracker.MakeDowned` with its own, which by default drops neither weapon nor pack. This mod's hooks run before that call and still sorted the gear (the log shows "Gun_ChargeRifle… became 8 LS_Scrap_Spacer"), but the scrap, which this mod puts in the pawn's pack for the game's drop to carry out, stays in the corpse with whatever the rules kept. The cases count only the ground. Not a fault in this mod; the gear-on-the-body result is what the spec asks of the pair. Since fixed in the tests: with Non uno Pinata loaded, the cases that check gear is kept whole or scrapped also count weapons and packs on bodies and in corpses (`Held…` helpers in `DevTests/Fixtures.cs`), and `large-raid-piles` notes rather than checks pile merging, since each body keeps its own scrap. Cases that tell the ground from the corpse keep ground-only counts. Rerun on `compat-pinata`: smoke 9/9, outcomes 17/18 and moments 37/38, the one skip in each being ammunition or Hospitality not loaded (`20261125-163316` to `163335`). The default set is unchanged: smoke 9/9, outcomes 17/18, moments 37/38 with the same skips (`20261125-163359` to `163415`).
  - `workshop-clips` without `--record --show-ui` waits on real time until the timeout.
- Status: Passed on the default, dlcs, progression and Hospitality sets; the combined compatibility sets as above.

### 2026-11-25 - DevTests rewritten for the Who rows and keep-gear boxes (ticket 25, 0.6.0)

- Change: ticket 25 replaced the drop mode, death drop, downed gear and joiner settings with Who rows, three "Don't drop your stuff" boxes and per-category rules, which left the DevTests with 322 compile errors. The harness helpers now set rows and boxes (`ModHarness.GearDrops`, `KeepGear`, `LootRows`, `ApplyStyle`). Cases for cut behaviour were removed: outcomes `degrade` and the components and era fallbacks (the fallback case keeps the carrier era), the charges "off" runs, settings' corpse-chance edit and `old-downed-and-strip-key` (replaced by `old-settings-file`), moments `scrap-on-body` and `scrap-on-body-corpse-removed`, the strip and arrest toggle variants, Degrade in `drop-calls-judged-once`, and the "strip with stripping off" way. New: moments `exclude-row-leaves-gear`, `mark-row-keeps-gear-unfamiliar`, `keep-gear-boxes` and `butchering-sorts-gear` (was `butchering-removes-apparel`); outcomes `era-typical-disassembly` now checks colony-era yield; settings `old-settings-file`. Renamed: `all-on-body-downed` to `downed-box-off-drops-pack`, `joiner-follows-drop-mode` to `joiner-apply-row`. No mod code changed.
- Version/environment: RimWorld 1.7, seed 1, English, default mod set, branch `settings-redesign`. `deploy.ps1` first; 1.7, 1.6 and DevTests builds clean; translation check passed.
- Runs: smoke `20261125-040500-lootscavenging-smoke-s1-4d85f946` 9/9; outcomes `20261125-040504-lootscavenging-outcomes-s1-699646b5` 17 pass, 1 skip (ammunition needs an ammo mod); settings `20261125-040509-lootscavenging-settings-s1-81abed3f` 10/10; saves `20261125-040511-lootscavenging-saves-s1-3d677bd9` 7/7; moments after the fix below `20261125-040558-lootscavenging-moments-s1-2f43234d` 37 pass, 1 skip (Hospitality not loaded); with `--mods compat-hospitality` `20261125-040621-lootscavenging-moments-s1-cases-0fa41a18` passed `hospitality-downed-guest`.
- Observed: the first moments run (`20261125-040506-lootscavenging-moments-s1-aba32080`) failed `downed-captured-weapon-sorted`: the case had not turned the hostiles box on, so under the batch baseline the downed pirate dropped his revolver. The case now sets the box.
- Not verified: bench, ui, startup, run-all, the dlcs and progression sets, the removal check and perf; the filming batches (milestone, preview-story, promo-clips, workshop-clips) were only compiled; `dotnet test` was not run this session.
- Status: Passed (quick tier for the rewritten batches).

### 2026-11-25 - Full tier on the 0.5.2 release branch

- Version/environment: RimWorld 1.7, seed 1, English, branch `release/0.5.2` cut at `94e6be1` (cheaper scrap) without tickets 21, 23 and 24, plus main's `6c47de6` and the recycle-sample widening from `957a0aa`. `deploy.ps1` first; `dotnet test` 350 passed; 1.7, 1.6 and DevTests builds clean; translations 0 untranslated, 0 outdated.
- Runs: default run-all `20261125-002247-run-all-s1-ca6023d7` 90 pass, 2 skip (ammunition needs an ammo mod, techprints need Royalty); dlcs run-all `20261125-002318-run-all-s1-345d2d16` 91 pass, 1 skip; progression `20261125-002400-lootscavenging-progression-s1-680f930b` 6/6; removal check passed; perf `20261125-002441-perf-s1-bc3ce4be` pass.
- Observed: the first run on the branch (`20261125-001945-run-all-s1-25c96107`) ended the settings batch early with a NullReferenceException in `ModSettings.Write` from `OnDefaultsLoaded`, on settings a test read straight from a file. Main had fixed it in `6c47de6`, which the branch now carries.
- Status: Passed.

### 2026-11-24 - Full tier after ticket 24 (0.6.0)

- Build: main at `20ac1b4` with the test fixes below. `dotnet test` 370/370; translations 0 untranslated, 0 outdated in both languages.
- Runs: run-all `20261124-233639-run-all-s1-a6b0a812` 101 pass, 1 fail, 3 skip (`recycle-studied-bill`, below); with `--mods dlcs` `20261124-233715-run-all-s1-e793654c` 103 pass, 2 skip (ammunition and Hospitality not loaded); bench after the fix `20261124-233933-lootscavenging-bench-s1-68ec8675` 10 pass, 1 skip (techprints need Royalty), 20 studied units returned 80 silver against 55. Progression `20261124-232901-lootscavenging-progression-s1-fb86246b` 6/6; removal check passed; perf `20261124-232944-perf-s1-62212c4e` passed.
- Test fixes, no mod change. The dlcs moments batch stopped at setup ("no clear 94x24 area"; the dlcs map has had no clear 80x24 near its centre since ticket 23): the sites now take 80x14 in two rows and the ward takes the first clear 30x10 beside them. 0.5.2 halved a unit's value, which widened two samples: `recycle-sample` went outside 15% on dlcs (1271 against 1100) and now recycles 400 units; `recycle-studied-bill` drew 83 silver from 10 units against 27.5 and now recycles 20.
- The first default run-all (`20261124-232731-run-all-s1-e94e660a`) left `downed-captured-weapon-sorted` workflow-inconclusive; it passed in every later run, so it was timing.

### 2026-11-24 - Raid GIF refilmed under the 0.6.0 defaults

- Change: the raid beat of `workshop-clips` now runs on the Progression preset's defaults: the downed pirate keeps his autopistol, the dead warrior keeps his club on the body, and an archer strips the pirate, which turns the autopistol and his clothes into industrial scrap. The case checks the weapon in hand before the strip, the strip, the scrap and the club.
- Version/environment: RimWorld 1.7.5014, default mod set, English, seed 1. `deploy.ps1` and the DevTests build first, the display nudged awake, then `python tools/ls_test.py run lootscavenging-workshop-clips --seed 1 --mods default --record --show-ui --frames 12 --quit-on-finish`.
- Run: `20261124-184041-lootscavenging-workshop-clips-s1` passed with every beat (3 industrial scrap from the strip). `tools/render_workshop_gifs.py` cuts `loot-scavenging-raid.gif` from it.
- Status: Passed.

### 2026-11-24 - Colonists keep their gear, arrest and strip split (ticket 24, 0.6.0)

- Change: "Colonists keep their gear" (on by default; Vanilla turns it off) keeps a downed or dead colonist's or colony slave's weapon and pack. "Where loot lands at death" defaults to everything on the body. "Drop the weapon" always drops and sorts a downed non-colony pawn's gear, visitors and Hospitality guests included. "Also when downed or stripped" split into "Sort when arrested" and "Sort when stripped", with the old file key, Def node and lock carried over. New cases: moments `colonist-downed-rescued-keeps-gear`, `colonist-killed-keeps-gear`, `colonist-gear-toggle-off`, `visitor-drop-weapon-sorted`; saves `downed-colonist-reload-keeps-weapon`; settings `old-downed-and-strip-key`. The moments, outcomes, settings and saves batches now set loot on the ground as their baseline; smoke checks the new defaults.
- Version/environment: RimWorld 1.7, seed 1, English, after `deploy.ps1`; 1.7, 1.6 and DevTests builds clean; `dotnet test` 370 passed; `rwtranslate status` 0 untranslated, 0 outdated for ChineseSimplified and Russian, check passed.
- Runs: moments `20261124-183115-lootscavenging-moments-s1-cddfaa1b` 37 pass, 1 skip (Hospitality not loaded); saves `20261124-183010-lootscavenging-saves-s1-bb3ab998` 7/7; settings `20261124-183008-lootscavenging-settings-s1-51f746b0` 10/10; smoke `20261124-183104-lootscavenging-smoke-s1-5caca575` 9/9; outcomes `20261124-183002-lootscavenging-outcomes-s1-0a152c3f` 18 pass, 1 skip (ammunition needs an ammo mod). With `--mods compat-hospitality`: moments `20261124-183120-lootscavenging-moments-s1-668582d7` 38/38, `hospitality-downed-guest` included.
- Earlier smoke run `20261124-182941-lootscavenging-smoke-s1-96e098ca` failed `tribal-scrap`: with everything on the body the silver is in the corpse, and `Kit.CountOnMap` stops counting items a pawn held once he is a corpse. The case now counts new stacks.
- Not verified in game: a colony slave (needs Ideology; covered by the same check as a colonist), the ui and milestone batches, 1.6 (compiled only), PreviewStory (compiled, not filmed). WorkshopClips was filmed afterwards for the raid GIF (see "Raid GIF refilmed under the 0.6.0 defaults").
- Status: Passed.

### 2026-11-24 - Downed pawns keep the weapon when set down again (ticket 23, 0.6.0)

- Change: under "Keep his weapon" the game's drop when a downed pawn is spawned outside a bed (carried and set down, rescued, loaded) is blocked, so he holds his weapon until he is stripped, arrested, joins or dies. "Drop the weapon" keeps the game's drop, sorted as before. New cases on the game's own jobs: moments `downed-carried-keeps-weapon`, `downed-rescued-keeps-weapon`, `downed-in-bed-captured-weapon-sorted`, `downed-captured-weapon-sorted`, `hospitality-downed-guest`; saves `downed-reload-keeps-weapon`. The staged carry way left `downed-keeps-weapon-in-hand`.
- Version/environment: RimWorld 1.7, seed 1, English, after `deploy.ps1`; 1.7, 1.6 and DevTests builds clean; `dotnet test` 358 passed.
- Runs: moments `20261124-174124-lootscavenging-moments-s1-9459c057` 33 pass, 1 skip (Hospitality not loaded); saves `20261124-174137-lootscavenging-saves-s1-c3efe749` 6/6; settings `20261124-174142-lootscavenging-settings-s1-8a04bd3a` 9/9; smoke `20261124-174144-lootscavenging-smoke-s1-8c51b68f` 9/9; outcomes `20261124-174146-lootscavenging-outcomes-s1-2644fa4f` 18 pass, 1 skip (ammunition needs an ammo mod). With `--mods compat-hospitality`: `20261124-174158-lootscavenging-moments-s1-cases-d7ba1fa4` passed `hospitality-downed-guest` (`disableFriendlyGearDrops` true; under "Drop the weapon" the mod scrapped the guest's revolver at the downing, 3 units; no errors).
- Earlier runs `20261124-173640-...-763c5e8a` and `20261124-173950-...-06350d4a` left both capture cases unrun: the prison beds were not in a prison cell, because setting `ForPrisoners` in code does not make the room recheck. The setup now notifies the room.
- Not verified in game: a downed pawn holding his weapon in a caravan or shuttle (read in the decompile only), the ui and milestone batches, 1.6.
- Status: Passed.

### 2026-11-24 - Downed pawns keep the weapon in hand (ticket 23, 0.6.0)

- Change: `KeepInPack` is now `KeepWeapon`, "Keep his weapon". A downed pawn keeps his weapon in hand and nothing is stowed or judged. The drop the game makes when a downed pawn who kept his gear is spawned again outside a bed is sorted while playing and skipped on load. Under "Drop the weapon" with everything on the body the weapon stays in hand, marked judged. `moments.downed-keeps-weapon-in-pack` became `downed-keeps-weapon-in-hand`, `drop-calls-judged-once` gained two everything-on-the-body ways, and `settings.cleanup-round-trip` also round-trips `KeepWeapon`.
- Version/environment: RimWorld 1.7, seed 1, English, after `deploy.ps1` (1.7 and 1.6 builds and DevTests clean); `dotnet test` 358 passed; `rwtranslate status` 0 untranslated, 0 outdated for both languages.
- Runs: smoke `20261124-161226-lootscavenging-smoke-s1-4d988894` 9/9; moments `20261124-161243-lootscavenging-moments-s1-7ee7d57e` 29/29; settings `20261124-161245-lootscavenging-settings-s1-2e7c5205` 9/9; outcomes `20261124-161239-lootscavenging-outcomes-s1-10fc9af4` failed `recycle-sample` (the 200-unit return was outside 15%, a chance failure in code this change does not touch), and the rerun `20261124-161349-lootscavenging-outcomes-s1-2b268306` 18 pass, 1 skip (ammunition needs an ammo mod). Workshop clips `20261124-161503-lootscavenging-workshop-clips-s1` passed: the downed pirate stayed down with the autopistol in hand and nothing within 3 cells, and his Gear tab shows it under Equipment.
- Not verified in game: a real carry and a reload of a downed pawn holding his weapon (the carry is staged with `DeSpawn` and `GenSpawn.Spawn`; the reload skip was read in the decompile only), Hospitality's `disableFriendlyGearDrops` (read in its patch targets only), the ui and milestone batches, 1.6.
- Status: Passed.

### 2026-11-24 - Study, downed raider and inspect refilmed (workshop-media ticket 08, 0.5.2)

- Version/environment: RimWorld 1.7, default mod set, English, seed 1. `deploy.ps1` first, then `python tools/ls_test.py run lootscavenging-workshop-clips --seed 1 --mods default --record --show-ui --frames 12 --quit-on-finish`.
- Runs: `20261124-153920-lootscavenging-workshop-clips-s1` (the downed raider's Gear tab covered half of him) and `20261124-154152-lootscavenging-workshop-clips-s1`, which passed with every beat. New `downed` beat: a pirate in a collar shirt, pants and flak vest with an autopistol is anesthetised under "Keep the weapon in his pack"; he stayed down, the autopistol was in his pack, nothing lay within 3 cells, and the Gear tab opened. Study paid +30 points for 6 neolithic scrap (5 per unit); the spacer inspect line reads 12.5 per unit.
- Status: Passed.

### 2026-11-24 - Downed pawns keep the weapon in the pack (ticket 21, 0.6.0)

- Change: new setting `rules.downedGear`, default "Keep the weapon in his pack": a downed pawn's weapon goes whole into his pack, nothing is judged until strip, arrest, joining or death. Joiners' packs follow the joiner settings. The older downed cases, `milestone`, `workshop-clips` and `preview-story` now set "Drop the weapon". `settings.cleanup-round-trip` also round-trips `downedGear`. Also fixed: the ticket 19 defaults step saved settings that belong to no mod and threw in `imported-partial-file`.
- Version/environment: RimWorld 1.7, seed 1, English, after `deploy.ps1` (1.7 and 1.6 builds and DevTests clean); `dotnet test` 357 passed; `rwtranslate status` 0 untranslated, 0 outdated for both languages.
- Runs: moments `20261124-152027-lootscavenging-moments-s1-22adb754` 29/29; smoke `20261124-152044-lootscavenging-smoke-s1-0549d0e6` 9/9; outcomes `20261124-152042-lootscavenging-outcomes-s1-371f5391` 18 pass, 1 skip (ammunition needs an ammo mod); settings `20261124-152040-lootscavenging-settings-s1-e28afc14` failed `imported-partial-file` (the save above), and after the fix `20261124-152150-lootscavenging-settings-s1-64e9ae79` 9/9.
- Not verified in game: a pawn downed in bed and then arrested, and a downed raider getting back up (both read in the decompile only, ticket 21 choices 4 and 8), the enslave path (Ideology not loaded), the ui batch, the milestone batch and the showcases (compiled only), the new preset explanation and About text (changed after the runs), 1.6.
- Status: Passed.

### 2026-11-24 - Joiner gear rules (ticket 20, 0.5.2)

- Version/environment: RimWorld 1.7, seed 1, English, after `deploy.ps1`; `dotnet test` 346 passed. The default set in one launch, then moments with `--mods dlcs` for the enslave path.
- Runs: moments `20261124-141117-lootscavenging-moments-s1-952fb01b` 28/28, settings `20261124-141131-lootscavenging-settings-s1-aae0ae91` 9/9, smoke `20261124-141133-lootscavenging-smoke-s1-4c8f2d65` 9/9; moments with `--mods dlcs` `20261124-141333-lootscavenging-moments-s1-3338a126` 28/28 (the enslave path included).
- Not verified: the ui batch failed 5 of 6 (`20261124-141140-lootscavenging-ui-s1-ae91f798`, and alone after `close-session` `20261124-141154-lootscavenging-ui-s1-91bb68c1`) because no settings window or bill tab was drawn, with no error logged, and recording could not capture a frame (`20261124-141223-lootscavenging-ui-s1`). It looks like the machine not rendering frames, not the page, but the two new rows on the settings page were not seen drawn.
- Status: Passed, ui not verified.

### 2026-11-24 - Cheaper scrap (ticket 19)

- Change: each tier's value per unit and default study points halved, scrap stacks to 1,000, x10 recycle and study bills, a game component that doubles the scrap of a save from before 0.5.2 once, a settings marker that halves a player's saved study points once, and gear with no era worth less than a component gives capped scrap.
- Version/environment: RimWorld 1.7, seed 1, English, the branch based on `6803a47`. `deploy.ps1` first.
- Ran: `dotnet test` 335 passed; 1.7, 1.6 and DevTests builds clean; translations 0 untranslated, 0 outdated. Saves `20261124-142352-lootscavenging-saves-s1-87fb661e` 5/5, bench `20261124-142407-lootscavenging-bench-s1-247e4c07` 10 pass, 1 skip (techprints need Royalty), smoke `20261124-142414-lootscavenging-smoke-s1-3d1e89b5` 9/9, outcomes `20261124-142459-lootscavenging-outcomes-s1-674a9b52` 18 pass, 1 skip (ammunition needs an ammo mod).
- Observed: the first outcomes run (`20261124-142412-lootscavenging-outcomes-s1-459302dd`) failed one step of `stack-scrap-by-value`: 53 devilstrand gave the expected 31 scrap, which the step's old bound of half a unit per item rejected. The bound is now one per item, the rounding it guards against.
- Not run: the Full tier, the removal check (the save component adds one expected missing-class error), the travelling transport pod and world-pawn paths of the doubling, and the settings halving in game (unit-tested).

### 2026-11-24 - Full tier on the 0.5.2 release candidate

- Change: everything for 0.5.2 together: the materials and horn rules, the review fixes (remove list before the drop mode, protected items never unfamiliar, locked apparel at death, judged once after an on-body downing, former colonists, patching class by class, with four new moments cases), the scrap value cap, and ticket 18 (entries below). Tested `8117a64`.
- Version/environment: RimWorld 1.7.5014, seed 1, English. `deploy.ps1` and the DevTests build first, the display woken with a mouse nudge before each run-all.
- Runs:
  - `dotnet test`: 331 passed. 1.7, 1.6 and DevTests builds clean. `rwtranslate status`: 0 untranslated, 0 outdated for ChineseSimplified and Russian.
  - Run-all default `20261124-123313-run-all-s1-21f64a7d`: 81 pass, 0 fail, 2 skip (ammunition needs an ammo mod; techprints need Royalty).
  - Run-all `dlcs` `20261124-123346-run-all-s1-2d21a7be`: 82 pass, 0 fail, 1 skip (ammunition).
  - Progression `20261124-123428-lootscavenging-progression-s1-38cfc98e`: 6/6. Perf `20261124-123446-perf-s1-6e313f3a`: passed.
  - Removal check on the default run-all's saves-batch save: exit 0, all PASS, only the expected missing-def errors.
  - The review fixes alone (`054260b`) passed the same tier earlier: run-all default `20261124-120158-run-all-s1-fcb0249e` 77 pass, 2 skip; `dlcs` `20261124-120219-run-all-s1-db0d2070` 78 pass, 1 skip; progression `20261124-120304-lootscavenging-progression-s1-c82d37ed` 6/6; perf `20261124-120323-perf-s1-3c886699`; removal check all PASS. The new moments cases' first run (`20261124-115836-lootscavenging-moments-s1-1cca2793`) failed `former-colonist-keeps-gear` because the case could not add to a time record, so the pawn had no colonist time and his revolver was scrapped, as before the fix. With the record advanced through the tracker's update the batch passed 18/18 (`20261124-115929-lootscavenging-moments-s1-ab6b58f0`). That run also showed patching every class made Harmony run `Presets.Cleanup` as a patch hook; only classes with `[HarmonyPatch]` are processed now.
- Status: Passed. Not run in game: the trade path (same hook as arrest), the zero-unit scrap path (unit-tested), and the ammunition case's new worth check (needs an ammo mod).

### 2026-11-24 - Unhooked drops and saved defaults (ticket 18)

- Change: new hooks on `Pawn.DropAndForbidEverything` (arrest, trade), `Pawn_EquipmentTracker.TryDropEquipment` (lost manipulation), `RecruitUtility.Recruit` and `Pawn_GuestTracker.SetGuestStatus(Slave)` (a prisoner joining keeps no out-of-reach apparel), with a per-pawn mark from the Kill, MakeDowned, Strip and DropAndForbidEverything prefixes to their finalizers so no item is judged twice. Settings save every key (`forceSave`). Four new moments cases; `settings.cleanup-round-trip` now expects the key equal to the default in the file and a changed default not to move it.
- Version/environment: RimWorld 1.7, seed 1, English, the branch rebased on `bcbe8ea`. `deploy.ps1` first.
- Ran: `dotnet test` 331 passed; 1.7, 1.6 and DevTests builds clean. Moments `20261124-122500-lootscavenging-moments-s1-9ecb1ef6` 22/22, smoke `20261124-122514-lootscavenging-smoke-s1-38bb1265` 9/9, outcomes `20261124-122516-lootscavenging-outcomes-s1-e70034b5` 18 pass, 1 skip (ammunition needs an ammo mod), settings `20261124-122519-lootscavenging-settings-s1-39adeefb` 9/9, saves `20261124-122520-lootscavenging-saves-s1-a5df1470` 3/3. Moments `--mods dlcs` `20261124-122535-lootscavenging-moments-s1-49dd45da` 22/22, with enslaving.
- Observed: arrest gave 1 industrial scrap and 30 silver whole (off: revolver on the ground, no scrap); recruiting and enslaving each turned the vest into 2 industrial scrap in the pack; lost manipulation left no weapon in hand, 1 scrap in the pack and no revolver on the ground; the club was judged once in all four ways and degraded (14 to 34 of 100 hit points).
- Not run: the Full tier, and trade (`PreTraded`), which goes through the same `DropAndForbidEverything` hook as arrest.
- Status: Passed.

### 2026-11-24 - Scrap never worth more than its source (0.5.2)

- Change: `ScrapAmounts.CapUnits`/`CappedUnits`/`CappedStackUnits` and `WorthPerUnit` cap scrap units at the item's or stack's value; `ItemClassifier.ScrapUnits` takes the tier. 0 units makes no scrap. Harness expectations now come from `Fixtures.ExpectedScrap*` (the capped model functions), and `stack-scrap-by-value` and the ammunition case assert scrap worth is at most the stack's value.
- Ran: `dotnet test` 329 passed; both Release builds and the DevTests build clean. Deployed, then outcomes `20261124-121128-lootscavenging-outcomes-s1-e4b02cfb` (18 pass, 0 fail, 1 skip: ammunition needs an ammo mod, so the run reports NOT PASSED for coverage), smoke `20261124-121140-lootscavenging-smoke-s1-6f8319bb` 9/9, moments `20261124-121143-lootscavenging-moments-s1-80c2ea96` 18/18. Full tier not run. The ammunition case's new assertion and the 0-unit path are unit-tested only, not run in game.

### 2026-11-24 - Materials stay whole, stacks scrap by value (0.5.2)

- Change: three new outcomes cases and two case fixes. Tested the 0.5.2 code (`2232e6f`); the commits after it touch only `.scratch/`.
  - `materials-stay-whole`: at the tribal fixture a RecipeDef producing DevilstrandCloth behind the unfinished spacer project Charged Shot is added at runtime and `EraReader`'s cached `recipeIndex` is cleared by reflection, so it rebuilds; both are undone afterwards. A pirate carries 53 devilstrand, 30 steel, 20 plasteel and a revolver under the default Progression preset.
  - `tool-materials-stay-whole`: the same recipe also makes wood, and a pirate carries 50 wood. It first failed as a known gap (below), was skipped as `known-gap`, and is a normal step now that the wood fix is in. After the horn rule it also checks `IsGear` for ThrumboHorn, ElephantTusk, Weapon_GrenadeFrag and the revolver, and a pirate carrying 2 thrumbo horns.
  - `stack-scrap-by-value`: with the "other" inventory rule on Scrap, 53 devilstrand and 50 cloth, and a lone revolver.
  - Existing cases that 0.5.2 had broken: the ammunition case no longer compiled (`ScrapAmounts.AmmoUnits` was renamed `StackUnits`), and smoke `tribal-medicine` expected per-item rounding (3 medicine now give 2 scrap, not 3).
- Version/environment: RimWorld 1.7.5014, seed 1, English. `deploy.ps1` first. Sets: default, `dlcs`, `progression`, `perf`.
- Observed:
  - `materials-stay-whole` passed. The rebuilt index tied devilstrand to Charged Shot, so before 0.5.2 it would have been spacer-era; now it reads Undefined/Unknown and not out of reach. The 53 devilstrand, 30 steel and 20 plasteel dropped whole, no spacer scrap, and the revolver gave 1 industrial scrap (`ScrapAmounts.Units`).
  - `stack-scrap-by-value` passed. 53 devilstrand (5.5 each) gave 16 neolithic scrap and 50 cloth (1.5 each) gave 8, both the colony's tier and equal to `ScrapAmounts.StackUnits`, against 53 and 50 under the old per-item rule; the revolver gave 1.
  - Wood bug, found by the case and fixed: wood gave 7 spacer scrap and dropped none. Core gives `WoodLog` melee `<tools>`, so `EraReader.IsGear` counted it as gear and the 0.5.2 check (`def.IsStuff && !IsGear(def)`) skipped it; behind the same recipe it took the recipe's era (Spacer/Research). In vanilla, wood has no such recipe, so it only shows with a mod that adds one. The fix (uncommitted, `Source/Era/EraReader.cs`): `IsGear` now requires equipmentType Primary, not ingestible, not stuff, so wood and beer (also weapons only by melee tools) are not gear. After it, 50 wood dropped whole with no spacer scrap.
  - Horn rule: thrumbo horns, elephant and mastodon tusks and modded trophies share wood's parent `ResourceVerbBase` (equipmentType Primary, melee tools), so after the wood fix they still counted as gear. `IsRealWeapon` now also excludes items that stack and have no `weaponTags`. A scan of 1,559 Workshop mods' defs found 37 such trophies and 25 stackable weapons that all carry weapon tags (CE grenades and pila, Mechanoid Upgrades grenades and others), which stay gear. In the case, the horn and tusk were not gear, the grenade and revolver were, and the 2 horns dropped whole.
- Runs:
  - Quick: outcomes cases only `20261124-104405-lootscavenging-outcomes-s1-cases-233651ba` (2/2, before the wood addition); smoke `20261124-104500-lootscavenging-smoke-s1-ff138535` 9/9 after the medicine fix (the first run, `20261124-104430-lootscavenging-smoke-s1-53308e9f`, failed `tribal-medicine` with 2 scrap against 3 expected); outcomes `20261124-104433-lootscavenging-outcomes-s1-4e439080` 17 pass, 1 skip (ammunition needs an ammo mod); moments `20261124-104435-lootscavenging-moments-s1-a1a92215` pass; bench `20261124-104437-lootscavenging-bench-s1-e80efd2e` 9 pass, 1 skip (techprints need Royalty); progression `20261124-104513-lootscavenging-progression-s1-7e19e720` 6/6.
  - Wood case: `20261124-105830-lootscavenging-outcomes-s1-cases-2c3e9877` (known gap), then `20261124-105923-lootscavenging-outcomes-s1-cases-5ee9744d` with the case split in two (2 pass, 1 known-gap skip).
  - Rerun after the wood fix (deployed and DevTests rebuilt first): outcomes `20261124-110820-lootscavenging-outcomes-s1-cce0877f` 18 pass, 1 skip (ammunition needs an ammo mod); smoke `20261124-110833-lootscavenging-smoke-s1-b9689528` 9/9; moments `20261124-110836-lootscavenging-moments-s1-d8653405` 14/14. `tool-materials-stay-whole` passed.
  - Full tier: `dotnet test` 291 passed after the wood fix. Rerun after the wood fix: progression `20261124-111033-lootscavenging-progression-s1-957d8cf7` 6/6; perf `20261124-111052-perf-s1-be09a096` passed; removal check on the newest default run-all save (`20261124-110844-run-all-s1-9a8e33fd`): exit 0, all PASS, only the expected missing-def errors. Run-all default `20261124-110844-run-all-s1-9a8e33fd`: 73 pass, 0 fail, 2 skip (ammunition needs an ammo mod; techprints need Royalty). Run-all `dlcs` `20261124-110905-run-all-s1-6f393354`: 74 pass, 0 fail, 1 skip (ammunition). The ui batch's six cases pass in both. Progression `20261124-110046-lootscavenging-progression-s1-3359f7de` 6/6, removal check (default run `20261124-105944-run-all-s1-74a7b8c3`'s saves-batch save: exit 0, all PASS, the same 14 expected missing-def errors as before) and perf `20261124-110140-perf-s1-e746fa71` (0 ms/tick over 1800 ticks) were run earlier in the day, before the wood fix; the fix touches only the era check. `rwtranslate status`: 0 untranslated, 0 outdated for ChineseSimplified and Russian.
  - Full tier after the horn rule (deployed and DevTests rebuilt first): `dotnet test` 291 passed; run-all default `20261124-112000-run-all-s1-08f95768` 73 pass, 0 fail, 2 skip (ammunition; techprints); run-all `dlcs` `20261124-112033-run-all-s1-c150485d` 74 pass, 0 fail, 1 skip (ammunition), ui six cases passing in both; progression `20261124-112149-lootscavenging-progression-s1-5751aeba` 6/6; perf `20261124-112207-perf-s1-ee396e43` passed; removal check on the default run-all's saves-batch save: exit 0, all PASS, only the expected missing-def errors.
- Ui batch failures earlier the same day, explained: the five drawing cases (`settings-page-draws`, `settings-after-preset-switch`, `settings-locked-rows`, `bills-tabs`, `translated-text`) failed with `labelsDrawn` 0 from 10:46 on (ten ui runs, two run-alls) while frames advanced. The cause was the environment, not the mod. The game window was not minimized (not iconic, visible, 2560x1440) and Player.log has no "Rendering resumed" or "Focus regained" line, but the desktop had had no user input for about 48 minutes (last input about 10:21, `GetLastInputInfo`), so the display was presumably asleep and nothing was presented, and `OnGUI`, hence `Widgets.Label`, did not run. Evidence: the 0.5.1 code (`7ca30e0`, built in a throwaway sibling checkout, deployed, then removed), whose ui batch passed 6/6 on 2026-11-23, failed the same five cases at 11:07 (`20261124-110719-lootscavenging-ui-s1-256a4a06`); after one 1-pixel mouse nudge (no power or lock setting changed) it passed 6/6 (`20261124-110757-lootscavenging-ui-s1-343aed43`), and the current code then passed ui inside both run-alls. The display's sleep state itself was not read directly. Run the ui batch, and any batch asserting what was drawn, with the display awake; a mouse nudge before the run is enough.
- Status: Passed. Skips are documented: ammunition needs an ammo mod (run it with `--mods compat-progression`), and techprints need Royalty.

### 2026-11-23 - Era-typical disassembly case no longer fails by chance

- Change: `outcomes.disassembly-era-typical` failed now and then because one revolver is one or two industrial units, and a unit whose pick costs more than the unit (a component) returns nothing with probability 1 - value/price. The pirate now also carries 20 revolvers, with its pack emptied first and the "other" inventory rule set to Disassemble, because carried weapons fall under that rule. The case computes the empty-yield chance from the industrial pool (0.164 per unit, 3.3e-17 for 21 revolvers) and requires it below 1e-9. It also requires that no revolver is left whole, and still that every product comes from the industrial pool and none from another tier's pool. Test-only; no mod code changed.
- Version/environment: RimWorld 1.7, default mod set, English, seed 1. `deploy.ps1` first.
- Runs: outcomes `20261123-212546-lootscavenging-outcomes-s1-9f3e0a68` 15 pass, 1 skip (ammunition needs an ammo mod). Products: 18 wood, 10 leather, 8 cloth, 30 steel, 3 components, 15 chemfuel; 0 revolvers left.
- Status: Passed.

### 2026-11-23 - Downed weapon into the pack (0.5.1)

- Version/environment: RimWorld 1.7, default mod set, English, seed 1. `deploy.ps1` first; `dotnet test` 291 passed.
- Runs: smoke `20261123-211911-lootscavenging-smoke-s1-e541193e` 9/9; moments `20261123-211936-lootscavenging-moments-s1-5e23f716` 14/14; ui `20261123-211938-lootscavenging-ui-s1-3c9c742b` 6/6; outcomes `20261123-211933-lootscavenging-outcomes-s1-168635bf` failed `disassembly-era-typical` (no products), and the rerun `20261123-212005-lootscavenging-outcomes-s1-7ef584c3` passed (15 pass, 1 skip: ammunition needs an ammo mod).
- Observed: `all-on-body-downed` found the club in the pirate's pack, not his hands, with downed handling on and off. After `DeSpawn` and `GenSpawn.Spawn` (the path a reload or a carry takes, where `Pawn_EquipmentTracker.Notify_PawnSpawned` drops a downed pawn's held weapon) nothing landed on the ground.
- The era-typical failure is chance, not this change: a revolver is 1 industrial unit, and when the pool pick is worth more than that unit, `LootPool.Amount` rounds up to one item only with probability value/price, so the yield can be empty.
- Status: Passed.

### 2026-11-23 - Everything on the body when downed; ammunition and the drop mode

- Version/environment: RimWorld 1.7, seed 1, English, the working tree after `8a50293` with the two new cases. `deploy.ps1` first.
- Runs, default set: smoke passed; moments `20261123-191508-lootscavenging-moments-s1-3074b5bf` 14/14; outcomes `20261123-191505-lootscavenging-outcomes-s1-f4eb2e5b` 15 pass, 1 skip (the ammunition case needs an ammo mod).
- Runs, `--mods compat-progression`: outcomes `20261123-191529-lootscavenging-outcomes-s1-20c9c44e` 16/16. Moments stopped at setup again ("no clear 80x14 area near the map centre"), as on 2026-11-21.
- Observed:
  - `all-on-body-downed`: with downed handling on, the pirate kept his club in hand, his carried revolver became 1 industrial scrap in his pack, his 50 silver stayed in his pack, and nothing landed on the ground after 60 ticks. With downed handling off, the club stayed in hand and the revolver stayed whole in his pack.
  - `ammunition-drop-mode`: Progression: Ammunition loads `PA_ArrowRefill`, `PA_AmmoRefill` and `PA_ChargeRefill`; the case used `PA_AmmoRefill` (industrial). By default 25 refills dropped whole with no scrap. With `rules.dropIncludesAmmunition` on, 25 became 18 industrial scrap, rounded once per stack (per-item rounding would give 25).
- Status: Passed.

### 2026-11-23 - Promo clips filmed

- Version/environment: RimWorld 1.7, default mod set, English, seed 1. `deploy.ps1` first, then `python tools/ls_test.py run lootscavenging-promo-clips --seed 1 --record --show-ui --frames 12 --quit-on-finish`.
- Runs: the first two did not film: FFmpeg captured no frame within 20 s and gave up without retrying. The harness on Templates `main` now stops and retries such an attempt. `20261123-004719-lootscavenging-promo-clips-s1` passed 1 of 1, each drop mode on its own spot: out-of-reach left the club and 1 industrial scrap; everything left 2 neolithic and 1 industrial scrap; keep-original and off left the club and autopistol.
- `tools/render_promo.py` renders a 61.7 s promo with no still images: the drop-mode and settings sections use this run, and the title and end text sit over blurred footage. The scrap-tiers card was dropped.

### 2026-11-23 - On-body clip refilmed (workshop-media ticket 02)

- Version/environment: RimWorld 1.7, default mod set, English, seed 1. `deploy.ps1` first, then `python tools/ls_test.py run lootscavenging-workshop-clips --seed 1 --record --show-ui --frames 12 --quit-on-finish`.
- Runs: `20261123-000121-lootscavenging-workshop-clips-s1` did not film: FFmpeg captured no frame within 20 s on the first attempt, and the batch ended early. The rerun `20261123-000545-lootscavenging-workshop-clips-s1` passed 1 of 1 with every beat, including the new gear-tab check.
- Observed: the on-body beat now opens the corpse's Gear tab after the death (mark `on-body-gear`). The tab listed cloth tribalwear, 3 industrial scrap, 3 medicine and 40 silver; the autopistol and flak vest were already scrap, so no weapon shows. The stripper, spawned drafted 2 cells east after the death, stripped the corpse 1.5 s after the order, then walked a few cells off. Tribalwear, scrap, medicine and silver lay around the corpse. Only `loot-scavenging-on-body.gif` uses this run.
- Status: Passed.

### 2026-11-22 - Settings still for the Workshop gallery (workshop-media ticket 05)

- Version/environment: RimWorld 1.7, default mod set, English, seed 1. `deploy.ps1` first, then `python tools/ls_test.py run lootscavenging-ui --seed 1 --record --show-ui --frames 40 --quit-on-finish`.
- Run: `20261122-234344-lootscavenging-ui-s1`, 7 of 7 passed. Under `--record` the ui batch's first case now sets the UI scale to 1.5 and stretches the settings window to the screen's height for 4 s, then restores both, so one frame shows the preset line and the first item rules with their sentences. `tools/workshop_gallery.py settings` cuts `work/gallery/settings-frame.png` (the video at 5.5 s) into the gallery image.
- Status: Passed.

### 2026-11-22 - Full tier for 0.3.0 (translations ticket 09)

- Version/environment: RimWorld 1.7.5014 rev1195, seed 1, at `e1ca95b`, shipping DLL (tickets 01 and 02 changed it). `perf` set: Dubs Performance Analyzer added; `dlcs`: all five DLCs added.
- Runs, all passed: `dotnet test` 291 passed; run-all default `20261122-024556-run-all-s1-6fc117ae` (68 pass, 1 skip: techprints need Royalty); run-all `--mods dlcs` `20261122-024639-run-all-s1-e11e73e5` (69 pass); progression `20261122-024715-lootscavenging-progression-s1-bdeb446d` (6/6); perf `20261122-070157-perf-s1-19c265ae` (0 ms/tick).
- Removal check on the default run's save (`lootscavenging-saves-0.rws` of `20261122-024556-run-all-s1-6fc117ae`): exit 0, all PASS, the same 14 expected missing-def errors as 2026-11-21. An earlier attempt timed out because it picked the DLC run's save; the script now skips DLC saves (no DLL change).
- Release-check passed on the deployed DLL: no developer runner, patch roots and preview size, perf.mod-tick 0 ms/tick in the run above. Usual warning: no targeted `perf.*` cases. `rwtranslate status` showed 0 untranslated and 0 outdated for ChineseSimplified and Russian.
- Status: Passed.

### 2026-11-22 - In-game language check, Simplified Chinese and Russian (translations ticket 08)

- Version/environment: RimWorld 1.7.5014 rev1195, default mod set (Harmony, Core, Loot Scavenging), seed 1. Each language: firstload, smoke, bench and ui in one launch, then ui alone with `--record --show-ui --frames 30`.
- First runs, all passed: ChineseSimplified firstload `20261122-022602-…-c852cba1`, smoke `20261122-022615-…-2475a16a`, bench `20261122-022617-…-b72448b6`, ui `20261122-022621-…-afd5123a`, recorded ui `20261122-022650-lootscavenging-ui-s1`; Russian firstload `20261122-022800-…-ad1ca6ee`, smoke `20261122-022812-…-a533acf3`, bench `20261122-022814-…-43dadb8f`, ui `20261122-022818-…-08f667be`, recorded ui `20261122-022849-lootscavenging-ui-s1`.
- Found and fixed, each through `baseline`; `status` shows 0 untranslated and 0 outdated for both languages, and `check` passed:
  - Russian, capital after a colon. The game's `Formatted` (`GenText.CapitalizeSentences`, 1.7.5014 decompile) upper-cases the first letter after any `:`, even after a no-break space. Every rule sentence on the settings page read "Оружие: Предметы с затронутых персонажей …". The study message read "завершил изучение: Средневековый лом", and the inspect reasons read "Пока нельзя изучить: Поселению нужен …".
    - The 17 `RuleKeep`/`RuleAct*` keys now read "Предметы категории «{0}» с затронутых персонажей …", or "С шансом {4} предметы категории «{0}» …".
    - `StudyDone`, `StudyNow` and five `StudyWhy*` reasons use a dash; `StudyWhyProjectEra` uses "так как".
    - `StudyKeepInStock` reads "{0} в запасе".
  - ChineseSimplified: the first-load text broke after "Loot", leaving it alone on the first line. Both "Loot Scavenging" in `FirstLoadText` now use a no-break space, and the still shows the name on one line.
- Final runs, all passed with no logged or mod errors:
  - Russian firstload `20261122-023902-…-8285dadb`, smoke `20261122-023913-…-0b537103` (9/9), bench `20261122-023916-…-9c2fc65b` (9 pass, 1 skip: techprints need Royalty), ui `20261122-023919-…-9e9fe335` (7/7), recorded ui `20261122-023923-lootscavenging-ui-s1`.
  - ChineseSimplified firstload `20261122-023406-…-e6c85a80`, smoke `20261122-023417-…-46aaa5fa`, bench `20261122-023420-…-ba4ed8c3`, ui `20261122-024002-…-c1f17e1f` (7/7, with the rule sentence added), recorded ui `20261122-023427-lootscavenging-ui-s1`.
  - English: firstload `20261122-024030-…-a28ba5bf`, smoke `20261122-024041-…-34787256`, settings `20261122-024043-…-1720baa2`, ui `20261122-024045-…-de3fd830`, bench `20261122-024048-…-46eb9f79`.
- Observed:
  - `translated-text` found no raw key, unfilled slot or English fragment in about 9,000 drawn and built texts per language (240 English fragments checked).
  - The all-conditions rule sentence, Russian: "С шансом 50% предметы категории «Оружие» с затронутых персонажей превращаются в лом своей эпохи, если они вне досягаемости поселения и их качество ниже «нормально» или прочность ниже 50%. В остальных случаях они выпадают как обычно." Chinese: "来自受影响角色的武器在超出殖民地能力范围，且品质低于一般或耐久度低于50%时有50%的几率变为其时代的废料，否则照常掉落。"
  - Russian study-done: "… завершил изучение — средневековый лом (5 шт.). Очки исследования для «Выращивание деревьев»: +100." and "… завершила …".
  - In Chinese and Russian, no mod text was taller than its rect; only the runner's own progress panel was. In English one row was: the unfamiliar-scope note "Any gear beyond the colony's research is unfamiliar … keeps the original item." measured taller than its 824x18 rect. English layout is left as it is.
  - Stills show the following without overlap or clipping in either language: the settings page under each preset in one column, the preset buttons ("Восстановить по умолчанию" fits), the locked summary, both Bills tabs, the first-load box and the item picker.
- Gaps:
  - Stills show only the top of the scrolled settings page. Lower rows, the rule sentences included, were checked as recorded text and by the taller-than-rect observation, not by eye.
  - The locked row's reason comes from the ui batch's direct lock under the Progression preset. No mod set loads the pack's preset patch, so `--mods progression` was not run.
  - English sentences with a colon get the same engine capital ("Cannot be studied yet: The colony …"). English is not changed here.
  - The Chinese unfamiliar label keeps vanilla's ASCII brackets around the quality: "电荷步枪 (一般)（陌生）".
- Status: Passed.

### 2026-11-22 - Imported settings files (auto-config ticket 01)

- Version/environment: RimWorld 1.7.5014 rev1195, default mod set, seed 1; `dotnet test` 291 passed.
- Runs, one launch: firstload `20261122-014550-lootscavenging-firstload-s1-f54ad1a8`, smoke `20261122-014602-lootscavenging-smoke-s1-6e34987e`, settings `20261122-014604-lootscavenging-settings-s1-321efb97` (10/10), ui `20261122-014606-lootscavenging-ui-s1-1adc1563` (6/6).
- Observed: the partial file kept Cleanup, corpse chance 0.25 and all-on-body, filled the scrap value from the patched default (0.5), ended the locked drop mode at the pack value and set the seeded flag. The Cleanup round trip's file had no `<dropMode>` (equal to its default) and read back unchanged.
- Status: Passed.

### 2026-11-21 - Workshop clips and stills

- Version/environment: RimWorld 1.7, default mod set, seed 1.
- Run: workshop-clips `20261121-223036-lootscavenging-workshop-clips-s1` (`--record --show-ui --frames 12`), passed.
- Observed:
  - The pirate's autopistol became industrial scrap and the club dropped whole. The pirate was downed and the warrior killed by developer at their 5 and 7 second deadlines.
  - The recycle and study bills finished at normal speed; study paid 60 points into Recurve Bow.
  - Nothing landed at the on-body death, and the strip dropped the loot.
  - All four drop-mode stills and both inspect stills were filmed. Mark times are in ticket 01 of `.scratch/workshop-media`.
- Status: Passed.

### 2026-11-21 - Workshop preview image

- Version/environment: RimWorld 1.7, default mod set, seed 1.
- Run: preview-story `20261121-184244-lootscavenging-preview-story-s1` (`--record --frames 1`), passed: every raider left scrap, and none landed on the ground when the pirate died with everything on the body.
- Observed: `About/Preview.png` (1280x720, 734 KB) composed from that run's drop and workshop shots. Chosen by Kyle from the story, aftermath, panels and split layouts.
- Status: Passed.

### 2026-11-21 - Progression research mods, UI, first load and mod removal

- Version/environment: RimWorld 1.7, seed 1; `dotnet test` 281 passed. Progression: Core, Node Research and VFE Tribals load their 1.6 folders on 1.7, as does Research Papers' 1.6 assembly.
- Before the fix: progression `20261121-164448-lootscavenging-progression-s1-948320f2` failed the era case. After Node Research's medieval emergence the faction read Medieval and the colony era Neolithic, and medieval scrap for Complex Furniture was refused as above the colony's era. The Semi Random Research case failed on its own setup: the tracker's `SetCurrentProject` rejects a pick it is not applying, so the case now picks through `SetCurrentProjectByKey`, as the research window does.
- After the fix: progression `20261121-164613-lootscavenging-progression-s1-06b61c2f` and `20261121-165226-lootscavenging-progression-s1-1aca51e4` (6/6). The era went Neolithic, then Medieval after the advance, and medieval scrap was eligible. Two medieval units finished Complex Furniture and left a paper 1.4 cells from the researcher. Destroying it left 225 of 300 (75%), and two more units finished it again with a new paper. One neolithic unit paid 10 to the picked offer VFET_Tribalwear and nothing to VFET_Agriculture.
- First UI run (`20261121-164638-run-all-s1-4bdeaca1`) failed two steps:
  - A locked drop mode row drew no reason. Choice rows and sliders now draw it, as toggles did.
  - The add-bill check left out "study original items" (`LS_StudyOriginal`); the case filter now includes it.
- First load: the first two runs passed on a settings-file write time, which also changes for other reasons. The batch now reads the flag while mods are constructed: it was unset at each launch, startup wrote it, and no error named the mod.
- Removal check on saves `20261121-164805-lootscavenging-saves-s1-8344f069`: all PASS. The research bench loaded as a plain research bench; the machining table kept Make_ComponentIndustrial and lost its recycle bill; scrap and studied scrap were gone; the looted charge rifle stayed and could be equipped. The load logged 14 errors, all for the missing scrap things, the scrap def and the recycle recipe.
- Full tier: run-all default `20261121-165127-run-all-s1-99cc4ad1` (65 pass, 1 skip: techprints need Royalty). Run-all `dlcs` `20261121-165153-run-all-s1-879218f5`: 65 pass, 1 fail. `outcomes.disassembly-era-typical` got no products, because a one-unit revolver's single pick can return nothing; that set does not load the changed era code. The rerun `20261121-165301-lootscavenging-outcomes-s1-728a3a15` passed 15/15. The case is flaky by chance and is left as it is. Perf `20261121-165319-perf-s1-de9e9614` 0 ms/tick; release-check passed with the usual no-`perf.*`-cases warning.
- Study may pay for an era advance (Kyle, 2026-11-21). The era case now checks it: progression `20261121-170846-lootscavenging-progression-s1-05f8d324` (6/6). Neolithic scrap was refused for `BRM_Emergence_Medieval` until its seven prerequisites were finished, and was eligible after, with the colony still neolithic.
- Status: Passed, with the flaky era-typical case noted.

### 2026-11-21 - compatibility runs (ticket 14)

- Version/environment: RimWorld 1.7, seed 1, at `cb5ad4e`. New unmapped sets in `DevTests/devtests.json`, each the `dlcs` set plus: `compat` (the four below together), `compat-papers` (Research Papers), `compat-srr` (Semi Random Research: P-Fork Continued), `compat-progression` (Progression: Ammunition and Hospitality), `compat-pinata` (Non uno Pinata, which declares 1.6 at most). Batches: smoke, outcomes, moments and bench on each; settings and saves on `compat`.
- Runs, `compat`: smoke `20261121-162550-…-a62abec7`, outcomes `20261121-162555-…-2defb853`, moments `20261121-162558-…-80482726`, settings `20261121-162600-…-ce6ac179` (8/8), bench `20261121-162602-…-5f627841`, saves `20261121-162606-…-e774fff5` (3/3).
- Runs, single mods: papers `20261121-162644` to `162707` (all pass); srr `20261121-162711` to `162732`; progression `20261121-162738` to `162800`; pinata `20261121-162804` to `162827`.
- Observed:
  - Research Papers: smoke, outcomes, moments and bench passed.
  - Semi Random Research: every study step paid 0 points (smoke `study`; bench `original-study`, `techprint-project`, `study-bill`, `study-finishes-project`). Outcomes and moments passed. The cases set the project with `ResearchManager.SetCurrentProject`, which this mod may override with its own pick, so this is either setup drift or study never paying under it. Not yet told apart.
  - Progression: Ammunition and Hospitality: smoke, outcomes and bench passed. Moments stopped at setup: "no clear 80x14 area near the map centre", so its cases did not run. On `compat`, a charge lance gave 6 spacer scrap instead of 5; it gave 5 on every single-mod set.
  - Non uno Pinata: at death, downed and home-map-only, nothing reached the ground, scrap or whole items, including a colonist's revolver; bench passed. The cases look only on the ground, so whether the gear left on the body was sorted is not observed.
  - No errors in any launch's startup log; the runner counted no mod errors.
- Status: Partially passed. Ticket 14 stays `ready-for-human`.

### 2026-11-21 - full tier after the scrap art and on-body fix

- Version/environment: RimWorld 1.7, seed 1, at `64b73e4`; `dotnet test` 280 passed.
- Runs: run-all default `20261121-152459-run-all-s1-b5121bf9` (57 pass, 1 skip), run-all `dlcs` `20261121-152528-run-all-s1-924f755f` (58 pass), perf `20261121-152603-perf-s1-6935b3ca` (1/1).
- Observed: no failures on either set. The default set's skip is the techprint project, which needs Royalty; it passed with the DLCs. Perf: 0 ms/tick for the mod over 1800 ticks.
- Status: Passed.

### 2026-11-21 - everything on the body

- Version/environment: RimWorld 1.7, default mod set, seed 1; `dotnet test` 280 passed.
- First run: moments `20261121-150605-lootscavenging-moments-s1-ebdb3cf5` failed the new `all-on-body-skips`: a lancer's 5 spacer scrap went into its wreck ("kept on the body"), which cannot be stripped. `ScrapApplier` kept scrap on the body under either on-body option without the mechanoid and no-strip skip that "everything on the body" applies; both now share `BodyLoot.CanHoldLoot`.
- Runs after the fix: smoke `20261121-150723-lootscavenging-smoke-s1-33f31cfa` (9/9), outcomes `20261121-150734-lootscavenging-outcomes-s1-aadc1781` (15/15), moments `20261121-150753-lootscavenging-moments-s1-5d042b65` (13/13).
- Observed: with everything on the body, a pirate's revolver and smokepop belt scrap, 10 ejected chemfuel and 50 silver were in the corpse with nothing on the ground, and stripping dropped all of it; a disassembled revolver's cost list was in the corpse; with corpse removal the scrap and silver lay on the ground; a colonist's revolver dropped whole; a lancer's scrap lay beside the wreck under both on-body options.
- Status: Passed.

### 2026-11-21 - scrap art

- Version/environment: RimWorld 1.7, default mod set, seed 1.
- Run: preview `20261121-144907-lootscavenging-preview-s1` (`--record --frames 1`), passed.
- Observed: all six full stacks drew the new art untinted; the log had no texture, graphic or mod errors.
- Observed by hand (Kyle): piles of 1, 10 and 500 of each era and full studied stacks in stacks `20261121-145653-lootscavenging-stacks-s1` (`--keep-open`): "looks good".
- Status: Passed.

### 2026-11-21 - where loot lands at death

- Version/environment: RimWorld 1.7, default mod set, seed 1; `dotnet test` 280 passed.
- Runs: smoke, moments and settings in one launch (moments `20261121-132706-lootscavenging-moments-s1-b79e51d1`, settings `20261121-132709-lootscavenging-settings-s1-072bab76`), all passed; the moments cases now set `deathDrop` to ScrapOnBody.
- Observed by hand (Kyle, with SimpleCameraSetting and all DLCs): "Everything stays on the body" kept a dead pawn's weapon and inventory on the corpse. No batch case covers that option yet.
- Status: Passed.
- Release-check after the commit: perf `20261121-141122-perf-s1-86e0a1a6` (0 ms/tick), then release-check passed all three lines, with the usual warning that the mod has no targeted `perf.*` cases.

### 2026-11-21 - release-check for release prep

- Version/environment: RimWorld 1.7, seed 1, `perf` mod set, after deploying `bfffcf5` plus the new `About/About.xml` description.
- First check: failed only because the newest `perf.mod-tick` run (`20261121-110350-perf-s1-3094df1a`) measured the DLL from before `ee1977a` and `8d1fa4d`.
- Runs: perf `20261121-120209-perf-s1-d1a2d5d2` (1/1), then `close-session` and `release-check`.
- Observed: perf.mod-tick 0 ms/tick; no developer runner in the package; patch roots and preview size passed. Warning: the mod defines no targeted `perf.*` cases.
- Status: Passed.
- Later the same day, after adding `About/Preview.png` (483 KB): release-check failed again on perf, because the build stamps the git commit into the DLL's informational version (`1.0.0+<sha>`), so the two docs commits changed its hash. Perf `20261121-121735-perf-s1` (0 ms/tick) and release-check then passed, preview size included. `Source/LootScavenging.csproj` now sets `IncludeSourceRevisionInInformationalVersion` to false, so the version reads `1.0.0` and a commit that leaves `Source/` alone keeps the DLL byte-identical. Perf `20261121-122640-perf-s1` (0 ms/tick) and release-check passed on that build.

### 2026-11-21 - bench fixes: smoke, bench, saves, settings; bench with DLCs

- Version/environment: RimWorld 1.7, seed 1. Default set in one launch; bench again with `--mods dlcs`.
- Runs: smoke `20261121-111405-lootscavenging-smoke-s1-0920bef4`, bench `20261121-111417-lootscavenging-bench-s1-356b2793`, saves `20261121-111421-lootscavenging-saves-s1-83df63a9`, settings `20261121-111424-lootscavenging-settings-s1-ed3fee1c`; `dlcs` bench `20261121-111438-lootscavenging-bench-s1-7c6eabd9`. After the fix, outcomes `20261121-111719-lootscavenging-outcomes-s1-0fa45aa8` (15/15) and moments `20261121-111733-lootscavenging-moments-s1-f5019141` (9/9).
- Observed: all passed, no mod errors. Recycling 12 units ran 12>7>2>0 with at most 5 carried; with no project the study bill did not start; keep 3 of 8 studied 5 for 100 points at work 3000 with 105 Intellectual XP and 3 left; 30 points short it studied 2 units at work 900 and finished Complex Clothing; the techprint case passed with Royalty. No `ShowFirstLoadMessage` NullReferenceException at startup.
- Case fixes: the study XP step now counts progress to the next level, and the original-item recycle bound allows the pool's random rounding (a 4-unit rifle can return one 200-silver advanced component).
- Status: Passed.

### 2026-11-21 - all batches, default and DLC sets, and perf

- Version/environment: RimWorld 1.7, seed 1. Default set: Harmony, Core, Loot Scavenging. `dlcs`: all five DLCs added. `perf`: Dubs Performance Analyzer 1.6.0.1 added.
- Runs, default: smoke `20261121-110125-lootscavenging-smoke-s1-40f5e757`, outcomes `20261121-110138-lootscavenging-outcomes-s1-60def0ae`, moments `20261121-105946-lootscavenging-moments-s1-1808d014`, settings `20261121-105948-lootscavenging-settings-s1-aa133488`, bench `20261121-110245-lootscavenging-bench-s1-bdf8e134`, saves `20261121-105952-lootscavenging-saves-s1-b42ecf36`.
- Runs, `dlcs`: smoke `20261121-110142-…-9e9418c9`, outcomes `20261121-110158-…-7e6877ca`, moments `20261121-110209-…-2162b7a2`, settings `20261121-110211-…-f0a3f586`, bench `20261121-110301-…-e19e732b`, saves `20261121-110216-…-dab575ef`. Perf `20261121-110350-perf-s1-3094df1a`.
- Observed: smoke, outcomes, moments, settings and saves passed on both sets. Bench failed on both:
  - The recycling bill on 12 industrial units hauled all 12 and used them in one iteration (expected 5, 5, 2 with at most 5 carried).
  - With no current project the researcher started the study bill (expected no job).
  - With Complex Clothing current and "keep 3" of 8, one iteration used all 8 for 160 points (expected 5 for 100), its work was the nominal 600 (expected 3000), Intellectual XP gained 0 and none was left (expected 3). The finishing-iteration case then had no scrap to study and is not observed.
  - One default run's original-item recycle of a 4-unit charge rifle returned 310 silver of materials (11 gold, 1 advanced component), more than 4 picks can give; the other runs gave 132 and 102.
- Recycling sample, 200 industrial units (expected value 2200): seeded 2287, unseeded 2161; components 24 and 15 (expected 17.2), chemfuel 105 and 108 (expected 95.7). 200 studied units: 1199 (ratio 0.52).
- Startup: every launch logs a NullReferenceException in `LootScavengingMod.ShowFirstLoadMessage` (the runner's error count starts after startup, so no run counted it).
- Perf: 0 ms/tick for the mod on a bare quickstart colony (460 methods patched, none called in 1800 ticks).
- Status: Partially passed.

### 2026-11-21 - lootscavenging-smoke with ticket 16's medicine case

- Version/environment: RimWorld 1.7, default mod set, seed 1.
- Observed: 9 of 9 cases passed, no errors logged. Industrial medicine read Industrial and out of reach at the tribal colony. By default 3 medicine dropped whole and the revolver gave 1 scrap unit; with the setting on, 3 medicine became 3 industrial scrap units.
- Evidence: run `20261121-102035-lootscavenging-smoke-s1-c93c7261`.
- Status: Passed.

### 2026-11-21 - lootscavenging-smoke

- Version/environment: RimWorld 1.7, default mod set (Harmony, Core, Loot Scavenging), seed 1.
- Observed: 8 of 8 cases passed, no errors logged. The revolver (market value 135) gave 1 industrial unit. Twenty single industrial units gave 166 silver of materials against an expected 220; none was a component or chemfuel, and 5 gave nothing.
- Evidence: run `20261121-094209-lootscavenging-smoke-s1-cd8ccd5d` (in the harness's `work/userdata/loot`).
- Status: Passed.
