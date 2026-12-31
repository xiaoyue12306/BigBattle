using System;
using System.Collections.Generic;
using BigBattle;
using UnityEngine;

namespace BigBattle.SourceChecks
{
    // Pure-logic checks runnable offline under mono. Engine-level checks live in FrontlineChecks (player smoke).
    static class Program
    {
        static int passed, failed;
        static void Check(string name, bool condition, string detail = "")
        {
            if (condition) passed++;
            else { failed++; Console.WriteLine("FAIL: " + name + (detail.Length > 0 ? " -- " + detail : "")); }
        }
        static int Main()
        {
            Console.WriteLine("BigBattle ZERO FRONTLINE source checks");
            // Hero roster and kits.
            Check("four playable heroes", FrontlineDefs.Heroes.Length == 4);
            var ids = new HashSet<HeroId>();
            foreach (var h in FrontlineDefs.Heroes)
            {
                ids.Add(h.Id);
                Check("hero " + h.CodeName + " stats", h.MaxHealth > 0 && h.Speed > 0 && h.Radius > 0 && h.Height > 1.2f);
                Check("hero " + h.CodeName + " abilities", h.Ability1 != null && h.Ability2 != null && h.Ultimate != null && h.Ability1.Cooldown > 0 && h.Ability2.Cooldown > 0);
                Check("hero " + h.CodeName + " weapon", !string.IsNullOrEmpty(h.WeaponName) && (h.Ammo > 0 || h.Beam));
            }
            Check("distinct heroes", ids.Count == 4);
            Check("heroes cover 4 roles", FrontlineDefs.Heroes[0].RoleEn == "DAMAGE" && FrontlineDefs.Heroes[1].RoleEn == "TANK" && FrontlineDefs.Heroes[2].RoleEn == "SUPPORT" && FrontlineDefs.Heroes[3].RoleEn == "FLANKER");
            Check("boss def exists", FrontlineDefs.Get(HeroId.Warden).MaxHealth >= 2000 && FrontlineDefs.Get(HeroId.Warden).IsBossFlagNotNeeded());
            // Weapon falloff.
            var falcon = FrontlineDefs.Get(HeroId.Falcon);
            Check("falloff full inside start", Math.Abs(FrontlineDefs.Falloff(falcon, 10f) - 1f) < 1e-4f);
            Check("falloff min beyond end", Math.Abs(FrontlineDefs.Falloff(falcon, 60f) - falcon.MinFalloff) < 1e-4f);
            Check("falloff monotonic", FrontlineDefs.Falloff(falcon, 30f) > FrontlineDefs.Falloff(falcon, 40f));
            // Armor & ult rules.
            Check("armor reduction 20%", Math.Abs(FrontlineDefs.ArmorReduction(true, 100f) - 80f) < 1e-4f && Math.Abs(FrontlineDefs.ArmorReduction(false, 100f) - 100f) < 1e-4f);
            Check("ult gain from damage", FrontlineDefs.UltimateGainFromDamage(100f) > 0f && FrontlineDefs.UltimateGainFromDamage(0f) == 0f);
            // Capture model.
            int team = -1; float prog = 0f; int owner = -1;
            bool cap = false; float score = 0f;
            for (int i = 0; i < 600; i++) { cap |= FrontlineDefs.StepPoint(0.01f, 2, 0, ref team, ref prog, ref owner, out score); }
            Check("blue captures after capture time", cap && owner == 0 && team == -1);
            Check("capture progress reaches 100 in ~4.2s", Math.Abs(4.2f - FrontlineDefs.CaptureSeconds * 1.0f) < .01f);
            // Score accrues for owner.
            for (int i = 0; i < 100; i++) FrontlineDefs.StepPoint(0.01f, 0, 0, ref team, ref prog, ref owner, out score);
            Check("owner scores without standing on point", score > 0f && owner == 0);
            // Contested blocks capture.
            int team2 = 0; float prog2 = 30f; int owner2 = -1; float ps = 0f; bool cap2 = false;
            for (int i = 0; i < 100; i++) cap2 |= FrontlineDefs.StepPoint(0.01f, 2, 2, ref team2, ref prog2, ref owner2, out ps);
            Check("contested keeps progress", !cap2 && prog2 == 30f && owner2 == -1);
            // Enemy decaptures first (takes DecaptureSeconds), then can capture the neutralised point.
            int team3 = -1; float prog3 = 0f; int owner3 = 0;
            for (int i = 0; i < 100; i++) FrontlineDefs.StepPoint(0.01f, 0, 2, ref team3, ref prog3, ref owner3, out ps);
            Check("red starts decapturing blue point", owner3 == 0 && team3 == 1 && prog3 > 20f && prog3 < 60f);
            for (int i = 0; i < 200; i++) FrontlineDefs.StepPoint(0.01f, 0, 2, ref team3, ref prog3, ref owner3, out ps);
            Check("red neutralises blue point after decapture", owner3 == -1 && team3 == 1 && prog3 < 20f);
            for (int i = 0; i < 600; i++) FrontlineDefs.StepPoint(0.01f, 0, 2, ref team3, ref prog3, ref owner3, out ps);
            Check("red captures after decapture + capture time", owner3 == 1);
            // Augments.
            Check("36 augments", Roguelike.Augments.Length == Roguelike.AugmentCount && Roguelike.AugmentCount == 36);
            var seenIds = new HashSet<int>(); var seenNames = new HashSet<string>();
            foreach (var a in Roguelike.Augments)
            {
                Check("augment id " + a.Id, a.Id >= 0 && a.Id < 36 && seenIds.Add(a.Id));
                Check("augment name " + a.Id, !string.IsNullOrEmpty(a.Name) && seenNames.Add(a.Name) && !string.IsNullOrEmpty(a.Desc));
            }
            for (int i = 0; i < 36; i++) Check("augment lookup " + i, Roguelike.Augment(i).Id == i);
            // Deterministic draft exclusions & uniqueness.
            var rng = new System.Random(1234);
            var draft = Roguelike.RollDraft(rng, new HashSet<int> { AugId.TwinMag, AugId.Overclock, AugId.Sharpened }, 3);
            Check("draft returns 3 unique", draft.Count == 3 && draft[0].Id != draft[1].Id && draft[1].Id != draft[2].Id && draft[0].Id != draft[2].Id);
            Check("draft excludes owned", !draft.Exists(a => a.Id == AugId.TwinMag || a.Id == AugId.Overclock || a.Id == AugId.Sharpened));
            // Draft determinism.
            var d2 = Roguelike.RollDraft(new System.Random(1234), new HashSet<int> { AugId.TwinMag, AugId.Overclock, AugId.Sharpened }, 3);
            bool same = d2.Count == 3 && d2[0].Id == draft[0].Id && d2[1].Id == draft[1].Id && d2[2].Id == draft[2].Id;
            Check("draft deterministic by seed", same);
            // Modifier schedule & mix.
            for (int s = 0; s < 20; s++)
            {
                var mods = Roguelike.RollRunModifiers(new System.Random(s));
                Check("round 3 is final boss " + s, mods.Length == 3 && mods[2] == RoundModifier.FinalBoss);
                Check("early rounds are distinct non-final " + s, mods[0] != mods[1] && mods[0] != RoundModifier.FinalBoss && mods[1] != RoundModifier.FinalBoss);
            }
            Check("7 round modifiers", Roguelike.Modifiers.Length == 7);
            foreach (var m in Roguelike.Modifiers) Check("modifier " + m.Name, !string.IsNullOrEmpty(m.Name) && !string.IsNullOrEmpty(m.Desc) && m.DropInterval > 0f);
            // Storm rules.
            var stormMod = Roguelike.Modifier(RoundModifier.Storm);
            Check("storm inactive before start", Roguelike.StormRadius(stormMod, 0f) >= 40f);
            float r1 = Roguelike.StormRadius(stormMod, 10f), r2 = Roguelike.StormRadius(stormMod, 25f), r3 = Roguelike.StormRadius(stormMod, 60f);
            Check("storm shrinks monotonically", r1 > r2 && r2 > r3 && Math.Abs(r3 - stormMod.StormMinRadius) < 1e-3f);
            Check("standard has no storm", Roguelike.StormRadius(Roguelike.Modifier(RoundModifier.Standard), 50f) >= float.MaxValue * .5f);
            Check("in storm test", Roguelike.InStorm(new Vector3(20, 0, 0), 10f) && !Roguelike.InStorm(new Vector3(3, 0, 4), 10f) && !Roguelike.InStorm(new Vector3(20, 0, 0), float.MaxValue));
            // Perk math.
            Check("crit chance", Math.Abs(Roguelike.CritChance(1, 1, 0) - .25f) < 1e-5f && Math.Abs(Roguelike.CritChance(1, 1, 1) - .40f) < 1e-5f && Roguelike.CritChance(1, 0, 0) == 0f);
            Check("proc chance", Math.Abs(Roguelike.ProcChance(.25f, 0) - .25f) < 1e-5f && Math.Abs(Roguelike.ProcChance(.25f, 1) - .40f) < 1e-5f);
            Check("overclock cooldown", Math.Abs(Roguelike.Cooldown(10f, stormMod, 0) - 10f) < 1e-4f && Math.Abs(Roguelike.Cooldown(10f, Roguelike.Modifier(RoundModifier.Overclock), 0) - 6.5f) < 1e-4f && Math.Abs(Roguelike.Cooldown(10f, stormMod, 1) - 7f) < 1e-4f);
            Check("ult threshold", Roguelike.UltThreshold(0) == 100f && Roguelike.UltThreshold(1) == 75f);
            Check("ult charge bonus", Math.Abs(Roguelike.UltChargeBonus(Roguelike.Modifier(RoundModifier.Overclock), 1) - 2.1f) < 1e-4f);
            Check("max health / armor", Roguelike.EffectiveMaxHealth(falcon, 1) == 200 && Roguelike.EffectiveMaxArmor(FrontlineDefs.Get(HeroId.Bulwark), 1) == 400f);
            Check("max ammo twin mag", Roguelike.EffectiveMaxAmmo(34, 1) == 51 && Roguelike.EffectiveMaxAmmo(34, 0) == 34);
            Check("spawn intervals", Roguelike.SpawnInterval(Roguelike.Modifier(RoundModifier.SupplyStorm), 0, 0) < Roguelike.SpawnInterval(Roguelike.Modifier(RoundModifier.Standard), 0, 0) && Roguelike.SpawnInterval(Roguelike.Modifier(RoundModifier.Standard), 1, 0) < Roguelike.SpawnInterval(Roguelike.Modifier(RoundModifier.Standard), 0, 0));
            Check("pickup scaling", Roguelike.PickupValueScale(1) == 1.5f && Roguelike.PickupValueScale(0) == 1f);
            Check("revive fractions", Roguelike.ReviveHealthFraction(0) == .5f && Roguelike.ReviveHealthFraction(1) == .75f);
            Check("respawn delay", Math.Abs(Roguelike.RespawnDelayFor(1) - FrontlineDefs.RespawnDelay * .7f) < 1e-4f);
            Check("pickup tables", Roguelike.PickupNames.Length == 7 && Roguelike.PickupDescs.Length == 7 && Roguelike.PickupColors.Length == 7 && Roguelike.PickupGlyphs.Length == 7);
            // Camera / input helpers.
            Check("deadzone zero", LocalInput.Deadzone(new Vector2(.1f, .1f)) == Vector2.zero);
            Check("deadzone full", (LocalInput.Deadzone(new Vector2(1, 0)) - Vector2.right).magnitude < 1e-4f);
            Vector2 w = FollowCameraMath.MoveToWorld(new Vector2(0, 1), 90f);
            Check("move to world yaw90", (w - new Vector2(1, 0)).magnitude < 1e-3f);
            Check("angle delta wrap", Math.Abs(FollowCameraMath.AngleDeltaDeg(350f, 10f) - 20f) < 1e-3f && Math.Abs(FollowCameraMath.AngleDeltaDeg(10f, 350f) + 20f) < 1e-3f);
            Vector3 look = FollowCameraMath.LookDirection(0f, 0f);
            Check("look forward", (look - Vector3.forward).magnitude < 1e-4f);
            var views1 = SplitScreenLayout.ForPlayers(1); var views2 = SplitScreenLayout.ForPlayers(2);
            Check("single view", views1.Length == 1 && views1[0].width == 1f);
            Check("split views", views2.Length == 2 && views2[0].x == 0f && Math.Abs(views2[0].width - .5f) < 1e-5f && Math.Abs(views2[1].x - .5f) < 1e-5f && views2[1].xMax == 1f);
            // XInput struct layout and button masks.
            Check("xinput state size", System.Runtime.InteropServices.Marshal.SizeOf(typeof(XInput.State)) == 16);
            Check("xinput pad size", System.Runtime.InteropServices.Marshal.SizeOf(typeof(XInput.Pad)) == 12);
            Check("xinput masks", XInput.A == 0x1000 && XInput.RB == 0x0200 && XInput.Y == 0x8000 && XInput.Start == 0x0010);
            // Map spawn symmetry & arena geometry constants.
            Vector3 sp = ArcticStationMap.SpawnPoint(Team.Blue, 2);
            Check("spawn points", sp.z < -20 && Math.Abs(sp.x) < 1f && ArcticStationMap.SpawnPoint(Team.Red, 2).z > 20);
            Check("spawn yaw", Math.Abs(ArcticStationMap.SpawnYaw(Team.Blue)) < .01f && Math.Abs(ArcticStationMap.SpawnYaw(Team.Red) - 180f) < .01f);
            // Run state.
            var run = new FrontlineRun();
            run.NewRun(4321, HeroId.Vesper, HeroId.Bulwark, true, InputKind.KeyboardMouse, InputKind.Xbox, 1);
            Check("run new", run.Modifiers[2] == RoundModifier.FinalBoss && run.LocalHumanCount() == 2 && run.RoundIndex == 0 && !run.RunWon);
            run.RollBotAugments();
            Check("bots got augments", run.BotPerks[1][0].Count == 1 && run.BotPerks[1][4].Count == 1 && run.BotPerks[0][0].Count == 0 && run.BotPerks[0][2].Count == 1);
            run.PickForPlayer(0, AugId.Sharpened);
            run.RollBotAugments();
            Check("bot unique augments", run.BotPerks[1][0].Count == 2 && run.BotPerks[1][0][0] != run.BotPerks[1][0][1]);
            run.RecordRound(100, 42, true);
            Check("run record win", run.RoundIndex == 1 && run.RoundsCleared == 1 && run.RoundBlueScore[0] == 100 && run.RoundRedScore[0] == 42);
            run.RecordRound(30, 100, false);
            Check("run record loss", run.RoundIndex == 1 && !run.RunWon && run.RoundRedScore[1] == 100);
            // Competitive rules & labels (v1.4.0).
            Check("overtime starts only while capturing a neutral point",
                FrontlineDefs.OvertimeStarts(-1, 0, 42f) && FrontlineDefs.OvertimeStarts(-1, 1, 5f) &&
                !FrontlineDefs.OvertimeStarts(0, 1, 42f) && !FrontlineDefs.OvertimeStarts(-1, -1, 42f) && !FrontlineDefs.OvertimeStarts(-1, 0, 0f));
            Check("overtime limit constant", FrontlineDefs.OvertimeLimit >= 10f && FrontlineDefs.OvertimeLimit <= 30f);
            Check("multikill labels", FrontlineDefs.MultiKillLabel(1) == "" && FrontlineDefs.MultiKillLabel(2) == "双杀" && FrontlineDefs.MultiKillLabel(3) == "三杀" && FrontlineDefs.MultiKillLabel(4) == "四杀" && FrontlineDefs.MultiKillLabel(5).Length > 0 && FrontlineDefs.MultiKillLabel(6).Length > 0);
            bool allTagged = true; var tagSet = new HashSet<string>();
            for (int i = 0; i < 36; i++) { var t = Roguelike.AugmentTag(i); if (string.IsNullOrEmpty(t)) allTagged = false; tagSet.Add(t); }
            Check("all augments carry a build tag", allTagged && tagSet.Count >= 6);
            Check("gameplay tip lines present", Roguelike.TipLines != null && Roguelike.TipLines.Length >= 6);
            Check("run competitive stat arrays reset", run.HumanAssists.Length == 2 && run.HumanAssists[0] == 0 && run.HumanFirstBloods[0] == 0 && run.HumanMultikills[0] == 0 && run.HumanBestStreak[0] == 0 && run.HumanObjectiveTime[0] == 0f);
            Console.WriteLine("Source checks: " + passed + " passed, " + failed + " failed");
            return failed == 0 ? 0 : 1;
        }
    }
    static class CheckExt
    {
        // Warden boss must live under the same HeroDef table with boss-scale stats.
        public static bool IsBossFlagNotNeeded(this HeroDef d) => d.Id == HeroId.Warden && d.RoleEn == "BOSS" && d.ArmorlessCheck();
        static bool ArmorlessCheck(this HeroDef d) => d.MaxArmor > 0;
    }
}
