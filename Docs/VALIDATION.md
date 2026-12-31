# v1.4.0 validation record — competitive & playability upgrade (overtime, competitive stats, role-based bot AI, HUD feedback)

2026-12-31 (Asia/Shanghai), Tuanjie 1.9.3 / editor 2022.3.62t11, Windows x64 / Direct3D 11 / NVIDIA GeForce RTX 4060 Ti. All core rules from v1.0–v1.3 are preserved (capture 4.2 s / decapture 2.6 s / score 42 s / 120 s limit, 36 augments, 7 modifiers, 7 pickups, 4 heroes + Warden, soulbloom 8 s / 1.1 s / 50%/75% + 80 shield, respawn 5 s / 3.5 s); this release adds overtime, competitive feedback/stats, role-based bot AI and HUD quality-of-life features.

## What changed

- **Overtime (加时赛)** in `ControlMatch`: when the 120 s limit expires on a neutral point (`PointOwner<0`) while a team is actively capturing (`CaptureTeam>=0 && CaptureProgress>0`, pure helper `FrontlineDefs.OvertimeStarts`), the round enters overtime for up to `FrontlineDefs.OvertimeLimit = 20 s`. The capturing team wins if it completes the capture (`RoundEndReason = 加时赛占领核心`); if progress decays to zero or the 20 s cap expires the round falls back to the normal `DecideWinner()` tiebreak (`加时赛超时判定`). History lines are tagged `（加时）`; the HUD objective panel shows an orange `加时 X.Xs` timer and status, and the round-over card shows the real end reason.
- **Competitive stats & feedback**: `HeroActor` now records `Assists, FirstBloods, Multikills, MultiKillChain, MaxMultiChain, CurrentStreak, BestStreak` and an 8 s recent-damager ring buffer (`NoteDamager` / `CreditAssists`). `ControlMatch.OnKill` announces first blood (once per round, `RoundFirstBloodTeam`), multikill labels from `FrontlineDefs.MultiKillLabel` (双杀/三杀/四杀/五杀团灭, 6.5 s chain window), streak milestones at 3/5 kills, and tags the kill feed with the multikill label. `FinishRound` aggregates assists, first bloods, multikill events, best streak and objective time into `FrontlineRun` (shown in the results stats rows), and the results screen computes an MVP chip from kills/assists/damage/healing/objective time/multikills/first bloods.
- **Role-based bot AI (`HeroBot`)** — roles Anchor (Bulwark) / Support (Lumen) / Assassin (Vesper) / Skirmisher (Falcon): storm safety (leaves the storm toward the safe centre with top priority), soulbloom revives (runs to a fallen ally's soul within 15 m when the soul isn't covered by enemies and channels the revive), supply-drop hunting (scored pickup weights within 12.5–13.5 m — Medkit when hurt, Ult Core when ult not ready, Overshield/Rage/Haste/Cooldown by situation — skipped when an enemy is capturing with >15% progress unless a Medkit is urgently needed), role-weighted target choice (Assassin hunts Lumen/low HP, Skirmisher prioritises Lumen, Anchor pressures enemies near the point, defenders prioritise enemies on the point), lower-HP-threshold retreats for all roles, Vesper retreat blink, and Anchor holding a tighter objective radius.
- **HUD & playability**: incoming-damage direction arc around the reticle (camera-relative angle to `LastAttacker`, 0.75 s fade), overtime timer/status in the objective panel, dynamic round-over reason line, rotating gameplay tips in the countdown (`Roguelike.TipLines`), augment build-category tag chip on draft cards (`Roguelike.AugmentTag`: 火力/生存/弹道/技能/机动/辅助), results history `加时` tag, MVP chip and per-player assist/objective/first-blood/multikill/streak line, and an ultimate-ready audio ping (`ui_confirm` pitched) for human players.

## Tests added

- **SourceChecks (221 → 227)**: overtime start condition truth table, overtime limit bounds, multikill labels, all 36 augments carry a build tag (≥6 distinct), gameplay tip lines, run competitive stat arrays reset.
- **Smoke (`FrontlineChecksPart2.CompetitiveChecks`, 238 → 250)**: overtime starts at the time limit while capturing; overtime capture wins the round for the capturing team (reason + history contain 加时); overtime lost capture falls back to score/tiebreak; first blood announced on first kill; double kill counted & announced; assist credited to chip-damage ally; triple kill extends the chain while first blood stays single; run aggregates competitive stats at round end; bot seeks and grabs a supply drop; bot leaves the storm zone toward centre; soulbloom spawned for bot revive; bot walks to soulbloom and revives ally. The fast-forward auto simulation now seeds `UnityEngine.Random.InitState(801/802)` so its dynamically-counted round checks are reproducible (two consecutive smoke runs produced identical 250/0 results).
- Test-iteration fix: the competitive scenario first left the double-kill target at 20 HP after a 10-damage chip, so a 17-damage Falcon shot didn't kill it (chain stayed at 1); target HP set to 20 before the chip so it sits at 10 HP.

## Verification

