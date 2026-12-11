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
