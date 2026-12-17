# Eclipside Dev Checklist — Chaos Residue + Full Game Loop

Source specs: `docs/Chaos Residue System_REVISED_FINAL.docx` (CR system), `docs/Eclipside GDD.docx` (full loop), `docs/ECLIPSIDE BOSS BIBLE.docx` (boss kits, portal event rules).
Audit date: 2026-11-19. Readable text extractions of both docx are in `Temp_DocExtract/` (untracked).

---

## Current state (audit summary)

**Chaos Residue: 0% implemented.** No CR stat, no chaos-infused level-ups, no permanent (P) items, no soft caps, no portal offer, no tiers, no tiered rewards. No localization strings exist for any of it.

**Game loop: playable through 2 of 6 biomes.** MainMenu → character select → Demo scene → Whispering Woods (2 waves) → portal → Obsidian Warden (placeholder for biome 1) → Crystal Catacombs → Abyssal Guardian as placeholder boss → "VICTORY" log with no screen and no payout. Shops, chests, 7 events, level-ups, rupee economy, death/retry, local gacha/missions/achievements all work.

**Usable foundations for CR work:**
- Level-up pipeline: `PlayerController.AddExperience/LevelUp/ApplyPermanentUpgrade` + `UI/LevelUpUI.cs` (3 options, uniform random from 6 stats)
- Portal pipeline: `BiomePortal.Interact()` → `GameDirector.HandlePortalInteraction()` → `WaveManager.StartBossEncounter()`
- Boss framework: `Bosses/BossBase.cs` (phases, HP-bar events) with `Sylvara.cs` (code complete, no prefab/wiring) and `ObsidianWarden.cs` (prefab exists, wired to wrong biome)
- Rarity enum `ItemRarity {Common, Rare, Epic, Mythical, Key}` in `Consumables/ItemData.cs`; luck-weighted RNG in `Player/LuckUtility.cs`
- Pity pattern reference: `Gacha/GachaManager.cs` (hard pity 50 / soft-epic 10)
- Stats/missions placeholders that already name the loop but are never incremented: `KILLS_MINIBOSS`, `PORTALS_OPENED`, `TOTAL_RUNS`, `RUNS_COMPLETED` (`Missions/StatisticsManager.cs`)
- 6 `BiomeData` assets exist; biomes 3–6 have empty enemy/boss pools; only 2 wired in `GameDirector.campaignBiomes` (Demo.unity)

---

## Phase 0 — Prerequisites

- [ ] **P0.1 Run mode (Quick / Normal)** — enum + selection UI at run start (MainMenu → `RunSceneTransitionState.BeginNewRun()`). Every CR tuning number depends on mode. Quick = 3 biomes (Woods → Catacombs → Sky Realm, final boss 1 phase); Normal = 6 biomes.
- [x] **P0.2 CR tuning data asset** — `ChaosResidueConfig` ScriptableObject implemented with all §12 numbers + boss preset tables; code builds a default instance when no asset is assigned (create `Assets/Objects/Chaos/ChaosResidueConfig.asset` in the editor when you want designer-tunable overrides).
- [ ] **P0.3 Fix run-stat plumbing** — PARTIAL: `KILLS_MINIBOSS` + `PORTALS_OPENED` now increment on portal completion. Still open: `TOTAL_RUNS` on run start, `TOTAL_DEATHS` vs `RUNS_COMPLETED` split (death still counts as a completed run).
- [x] **P0.4 Restore real pacing** — Whispering Woods `wavesToClear` 2 → 4.

## Phase 1 — CR generation (residue accumulates)

- [ ] **P1.1 ChaosResidueManager** (new, e.g. `Assets/Scripts/Chaos/ChaosResidueManager.cs`): current CR (clamped 0–100), OverflowDebt, level-up pity counter, last chaos-infused stat, run-mode awareness. Raises events: `OnCrChanged`, `OnChaosLevelUpTaken`.
- [ ] **P1.2 Chaos-Infused level-up option** — in `LevelUpUI`:
  - Max 1 infused option per screen; spawn chance 25% (Quick) / 18% (Normal); pity force after 4/5 consecutive misses
  - Weighted stat selection: Damage 1.0, AtkSpd/MoveSpd/Crit 0.85, MaxHP/Defense 0.75, Cooldown 0.65; same stat never infused twice in a row
  - Picking it: apply Overcharged version (×1.15 of the normal increment — add overcharge path to `PlayerController.ApplyPermanentUpgrade`) + roll CR 8–14 (Quick) / 5–9 (Normal)
  - UI: chaos styling variant on the button (crimson accent, "Chaos-Infused" label, shows +CR) + localization keys (`levelup.chaos.*`) in all 4 languages