- **CheckSource**: **227 passed / 0 failed**. **Editor build** (`Version="1.4.0"`, HUD badge v1.4.0): **Succeeded / 0 errors / 0 warnings / 381,059,188 bytes**.
- **Standalone smoke**: **250 passed / 0 failed / 0 runtime errors or exceptions**, UTC 2026-12-31T14:08:07Z, 11 screenshots (two consecutive runs identical). Report: [Validation/smoke-report-v1400.json](Validation/smoke-report-v1400.json). Screenshots inspected: `gameplay_solo.png` shows the "红·雷隼 II 拿下首杀！" announcement, "红队正在占领 21%" objective status and three Bulwark bots charging the point; `draft_overlay.png` shows the new category tags (机动/生存); `results_overlay.png` shows MVP chip and the assist/objective/first-blood/multikill/streak sub-line without layout overflow.
- **Showcase capture**: `--frontline-preview` → 148 frames + 7 stills, 0 errors; `Tools/MakeFrontlineGif.py` (tag v1400) → `Docs/Images/frontline-v1400.gif` **14,077,211 bytes / 148 frames / 640×360 / 10 fps** + 10 stills. Record: [Validation/frontline-preview-v1400.json](Validation/frontline-preview-v1400.json).
- **Package** (`python Tools/PackageWindows.py --version 1.4.0`): `Builds/BigBattle-v1.4.0-Windows.zip`, **96,110,733 bytes / 137 entries**, CRC PASS; record [Validation/build-v140.json](Validation/build-v140.json); zipSHA256 `b343441b47a4ed04147a45605eda954761c175a8c7853f8859cc7bc5d2aaf82f`, runtimeAssemblySHA256 `08cdc567501c46d31e66ecaf314d5b7f925d82e592318056ed634822abbd0b9f`.

## Known limits (v1.4.0)

- Bots remain rule/steering-driven (no navmesh pathfinding or user-selectable difficulty tiers); smarter pickup/soulbloom behaviour is deterministic per actor RNG but not tuned against human playtests.
- Overtime only triggers on a neutral point with active capture progress (an owned point at the limit still resolves by score as before); no replays, stat persistence or matchmaking.
- All earlier limits remain (rigid armor kits, procedural animation without IK, ~381 MB player data, physical controller/TV/balance QA pending).

---

# v1.3.0 validation record — spring-driven procedural animation overhaul

2026-12-31 (Asia/Shanghai), Tuanjie 1.9.3 / editor 2022.3.62t11, Windows x64 / Direct3D 11 / NVIDIA GeForce RTX 4060 Ti. Gameplay rules, collision, assets, camera, HUD and all 221 source checks / 238 smoke checks are unchanged from v1.2.0; this release replaces the procedural animation layer in `HeroRig.Animate` with a smoother, more flexible spring-driven system.

## Implementation

- `HeroRig` animation state is now a set of substepped damped springs (`Sp` struct: semi-implicit integration with <=10 substeps per frame, configurable omega/zeta) for legs, knees, feet, hips (x/height/yaw/roll/pitch), torso (pitch/yaw/roll), head (pitch/yaw/roll), both shoulders and elbows (3 axes each) and weapon sway. Follow-through, lag and small overshoot replace plain exponential lerps.
- Motion is derived from the `Root` transform itself (forward/strafe velocity in root space, yaw rate, vertical fall speed; root jumps over 1.2 m/frame such as teleports/respawns are ignored). The public 14-argument `Animate(...)` signature is unchanged, so players, bots, preview and the hero-select stage all animate automatically.
- Gait: signed-stride phase (backpedal reverses and shortens the stride), stride/knee amplitude blend with speed, knee phase lag (0.85 rad), heel/toe foot roll, pelvis yaw/roll + lateral weight shift, 2-per-step vertical bob, speed-proportional torso lean, step-synced shoulder bob, recoil distributed into torso/head/shoulders/elbows and weapon pitch.
- Idle: breathing chest/shoulder rise, slow lateral weight shift with hip roll, head scanning (two incommensurate sines) and subtle weapon micro-sway; hero-select turntable shows living idle motion.
- Air & landing: tuck pose blended by a spring air weight; on ground contact a velocity-scaled impulse drives a landing-dip spring (hips dip, torso/weapon pitch follow-through); jumps read as takeoff → tuck → landing recovery.
- Banking: strafe velocity rolls/twists the torso and sweeps cloth sideways; yaw rate banks torso/head and lags the weapon (inertial sway); head counter-rotates to stay on aim.
- Death: staged collapse over 0.55 s (accelerating fall to -86° pitch with 9° side roll) plus a damped bounce after impact; `SnapDeath`/`ResetDeath` updated to the new end pose and clear all spring state.
- `HeroAssetImporter.Preview` now renders three states per hero — idle, forward jog (`<Hero>_run.png`) and right strafe (`<Hero>_strafe.png`) — advancing the rig while moving its root so velocity-derived drive engages (fixed a preview bug where the second `Camera.Render` wrote to the screen because `targetTexture` had been cleared).

## Verification

- **CheckSource**: 221 passed / 0 failed. **Editor build** (`Version="1.3.0"`, HUD badge v1.3.0): **Succeeded / 0 errors / 0 warnings / 381,045,364 bytes**.
- **Standalone smoke**: **238 passed / 0 failed / 0 runtime errors or exceptions**, UTC 2026-12-31T13:21:14Z, 11 screenshots. Report: [Validation/smoke-report-v1300.json](Validation/smoke-report-v1300.json). Screenshots inspected: `gameplay_solo.png` shows Bulwark bots mid-stride (one leg forward, knee bent, torso leaning) and a downed hero in the new collapse pose; `select_*` frames keep the hero-select framing working with the new idle.
- **Asset previews**: `Artifacts/HeroPreview/<Hero>{,_run,_strafe}.png` for all 5 heroes inspected — the jog frame shows a clear stride with bent trailing knee, forward torso lean (~7°) and swept cape; the strafe frame shows lateral banking with cloth sweep. Five run frames archived as `Docs/Images/herokit-v1300-<hero>-run.png`.
- **Showcase capture**: `--frontline-preview` → 148 frames + 7 stills, 0 errors; `Tools/MakeFrontlineGif.py` (tag v1300) → `Docs/Images/frontline-v1300.gif` **13,671,565 bytes / 148 frames / 640×360 / 10 fps** + 10 documentation stills (co-op still inspected: Falcon mid-stride). Record: [Validation/frontline-preview-v1300.json](Validation/frontline-preview-v1300.json).
- **Package** (`python Tools/PackageWindows.py --version 1.3.0`): `Builds/BigBattle-v1.3.0-Windows.zip`, **96,105,399 bytes / 137 entries**, CRC PASS; record [Validation/build-v130.json](Validation/build-v130.json); zipSHA256 `82b428eb029f96d05b0961b6ff3f841708e0db28fffe9d6ca814d7d888eefd2c`, runtimeAssemblySHA256 `5e9aef76a37dce27a03a60e6aaa7d13b0886de9c82a019ea0c6f426b69627e91`.

