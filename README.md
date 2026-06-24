# Space-AI-Companion

An adaptive AI companion for a top-down, space-themed arena shooter, built in Unity 6. The companion tracks the player's combat behaviour in real time and adapts its own strategy accordingly, rather than following fixed scripted logic.

Built as the Atelier project for the Artificial Intelligence for Games course. See [Space_Companion_CoG.pdf](Space_Companion_CoG.pdf) for the full write-up of related work, system design, evaluation methodology, and results.

## How It Works

The player and a companion fight through escalating waves of enemies in a bounded arena. While a wave is active, the `PlayerBehaviourTracker` samples the player's velocity, shot rate, dash rate, and proximity to enemies every 0.25s and combines them into a single **Aggression Score** from −1 (defensive) to +1 (aggressive).

The companion reacts to that score through two AI layers running at different speeds:

- **Tier 1 — GOAP** (via the [ReGoap](https://github.com/luxkun/ReGoap) planning library): replans roughly every 0.4s, choosing between an `EngageGoal` (fight actively) and a `SupportGoal` (protect and follow the player). Priorities are remapped from the Aggression Score, in a direction that depends on the active cooperation mode.
- **Tier 2 — Utility AI**: every frame, `CompanionUtilitySystem` scores four candidate actions — `ChaseEnemy`, `HoldAndFire`, `ProtectPlayer`, `Retreat` — using base weights for the current GOAP role plus live world state (health, enemy distance, threat count), and executes the highest-scoring one.


## Cooperation Modes

- **Mimic** — the companion shifts its behaviour in the *same* direction as the player's aggression.
- **Complement** — the companion shifts in the *opposite* direction, taking on whichever role the player isn't.
- **Baseline** — a damped version of Mimic with a narrower priority range.
- **No Companion** — solo play, used as the performance reference point.

## Controls

- **Move** — WASD
- **Aim** — follows movement direction by default; switches to mouse aim while the fire button is held
- **Shoot** — hold the fire button (auto-fires on a cooldown until ammo is spent, then reloads)
- **Dash** — short burst in the current movement direction, on a cooldown

## Running the Project

Requires **Unity 6** with the Input System package.

1. Open the project folder in Unity Hub and let it import.
2. Open the main scene and press Play.
3. From the main menu:
   - **Test Mode** runs the fixed three-phase sequence used in the dissertation's user study (No Companion → Mimic → Complement) and logs per-phase stats.
   - **Free Play** lets you pick any single mode (Baseline / Mimic / Complement / No Companion) for an open-ended session.
   - **Open Stats Folder** opens the directory where per-session CSV logs are written.

## Running the Prebuilt Build

A prebuilt Windows version is included in `Space_Shooter_Build/` — run the `.exe` inside that folder directly, no Unity install required.

## Project Structure

```
Assets/Scripts/
├── Player/          # PlayerController (move/dash), PlayerShooter, PlayerXP
├── Companion/        
│   ├── GOAP/         # EngageGoal, SupportGoal, CompanionAgent, CompanionMemory
│   ├── CompanionUtilitySystem.cs   # Tier 2 per-frame action scoring
│   └── CompanionRespawn.cs
├── AI/
│   └── PlayerBehaviourTracker.cs   # computes the Aggression Score
├── Enemies/          # EnemyBasicChase, EnemyShooter, EnemyTank, EnemySpawner
├── Environment/      # Asteroid, AsteroidSpawner
├── Managers/         # GameModeManager (Test/Free Play), WaveManager
├── UI/                # DebugUI, HUD, MainMenuUI, PhaseTransitionUI
├── Utilities/        # DataLogger (CSV logging), ModeSelector, CameraFollow
└── ReGoap/           # third-party GOAP planning library (see Acknowledgements)
```

## Data & Evaluation

`DataLogger` writes a per-wave CSV (role time splits, accuracy, damage, deaths) for every session, plus a post-session questionnaire response. Eleven participants' session data, the analysis notebook, and the resulting plots used in the paper are in the accompanying data folder.

## Acknowledgements

Built on [ReGoap](https://github.com/luxkun/ReGoap) (Apache License 2.0) for the GOAP planning layer, bundled under `Assets/Scripts/ReGoap`.

## References

- Scott, G. and Khosmood, F. (2018). *A framework for complementary companion character behavior in video games.* arXiv:1808.09079.
- Angevine, T. and Khosmood, F. (2016). *MimicA: A general framework for self-learning companion AI behavior.* FDG.
- Lebedeva, E. and Brown, J. A. (2020). *Companion AI for Starbound game using utility theory.* NIR.