- [ ] **P1.3 Permanent (P) item system** — biggest new subsystem:
  - `ItemData` gains `isPermanent` + passive stat modifiers + stack count; new `PermanentItem` application path (on pickup, applies/stacks stat buffs for the rest of the run)
  - Hook pickups in `LootPedestal`, `ShopManager.TryBuyItem`, `TimedChest`, chest/reward paths
  - CR on pickup per stack for R/E Mythical only: Normal R 6–10, E 12–18, M 18–26; Quick R 9–14, E 16–24, M 22–32. Common (P) = 0 CR. Consumables/keys never generate CR
  - Create an initial (P) item set from the GDD lists (enough Rare/Epic/Mythical passives to feed CR in all biomes)
- [ ] **P1.4 Segment soft caps + OverflowDebt** — cap CR entering portal N: Quick 40/70/100; Normal 25/40/55/70/85/100. Overflow converts to OverflowDebt (boss-power-only, spent at next portal, cleared after applying).

## Phase 2 — The portal contract (offer → tiered boss → tiered rewards)

- [x] **P2.1 Portal Offer UI** — `Chaos/PortalOfferUI.cs` runtime-built modal on `BiomePortal.Interact()`: 25/60/100 choices, live breakdown (RewardCR, Siphon, Debt, Guardian Power, both tiers, chest chance, rupee mult), timeScale pause, click-selected-offer-again to confirm fast. Localized ×4 via `UiLocalizationTableSeeder`.
- [x] **P2.2 Offer math** — `Chaos/PortalOfferMath.cs` per spec §7.1 (round/siphon 20%/debt/BossTier cap RewardTier+1/MaxCRForTier clamp). CR resets to 0 when the fight begins.
- [x] **P2.3 Tier config T0–T4** — bands 0–19…80–100 in `ChaosResidueConfig` + per-boss kit presets (twist slots/CDs/counts). HP/DMG excluded — Bible stat profiles cover it.
- [x] **P2.4 Boss tier presets** — implemented for both coded bosses (CR presets set phase-1 baseline; Bible 60%/30% phases stack on top, clamped to CR floors/locks):
  - Sylvara: all four Bible corrections applied (no Freeze on Vine Lance, fire suppresses pond healing instead of destroying it, web spawns exactly 2 per trigger, base CDs VL 3.2s / pond 14s). Double-line every 3rd cast (T3) / every 2nd (T4) or phase 3, whichever is stronger. Prefab built + wired into biome 1 (⚠ placeholder: reuses the Warden sprite, green-tinted — swap art when available)
  - Obsidian Warden: Bible stat profile hardcoded in Awake (was dev-placeholder 5 HP in prefab), slam CD 8.5→6.6s, spikes 8→12 (+2 delayed micro-bloom at T3/T4, shorter duration, safe lanes preserved), back-arc trigger 1.2→0.9s, facing-lock window 0.4→0.6s, phase-3 core bonus +50%. Moved to biome 2 (Crystal Catacombs)
  - HP/DMG: per-boss stat profiles from the Boss Bible (signed off — no per-tier HP/DMG ladder); BossTier scales the kit only (CDs/counts/twists); existing time-based difficulty still applies via `BossBase` (respect spec locks: telegraphs, hitboxes, caps)
- [x] **P2.5 Miniboss reward scaling** — payout = 25–35% of the biome's `rupeeYieldBaseline` × tier mult (confirmed §10.1: T0 ×1.00 … T4 ×1.90) on boss death; miniboss EXP ×2 (`EnemyBase.expRewardOverride`); boss's own flat rupee drop zeroed so the payout is the only source. Woods baseline 70, Catacombs 80.
- [x] **P2.6 Mythic Chest spawn** — single roll on portal completion by RewardTier (5/7/9/12/15%); <3 keys → skip + localized toast; on success spawns `MythicChest` (TimedChest variant, 3-key cost, guaranteed Mythical from its pool) near the portal. Prefab built from chest sprite + crimson tint (approved reuse); wired into Demo.unity.
- [x] **P2.7 Fight boundary + portal ignition** — `Chaos/PortalFightBarrier.cs`: 12-tile circular hard boundary centered on the portal (position clamp + crimson shimmer ring), activates at encounter start, drops on boss death/player death/biome load. Ignition sequence (2s, "Igniting..." prompt) before "Enter Portal" unlocks.
- [x] **P2.8 Basic CR meter (run HUD)** — `Chaos/ChaosResidueHudMeter.cs`: crimson bar + value top-left, subscribes to `OnCrChanged`, hidden at 0 CR, shows debt count.

## Phase 3 — Full loop completion (animations NOT required)

