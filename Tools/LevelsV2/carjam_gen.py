"""Solution-first CarJam level generator. Builds a solved board from planned routes, fills decoys,
verifies with the runtime simulator, scrambles, then solves the scrambled puzzle to measure it."""
import json
import math
import random
from carjam_sim import simulate, is_open, opp, DR, Board
from carjam_solver import solve, rotatable

TYPE_FOR = {}


def nbr(n, i, d):
    r, c = divmod(i, n)
    r2, c2 = r + DR[d][0], c + DR[d][1]
    return r2 * n + c2 if 0 <= r2 < n and 0 <= c2 < n else None


def dir_between(n, a, b):
    for d in range(4):
        if nbr(n, a, d) == b:
            return d
    return None


def shape_for(dirs, rng, branch=0.0):
    """Pick (type, r) whose openings cover `dirs`; optionally add a branch."""
    dirs = set(dirs)
    if len(dirs) == 1:
        d = next(iter(dirs))
        return ("I", d % 2) if rng.random() < 0.7 else ("L", d)
    if len(dirs) == 2:
        a, b = sorted(dirs)
        if (a + 2) % 4 == b:
            if rng.random() < branch:
                extra = rng.choice([(a + 1) % 4, (a + 3) % 4])
                return shape_for(dirs | {extra}, rng)
            return ("I", a % 2)
        if rng.random() < branch:
            extra = rng.choice([d for d in range(4) if d not in dirs])
            return shape_for(dirs | {extra}, rng)
        for r in range(4):
            if is_open("L", r, a) and is_open("L", r, b):
                return ("L", r)
    if len(dirs) == 3:
        for r in range(4):
            if all(is_open("T", r, d) for d in dirs):
                return ("T", r)
    return ("+", 0)


def random_path(n, start, heading, goal, blocked, lo, hi, rng, tries=400):
    """Random simple path start -> goal whose first move is `heading`. Returns tile list."""
    best = None
    for _ in range(tries):
        first = nbr(n, start, heading)
        if first is None or first in blocked:
            return None
        path = [start, first]
        seen = set(path)
        cur = first
        ok = False
        while len(path) <= hi:
            if cur == goal:
                ok = True
                break
            opts = []
            for d in range(4):
                nb = nbr(n, cur, d)
                if nb is None or nb in seen or (nb in blocked and nb != goal):
                    continue
                gr, gc = divmod(goal, n)
                r, c = divmod(nb, n)
                dist = abs(gr - r) + abs(gc - c)
                remaining = hi - len(path)
                if dist > remaining:
                    continue
                w = 1.0
                need_long = len(path) < lo
                w *= (1.6 if not need_long else 0.8) ** (-dist)
                opts.append((nb, w))
            if not opts:
                break
            tot = sum(w for _, w in opts)
            x = rng.random() * tot
            for nb, w in opts:
                x -= w
                if x <= 0:
                    break
            path.append(nb)
            seen.add(nb)
            cur = nb
        if ok and lo <= len(path) - 1 <= hi:
            return path
    return best


