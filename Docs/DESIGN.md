# ZERO FRONTLINE — Design & Architecture (v1.4.0)

## 1. Product definition

**BIGBATTLE: ZERO FRONTLINE（零度前线 · 冰渊行动）** is an original realistic-PBR hero shooter built for **1–2 local players on one screen** with a **roguelike run structure** and several **Naraka-inspired survival systems**. It replaces the earlier v0.1–v0.14 garden / brawler / lane / Rift game completely (all old heroes, skill systems, modes, Timeline assets, Mixamo data and models were removed in v1.0.0).

Design pillars:

1. **Readable hero-shooter combat** — four distinct roles (damage / tank / support / flanker) with conventional controls (WASD + mouse or twin-stick controller), hitmarkers, kill feed, 5v5 squads, a symmetric control-point arena, cover, barriers, projectiles and hit-scan weapons.
2. **Party co-op on the couch** — P2 joins from hero select with a controller or the second keyboard layout; the run is shared, each local player signs their own hero and picks their own roguelike augments; HUD/camera split automatically.
3. **Roguelike unpredictability** — short run of three 战区: two random modifiers from six plus a fixed final boss stage; independent 3-choice drafts from 36 augments after each win (bots draft too); random supply drops every few seconds; random crit/proc rolls; randomized loot and enemy composition; fresh seed every run and on retry.
4. **Naraka-like tension** — downed heroes leave a timed soulbloom teammates can channel for an instant revive; the storm zone shrinks and deals true damage ignoring defenses; grapple pickups launch heroes across the point; Vesper's deflect parries and reflects incoming damage.
5. **Original procedural realism + Blender-authored garden assets** — original PBR GGX materials, night sky with moon/stars/clouds (DaySkybox night mode), runtime reflection cubemap, ACES post stack, hard-surface articulated armor rigs with procedural animation, original moonlit Chinese garden-tower courtyard **JADE TERRACE** assembled from a 15-prop Blender-authored pack (pagoda, pavilion, moon gates, paifang, plaster walls, balustrades, stone lanterns, scholar rocks, crates, bridge, bamboo, karst peaks), and (v1.2.0) five Blender-authored rigid hero armor + weapon kits (37–49 baked-texture parts per hero/boss) attached to the existing animated skeleton, original synthesized SFX. No third-party models, textures (except retained CC0 particle sprites), fonts or audio.

## 2. Runtime architecture

```
GameRoot (MonoBehaviour, scene root)
 ├─ phase state machine: HeroSelect / Countdown / Playing / RoundOver / Draft / Results (+Paused)
 ├─ ArcticStationMap (JADE TERRACE arena, built once, persists across phases; Blender garden prefabs + moon/lantern lighting; petals/fireflies & point visuals retinted per round)
 ├─ FrontlineSound (21 synthesized clips, 14-source pool)
 ├─ FrontlineVfx root + VfxRunner (transient effects, scaled time)
 ├─ HeroCamera P1 (+ P2 lazily activated; one AudioListener on P1)
 ├─ FrontlineHud (IMGUI: hero select, per-viewport HUD, overlays)
 └─ ControlMatch (one per round; disposed on round exit / hero-select return)
      ├─ HeroActor × 10 (local humans, AI allies/enemies, optional Warden boss)
      ├─ HeroBot × bots (also drives humans when AutoPlayHumans=true for preview/smoke)
      ├─ Projectiles / Barriers / Pickups / HealFields / Souls
      └─ ActorsRoot / TransientsRoot
```

### Input separation (`Runtime/Input/LocalInput.cs`)

- `LocalInput` reads either `KeyboardMouse`, `Keyboard2` (arrows + numpad) or `Xbox` (XInput slot-addressed, `xinput1_4.dll`) and returns a normalized `CombatInput`. Edge-triggered buttons are computed inside the device readers. `Injected=true` + `InjectedFrame` allows deterministic tests and preview drive without touching hardware.
- Gameplay code never reads raw keys. `GameRoot` maps local devices to `HeroCommand`s (`Move`, aims, fire/alt/jump/ability/ultimate/reload) and routes them to `ControlMatch.SetHumanCommand`. Bots produce the exact same `HeroCommand` via `HeroBot`.
- `SplitScreenLayout.ForPlayers(1|2)` defines viewports; `HeroCamera` applies them to Camera.rect and draws HUD in per-viewport virtual canvases (height 900; width = viewportAspect × 900). HUD text/fonts: Unity dynamic system font fallback (no bundled fonts).

### Simulation separation (`ControlMatch`, `HeroActor`)

`ControlMatch.Tick(dt)` is the single authoritative step during Playing:

