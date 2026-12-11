"""Difficulty v3 for CarJam (see the plan doc). Inputs come from the runtime simulator and solver."""
import copy
import math
from carjam_sim import simulate, is_open, Board
from carjam_solver import solve, rotatable

SHAPES = {"I": 2, "L": 4, "T": 4, "+": 1}
MECH_POINTS = {"rock": 1.0, "lock": 1.0, "color": 1.5, "portal": 2.0, "oil": 2.5, "bomb": 2.5, "button": 3.0}


def mechanics(level):
    m = level["map"]
    found = set()
    homes = set()
    for c in m:
        o = c.get("o")
        p = c.get("props") or {}
        if o == "rock":
            found.add("rock")
        if p.get("lock"):
            found.add("lock")
        if o in ("portal-in", "portal-out"):
            found.add("portal")
        if o in ("button", "gate"):
            found.add("button")
        if o == "vehicle" and p.get("leak"):
            found.add("oil")
        if o == "vehicle" and p.get("timer"):
            found.add("bomb")
        if o == "home":
            homes.add(p.get("color", -1) if p.get("color") is not None else -1)
    if len([h for h in homes if h != -1]) >= 2:
        found.add("color")
    return found


def traps(level, rot, routes):
    """Path tiles where another distinct shape keeps the car driving but the run still fails."""
    m = level["map"]
    n = int(math.isqrt(len(m)))
    count = 0
    tiles = []
    for s, route in routes.items():
        for t in route:
            if t not in tiles:
                tiles.append(t)
    for t in tiles:
        c = m[t]
        if not rotatable(c) or c["t"] == "+":
            continue
        hit = False
        for k in range(1, SHAPES[c["t"]]):
            r2 = list(rot)
            r2[t] = (rot[t] + k) % 4
            res = simulate(level, r2)
            if res["win"]:
                continue
            # a trap: the failing run still drives at least two tiles past this tile
            for s, route in res["intent"].items():
                if t in route and len(route) - route.index(t) >= 3 and res["crash"]:
                    hit = True
            if hit:
                break
        if hit:
            count += 1
    return count


def score(level, sol=None, v2_rarity=None):
    m = level["map"]
    n = int(math.isqrt(len(m)))
    if sol is None:
        sol = solve(level)
    if not sol or sol.get("cost") is None:
        return None
    rot = sol["rot"]
    res = sol["result"]
    routes = res["routes"]
    rmin = sol["cost"]
    decision = set()
    for s, route in routes.items():
        for t in route:
            if rotatable(m[t]) and m[t]["t"] != "+":
                decision.add(t)
    cars = len(routes)
    use = {}
    for s, route in routes.items():
        for t in set(route):
            use[t] = use.get(t, 0) + 1
    shared = sum(1 for t, k in use.items() if k >= 2 and m[t].get("o") != "home")
    mech = mechanics(level)
    mpts = sum(MECH_POINTS[x] for x in mech)
    trap = traps(level, rot, routes)
    drive = res["time"]
    t_need = drive + 2.0 * rmin
    timer = level.get("time", 90)
    R = min(1, rmin / 14)
    K = min(1, len(decision) / 18)
    B = min(1, trap / 5)
    X = min(1, ((cars - 1) + 2 * shared) / 8)
    M = min(1, mpts / 10)
    S = (v2_rarity / 20) if v2_rarity is not None else 1.0
    T = min(1, t_need / (0.3 * timer))
    G = (n - 3) / 4
    parts = {"R": 18 * R, "K": 12 * K, "B": 12 * B, "X": 14 * X, "M": 14 * M, "S": 10 * S, "T": 10 * T, "G": 10 * G}
    D = sum(parts.values())
    return {"D": round(D, 1), "parts": {k: round(v, 1) for k, v in parts.items()}, "rmin": rmin,
            "decision": len(decision), "traps": trap, "shared": shared, "mech": sorted(mech),
            "drive": drive, "t_need": round(t_need, 1)}


# ---------------- Difficulty v4 ----------------
import itertools as _it
from carjam_solver import car_paths, assign, repair, click_cost


def count_solutions(level, cap=24, max_sims=250):
    """Distinct winning rotation boards reachable from the route combinations the solver enumerates."""
    m = level["map"]
    cars = [i for i, c in enumerate(m) if c.get("o") == "vehicle"]
    per = [car_paths(level, s, 120) for s in cars]
    if not all(per):
        return 0
    wins = set()
    sims = 0
    for combo in _it.islice(_it.product(*per), 3000):
        need, startrot, ok = {}, {}, True
        for (path, nd, rs), s in zip(combo, cars):
            startrot[s] = rs
            for t, ds in nd.items():
                need.setdefault(t, set()).update(ds)
        if assign(m, need, startrot, {}) is None:
            continue
        rot, res, used = repair(level, combo, cars, need, startrot, depth=6)
        sims += used
        if rot is not None:
            wins.add(tuple(rot))
            if len(wins) >= cap:
                break
        if sims > max_sims:
            break
    return len(wins)


def score_v4(level, sol=None):
    m = level["map"]
    n = int(math.isqrt(len(m)))
    if sol is None:
        sol = solve(level)
    if not sol or sol.get("cost") is None:
        return None
    rot = sol["rot"]; res = sol["result"]; routes = res["routes"]
    rmin = sol["cost"]
    decision = set(t for r in routes.values() for t in r if rotatable(m[t]) and m[t]["t"] != "+")
    use = {}
    for r in routes.values():
        for t in set(r):
            use[t] = use.get(t, 0) + 1
    shared = sum(1 for t, k in use.items() if k >= 2 and m[t].get("o") != "home")
    mech = mechanics(level)
    trap = traps(level, rot, routes)
    sols = count_solutions(level)
    cars = len(routes)
    R = min(1, rmin / 16)
    B = min(1, trap / 5)
    K = min(1, len(decision) / 20)
    H = (1 - min(1, math.log2(max(1, sols)) / 5)) * min(1, len(decision) / 12)
    X = min(1, ((cars - 1) + 2 * shared) / 8)
    M = min(1, sum(MECH_POINTS[x] for x in mech) / 10)
    G = (n - 3) / 4
    parts = {"R": 30 * R, "B": 20 * B, "K": 12 * K, "H": 14 * H, "X": 10 * X, "M": 8 * M, "G": 6 * G}
    return {"D": round(sum(parts.values()), 1), "parts": {k: round(v, 1) for k, v in parts.items()},
            "rmin": rmin, "traps": trap, "decision": len(decision), "solutions": sols, "shared": shared,
            "mech": sorted(mech), "drive": res["time"], "t_need": round(res["time"] + 2.0 * rmin, 1)}


TIER_V4 = {"N": (0, 48), "H": (48, 65), "VH": (65, 101)}


def floors_ok(tier, lv, s, relief_or_intro):
    if tier == "VH":
        return s["rmin"] >= 12 and s["traps"] >= 3
    if tier == "H":
        return s["rmin"] >= 8 and s["traps"] >= 2
    if relief_or_intro:
        return s["rmin"] >= 2
    return s["rmin"] >= (3 if lv <= 10 else 4)