def build(spec, rng):
    n = spec["n"]
    N = n * n
    cars = spec["cars"]  # list of dicts: color, home (index into homes), leak, bomb
    homes = spec["homes"]  # list of colors (-1 shared)
    cells = [None] * N
    taken = set()

    def free_tile(avoid_edge=False):
        for _ in range(200):
            i = rng.randrange(N)
            if i in taken:
                continue
            return i
        return None

    home_pos = []
    for h in homes:
        i = free_tile()
        taken.add(i)
        home_pos.append(i)
    car_pos = []
    for c in cars:
        i = free_tile()
        taken.add(i)
        car_pos.append(i)
    for k, c in enumerate(cars):
        for j, hc in enumerate(homes):
            if hc == -1 or hc == c["color"]:
                r1, c1 = divmod(car_pos[k], n); r2, c2 = divmod(home_pos[j], n)
                if abs(r1 - r2) + abs(c1 - c2) < 2:
                    return None
    # rocks reserved later; portals
    blocked_all = set(taken)
    need = {}
    paths = []
    portal = spec.get("portal")
    portal_tiles = {}
    for k, c in enumerate(cars):
        s = car_pos[k]
        g = home_pos[c["home"]]
        blocked = (blocked_all - {g}) | set(t for p in paths for t in p if spec.get("disjoint", True)) - {g}
        hs = [d for d in range(4) if nbr(n, s, d) is not None and nbr(n, s, d) not in blocked]
        if not hs:
            return None
        heading = rng.choice(hs)
        lo, hi = c.get("len", (3, n * 2))
        if portal and k == portal.get("car", 0) and not portal_tiles:
            # route: s -> pin, pout -> g
            pin = free_tile(); taken.add(pin)
            pout = free_tile(); taken.add(pout)
            p1 = random_path(n, s, heading, pin, blocked | {pout}, 2, hi, rng)
            if not p1:
                return None
            exitd = rng.randrange(4)
            enter_d = dir_between(n, p1[-2], p1[-1])
            # car keeps heading after warp; first move from pout chosen by BFS (no U-turn)
            if exitd == opp(enter_d):
                exitd = enter_d
            p2 = random_path(n, pout, exitd, g, blocked | set(p1), 2, hi, rng)
            if not p2:
                return None
            path = p1 + p2
            portal_tiles = {"in": pin, "out": pout}
            seg = [p1, p2]
        elif c.get("via") is not None and c["via"] < len(paths):
            other = paths[c["via"]]
            mids = [t for t in other[2:-1] if t not in taken]
            if not mids:
                return None
            w = rng.choice(mids)
            bl = (blocked_all - {g}) - {w}
            p1 = random_path(n, s, heading, w, bl | set(other) - {w}, 2, hi, rng)
            if not p1:
                return None
            ind = dir_between(n, p1[-2], p1[-1])
            outs = [d for d in range(4) if d != opp(ind)]
            rng.shuffle(outs)
            p2 = None
            for od in outs:
                p2 = random_path(n, w, od, g, bl | set(p1) | set(other) - {g}, 1, hi, rng, tries=60)
                if p2:
                    break
            if not p2:
                return None
            path = p1 + p2[1:]
            seg = [path]
        else:
            path = random_path(n, s, heading, g, blocked, lo, hi, rng)
            if not path:
                return None
            seg = [path]
        paths.append(path)
        for sp in seg:
            for a, b in zip(sp, sp[1:]):
                d = dir_between(n, a, b)
                need.setdefault(a, set()).add(d)
                need.setdefault(b, set()).add(opp(d))
        c["_heading"] = heading
    path_tiles = set(t for p in paths for t in p)
    # build cells
    for i in range(N):
        cells[i] = None
    for k, c in enumerate(cars):
        s = car_pos[k]
        h = c["_heading"]
        props = {"type": 0, "color": c["color"], "timer": None, "leak": bool(c.get("leak"))}
        if c.get("bomb") is not None:
            props["timer"] = len(paths[k]) - 1 - (1 if portal_tiles and portal_tiles.get("in") in paths[k] else 0) + c["bomb"]
        t, r = ("I", h % 2) if rng.random() < 0.75 else ("L", h)
        d = (h - r) % 4
        cells[s] = {"t": t, "r": r, "o": "vehicle", "d": d, "props": props}
    for j, hc in enumerate(homes):
        i = home_pos[j]
        ds = need.get(i)
        if not ds:
            return None  # unused home
        t, r = shape_for(ds, rng, 0.3)
        cells[i] = {"t": t, "r": r, "o": "home", "props": {"color": hc}}
    if portal_tiles:
        pid = 1
        for key, o in (("in", "portal-in"), ("out", "portal-out")):
            i = portal_tiles[key]
            t, r = shape_for(need[i], rng, 0.0)
            cells[i] = {"t": t, "r": r, "o": o, "props": {"id": pid}}
    branch = spec.get("branch", 0.25)
    for i in path_tiles:
        if cells[i] is None:
            t, r = shape_for(need[i], rng, branch)
            cells[i] = {"t": t, "r": r, "o": None, "props": {}}
    # mechanics on path
    order_tiles = [t for p in paths for t in p if cells[t]["o"] is None]
    if spec.get("lock"):
        cand = [t for t in order_tiles]
        rng.shuffle(cand)
        for t in cand[:spec["lock"]]:
            cells[t]["props"]["lock"] = True
    if spec.get("button"):
        # button on car A path, gate on car B path (later index)
        a, b = spec["button"]
        pa = [t for t in paths[a][1:-1] if cells[t]["o"] is None and not cells[t]["props"].get("lock")]
        pb = [t for t in paths[b][2:-1] if cells[t]["o"] is None and not cells[t]["props"].get("lock")]
        if not pa or not pb:
            return None
        bt = rng.choice(pa[: max(1, len(pa) // 2)])
        gt = rng.choice(pb[len(pb) // 2:])
        if bt == gt:
            return None
        cells[bt]["o"] = "button"; cells[bt]["props"] = {"id": 1}
        cells[gt]["o"] = "gate"; cells[gt]["props"] = {"id": 1}
    # fill the rest
    weights = spec.get("fill", {"I": 0.35, "L": 0.35, "T": 0.2, "+": 0.1})
    rocks = spec.get("rocks", 0)
    free = [i for i in range(N) if cells[i] is None]
    rng.shuffle(free)
    # rocks prefer tiles next to the path
    def adj_path(i):
        return any(nbr(n, i, d) in path_tiles for d in range(4))
    free.sort(key=lambda i: 0 if adj_path(i) else 1)
    for k, i in enumerate(free):
        t = rng.choices(list(weights), weights=list(weights.values()))[0]
        cells[i] = {"t": t, "r": rng.randrange(4), "o": None, "props": {}}
        if k < rocks:
            cells[i]["o"] = "rock"
    for i in range(N):
        if cells[i]["t"] == "+":
            cells[i]["r"] = 0
        if cells[i]["t"] == "I":
            cells[i]["r"] %= 2
    level = {"level": spec["level"], "diff": "normal", "time": 90, "map": cells}
    return level, paths, path_tiles


def fix_decoys(level, paths, path_tiles, rng, depth=12):
    """Run the solved board; if a car is pulled off its planned route onto a decoy tile, turn the
    decoy so it no longer connects. Returns the result of the final run."""
    m = level["map"]
    n = int(math.isqrt(len(m)))
    starts = [p[0] for p in paths]
    for _ in range(depth):
        res = simulate(level)
        if res["win"]:
            routes = res["routes"]
            if all(routes[p[0]] == p for p in paths):
                return res
        moved = False
        for p in paths:
            route = res["intent"][p[0]]
            for k in range(1, len(route)):
                if k < len(p) and route[k] == p[k]:
                    continue
                x, y = route[k - 1], route[k]
                d = dir_between(n, x, y)
                if d is None or y in path_tiles or not rotatable(m[y]) or m[y]["t"] == "+":
                    return None
                opts = [r for r in range(4) if not is_open(m[y]["t"], r, opp(d))]
                if not opts:
                    return None
                m[y]["r"] = rng.choice(opts)
                moved = True
                break
            if moved:
                break
        if not moved:
            return None
    return None


def scramble(level, path_tiles, k, rng, decoy_spin=True):
    m = level["map"]
    cand = [t for t in path_tiles if rotatable(m[t]) and m[t]["t"] != "+"]
    rng.shuffle(cand)
    for t in cand[:k]:
        c = m[t]
        steps = 1 if c["t"] == "I" else rng.choice([1, 2, 3])
        c["r"] = (c["r"] + steps) % 4
        if c["t"] == "I":
            c["r"] %= 2
    if decoy_spin:
        for i, c in enumerate(m):
            if i not in path_tiles and rotatable(c) and c["t"] != "+" and rng.random() < 0.6:
                c["r"] = rng.randrange(2 if c["t"] == "I" else 4)
    return min(k, len(cand))
