"""Generate levels from plan.PLAN. Usage: python3 gen_all.py OUTDIR [levels...]"""
import copy
import json
import math
import os
import random
import sys
import time

from carjam_gen import build, fix_decoys, scramble
from carjam_sim import simulate
from carjam_solver import solve, rotatable
from carjam_score import score, score_v4, traps, floors_ok, TIER_V4
from plan import INTRO_RELIEF
from plan import PLAN, TIER

K_TIMER = {"N": 4.0, "H": 3.4, "VH": 3.0}


def set_timer(level, s, tier):
    t = s["t_need"] * K_TIMER[tier]
    t = int(math.ceil(t / 15.0) * 15)
    level["time"] = max(45, min(180, t))


def mechanic_matters(level, need):
    """The cheapest solution of the board without the mechanic must fail with it."""
    if not need:
        return True
    base = copy.deepcopy(level)
    for c in base["map"]:
        p = c.get("props") or {}
        if need == "oil" and c.get("o") == "vehicle":
            p["leak"] = False
        if need == "bomb" and c.get("o") == "vehicle":
            p["timer"] = None
        if need == "button" and c.get("o") == "gate":
            c["o"] = None; c["props"] = {}
        if need == "button" and c.get("o") == "button":
            c["o"] = None; c["props"] = {}
    sol0 = solve(base)
    if not sol0 or sol0.get("cost") is None:
        return need == "button"
    if need == "button":
        # with the gate present the run must still depend on the button: removing only the button fails
        nob = copy.deepcopy(level)
        for c in nob["map"]:
            if c.get("o") == "button":
                c["o"] = None; c["props"] = {}
        s = solve(nob)
        return not s or s.get("cost") is None
    res = simulate(level, sol0["rot"])
    return not res["win"]


def bigroad_ok(level, sol):
    """Find a route tile which, turned into +, still leaves a winnable board with no more clicks."""
    m = level["map"]
    for s, route in sol["result"]["routes"].items():
        for t in route[1:-1]:
            c = m[t]
            if not rotatable(c) or c["t"] == "+" or c.get("o"):
                continue
            if sol["rot"][t] == c["r"]:
                continue  # booster on an already-correct tile teaches nothing
            alt = copy.deepcopy(level)
            alt["map"][t]["t"] = "+"; alt["map"][t]["r"] = 0
            s2 = solve(alt)
            if s2 and s2.get("cost") is not None and s2["cost"] < sol["cost"]:
                return t
    return None


def gen_level(lv, budget_s=240, want=6, seed=0):
    spec = copy.deepcopy(PLAN[lv])
    spec["level"] = lv
    for c in spec["cars"]:
        h = c["home"]
        if spec["homes"][h] != -1 and spec["homes"][h] != c["color"]:
            spec["homes"][h] = c["color"]
    tier = spec["tier"]
    lo, hi = TIER[tier]
    rng = random.Random(1000 * lv + seed)
    cands = []
    t0 = time.time()
    tries = 0
    while time.time() - t0 < budget_s and len(cands) < want:
        tries += 1
        b = build(copy.deepcopy(spec), rng)
        if not b:
            continue
        L, paths, pt = b
        if not fix_decoys(L, paths, pt, rng):
            continue
        solved = copy.deepcopy(L)
        k = rng.randint(*spec["scr"])
        scramble(L, pt, k, rng)
        if spec.get("spawn"):
            for p in paths[:1]:
                c = L["map"][p[0]]
                c["r"] = (c["r"] + rng.choice([1, 2, 3])) % 4
        if simulate(L)["win"]:
            continue
        sol = solve(L)
        if not sol or sol.get("cost") is None:
            continue
        if min(len(r) for r in sol["result"]["routes"].values()) < 4:
            continue
        quick = {"rmin": sol["cost"], "traps": 99}
        if not floors_ok(tier, lv, quick, lv in INTRO_RELIEF):
            continue
        quick["traps"] = traps(L, sol["rot"], sol["result"]["routes"])
        if not floors_ok(tier, lv, quick, lv in INTRO_RELIEF):
            continue
        s = score_v4(L, sol)
        set_timer(L, s, tier)
        lo, hi = TIER_V4[tier]
        if not (lo <= s["D"] < hi):
            continue
        if tier == "N" and abs(s["D"] - 0.75 * spec["D"]) > float(os.environ.get("TOL", "8")):
            continue
        if not mechanic_matters(L, spec.get("need")):
            continue
        extra = {}
        if spec.get("booster") == "bigRoad":
            t = bigroad_ok(L, sol)
            if t is None:
                continue
            extra["bigRoadTile"] = t
        cands.append((abs(s["D"] - spec["D"]), L, sol, s, solved, extra))
    if not cands:
        return None, tries
    cands.sort(key=lambda x: x[0])
    _, L, sol, s, solved, extra = cands[0]
    L["diff"] = {"N": "normal", "H": "hard", "VH": "very hard"}[tier]
    return {"level": L, "solution_rot": sol["rot"], "routes": sol["result"]["routes"], "score": s,
            "extra": extra, "note": spec["note"], "tier": tier, "cands": len(cands)}, tries


def main():
    out = sys.argv[1]
    levels = [int(x) for x in sys.argv[2:]] or sorted(PLAN)
    budget = float(os.environ.get("BUDGET", "180"))
    os.makedirs(out, exist_ok=True)
    for lv in levels:
        t = time.time()
        r, tries = gen_level(lv, budget)
        if r is None:
            print(lv, "FAILED", tries, round(time.time() - t), flush=True)
            continue
        with open(os.path.join(out, "Level_%03d.json" % lv), "w") as f:
            json.dump(r["level"], f, ensure_ascii=False, indent=2)
        meta = {k: v for k, v in r.items() if k != "level"}
        meta["routes"] = {str(k): v for k, v in meta["routes"].items()}
        with open(os.path.join(out, "Level_%03d.meta.json" % lv), "w") as f:
            json.dump(meta, f, ensure_ascii=False)
        print(lv, r["tier"], r["score"]["D"], "time", r["level"]["time"], "rmin", r["score"]["rmin"], "cands", r["cands"], "tries", tries, round(time.time() - t), "s", flush=True)


if __name__ == "__main__":
    main()