1. build commands (human or bot) and call `HeroActor.Tick(cmd, dt)` for every actor;
2. separate overlapping living actors (boss pushes nearly full displacement onto the other actor);
3. update soulbloom channel progress & auto-respawn;
4. update projectiles (bolt/boss bolt/homing/barrage/smart dart/lobbed canister) with segment checks vs world, enemy barriers and enemy actors;
5. update barriers (lifetime, hit flash, alpha by HP), heal fields, pickups, storm wall + true damage, capture/score;
6. update kill-feed expiry and end the round at 100% or 120 s.

`HeroActor` owns all player-facing rules: movement and jump/double-jump, dash (Falcon boost / Bulwark charge / grapple), weapon timing and spread, all 4 kits + boss kit, damage multipliers/procs from the 36 augments, armor/overshield/heal, statuses (stun/slow/burn/deflect/invulnerable), soulbloom state, pickup effects and rig animation params. All collisions go through `ArcticStationMap.ResolveMove` then enemy `Barrier.ResolveCircle`; dashes/blinks sample the same map/barrier legality.

Damage pipeline:

- `DealDamage` (attacker) applies outgoing multipliers (Sharpened, Berserker, Chaos Pact, Rage, Red elite rule, crit multiplier passed in), calls `ReceiveDamage` on the target, then applies on-hit logic (Leech, Frost, Incendiary, Splash, Chain Lightning, Ricochet, Smart darts/multishot are handled at fire time). `procChain` prevents infinite deflect/thorns/chain recursion.
- `ReceiveDamage` checks alive/invulnerability/Vesper untargetable, Deflect (flat 25 reflect), Thorns (procChain), Unyielding (once per round lethal save + knockback + 2 s invulnerability), then absorbs overshield → armor (×0.8 while armor exists) → health, records stats/feedback and calls `Die`.
- `Die` creates a soulbloom (unless boss), starts the 5 s / 3.5 s respawn timer, resets ultimate charge and cancels casts; `ControlMatch.OnKill` handles kill feed, boss reward (+30% blue score, three loot drops), elite-hunt drops and camera shake. Since v1.4.0 it also credits assists (recent damagers within 8 s), announces first blood once per round, multikill chains (6.5 s window; 双杀/三杀/四杀/五杀团灭) and 3/5 kill-streak milestones, and tags the kill feed. `ControlMatch` resolves overtime: when the 120 s limit expires on a neutral point while a team is capturing (progress > 0) the round enters 加时赛 (max 20 s) until the capture completes (capturing team wins), progress is lost, or the limit expires (normal score/tiebreak). `FinishRound` aggregates kills/assists/first bloods/multikills/best streak/objective time into `FrontlineRun` for the results MVP; the HUD adds a damage-direction arc, overtime timer/status, dynamic round-over reason, countdown tips, draft build tags and an ultimate-ready ping.
- Healing (`Heal`) restores health then armor, applies Field Medic ×1.35 when the healer owns it, Shield Converter (25% of healed → overshield), and counts healing stats/ultimate gain.
- Lumen's beam runs on 0.1 s ticks through the same `DealDamage`/`Heal` functions so crits, procs and augments apply consistently.

### Roguelike data (`RoguelikeDefs.cs`, `FrontlineRun.cs`)

Pure static rules (`Roguelike`) hold the 36-card table (with v1.4.0 build-category tags), 7 modifiers, pickup tables, gameplay tip lines, storm radius interpolation, crit/proc/cooldown/ult formula helpers, spawn interval scaling and card/modifier rollers. `HeroBot` (v1.4.0) is role-aware (Anchor/Support/Assassin/Skirmisher): it holds/contests the point, hunts supply drops with situational weights, runs to revive fallen allies' soulblooms when safe, leaves the storm zone toward the centre, prioritises support/low-HP targets by role and retreats at low health. `FrontlineRun` stores the seed/RNG, chosen heroes & devices/party state, three-round modifier schedule, local player perk lists, bot perk lists (per team/slot), round scores/history, cumulative local stats and win state. Every round rebuilds actors from `FrontlineRun` (perks persist, HP/cooldowns/ult reset), keeping state deterministic and cleanup simple.

### Rendering (`PbrArt`, shaders, `ArcticStationMap`, `HeroRig`, `CinematicPost`)

