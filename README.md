# Adaptive Boss Memory

A Unity 2D boss AI that learns a player's strategy in two layers: **attack** (which way the player dodges) and **defense** (how to answer the player's attacks). It also remembers each player across encounters. This repository holds the game project, the experiment code, the frozen benchmark results and a playable demo for a master's thesis.

**Main finding:** player-specific memory helps when a player returns to a strategy the boss has seen before. It helps in both layers. Against the same synthetic player, the boss with memory in both layers beats the memoryless boss by **+16.3 points** on the return encounter (95% CI [+15.4, +17.2], all 50 seeds in the same direction).

All results come from synthetic players. No human study has been run yet.

## How the boss learns

| Layer | Learner | Strategy recognition | Memory |
|---|---|---|---|
| Attack (5 attacks) | Sliding-window UCB bandit | 2-state HMM (right vs. left dodger) or a sliding-window estimator | Per-style outcome memory, recalled when the style is recognized |
| Defense (hold, evade, guard, counter) | Discounted contextual UCB | HMM on behavior cues | Per-player memory (D4) or per-style memory (D3) |

Memory enters the bandit as at most 3 pseudo-observations per cell. Recall is gated by 80% recognition confidence and recent directional evidence.

## Results (frozen held-out benchmarks)

**Protocol for every benchmark:**
- Code, configuration and analysis script were SHA-256 hashed before the run.
- Each benchmark ran once on seeds never generated before.
- The independent unit is the seed (50 per benchmark). Methods are paired on identical random draws.
- Intervals are two-sided 95% Student t.
- Primary metric: first 12 decisions of the third encounter. That is hit rate for attack and mean reward for defense.

Scenarios:
- **A→B→A:** the player returns to a known style.
- **A→B→C:** the third style is unseen.
- **A→B→D:** a deceptive player mimics A's habit but counters A's weak spot.

| Benchmark | Question | Result |
|---|---|---|
| Attack v1–v3 | Does attack memory help on return? | +4.9 to +6.3 pp hit rate in three independent benchmarks; no harm on unseen C |
| Attack v2–v3 | Does the recognizer type matter? | HMM vs. sliding window: +3.9 pp when the window used the HMM's threshold, **0.0 pp [−0.9, +0.9]** once tuned. Memory, not the recognizer, drives the gain |
| Attack v2 | Gap to perfect recognition (oracle) | +0.9 pp; the HMM captures about 86% of the oracle gain |
| Attack v5 | Deceptive player D | HMM memory −0.6 pp (whole encounter −1.8); tuned window −3.9 pp (−5.8). The HMM is more robust |
| Defense v1 | Does defense memory help? | Per-style memory +9.6 pp over memoryless; simple per-player memory +26.4 pp |
| Combined v1 | Attack memory × defense memory, same player | Full memory vs. none: +16.3 pp combined score. Main effects: defense memory +13.7, attack memory +2.6 |
| Combined v1 | Share defense cues with the attack HMM? | No gain (+0.0 pp); harm on unseen C (−2.7 pp). A negative result |

There were 0 rule violations across about 4.9 million simulated decisions and rounds. Every negative result and protocol deviation is reported; for example, benchmark v4 crashed in its report step and was rerun as v5 on fresh seeds without inspecting v4.

Full results are in `Experiments/HeldOut/*/RESULTS_TR.md` (Turkish).

## Repository layout

```
Assets/Thesis/Scripts/   Game and learning code (runtime)
  BossLearning.cs          Attack learner, HMM / window / oracle estimators, memory
  AdaptiveDefense.cs       Defense learner used in the original arena
  DefenseExperiment.cs     Fixed-step defense simulator and D0-D5 learners
  CombinedExperiment.cs    Two-layer simulator (shared synthetic player)
  BossExperiment.cs        Fixed-step attack simulator
  SimulatedPlayerPolicy.cs Synthetic player families and styles
  ThesisDemo.cs            Playable demo of the tested boss
Assets/Thesis/Editor/    Validation, development sweeps, frozen benchmark runners, build script
Assets/Thesis/Models/    Fitted HMM parameters (JSON)
Experiments/             Design notes, analysis and freeze scripts (Python, standard library only)
Experiments/HeldOut/     Frozen benchmarks: protocol, config, source snapshot, summaries
Reports/                 Thesis framing and progress reports (Turkish)
research_notes/          Literature notes (Turkish)
```

Raw per-decision logs (`decisions.csv`, up to 290 MB each) are not in the repository. They can be regenerated from each benchmark's `frozen_config.json` and `source_snapshot/`.

## Running

**Requirements:** Unity 6000.5.9f1. Python 3 for the analysis scripts (no third-party packages).

**In the editor**, the `Thesis` menu has entries for validation, development pilots, frozen benchmark runs and the demo build (`Thesis/Demo/Build Windows demo`).

**In batch mode**, for example the combined-study validation:

```
Unity.exe -batchmode -nographics -projectPath <path> -executeMethod ThesisBoss.Editor.CombinedStudy.BatchValidate -logFile validate.log
```

Frozen benchmarks refuse to run twice under the same label and refuse to run if the source, configuration or analysis hash has changed.

**Analysis**, for example:

```
python Experiments/analyze_combined_v1.py Experiments/HeldOut/combined_v1
```

## Demo

The demo scene (`Assets/Scenes/TezDemo.unity`) runs the tested boss: HMM attack memory (B3) and per-player defense memory (D4). Memory can be switched off to compare with the memoryless boss (B2 + D2). A bot plays A→B→A, or you can play yourself.

| Key | Action |
|---|---|
| B | Bot / human |
| 1 / 2 / 3 | Bot style A / B / automatic A→B→A |
| M | Memory on / off |
| H | Speed 0.5x / 1x / 3x / 6x |
| P | Pause |
| Y | New empty profile |
| WASD, Space, J, K | Move, dodge, melee, shoot (human mode) |

The interface text is in Turkish.

## Limitations

- **Synthetic players only.** The styles are consistent by design, so the setting favors memory. Generalization to human players is untested.
- **Deceptive player.** It is a single, deliberately adversarial design.
- **Defense HMM.** It uses hand-set parameters, not fitted ones.
- **Combined study.** The two layers share the player but do not interact physically.
- **Baselines.** These are variants built in this project, not established methods from the literature.
- **Preregistration.** It is local (hash records), not external.
