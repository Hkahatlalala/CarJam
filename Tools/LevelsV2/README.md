# LevelsV2 tools

Python port of the CarJam runtime rules used to design and check `Assets/Game/Data/LevelsV2`.

- `carjam_sim.py` – runtime simulator (CarController / GridManager / oil / bomb / portal / button-gate / car collisions).
- `carjam_solver.py` – finds the cheapest verified rotation solution.
- `carjam_score.py` – Difficulty v3 (see the plan doc).
- `carjam_gen.py`, `plan.py`, `gen_all.py` – solution-first generator and the 2–50 plan.
- `verify.py LEVEL_DIR` – schema + "solution wins, start does not" check.
- `export_unity.py LEVEL_DIR PROJECT_ROOT` – writes LevelsV2 + LevelCatalogV2.asset.
- `solutions/` – per-level solution rotations, routes and scores. `LevelsV2_BanGiao.md` – hand-off table.

Run from this folder with Python 3.10+, no extra packages.