## Known limits (v1.3.0)

- Animation remains fully procedural (no mocap, no two-bone foot IK): feet can slide slightly during hard speed changes and strafing uses the running leg cycle with banking rather than a dedicated strafe-step. Rigid armor parts are not skinned; large joint bends are covered by spherical joint caps.
- All previous v1.2.0 limits still apply (rigid kit style, ~381 MB player data, physical controller/TV/balance QA still manual).

---

# v1.2.0 validation record — Blender-authored hero armor & weapon kits

2026-12-31 (Asia/Shanghai), Tuanjie 1.9.3 / editor 2022.3.62t11, Windows x64 / Direct3D 11 / NVIDIA GeForce RTX 4060 Ti. Gameplay rules, collision layout, camera, HUD and all 221 source checks / 238 smoke checks are unchanged from v1.1.0; this release swaps every hero/boss visual for Blender-authored rigid armor + weapon kits attached to the existing animated skeleton.

## Blender authoring (local tools, not committed)

- 5 original kits modelled procedurally in Blender 5.2.2 LTS through the Blender MCP addon (`mcp-for-blender` 2.7.1), each assembled from primitive hard-surface parts (bevelled boxes, cylinders, spheres, tori, crystal cones, cloth panels), split into named `<Joint>__<Part>` groups, Smart-UV unwrapped as one proxy mesh, Cycles CPU baked to a single 2048² atlas (BaseColor / colour-only Emission / tangent Normal / packed MaskMap R-metal G-AO A-smoothness), then exported as separate FBX nodes in joint-local space (`bake_space_transform=True`).
- Part / triangle counts (Unity import log `Artifacts/heroes-import.log`): Falcon 37 parts / 9,652 tris; Bulwark 41 / 11,616; Lumen 45 / 11,292; Vesper 49 / 10,264; Warden 47 / 11,376. Attach prefixes used: skeleton joints (Hips/Torso/Head/Shoulder/Elbow/Hand/WeaponRoot/Leg/Knee/Foot R/L), cloth segments `Cloth0..5` (Falcon cape 3, Lumen twin coat tails 6, Vesper scarf 4) and extras `Halo`/`Orb` (Lumen), authored in attach-local space.
- Kits include hero-specific equipment: Falcon swept crest + antenna + jet pack with twin thruster glows + waist cape + VK-9 pulse rifle (white shell, barrel/brake, scope, magazine, cyan rails); Bulwark brow/face guard/respirator + amber reactor ring + power pack with exhaust stacks + hazard pauldron plates + MK-IV triple-barrel plasma repeater (three barrels, steel shrouds, glowing core, drum); Lumen halo ring/ticks + med-pack with glowing cross + canisters + floating bio orb + twin white coat tails + biotic emitter (ring, core, fins, tank, screen); Vesper hood shell + glowing blade visor + filters + hood fins + violet V-chest/diamond core + sheath/kunai + tasset plates + forearm blade fins + 4-segment scarf + twin pulse caster (prongs, bow arms, glowing tips); Warden crystal crown (5) + shoulder/back crystal clusters (6+6) + heavy slabs + giant twin-barrel ice cannon (long barrels, coils, glowing muzzles, drum).
- Blender source scripts stay local under gitignored `Artifacts/BlenderDemo/HeroScripts/` (`hero_lib.py` bake pipeline, `hero_props.py` builders, `run_hero.py`).

## Unity integration and verification

- `Assets/BigBattle/Resources/Heroes/<Hero>/`: FBX + 4 PNGs + Standard `.mat` (`_NORMALMAP`, `_EMISSION` ×2.0, `_METALLICGLOSSMAP`, `_OcclusionMap` sharing the MaskMap) + `.prefab`. `HeroAssetImporter.Setup`: 5 `HERO_IMPORT_OK`; fresh-session `Verify`: `HERO_VERIFY_SUMMARY fails=0 heroes=5` (each ≥29 parts, all attach prefixes valid, material/textures resolved, `Artifacts/heroes-verify.log`).
- `HeroRig`: skeleton creation unchanged; new `Attach` registry + `ApplyBlenderKit` instantiate the kit prefab, reparent each `<Joint>__<Part>` mesh under its animated joint with zero local offset (parts are authored in attach-local space), then disable/destroy the procedural placeholder renderers (BlobShadow kept). Cloth chains, Halo/Orb extras, WeaponRoot aim orientation, Muzzle positions, afterimage ghosts (clone Rig.Visual) and hero-select turntable all continue to work through the same transforms.
- Editor preview renders (`HeroAssetImporter.Preview`, 3/4 hero-select framing) inspected for all five heroes: `Docs/Images/herokit-v1200-{falcon,bulwark,lumen,vesper,warden}.png` (also in `Artifacts/HeroPreview/`). Preview iterations fixed: Warden crown/shoulder/back crystals offset double-scaled by S (floating ~1 m above the head) → offsets rebuilt in S-units; Vesper chest glow reduced; preview camera rotated 3/4 and lights raised.
- Real-game smoke screenshots inspected: hero-select frames for Vesper/Bulwark/Falcon show kits lit by the night courtyard with bloom, and the split-screen boss round shows Warden's crystal crown/cannon and both players' new kits at gameplay distance; all 11 render checks passed.

