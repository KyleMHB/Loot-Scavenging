using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HarmonyLib;
using LootScavenging.Model;
using RimWorld;
using RimWorldDevTests;
using UnityEngine;
using Verse;
using static LootScavenging.DevTests.Fixtures;

namespace LootScavenging.DevTests;

// Films stills for the Workshop preview candidates with --record --frames: a story scene (raiders downed and dead, their gear
// as scrap, a colonist hauling it, a machining table with what recycling made and a research bench being studied at) and a raid
// aftermath behind sandbags, then close-ups of the story scene, the workshop, and a downed pirate shown first with his gear on the
// ground and then with scrap in its place, and the same before and after for a pirate with a rifle and a helmet, on soil and on
// sand, the sand pirate also filmed with his gear whole under Mark unfamiliar, with the right-click menu that refuses it, for
// the three-panel preview (run it with --show-ui so the menu is recorded). The game stays paused; each shot is held
// for HoldSeconds. Writes layout.json (shots and key cells) for tools/preview_story.py. Not a gameplay test: the case passes when
// every raider left scrap. Not part of run-all.
public sealed class PreviewStoryBatch : Batch
{
    public override string Id => "lootscavenging-preview-story";
    public override bool IsShowcase => true;
    public override int SegmentCount => 1;
    public override TimeSpan WallLimit => TimeSpan.FromMinutes(5);
    public override IReadOnlyList<PlannedCase> Plan { get; } = new[] { new PlannedCase("preview-story.filmed", Levels.Evidence) };

    public const double HoldSeconds = 3.0;
    private const float WideZoom = 7.5f, CloseZoom = 4f;

