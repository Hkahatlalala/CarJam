"""Route-combination solver on top of carjam_sim. Finds the cheapest (fewest clockwise clicks)
rotation assignment it can verify with the full runtime simulation."""
import itertools
from carjam_sim import Board, simulate, is_open, opp, BASE

FIXED_OBJ = {"home", "rock"}


def rotatable(cell):
    return cell.get("o") not in FIXED_OBJ and not (cell.get("props") or {}).get("lock")


def click_cost(cell, r0, r):
    return (r - r0) % 4


def rot_options(cell, need, r0):
    """rotations that open every direction in `need`; for fixed tiles only r0."""
    rs = range(4) if rotatable(cell) else [r0]
    return [r for r in rs if all(is_open(cell["t"], r, d) for d in need)]


def car_paths(level, start, max_paths=400, max_len=None):
    b = Board(level)
    n = b.n
    m = b.map
    cell = m[start]
    color = (cell.get("props") or {}).get("color") or 0
    dd = cell.get("d") or 0
    max_len = max_len or n * n
    out = []
    starts = range(4) if rotatable(cell) else [cell["r"]]
    for rs in starts:
        heading = (rs + dd) % 4
        if not is_open(cell["t"], rs, heading):
            continue
        req0 = {start: {heading}}
        # DFS
        stack = [(start, heading, [start], {start: rs}, {start: {heading}})]
        while stack and len(out) < max_paths:
            tile, d, path, fixed, need = stack.pop(0)
            nxt = b.nb(tile, d)
            if nxt is None or nxt in path or b.is_rock(nxt) or m[nxt].get("o") == "portal-out":
                continue
            ent = opp(d)
            ncell = m[nxt]
            if b.accepts(nxt, color):
                opts = rot_options(ncell, {ent}, ncell["r"])
                if opts:
                    nd = dict(need); nd[nxt] = {ent}
                    out.append((path + [nxt], nd, rs))
                continue
            if len(path) >= max_len:
                continue
            if ncell.get("o") == "portal-in":
                if not rot_options(ncell, {ent}, ncell["r"]):
                    continue
                dest = b.portal_dest.get(nxt)
                if dest is None or dest in path:
                    continue
                dcell = m[dest]
                for ex in range(4):
                    if ex == opp(d):
                        continue
                    if not rot_options(dcell, {ex}, dcell["r"]):
                        continue
                    nd = dict(need); nd[nxt] = {ent}; nd[dest] = {ex}
                    stack.append((dest, ex, path + [nxt, dest], fixed, nd))
                continue
            for ex in range(4):
                if ex == ent:
                    continue
                if not rot_options(ncell, {ent, ex}, ncell["r"]):
                    continue
                nd = dict(need); nd[nxt] = {ent, ex}
                stack.append((nxt, ex, path + [nxt], fixed, nd))
    return out


def solve(level, max_paths=300, max_combos=6000, max_sims=600):
    m = level["map"]
    cars = [i for i, c in enumerate(m) if c.get("o") == "vehicle"]
    per = []
    for s in cars:
        ps = car_paths(level, s, max_paths)
        if not ps:
            return None
        per.append(ps)
    combos = []
    for combo in itertools.islice(itertools.product(*per), max_combos * 4):
        need, startrot, ok = {}, {}, True
        for (path, nd, rs), s in zip(combo, cars):
            if s in startrot and startrot[s] != rs:
                ok = False
            startrot[s] = rs
            for t, ds in nd.items():
                need.setdefault(t, set()).update(ds)
        if not ok:
            continue
        rot = assign(m, need, startrot, {})
        if rot is None:
            continue
        cost = sum(click_cost(m[i], m[i]["r"], rot[i]) for i in range(len(m)))
        combos.append((cost, combo, need, startrot))
        if len(combos) >= max_combos:
            break
    combos.sort(key=lambda x: x[0])
    sims = 0
    best = None
    for cost, combo, need, startrot in combos:
        if best is not None and cost >= best["cost"]:
            break
        rot, res, used = repair(level, combo, cars, need, startrot)
        sims += used
        if rot is not None:
            c2 = sum(click_cost(m[i], m[i]["r"], rot[i]) for i in range(len(m)))
            if best is None or c2 < best["cost"]:
                best = {"cost": c2, "rot": rot, "result": res, "combos": len(combos),
                        "paths": {s: p for (p, _, _), s in zip(combo, cars)}}
        if sims > max_sims:
            break
    if best is None:
        return {"cost": None, "combos": len(combos), "sims": sims}
    best["sims"] = sims
    return best


def assign(m, need, startrot, forbid):
    rot = [c["r"] for c in m]
    tiles = set(need) | set(forbid)
    for t in tiles:
        c = m[t]
        ds = need.get(t, set())
        fb = forbid.get(t, set())
        if t in startrot:
            cand = [startrot[t]]
        else:
            cand = range(4) if rotatable(c) else [c["r"]]
        opts = [r for r in cand if all(is_open(c["t"], r, d) for d in ds) and not any(is_open(c["t"], r, d) for d in fb)]
        if not opts:
            return None
        rot[t] = min(opts, key=lambda r: click_cost(c, c["r"], r))
    return rot


def repair(level, combo, cars, need, startrot, depth=10):
    """Simulate; when a car leaves its intended path from x toward y, forbid that connection
    (close x's side if x does not need it, else close y's side) and retry."""
    m = level["map"]
    b = Board(level)
    forbid = {}
    sims = 0
    for _ in range(depth):
        rot = assign(m, need, startrot, forbid)
        if rot is None:
            return None, None, sims
        res = simulate(level, rot)
        sims += 1
        if res["win"]:
            return rot, res, sims
        fixed = False
        for (path, nd, rs), s in zip(combo, cars):
            route = res["intent"][s]
            for k in range(1, len(route)):
                if k < len(path) and route[k] == path[k]:
                    continue
                x, y = route[k - 1], route[k]
                ds = [dd for dd in range(4) if b.nb(x, dd) == y]
                if not ds:
                    break  # portal jump mismatch
                d = ds[0]
                for t, dd in ((x, d), (y, opp(d))):
                    if dd in need.get(t, set()) or dd in forbid.get(t, set()):
                        continue
                    trial = dict(forbid); trial[t] = forbid.get(t, set()) | {dd}
                    if assign(m, need, startrot, trial) is not None:
                        forbid = trial; fixed = True
                        break
                break
            if fixed:
                break
        if not fixed:
            return None, res, sims
    return None, None, sims