## Build, smoke, showcase and packaging (v1.2.0)

- **CheckSource**: 221 passed / 0 failed.
- **Editor build** (`ProjectBuilder.Version="1.2.0"`, HUD badge v1.2.0): **Succeeded / 0 errors / 0 warnings / 381,041,268 bytes** (growth from 5 hero 2048² texture sets + meshes).
- **Standalone smoke**: **238 passed / 0 failed / 0 runtime errors or exceptions**, UTC 2026-12-31T12:47:55Z, 11 screenshots; rig checks `rig <Hero> parts>28` pass with kit renderers (38/42/46/50/48 renderers incl. BlobShadow). Report: [Validation/smoke-report-v1200.json](Validation/smoke-report-v1200.json).
- **Showcase capture**: `--frontline-preview` → 148 frames + 7 stills, 0 errors; `Tools/MakeFrontlineGif.py` (tag v1200) → `Docs/Images/frontline-v1200.gif` **13,894,402 bytes / 148 frames / 640×360 / 10 fps** + 10 documentation stills. Record: [Validation/frontline-preview-v1200.json](Validation/frontline-preview-v1200.json).
- **Package** (`python Tools/PackageWindows.py --version 1.2.0`): `Builds/BigBattle-v1.2.0-Windows.zip`, **96,103,717 bytes / 137 entries**, CRC PASS; record [Validation/build-v120.json](Validation/build-v120.json); zipSHA256 `15283331f1a70f7f52b19df18a62c3f1b3642a7e56fab07135b253ddee019f6f`, runtimeAssemblySHA256 `ec15a783cd308ea1d08557a3ec25ff1a9a503934da0efa24fdcb88b8eb7ec737`.

## Known limits (v1.2.0)

- Hero kits are rigid articulated armor parts (no skeletal skinning/deformation on the parts themselves; joints are covered by spherical caps); silhouettes are stylized hard-surface "action-figure" armor, not scanned humans. Total player data is now ~381 MB (garden + hero 2048² atlases).
- Blender `.blend`/scripts for hero kits remain local-only under gitignored `Artifacts/BlenderDemo/`; the committed FBX + baked maps + prefabs are the source of truth.
- Physical controller / dual-keyboard / TV-performance checks and human balance testing remain pending as in v1.0.

---

# v1.1.0 validation record — JADE TERRACE garden arena (Blender-authored visual overhaul)

2026-12-31 (Asia/Shanghai), Tuanjie 1.9.3 / editor 2022.3.62t11, Windows x64 / Direct3D 11 / NVIDIA GeForce RTX 4060 Ti. Gameplay rules, collision layout (bounds, spawns, 18 symmetric obstacles, ray planes) and all 221 source checks / 238 smoke checks are unchanged from v1.0.x; this release replaces every arena visual and the weather/sky/ground presentation with an original moonlit Chinese garden tower courtyard.

## Blender authoring (local tools, not committed)

- 15 original garden props modelled procedurally in Blender 5.2.2 LTS through the Blender MCP addon (`mcp-for-blender` 2.7.1), joined to single meshes, Smart-UV unwrapped and baked with Cycles CPU (BaseColor / colour-only Emission / tangent Normal with boosted procedural bump / packed MaskMap R-metal G-AO A-smoothness). 2048² maps for `PagodaTower, Pavilion, MoonGate, PaifangGate, PalaceWall, GardenWallLong, GardenWallShort`; 1024² for the other 8. Blender source `.blend`, bake scripts and previews stay local under gitignored `Artifacts/BlenderDemo/`.
- Tri counts after Unity import (`Artifacts/garden-import.log`): PagodaTower 38,408; Pavilion 17,924; KoiBridge 13,320; PaifangGate 6,836; MoonGate 5,376; GardenWallLong 5,116; PalaceWall 4,672; GardenWallShort 4,492; StoneLantern 3,520; ScholarRock 3,952; GiftCrates 2,804; BambooCluster 2,760; KarstPeak 2,268; LanternPost 1,796; StoneBalustrade 5,152.
- Blender 5.2 quirk handled: AO bake is multiplied by world colour, so AO is baked under a temporary white world with the prop isolated; FBX exports use `bake_space_transform=True` + triangulation so Unity imports Y-up meshes with identity root rotation, base at y=0.

## Unity import, shaders and runtime integration

- `Assets/BigBattle/Resources/Garden/<Name>/`: FBX + 4 baked PNGs + Standard `.mat` (`_NORMALMAP`, `_EMISSION` ×1.5, `_METALLICGLOSSMAP`, `_OcclusionMap` sharing the MaskMap) + `.prefab` for all 15 props, plus `SupplyCrate/SupplyCrate.prefab` (BB-07 crate reused for supply drops). `GardenAssetImporter.Setup`: 16 `GARDEN_IMPORT_OK` lines; fresh-session `Verify`: 16 OK / 0 fail / 15 props + SupplyCrate (`Artifacts/garden-verify.log`).
- `DaySkybox.shader`: `_Night`/`_Stars` night branch (indigo gradient, mottled moon disc + halo, twinkling stars, moonlit clouds); day path unchanged. `RealisticGround.shader`: `_Garden` branch (bluestone slabs with moss joints, lotus medallion pad with gold rings, koi pond ring with lily pads, timber boardwalks); snow path unchanged. Shader count stays 11 (Always Included list untouched).
- `PbrArt`: `GardenGroundMat()`, night reflection cubemap variant. `GardenArt`: `Resources.Load` cache, `Spawn/SpawnAt/Fit` (covers fitted onto the existing collision footprints). `ArcticStationMap`: collision/ray code untouched; visuals now instantiate garden props (cover, perimeter walls, paifang gates, pagoda/pavilion/moon-gate/karst/bamboo/lanterns), moon key light + lantern fill, moon-pearl point centrepiece, petals + fireflies. `ControlMatch`: supply drops instantiate the BB-07 crate prefab. HUD version label updated to v1.1.0.
- Editor preview renders (`GardenAssetImporter.Preview`, 5 views) and the 11 smoke screenshots were inspected: hero-select view frames the lotus pad, lit south gate, paifang and pagoda; overview/lane/centre views show walls, lanterns, balustrades, pond ring, karst skyline and night sky; gameplay shots confirm readable night lighting (all 11 render checks passed mean/std thresholds) and both playable splits render the garden correctly.