- **Shaders:** `BigBattle/RealisticPbr` (surface shader over Built-in Standard BRDF/GGX with procedural detail, wear, brushed streaks, upward-normal snow dusting, optional hazard stripes and HDR emission), `BigBattle/RealisticGround` (snow-mode deck; `_Garden` branch paints the night courtyard: bluestone slabs with moss joints, lotus medallion pad with gold rings, koi pond ring with lily pads, timber boardwalks), `BigBattle/DaySkybox` (day sky gradient/sun/aurora; `_Night` branch adds indigo gradient, mottled moon with halo, twinkling stars and moonlit clouds), `BigBattle/HoloShield` (additive hex-grid/fresnel/scanline barrier, reused for spawn gates, Aegis barriers and the storm cylinder), `BigBattle/FxAdditive` + `SpriteAlpha` + `AdditiveAura` + `SoftShadow` + `CombatFX` + `SoulParticle` and the retained `Hidden/BigBattle/CinematicPost` (ACES, threshold bloom, small edge softening, vignette/grain/CA).
- **Materials/meshes:** `PbrArt` caches parameter-keyed materials and parametric procedural meshes (rounded box with snapped-radius grid, ellipsoid, cylinder/cone, torus, planes/curved panels) and owns them. Environment reflection uses a small runtime-built cubemap assigned to `RenderSettings.customReflectionTexture`.
- **Map:** built once, static parts batched via `StaticBatchingUtility.Combine`; dynamic moon-pearl rings/point rings/gates/weather remain separate. Collision layout is unchanged from v1.0 (bounds, spawns, 18 symmetric `Obstacle` AABBs, ray planes) and still drives movement, hitscan/projectile hits and LOS. Visuals come from `Resources/Garden/<Name>/<Name>.prefab` via `GardenArt` (covers fitted onto the collision footprints; perimeter garden walls, paifang gates, pagoda/pavilion/moon-gate/kio-bridge/karst backdrop, lantern posts, bamboo); the BB-07 supply crate prefab is used for supply drops.
- **Hero rigs (v1.2.0 Blender kits):** every hero/boss instantiates its Blender-authored rigid armor + weapon kit (`Resources/Heroes/<Hero>/<Hero>.prefab`, parts named `<Joint>__<Part>` such as `Torso__Chest`, `WeaponRoot__GunBody`, `Cloth0__Cape`, `Halo__HaloOuter`). `HeroRig.ApplyBlenderKit` parents each part under the matching animated joint in attach-local space and hides the procedural placeholders, so all poses, cloth chains, halo/orb extras, muzzle VFX and afterimage ghosts keep working; the procedural rig remains as fallback when the kit prefab is missing. v1.3.0 animation layer: pose channels are substepped damped springs; gait phase/direction, forward/strafe velocity, yaw rate and landing impulses are derived from Root movement deltas, adding idle breath/weight shift/head scan, air tuck, landing dip/bounce, strafe & turn banking, recoil distribution, inertial weapon sway, cloth step-bounce and a staged death collapse. Underlying articulation: a hierarchical skeleton (`Hips → Torso → Head / shoulders → elbows → hands → weapon`, hips → legs → knees → feet, plus cloth chains and extras) carrying layered rounded-box/ellipsoid armor parts. `HeroRig.Animate` procedurally layers walk cycles (phase-driven thighs/knees/feet), idle breathing, torso lean/twist from movement/dash/recoil, arm poses for aim, stun, reload, three cast kinds, ult and death; weapon orientation is overridden in world space to the aim pitch/reload tilt; cloth/extras sway/spin. Boss shares the skeleton with a 1.58 scale, heavy bulk and custom crystals/cannon.
- **Post:** two cameras (P1/P2) each render with `CinematicPost`; HDR bloom threshold 1.18, intensity .22, exposure .96, vignette .17; lighting is tuned for a moonlit night courtyard (moon key 1.08 cool blue-white with soft shadows, warm lantern bounce fill .26, trilight night ambient, cool night fog, emissive lantern windows under bloom).

### Audio & VFX

- `FrontlineSound` synthesizes 21 mono PCM clips (sine sweeps, noise bursts, envelopes) at startup into `AudioClip`s and plays them through a 14-source pool with deterministic pan from world X. No external audio files.
- `FrontlineVfx` is a bounded manager under one owned root. `VfxRunner.Update` ticks on `Time.deltaTime` (so pause/timeScale 0 freezes everything). Lists: scale/fade mesh effects with per-renderer MaterialPropertyBlock `_Intensity`, fading `LineRenderer` tracers/lightning, additive ghost afterimages (cloned rig with shared ghost material, skipped blob shadow), timed particle-system bursts (emitter disabled, explicit `Emit(n)`, auto-destroy). Methods cover tracers, persistent beams, flashes, glow spheres, rings, bursts, explosions, lightning, heal pulse, slash, pickup burst and afterimages.

## 3. UI architecture (`UiKit`, `FrontlineHud`)