- [ ] **P3.1 Populate biomes 3–6** — fill `commonEnemies` pools (reuse/recolour existing enemy scripts as placeholders is fine) + `bossPool`, wire all 6 into `GameDirector.campaignBiomes` (currently 2). Verify `AdvanceToNextBiome` → `LoadBiome` chain works for 6 (tint + banner already exist).
- [ ] **P3.2 Bosses 3–6 (minimal viable)** — Vel'Kari, Ignath, Mora as `BossBase` subclasses with a reduced kit (1–2 telegraphed attacks each, reusing existing projectile/hazard/VFX prefabs). Kits are now fully specified in the Boss Bible (stat profiles, ability locks, fairness rules) — build to those from the start. Full kits move to Phase 4.
- [ ] **P3.3 Nyxarion final boss (minimal)** — 2 phases via palette swap (reuse BossBase + existing sprites), per Boss Bible: Phase 1 Light Slash + Holy Bind; Phase 2 Void Flame Burst + Meteor Drop; 50% swap (2.0s, −80% resist window); Meteor Core Exposure (+25% dmg window after big attacks); 16-tile barrier. Set `has_defeated_final_boss` on kill (unlocks Hard mode + arena later).
- [ ] **P3.4 Final Gate offer** — same offer UI/math as portals (spec §0) before Nyxarion; rewards scale by RewardTier using final-run equivalents.
- [ ] **P3.5 Victory + run summary screen** — stats (enemies killed, biomes cleared, time, minibosses, CR offered/taken, damage dealt), Gold/Orb payout per GDD (~35–45 Gold per environment + miniboss/final-boss bonuses; defeat pays only completed environments). Route to MainMenu, clear run state.
- [ ] **P3.6 Defeat flow payout** — death also pays out Gold for completed environments + shows the same summary (death screen exists; add payout + stats).

## Phase 4 — Polish & correctness (post first-full-loop)

- [ ] **P4.1 CR visual escalation by BossTier** — crimson palette shift, glow/particle intensity via existing tint/VFX systems (no new animations). T4 must read as "overcharged corruption" at a glance.
- [ ] **P4.2 Full miniboss kits** — Vel'Kari (Glacial Mirage/Shatter Field/Frozen Grasp), Ignath (Molten Veins COOLED loop + 3 abilities), Mora (Siren Song interrupt loop/Poison Mist/adds), Nyxarion full 6-attack kit, per Boss Bible kits + CR tier presets and locks.
- [ ] **P4.3 Difficulty modes UI** — Easy/Normal/Hard selector (hooks already exist: `is_hard_mode_unlocked`, `BossBase.isElite`); Easy/Hard multipliers per GDD §8.
- [ ] **P4.4 Mid-run save** — persist `RunSceneTransitionState` to disk via `SaveManager` (currently memory-only; closing the app loses the run).
- [ ] **P4.5 Wire the Meteorite Fragment in-run event** (`Gacha/DustyMeteorite.cs` exists, no prefab, not in ZoneSpawner list) — +1 gacha pity, −0.5 max hearts.
- [ ] **P4.6 Known bug/stub fixes:**
  - `Rooms/CursedChest.cs` — "Spawn miniboss here later" stub → Wraithbound Mimic per Boss Bible (50/50 on open, no loot on boss path, 12-tile chest-centered barrier, Lid Crash/Tongue Latch/Rune Spit kit, EXP only on kill, chest ends burned)
  - `Rooms/Wheel of Fate.cs` — buff/debuff/poison outcomes commented out (only temp hearts fire)
  - `Rooms/EventObject.cs:28` — prompt returns `"yup"`
  - Demo.unity `ShopManager.xpItem` = `{fileID: 0}` (dead shop slot)
  - `Missions/AchievementManager.cs` — Orb rewards no-op; Gold rewards paid as rupees
  - `Rooms/SanctuaryOfFortune.cs` — price hardcoded to 5
  - `Missions/ChallengeManager.cs` — Crossfire empty stub; TotalConfusion applies once; ThePurge removes index-0 blindly
  - Corrupted Fairy prefab: `rupeeReward: 0`, `preferredRangeMin 2.4 > max 1.5`
  - Duplicate `MenuGachaManager` roots in MainMenu.unity
  - `Missions/ChallengeManager.BloodForPower` + CR overcharge both touch level-ups — verify they compose

---

## Definition of done — "First full CR loop"

A Quick run (3 biomes): pick chaos-infused level-ups → CR accumulates with soft caps → portal offer 25/60/100 → tiered Sylvara/Warden fight → tiered rupee payout + Mythic Chest roll → biome 2 → Final Gate offer → tiered Nyxarion (1 phase) → victory summary + Gold/Orb payout persisted to profile.

A Normal run additionally passes through all 6 biomes with per-portal soft caps 25→100.

## Suggested build order

P0 (small) → P1.1/P1.2 (CR visible immediately) → P2.1/P2.2/P2.3/P2.4 (the contract core) → P2.5/P2.6 → P3.1–P3.6 (loop closure) → P1.3 (P-items can land anytime after P1.1; loop works with level-up-only CR until then) → P4.

## Open design questions (need a decision)

1. RESOLVED — Rupee tier multipliers: §10.1 values are final (T3 ×1.60 / T4 ×1.90).
2. Portal Event framing: GDD §3.5 describes a ~90s survival event; GDD §13.1 + CR doc describe an isolated 1v1 miniboss with spawns suspended. Current code = straight boss summon (matches the CR doc). Keep as straight summon?
3. RESOLVED — CR on HUD: basic CR meter ships with P2 (P2.8).
4. RESOLVED — Boss HP/DMG by tier: Boss Bible stat profiles are the source; BossTier scales kits only.