## Build, smoke, showcase and packaging (v1.1.0)

- **CheckSource**: Runtime, Editor-conditional Runtime and Editor compile; pure-logic checks **221 passed / 0 failed**. Cleaned four pre-existing unused-variable compiler warnings in `FrontlineChecks.cs` / `HeroActor.cs` that a full recompile surfaced.
- **Editor build** (`ProjectBuilder.Version="1.1.0"`): **Succeeded / 0 errors / 0 warnings / 294,048,060 bytes** (growth from 15 prop texture sets + meshes).
- **Standalone smoke**: **238 passed / 0 failed / 0 runtime errors or exceptions**, UTC 2026-12-31T11:56:25Z, 11 screenshots, zero missing-garden warnings in `Artifacts/player-smoke.log`. Report: [Validation/smoke-report-v1100.json](Validation/smoke-report-v1100.json).
- **Showcase capture**: `--frontline-preview` → **148 frames + 7 stills**, 0 errors; `Tools/MakeFrontlineGif.py` (retargeted to v1100) → `Docs/Images/frontline-v1100.gif` **13,672,768 bytes / 148 frames / 640×360 / 10 fps**, SHA-256 starts `eeda3767ce3f45db` + 10 documentation stills. Record: [Validation/frontline-preview-v1100.json](Validation/frontline-preview-v1100.json).
- **Package** (`python Tools/PackageWindows.py --version 1.1.0`): `Builds/BigBattle-v1.1.0-Windows.zip`, **80,368,097 bytes / 137 entries**, CRC PASS; record [Validation/build-v110.json](Validation/build-v110.json); zipSHA256 `c83d2d5d99aad17fe9d68c1167a2b19e8bc7b5dbf1560cff397e7bd488820417`, runtimeAssemblySHA256 `8874b9956e32061f26905dcbbb10cf9f3e5860deafbd5a5b1d184ca5b19f43af`.

## Known limits (v1.1.0)

- JADE TERRACE is an **original** design (moonlit Chinese garden tower courtyard) built from original Blender props — it is not a copy or port of any existing game's map geometry.
- Map data grows to ~294 MB of player data because several props use 2048² BaseColor/Normal/Emission/MaskMap sets; backdrop props (pagoda, pavilion, karst, bridge, bamboo) carry no colliders/LODs (arena collision remains the unchanged `Obstacle` AABB list). Blender `.blend` files and bake scripts are local-only under gitignored `Artifacts/BlenderDemo/`.
- Physical controller / dual-keyboard / TV-performance checks remain pending as in v1.0; showcase and fast-forward smoke are AI-driven diagnostic captures.

---

# v1.0.1 validation record — BB-07 supply crate Unity import

2026-12-31 (Asia/Shanghai), Tuanjie 1.9.3 / editor 2022.3.62t11, Windows x64 / Direct3D 11 / NVIDIA GeForce RTX 4060 Ti. This update is asset-only: the runtime scene and all gameplay code are unchanged from v1.0.0.

## Blender authoring and export (local tools, not committed)

- Model: original **BB-07 supply crate**, built procedurally in Blender 5.2.2 LTS via the Blender MCP addon (`mcp-for-blender` 2.7.1, addon protocol 23). Source `.blend` and preview: `Artifacts/BlenderDemo/SupplyCrate.blend`, `Artifacts/BlenderDemo/SupplyCrate_Preview.png` (gitignored, local reference for regenerating textures).
- Export: 37 crate parts (beveled hull, lid, accent plate, 4 orange bumpers, handles, latch, vent slats, emissive strips, hex beacon + antenna, label plate with 3D text, indicator dots) joined into one mesh, Smart UV unwrapped (2048 atlas), baked with Cycles CPU: BaseColor (albedo, metallic/emission neutralised for the pass), Emission (colour-only, strength normalised), tangent-space Normal (boosted procedural bump), and a packed MaskMap (R metallic, G ambient occlusion, B 0, A smoothness). Blender 5.2 multiplies AO bake by world colour, so AO was baked under a temporary white world with the crate isolated (mean 0.50, range 0–1; first pass read 0.04 and was discarded).
- FBX: triangulated, tangents exported, `bake_space_transform=True` so Unity imports a Y-up mesh with identity root rotation and base at y=0. Blender bounds 1.455 × 0.959 × 1.460 m (X × depth × height).

## Unity import and verification