    private static Faction Tribe => Find.FactionManager.FirstFactionOfDef(DefDatabase<FactionDef>.GetNamedSilentFail("TribeSavage"))
        ?? Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => !f.IsPlayer && !f.Hidden && f.def.humanlikeFaction
            && f.def.techLevel == TechLevel.Neolithic && f.HostileTo(Faction.OfPlayer));

    private static string RunDir()
    {
        string pointer = Path.Combine(TestRunner.EvidenceRoot, "active.txt");
        string dir = File.Exists(pointer) ? File.ReadAllText(pointer).Trim() : null;
        return !string.IsNullOrEmpty(dir) && Directory.Exists(dir) ? dir : TestRunner.EvidenceRoot;
    }

    private static string Num(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

    // The unfamiliar shot's menu needs --show-ui, which also draws every item's quality and stack label and the pawns' names
    // on the map. Skipped while the batch films, so the shots match the hidden-UI ones.
    private static bool SkipMapLabel() => false;

    private static Harmony PatchMapLabels()
    {
        var harmony = new Harmony(ModHarness.HarmonyIdPreviewStory);
        var skip = new HarmonyMethod(typeof(PreviewStoryBatch), nameof(SkipMapLabel));
        foreach (var m in typeof(GenMapUI).GetMethods(AccessTools.all).Where(m => m.Name == "DrawThingLabel" || m.Name == "DrawPawnLabel"))
            harmony.Patch(m, prefix: skip);
        return harmony;
    }

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var map = ctx.Map;
        Kit.RemoveStartingColonists(ctx);
        yield return Wait.Ticks(1);
        foreach (var w in Find.WindowStack.Windows.Where(w => w is Dialog_MessageBox || w is Dialog_NodeTree).ToList()) w.Close(false);
        Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;

        map.weatherManager.curWeather = WeatherDefOf.Clear;
        map.weatherManager.lastWeather = WeatherDefOf.Clear;
        int hour = GenLocalDate.HourOfDay(map);
        Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + ((36 - hour) % 24) * GenDate.TicksPerHour);
        ctx.Setup("Developer set clear weather and moved the clock to midday");

        ModHarness.SaveSettings();
        ModHarness.ApplyStyle(Rules, ModHarness.LootStyle.ScrapEverything);
        // Shot before tickets 21 and 24: downed raiders drop their gear, scrapped as it drops, and the scrap of the dead lies
        // beside the bodies.
        ModHarness.GearDrops(Settings.values);
        ctx.Setup("Developer set every category but medicine and ammunition to Scrap and turned off the hostile and non-hostile keep-gear boxes, so every raider's gear becomes scrap beside him");

        var tribe = Tribe ?? throw new SetupException("no hostile neolithic faction in this world");
        var area = Kit.Area(ctx, 64, 18);
        int x0 = area.minX, z0 = area.minZ, x1 = x0 + 34;
        var points = new List<(string name, float x, float z)>();
        void Point(string name, IntVec3 c) => points.Add((name, c.x + 0.5f, c.z + 0.5f));
        int raiders = 0, raidersWithScrap = 0;
        var scrapDefs = AllScrap.ToList();

        Pawn Raider(PawnKindDef kind, Faction faction, IntVec3 cell, string weapon, string[] apparel, bool dead, Rot4 facing)
        {
            var p = Spawn(ctx, kind, faction, cell);
            foreach (var a in apparel) Dress(p, Kit.Def(a), QualityCategory.Normal);
            Arm(p, Kit.Def(weapon), QualityCategory.Normal);
            p.Rotation = facing;
            int before = scrapDefs.Sum(d => map.listerThings.ThingsOfDef(d).Where(t => t.Spawned && t.Position.DistanceTo(cell) <= 4f).Sum(t => t.stackCount));
            if (dead)
            {
                p.Kill(null);
                // Scrap everything also took the clothes; dressed again, the body reads as a raider and only the gear is gone.
                foreach (var a in apparel) Dress(p, Kit.Def(a), QualityCategory.Normal);
                p.Drawer.renderer.SetAllGraphicsDirty();
                FilthMaker.TryMakeFilth(cell, map, ThingDefOf.Filth_Blood, 3);
                FilthMaker.TryMakeFilth(cell + IntVec3.East, map, ThingDefOf.Filth_Blood, 1);
            }
            else HealthUtility.TryAnesthetize(p);
            int after = scrapDefs.Sum(d => map.listerThings.ThingsOfDef(d).Where(t => t.Spawned && t.Position.DistanceTo(cell) <= 4f).Sum(t => t.stackCount));
            raiders++;
            if (after > before) raidersWithScrap++;
            ctx.Setup($"{(dead ? "Killed" : "Downed")} {kind.defName} with {weapon} at {cell}: {after - before} scrap units nearby");
            return p;
        }

        Pawn Colonist(IntVec3 cell, Rot4 facing, string weapon = null)
        {
            var p = Kit.Worker(ctx, cell, WorkTypeDefOf.Hauling);
            p.equipment?.DestroyAllEquipment();
            if (weapon != null) Arm(p, Kit.Def(weapon), QualityCategory.Good);
            p.Rotation = facing;
            return p;
        }

        // ----- Story: raiders on the left, a hauler in the middle, the workshop on concrete to the right -----
        var concrete = DefDatabase<TerrainDef>.GetNamed("Concrete");
        foreach (var c in new CellRect(x0 + 16, z0 + 1, 12, 11).Cells) map.terrainGrid.SetTerrain(c, concrete);

        var dead = new IntVec3(x0 + 3, 0, z0 + 7);
        var downed = new IntVec3(x0 + 5, 0, z0 + 3);
        Raider(Mercenary, Pirates, dead, "Gun_AssaultRifle", new[] { "Apparel_FlakVest", "Apparel_Pants", "Apparel_CollarShirt" }, true, Rot4.East);
        Raider(Mercenary, Pirates, downed, "Gun_Autopistol", new[] { "Apparel_Pants", "Apparel_CollarShirt" }, false, Rot4.East);
        Point("bodies", new IntVec3(x0 + 4, 0, z0 + 5));

        var industrial = Scrap(ScrapTier.Industrial);
        var hauler = Colonist(new IntVec3(x0 + 11, 0, z0 + 6), Rot4.East);
        hauler.carryTracker.TryStartCarry(Stack(industrial, 6));
        Point("hauler", hauler.Position);

        var table = Kit.Place(ctx, "TableMachining", new IntVec3(x0 + 21, 0, z0 + 8), Rot4.North);
        if (table.TryGetComp<CompPowerTrader>() != null) Kit.HoldPower(ctx, table, true);
        Colonist(table.InteractionCell, Rot4.North);
        SpawnStack(map, ThingDefOf.Steel, 45, new IntVec3(x0 + 24, 0, z0 + 8));
        SpawnStack(map, ThingDefOf.ComponentIndustrial, 4, new IntVec3(x0 + 25, 0, z0 + 7));
        Point("recycle", table.Position);

        var bench = Kit.Place(ctx, "SimpleResearchBench", new IntVec3(x0 + 21, 0, z0 + 4), Rot4.North, ThingDefOf.Steel);
        Colonist(bench.InteractionCell, Rot4.North);
        SpawnStack(map, industrial, 12, new IntVec3(x0 + 24, 0, z0 + 3));
        // Scrap waiting beside the crafter too, so the workshop shot has scrap at both benches.
        SpawnStack(map, industrial, 8, new IntVec3(x0 + 19, 0, z0 + 7));
        Point("study", bench.Position);
        ctx.Setup("Story scene: a dead and a downed pirate, a colonist hauling industrial scrap, a powered machining table beside steel and components, and a research bench with a colonist at it");

        // ----- Aftermath: colonists behind sandbags, raiders of four eras down in the field -----
        for (int z = z0 + 1; z <= z0 + 11; z++) Kit.Place(ctx, Kit.Def("Sandbags"), new IntVec3(x1 + 6, 0, z), Rot4.North, null, quiet: true);
        foreach (var (z, gun) in new[] { (z0 + 3, "Gun_BoltActionRifle"), (z0 + 7, "Gun_AssaultRifle"), (z0 + 10, "Gun_BoltActionRifle") })
        {
            var p = Colonist(new IntVec3(x1 + 5, 0, z), Rot4.East, gun);
            p.drafter.Drafted = true;
            p.Rotation = Rot4.East;
        }
        var carrier = Colonist(new IntVec3(x1 + 9, 0, z0 + 5), Rot4.West);
        carrier.carryTracker.TryStartCarry(Stack(Scrap(ScrapTier.Neolithic), 5));

        var tribal = new[] { "Apparel_TribalA" };
        Raider(DefDatabase<PawnKindDef>.GetNamed("Tribal_Archer"), tribe, new IntVec3(x1 + 12, 0, z0 + 8), "Bow_Recurve", tribal, true, Rot4.West);
        Raider(Mercenary, Pirates, new IntVec3(x1 + 15, 0, z0 + 3), "Gun_AssaultRifle", new[] { "Apparel_FlakVest", "Apparel_Pants" }, true, Rot4.West);
        Raider(DefDatabase<PawnKindDef>.GetNamed("Tribal_Warrior"), tribe, new IntVec3(x1 + 18, 0, z0 + 10), "MeleeWeapon_LongSword", tribal, false, Rot4.West);
        Raider(Mercenary, Pirates, new IntVec3(x1 + 21, 0, z0 + 5), "Gun_ChargeRifle", new[] { "Apparel_Pants", "Apparel_CollarShirt" }, true, Rot4.West);
        Raider(DefDatabase<PawnKindDef>.GetNamed("Tribal_Archer"), tribe, new IntVec3(x1 + 24, 0, z0 + 8), "Bow_Short", tribal, true, Rot4.West);
        ctx.Setup("Aftermath scene: sandbags, three drafted colonists, a colonist carrying neolithic scrap, and five raiders down with recurve and short bows, an assault rifle, a longsword and a charge rifle");

        // ----- Drop: one pirate downed keeping his rifle, which is laid whole beside him; vest and helmet beside him too.
        // Between the two shots each item is replaced by industrial scrap where it lay. -----
        // Since ticket 24 a downing with the box off always sorts the weapon, so this pirate keeps it and it is laid down below.
        Settings.values.hostilesKeepGear = true;
        // Its own area, asked for once the other scenes stand, so it lands clear of their pawns and buildings.
        var dropArea = Kit.Area(ctx, 22, 14);
        var dropCell = dropArea.CenterCell;
        var victim = Spawn(ctx, Mercenary, Pirates, dropCell);
        Dress(victim, Kit.Def("Apparel_CollarShirt"), QualityCategory.Normal);
        Dress(victim, Kit.Def("Apparel_Pants"), QualityCategory.Normal);
        var rifle = Arm(victim, Kit.Def("Gun_AssaultRifle"), QualityCategory.Normal);
        victim.Rotation = Rot4.West;
        HealthUtility.TryAnesthetize(victim);
        FilthMaker.TryMakeFilth(dropCell, map, ThingDefOf.Filth_Blood, 2);
        var gear = new List<Thing>();
        if (rifle.Spawned) gear.Add(rifle);
        else
        {
            // Not dropped (the pawn kept it): lay it down by hand so the shot still shows the weapon.
            victim.equipment.Remove(rifle);
            GenPlace.TryPlaceThing(rifle, dropCell + IntVec3.East, map, ThingPlaceMode.Direct);
            gear.Add(rifle);
            ctx.Setup("The downed pirate kept his rifle; developer laid it beside him");
        }
        // In a row east of him with the rifle, so the preview's flat panels show all of it on one line.
        foreach (var (def, offset) in new[] { ("Apparel_FlakVest", new IntVec3(2, 0, 0)), ("Apparel_SimpleHelmet", new IntVec3(3, 0, 0)) })
        {
            var item = Make(Kit.Def(def), QualityCategory.Normal);
            GenPlace.TryPlaceThing(item, dropCell + offset, map, ThingPlaceMode.Direct);
            gear.Add(item);
        }
        Point("drop", dropCell);
        ctx.Setup($"Drop scene: a downed pirate at {dropCell} with {string.Join(", ", gear.Select(g => $"{g.def.defName} at {g.Position}"))}");

        // ----- Pair: the before/after preview. A downed pirate with his helmet up-left and his rifle down-right, clear of his
        // head, so each pile of scrap can take its item's place without covering him. Filmed on soil and again on sand. -----
        var pairs = new List<(string name, CellRect area, IntVec3 cell, List<Thing> gear)>();
        foreach (var (name, terrain) in new[] { ("pair", (TerrainDef)null), ("sand", DefDatabase<TerrainDef>.GetNamed("Sand")) })
        {
            var pairArea = Kit.Area(ctx, 22, 14);
            var cell = pairArea.CenterCell;
            if (terrain != null)
                foreach (var c in pairArea.Cells) map.terrainGrid.SetTerrain(c, terrain);
            var pirate = Spawn(ctx, Mercenary, Pirates, cell);
            // The same plain-looking man in both scenes: a generated pawn's hair, build and skin are random.
            pirate.gender = Gender.Male;
            pirate.story.bodyType = BodyTypeDefOf.Male;
            pirate.story.headType = DefDatabase<HeadTypeDef>.GetNamedSilentFail("Male_AverageNormal") ?? pirate.story.headType;
            pirate.story.hairDef = DefDatabase<HairDef>.GetNamedSilentFail("Mess") ?? pirate.story.hairDef;
            pirate.story.HairColor = new Color(0.33f, 0.24f, 0.17f);
            pirate.story.SkinColorBase = new Color(1f, 0.89f, 0.78f);
            if (pirate.style != null) pirate.style.beardDef = BeardDefOf.NoBeard;
            Dress(pirate, Kit.Def("Apparel_CollarShirt"), QualityCategory.Normal).SetColor(new Color(0.62f, 0.76f, 0.9f), false);
            Dress(pirate, Kit.Def("Apparel_Pants"), QualityCategory.Normal);
            var gun = Arm(pirate, Kit.Def("Gun_AssaultRifle"), QualityCategory.Normal);
            HealthUtility.TryAnesthetize(pirate);
            // Lying on his side with his head up-right, between the helmet and the rifle.
            pirate.Rotation = Rot4.West;
            pirate.Drawer.renderer.wiggler.SetToCustomRotation(55f);
            pirate.Drawer.renderer.SetAllGraphicsDirty();
            FilthMaker.TryMakeFilth(cell, map, ThingDefOf.Filth_Blood, 2);
            if (gun.Spawned) gun.DeSpawn();
            else pirate.equipment.Remove(gun);
            GenPlace.TryPlaceThing(gun, cell + new IntVec3(1, 0, -1), map, ThingPlaceMode.Direct);
            // A battered helmet is worth one unit of scrap, which shows as the small pile.
            var helmet = Make(Kit.Def("Apparel_SimpleHelmet"), QualityCategory.Awful);
            helmet.HitPoints = helmet.MaxHitPoints / 2;
            GenPlace.TryPlaceThing(helmet, cell + new IntVec3(-1, 0, 1), map, ThingPlaceMode.Direct);
            pairs.Add((name, pairArea, cell, new List<Thing> { gun, helmet }));
            ctx.Setup($"Pair scene {name}: a downed pirate at {cell} with his rifle at {gun.Position} and a helmet at {helmet.Position}");
        }
        Settings.values.hostilesKeepGear = false;

        // Raiders' drops and corpses come forbidden; the red crosses would cover the scrap.
        foreach (var t in map.listerThings.AllThings.Where(t => t.Spawned && (area.Contains(t.Position) || dropArea.Contains(t.Position) || pairs.Any(p => p.area.Contains(t.Position)))).ToList())
            t.SetForbidden(false, warnOnFail: false);

        // ----- Shots -----
        var shots = new List<(string name, Vector3 look, float zoom)>
        {
            ("story", new Vector3(x0 + 14f, 0f, z0 + 8f), WideZoom),
            ("aftermath", new Vector3(x1 + 14f, 0f, z0 + 8f), WideZoom),
            ("close-bodies", new Vector3(x0 + 5f, 0f, z0 + 5.5f), CloseZoom),
            ("close-recycle", new Vector3(x0 + 23f, 0f, z0 + 8f), CloseZoom),
            ("close-study", new Vector3(x0 + 23f, 0f, z0 + 3.5f), CloseZoom),
            ("workshop", new Vector3(x0 + 22f, 0f, z0 + 5.5f), 5f),
            ("drop-gear", dropCell.ToVector3Shifted(), CloseZoom),
            ("drop-scrap", dropCell.ToVector3Shifted(), CloseZoom),
            ("drop-body", dropCell.ToVector3Shifted(), CloseZoom),
        };
        // The sand pirate is filmed a second time before his gear turns to scrap, with hostiles set to Mark unfamiliar: the
        // three-panel preview's last panel. Under Mark the gear stays as it lay, so it is the same scene.
        var unfamiliarPair = pairs.Single(p => p.name == "sand");
        foreach (var p in pairs)
        {
            shots.Add((p.name + "-gear", p.cell.ToVector3Shifted(), CloseZoom));
            if (p.name == "sand") shots.Add(("unfamiliar", p.cell.ToVector3Shifted(), CloseZoom));
            shots.Add((p.name + "-scrap", p.cell.ToVector3Shifted(), CloseZoom));
        }
        int scrapOnGroundAfterDeath = -1;
        bool rifleUnfamiliar = false;
        string menuReason = null;
        Pawn looker = null;
        FloatMenu menu = null;
        float uiScale = Prefs.UIScale;
        var scrapCounts = new[] { 6, 4, 2 };
        File.WriteAllText(Path.Combine(RunDir(), "layout.json"),
            "{\"hold\":" + Num((float)HoldSeconds) + ",\"shots\":[" + string.Join(",", shots.Select(s => $"{{\"name\":\"{s.name}\",\"x\":{Num(s.look.x)},\"z\":{Num(s.look.z)},\"zoom\":{Num(s.zoom)}}}"))
            + "],\"points\":[" + string.Join(",", points.Select(p => $"{{\"name\":\"{p.name}\",\"x\":{Num(p.x)},\"z\":{Num(p.z)}}}")) + "]}");

        var config = Find.CameraDriver.config;
        var range = config.sizeRange;
        config.sizeRange = new FloatRange(CloseZoom, range.max);
        Find.Selector.ClearSelection();
        var labelPatch = PatchMapLabels();
        try
        {
            Find.CameraDriver.SetRootPosAndSize(shots[0].look, shots[0].zoom);
            if (RunRecording.Enabled)
            {
                RunRecording.Ready();
                yield return Wait.Recorder();
            }
            foreach (var shot in shots)
            {
                if (shot.name == "drop-scrap")
                    for (int i = 0; i < gear.Count; i++)
                    {
                        var cell = gear[i].Position;
                        gear[i].Destroy();
                        GenPlace.TryPlaceThing(Stack(industrial, scrapCounts[i]), cell, map, ThingPlaceMode.Direct);
                    }
                foreach (var p in pairs.Where(p => shot.name == p.name + "-scrap"))
                    foreach (var item in p.gear)
                    {
                        // The amount the mod gives for the item, so the piles are the sizes a player would see.
                        int units = Math.Max(1, ScrapAmounts.Units(item.MarketValue, 1));
                        var at = item.Position;
                        ctx.Setup($"Pair scene {p.name}: {item.def.defName} replaced by {units} industrial scrap at {at}");
                        item.Destroy();
                        GenPlace.TryPlaceThing(Stack(industrial, units), at, map, ThingPlaceMode.Direct);
                    }
                if (shot.name == "drop-body")
                {
                    // The scrap goes back into his pack, and he dies with "everything stays on the body": the mod keeps it all
                    // in the corpse, so nothing lands on the ground.
                    foreach (var pile in map.listerThings.ThingsOfDef(industrial).Where(t => t.Spawned && t.Position.DistanceTo(dropCell) <= 3f).ToList())
                    {
                        pile.DeSpawn();
                        victim.inventory.innerContainer.TryAdd(pile);
                    }
                    Settings.values.hostilesKeepGear = true;
                    victim.Kill(null);
                    // Scrap everything also took his clothes into the corpse as scrap; dressed again so the body reads as a raider.
                    Dress(victim, Kit.Def("Apparel_CollarShirt"), QualityCategory.Normal);
                    Dress(victim, Kit.Def("Apparel_Pants"), QualityCategory.Normal);
                    victim.Drawer.renderer.SetAllGraphicsDirty();
                    scrapOnGroundAfterDeath = map.listerThings.ThingsOfDef(industrial).Where(t => t.Spawned && t.Position.DistanceTo(dropCell) <= 3f).Sum(t => t.stackCount);
                    foreach (var t in dropCell.GetThingList(map).ToList()) t.SetForbidden(false, warnOnFail: false);
                    ctx.Setup($"Developer moved the drop scrap into the pirate's inventory, set loot at death to everything on the body and killed him: {scrapOnGroundAfterDeath} scrap on the ground");
                }
                if (shot.name == "unfamiliar")
                {
                    // Mark unfamiliar for hostiles, with every item beyond research unfamiliar: the rifle lying whole is then the
                    // one a player would see. The batch end restores the settings.
                    Rules.whoHostile = WhoRule.Mark;
                    Settings.values.unfamiliarScope = UnfamiliarScope.AllOutOfReach;
                    Unfamiliar.ResetCache();
                    var gun = unfamiliarPair.gear[0];
                    rifleUnfamiliar = Unfamiliar.IsUnfamiliar(gun);
                    ctx.Setup($"Developer set hostile pawns to Mark unfamiliar: {gun.LabelCap} at {gun.Position}");
                }
                Find.CameraDriver.SetRootPosAndSize(shot.look, shot.zoom);
                if (shot.name == "unfamiliar")
                {
                    // The game's own right-click menu on the rifle, for a selected colonist: its greyed "cannot equip" entry and
                    // reason are what tell this panel apart from the gear panel. The colonist stands out of the panel's crop so
                    // the scene matches the other two; only the equip entry is shown (the haul entry is noise here). UI scale 1.5
                    // so the entry survives the downscale. Needs --show-ui, or the recording hides every window.
                    var gun = unfamiliarPair.gear[0];
                    looker = Colonist(unfamiliarPair.cell + new IntVec3(6, 0, -1), Rot4.West);
                    Find.Selector.Select(looker, playSound: false, forceDesignatorDeselect: false);
                    Prefs.UIScale = 1.5f;
                    yield return Wait.Frames(2);
                    var options = FloatMenuMakerMap.GetOptions(new List<Pawn> { looker }, gun.DrawPos, out _);
                    string reason = "LootScavenging_CannotEquipUnfamiliar".Translate().Resolve();
                    var equip = options.FirstOrDefault(o => o.Disabled && o.Label.IndexOf(reason, StringComparison.OrdinalIgnoreCase) >= 0);
                    menuReason = equip?.Label;
                    ctx.Setup($"Colonist at {looker.Position} right-clicks {gun.LabelCap}: {string.Join(" | ", options.Select(o => o.Label))}");
                    if (equip != null)
                    {
                        // A float menu closes itself when the mouse is far away, and the recorder's mouse is wherever it is.
                        menu = new FloatMenu(new List<FloatMenuOption> { equip }) { vanishIfMouseDistant = false };
                        Find.WindowStack.Add(menu);
                        // tools/preview_story.py crops the third panel 427 px wide at 0.75 of the frame, centred on the
                        // pirate's cell 250 px from its top: the menu's right edge 10 px inside the panel, its top 15 px down.
                        float perOut = 1f / (0.75f * Prefs.UIScale);
                        menu.windowRect.position = new Vector2(UI.screenWidth / 2f + (417f - 213.5f) * perOut - menu.windowRect.width,
                            UI.screenHeight / 2f + (15f - 250f) * perOut);
                        ctx.Setup($"Menu opened: rect {menu.windowRect}"); // not translated
                    }
                }
                yield return Wait.Seconds(HoldSeconds);
                if (shot.name == "unfamiliar")
                {
                    menu?.Close(false);
                    menu = null;
                    Prefs.UIScale = uiScale;
                    Find.Selector.ClearSelection();
                    looker.Destroy();
                    looker = null;
                }
            }
            // The recorder can lose the last seconds when the game quits.
            yield return Wait.Seconds(2.0);
        }
        finally
        {
            config.sizeRange = range;
            labelPatch.UnpatchAll(ModHarness.HarmonyIdPreviewStory);
            menu?.Close(false);
            Prefs.UIScale = uiScale;
        }

        ctx.Begin("preview-story.filmed").Expect("raidersWithScrap", raiders).Observe("raidersWithScrap", raidersWithScrap)
            .Expect("scrapOnGroundAfterDeath", 0).Observe("scrapOnGroundAfterDeath", scrapOnGroundAfterDeath)
            .Expect("rifleUnfamiliar", true).Observe("rifleUnfamiliar", rifleUnfamiliar)
            .Observe("menuReason", menuReason ?? "none")
            .Check(raiders > 0 && raidersWithScrap == raiders && scrapOnGroundAfterDeath == 0 && rifleUnfamiliar && menuReason != null,
                "a raider left no scrap, scrap landed on the ground with everything on the body, the unfamiliar scene's rifle was not unfamiliar, or its right-click menu had no greyed unfamiliar entry");
    }
}