- `UiKit` provides rounded 9-slice white texture drawing (correctly V-oriented), panels with border/shadow, bars, chips, keycaps, emblems and per-variant cached `GUIStyle`s (fixing a shared-style color override bug between shadow/main labels).
- `FrontlineHud.OnGUI` switches on `GameRoot.Phase`. Per-player HUD uses an explicit `GUI.matrix = TRS(viewportPixelOrigin, identity, scale)` with virtual height 900 and width = viewportWidth/scale; compact mode (W < 1100) adapts panel widths/fonts for 800px split viewports. Global overlays (countdown, round result, pause, draft, results) draw in a letterboxed 1600×900 virtual canvas.
- Hero select: 3D turntable camera frames the selected hero in the central gap between the 4 hero cards + party panel (left) and dossier panel (right); input injection tested. In-match HUD: radar, objective/score/capture, boss bar, announcement, ally roster, kill feed, health/armor/overshield, weapon/energy, 2 ability cards + ultimate, crosshair per hero with hitmarkers/reload, world labels (human ally tags, thin ally bars, damaged-enemy tags with distance, soulbloom channel timers, pickup tags), edge damage/heal/storm overlays, death card with respawn/soul timers.
- Draft: three rarity-colored cards (selected card inverted to light paper with dark text), current player chip, controls hint, owned augment chips. Results: history, per-human stats, final builds, retry/return buttons.

## 4. Validation design

- **Source checks (`Tools/CheckSource.ps1` + `Tools/Checks/SourceChecks.cs`)** compile Runtime, Editor-conditional Runtime and Editor with offline mono/csc, then run 221 pure-logic checks (hero/ability sanity, falloff, armor/ult math, capture state machine including contested/decapture/recapture, 36 augments ids/names/uniqueness/determinism/exclusion, 7 modifiers & run schedule, storm radius monotonic/in-storm, perk math, pickup tables, input deadzone/aim math, split-screen viewports, XInput ABI sizes/masks, spawn symmetry, run state progression).
- **Engine checks (`--smoke-test`, `FrontlineChecks` + `FrontlineChecksPart2`)** run inside the built player with a stack-based coroutine driver that catches exceptions and always writes `Artifacts/Smoke/report.json` + PNG screenshots. They cover boot/render/shader/rig checks, hero-select UI + input injection + P2 join/ready/split-screen/single listener, all four hero kits in isolated manual-tick sandboxes (including cover blocking, falloff, reload, dash, seekers, barrage, barrier block/expire, charge, nova, heal/damage beam, energy regen, nano field, warp, revival, shadow step, deflect, phantom storm), representative/all-category perk behaviors (stat perks, crit/leech statistics, procs, smart rounds/multishot, unyielding/thorns/soul siphon/killer rhythm, defensive/utility perks, all 36 granted together), pickups/status effects/grapple, soulbloom/revive/auto-respawn/Field Medic, storm shrink/damage/safe zone, capture/contested/decapture/recapture/round win & loss transitions, real round-over → draft → next-round flow, pause freeze/navigation/sound/restart/resume, results confirm/retry, two-player independent draft, Warden boss stats/fire/slam/immunity/kill reward/no respawn, live screenshots for solo/split/boss/draft/results/pause/party-select, full AI 5v5 fast-forward rounds with draft progression and a standalone final-boss round, and cleanup/reset assertions.
- **Preview (`--frontline-preview` + `Tools/MakeFrontlineGif.py`)** captures real-time frames of the hero-select turntable, a staged 2P co-op fight, the Warden fight, and the draft overlay for documentation/GIF. `AutoPlayHumans`, `AutoDraft`, `ManualSim`, `ForceSeed`, `Debug*` methods are strictly test/preview hooks.

## 5. Deliberate scope choices & future extension points

- Keeping to 2 local players allowed a compact, readable 50/50 split HUD and fixed keyboard-2 mapping; the input layer is device-abstracted so extra seats or Raw Input keyboards would be additive but are not implemented.
- Procedural rigs/meshes/audio keep the repository free of third-party assets and make every hero reproducible from code; a future art pass could swap meshes/materials behind `HeroRig` without touching combat rules.
- Extension points: add `HeroDef` rows + `HeroRig` builders + ability branches in `HeroActor`/`HeroBot`; add `AugmentDef` rows + hooks in `HeroActor`/`ControlMatch`; add `ModifierDef` + weather settings and optional storm/boss flags; add `PickupType` + effect branch in `ApplyPickup`; add cover via `AddObstacle` with matching style builder; add new VFX through the bounded `FrontlineVfx` manager.