- Asset folder `Assets/BigBattle/Models/SupplyCrate/`: `BB_SupplyCrate.fbx` (670,380 bytes), `BB_SupplyCrate_BaseColor.png` (sRGB), `BB_SupplyCrate_Normal.png` (NormalMap importer), `BB_SupplyCrate_Emission.png` (sRGB), `BB_SupplyCrate_MaskMap.png` (linear, 2048² RGBA), `BB_SupplyCrate.mat` (Standard; `_NORMALMAP`, `_EMISSION` ×1.4, `_METALLICGLOSSMAP`, `_OcclusionMap`), `BB_SupplyCrate.prefab`, and every `.meta`. New editor tool `Assets/BigBattle/Editor/SupplyCrateImporter.cs` (`Tools/BigBattle/Import Supply Crate Asset` / `Verify`).
- `SupplyCrateImporter.Setup` (batchmode): `BB_SUPPLYCRATE_OK verts=8823 tris=9116 submeshes=1 bounds=(1.455, 1.460, 0.960) mat=BB_SupplyCrate shader=Standard baseTex=BB_SupplyCrate_BaseColor normalTex=BB_SupplyCrate_Normal emissionTex=BB_SupplyCrate_Emission maskTex=BB_SupplyCrate_MaskMap`; `rootRot=(0.0, 0.0, 0.0)`, `rootScale=(1.00, 1.00, 1.00)`, mesh centre `(0.000, 0.730, 0.010)`; source `texture_size=2048x2048 normal_type=NormalMap mask_linear=True fbx_normals=Import fbx_tangents=CalculateMikk`. FBX importer remaps the embedded `BB_SupplyCrate` material to the external `.mat` (verified `fbxMat=BB_SupplyCrate`).
- Fresh-session check `SupplyCrateImporter.Verify`: `BB_SUPPLYCRATE_VERIFY_OK prefab=BB_SupplyCrate verts=8823 tris=9116 bounds=(1.455, 1.460, 0.960) rootRot=(0.0, 0.0, 0.0) mat=BB_SupplyCrate shader=Standard fbxMat=BB_SupplyCrate textures=BB_SupplyCrate_BaseColor,BB_SupplyCrate_Normal,BB_SupplyCrate_Emission,BB_SupplyCrate_MaskMap`.
- In-engine preview render (temporary scene, 3 directional lights, Standard shader) inspected: `Docs/Images/supplycrate-v101-unity.png` — front label/vent/latch, emissive strips, beacon ring and antenna tip, normal-map grain and AO all present under Linear colour space.

## Build, smoke and packaging (v1.0.1)

- **CheckSource** (`Tools/CheckSource.ps1`): Runtime, Editor-conditional Runtime and Editor C# compile; pure-logic checks **221 passed / 0 failed**.
- **Editor build** (`Tools/Build.ps1` → `ProjectBuilder.Build`, `Version="1.0.1"`): `Artifacts/build-result.txt` **Succeeded / 0 errors / 0 warnings / 119,838,148 bytes** (unchanged because no asset is referenced by the scene yet).
- **Standalone smoke** (`Tools/Smoke.ps1`): **238 passed / 0 failed / 0 runtime errors or exceptions**, UTC 2026-12-31T11:35:02Z, 11 screenshots. Report archived: [Validation/smoke-report-v101.json](Validation/smoke-report-v101.json).
- **Package** (`python Tools/PackageWindows.py --version 1.0.1`): `Builds/BigBattle-v1.0.1-Windows.zip`, **41,351,819 bytes / 137 entries**, CRC PASS; record [Validation/build-v101.json](Validation/build-v101.json); zipSHA256 `cc419a2ff16c61d0ae3a1ec73cdaef3c2939bbe061c1ec94a8f66adccbecb31d`, exeSHA256 `2b0b27140664ec090e1bca4bea283311b09210f401190d1e8ddfab8bbf462123`, runtimeAssemblySHA256 `25d27cc1a638a60c25498209675d21a6982265c8f0256d253ddea612d6a073e6`.

## Known limits (v1.0.1)

- The crate is imported and ready as a reusable prefab but is **not referenced by the runtime scene yet**; supply drops still use procedural visuals. No collider, LOD or lightmap UVs were authored.
- The Blender `.blend`, MCP helper scripts and bake scripts are local-only (gitignored `Artifacts/`); the committed FBX and baked 2048 maps are the source of truth in-repo. Only the Built-in Standard shader is targeted (no URP/HDRP variant).

---

# v1.0.0 validation record — ZERO FRONTLINE

2026-12-30 (Asia/Shanghai), Tuanjie 1.9.3 / editor 2022.3.62t11, Windows x64 / Direct3D 11 / NVIDIA GeForce RTX 4060 Ti (shader level 50, shadows on). This record supersedes earlier v0.1–v0.14 validation docs in git history.

## Final build, source and packaging

- **CheckSource** (`Tools/CheckSource.ps1`): Runtime, Editor-conditional Runtime and Editor C# compile with offline mono/csc; pure-logic checks **221 passed / 0 failed**. (The mono shutdown message about unsupported `UnityEngine.Random` internal calls is from external Unity DLL cleanup after the checks exit 0; source-check code itself uses managed math.)
- **Editor build** (`Tools/Build.ps1` → `BigBattle.Editor.ProjectBuilder.Build`): scene rebuilt (`Assets/BigBattle/Scenes/BananaGarden.unity` with a single `GameRoot` object), version 1.0.0, all 11 custom shaders registered in Always Included, Windows x64 player written to `Builds/Windows/BigBattle.exe`. Final `Artifacts/build-result.txt`: **Succeeded / 0 errors / 0 warnings / 119,838,148 bytes**. No shader compile errors in the editor log; all 10 new/retained shader compilations succeeded (including forward/deferred/shadow caster passes for RealisticPbr).
- **Portable package** (`python Tools/PackageWindows.py --version 1.0.0`): `Builds/BigBattle-v1.0.0-Windows.zip`, **41,351,817 bytes / 137 entries**, full ZIP CRC PASS, launcher / Assembly-CSharp / Unity.Timeline hashes match the tested folder. Record: `Docs/Validation/build-v1000.json`.
  - zipSHA256 `4917e9e1643f65642678536517ed904c692f3a868473d14734a76a58bdd29998`
  - exeSHA256 `2b0b27140664ec090e1bca4bea283311b09210f401190d1e8ddfab8bbf462123`
  - runtimeAssemblySHA256 `25d27cc1a638a60c25498209675d21a6982265c8f0256d253ddea612d6a073e6`

## Standalone engine regression (`Tools/Smoke.ps1`, `--smoke-test`)

- Final result: **238 passed / 0 failed / 0 recorded runtime errors or exceptions**, UTC **2026-12-30T11:43:40.6206943Z**, runtime ~33 s on the built player. Versioned report: [Validation/smoke-report-v1000.json](Validation/smoke-report-v1000.json). 11 screenshot captures are embedded in `Artifacts/Smoke/shots/` and passed the automated non-blank/balanced analysis.
- **Boot, rendering & rigs:** hero-select phase, 18 obstacles + 180° symmetry, clear centre/spawns, all 11 shaders resolved, sun/skybox, movement push-out & arena clamp, obstacle ray hits, RayAabb helper, 5 rigs (Falcon/Bulwark/Lumen/Vesper/Warden) each >28 mesh parts with complete skeleton, animation smoke call, four hero-select screenshots (turntable camera), plus party-select screenshot.
- **Hero select & party:** injected P1 hero cycling, P2 join (Keyboard 2), injected P2 cycling, both ready starting the run, captured run configuration (Falcon/Lumen, FinalBoss scheduled third), 50/50 split viewports, exactly one enabled AudioListener, 2 humans + 5v5 teams, cursor lock during countdown, manual clock advance, return-to-select restoring full-screen single camera, party kept, timeScale/cursor restored.
- **Falcon kit:** stats, first shot 13.6 armor-adjusted damage & ammo/hitmarker/damage stats, sustained fire, 40 m falloff range, reload cycle, cover blocking hitscan, boost dash movement & cooldown gate, seeker pod launch + 4 homing impacts, Sky Barrage rocket spawn/explosion/damage, charge consumption & end.
- **Bulwark kit:** heavy stats, armor 20% reduction math, hard-light barrier deployment position/HP/width, enemy hitscan blocked vs allied hitscan passing, enemy movement blocked, barrier damage & 7 s expiry, seismic charge lunge/damage/knockback/stun, Overdrive Nova windup, nearby AoE damage/stun, far enemy spared, self-heal.
- **Lumen kit:** stats, heal beam on low ally (healing stat + energy drain), damage beam on enemy, energy recharge after delay, nano canister → heal field → heal-over-time, guardian warp 6.5 m blink + overshield, Aurora Revival channel → revives dead ally at 60%, heals/shields team, soul consumed.
- **Vesper kit:** stats, pulse bolts hit & ammo, shadow step 10 m + brief invulnerability, deflect negates 100 damage and reflects to attacker, deflect expiry, Phantom Storm start/untargetable during/6 strikes/finish.
- **Roguelike augments (36):** deterministic stat cards (Plated Armor +100, Twin Mag 51 ammo & −20% reload, Overclock −18% interval, Sharpened +18% verified on a live shot, Fleet Feet speed, Jet Boots air jump, Cooldown Engine −30%, Ultra Capacitor starting/gain, Warlord threshold 75 + 2.8 s duration), Crit Core 1.8× + Leech heal, Splash/Chain/Ricochet/Frost/Incendiary combined procs + burn-over-time, Smart Rounds exact 20×17 + 5×22 damage & no extra ammo, Multishot extra free hits & no extra ammo, Chaos Pact +25% dealt / +15% taken + Berserker +30% low-HP, Unyielding save/invulnerability, Soul Siphon + Killer Rhythm on kill, Thorns procs over ticks, Nanite Repair, Phase Shield, Field Medic ×1.35 & Shield Converter, Infinite Reserve, Rift Blessing 3.5 s respawn at base, Magnet pickup radius + Grapple Master ×1.5 value, Cooldown Chip/Overshield/Ult Core/Rage/Haste/Grapple pickups, all 36 augments active together without breakage. IDs/names/uniqueness/weights and roll determinism are covered by the 221 source checks.
- **Souls, revives, respawns:** death creates soulbloom with ≥4.8 s timer, P1 proximity channel progresses then revives ally at 150/150 (half of 300+300), soul consumed; unreviewed ally auto-respawns at base after 5 s; Field Medic revives in <0.85 s.
- **Storm, capture & round flow:** Storm modifier shrinks radius, storm wall exists, outside loses 8–17 HP in 1 s (12/s), inside loses 0; blue captures neutral point and scores, contest pauses progress while owner scores, red decaptures then captures, map visual owner sync; score threshold ends round as blue win and records `Run.RoundIndex`/score; real 3.2 s RoundOver → Draft with 3 cards and timeScale 0, AutoDraft P1 pick → bot augment + next round Countdown + fresh actors + picked augment active; loss via red score threshold → Results failure.
- **Pause, results, party draft:** Esc-injected pause sets Paused/timeScale 0/unlocks cursor and freezes match clock; 3×Down + Confirm toggles Sound.Muted; Esc resumes; pause restart rebuilds a fresh match in Countdown; results confirm returns to hero select; results retry (Reload) starts same hero/new run; 2P draft opens for P1 first; AutoDraft gives both P1/P2 one augment, bots gain augments, next round starts with both perks active on respective actors.
- **Warden boss:** final round spawns Warden with 2400+600, boss + 4 non-boss escorts, large rig; bot-controlled fire spawns BossBolt, melee slam damages/knocks back/staggers, ApplyStun ignored; killing Warden grants +30 score, ≥3 loot drops, kill announcement, no soulbloom and no respawn after 6 s.
- **Fast-forward AI simulation:** full 5v5 run with 2 autopilot local heroes + 8 bots at 0.05 s ticks: round finishing, real combat damage/kills, all actors stay in bounds, auto round-over → draft → both humans & bot perk counts increasing; Results matches outcome/history; plus an independent complete FinalBoss round (Storm + SupplyStorm + FinalBoss, Warden present, >500 damage, kills, results consistent).
- **Cleanup:** exit restores hero select, single full-screen camera, P2 camera disabled, timeScale 1, unlocked/visible cursor, party defaults, rebuilt stage, bounded VFX (<90 active), synthesized clips present, transient `ControlMatch` stays destroyed after fresh run & second cleanup.

### Defects found and fixed during validation

1. First standalone run produced 215/23: `FollowCameraMath.MoveToWorld` returned a `Vector2` implicitly converted to `Vector3` (z→y), so hero/bot horizontal movement was zero — bots never reached the point and full simulation scored 0–0. Added `MoveToWorld3` (explicit XZ vector) in `HeroActor`; fixed dash/step/charge/world labels behavior and all AI simulation tests.
2. `FrontlineVfx.Init` forgot to attach `VfxRunner`; transient effects accumulated (2340 active) instead of ticking. Attached runner; active count bounded.
3. `UiKit.Label` shared one cached `GUIStyle` between shadow and main text, turning all shadowed titles black. Split style cache by variant.
4. `UiKit.Rounded` 9-slice sampled texture V-bands unflipped, producing wedge/notch corners; reversed V mapping.
5. First smoke also caught: test-side join lock timing (P2 confirm), test-side cover ray coordinate, test-side stale cast-lock timings before ultimate/deflect, test-side ammo expectation, test-side RiftBlessing tested on an ally instead of self, test-side health clipping Chaos Pact taken-damage check, SmartRounds test firing extra shots, Thorns test not advancing time, combined SmartRounds/Multishot assertion split into independent tests, `bd0` measured before simulation, history check allowing red-only score, and `FindObjectsOfType` listener count ignoring inactive/disabled components. None were remaining gameplay bugs after the movement/VFX/UI fixes.
6. Balancing/visual iterations from screenshot review: initial build was heavily overexposed/white (snow/armor/bloom); reduced sun/ambient/stage lights/exposure/bloom, darkened snow & sky palette, reduced emissive intensities, removed oversized additive snow-dust billboards (now alpha-blended soft sprites), added cool fill from the blue-side camera direction, lowered explosion/projectile flash brightness, reduced point-aura intensity, fixed hero-select camera framing to center the hero between panels, fixed dossier/party text clipping, moved overlap of patch/notice chips, compacted objective panel layout, decluttered ally nameplates, fixed keyboard-2 compact keycaps, reduced dominant hangar roof and shrank hero joint spheres.

## Real-time showcase capture and stills

- `BigBattle.exe --frontline-preview -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile Artifacts/preview.log`: AI-driven (`AutoPlayHumans`) real-time capture, 1600×900, RTX 4060 Ti/D3D11. Output: **148 frames** at 10 fps nominal + 7 stills (`Artifacts/FrontlinePreview/`). Record: [Validation/frontline-preview-v1000.json](Validation/frontline-preview-v1000.json).
- `python Tools/MakeFrontlineGif.py` → [Images/frontline-v1000.gif](Images/frontline-v1000.gif): **148 frames / 14.8 s / 13,268,009 bytes**, 640×360, 10 fps, shared adaptive palette, loop; SHA-256 `fb447daf056b81846fe5e441bfa8f493fb43404427f52b3496a4d09d580135f8`. Sequence: four hero-select turntable segments (Falcon/Bulwark/Lumen/Vesper) → staged 2P split-screen co-op fight with ults, pickups, soulblooms and deaths → staged final-boss fight (Warden + escorts + Storm) → roguelike three-choice draft overlay.
- Documentation stills in `Docs/Images/`: `frontline-v1000-select-falcon.png`, `-select-bulwark.png`, `-select-lumen.png`, `-select-vesper.png`, `-select-party.png`, `-coop-split.png`, `-boss.png`, `-draft.png`, `-results.png`, `-pause.png`. All were visually inspected after the final lighting/UI pass; 11 smoke screenshots were also inspected/analyzed (mean luminance 0.07–0.92, std > 0.035).
- The preview and fast-forward smoke are **AI-driven diagnostic captures**, not manual playthroughs, physical controller tests, real matchmaking, or frame-rate benchmarks.

## Known limitations and manual QA still required

- No physical Xbox controllers, second physical keyboard or TV were attached/verified in this environment. Keyboard-2/handheld-style binds and gamepad aim assist were verified through code, source checks and injected input, not hardware feel. Windows merges physical keyboards; Raw Input is not implemented.
- No human balance testing for heroes, bots, modifiers, 36 cards, 7 pickups or Warden difficulty; the fast-forward smoke only asserts systems complete with real combat and consistent results.
- No performance benchmark at 4K/TV or on low-end GPUs; 10 animated procedural rigs are not GPU-instanced across cameras.
- Visuals are an original procedural hard-surface realistic-PBR style (armored mech-like humanoids, faceted snow mountains, clean geometric UI), not photoreal humans or licensed 3D assets; retained CC0 particle textures (`Resources/SoulVfx`, see `License.txt`) supply snow/mist sprite shapes. Fonts are the engine's dynamic system fallback (nothing bundled).
- Only 1–2 local co-op players are supported; no versus local mode, networking, equipment/shop, persistent progression or additional heroes. Old v0.1–v0.14 docs remain as history only.
