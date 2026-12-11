"""Independent check of a level folder: schema (as LevelLoader validates it), solution wins in the
runtime simulator, the starting board does not win by itself. Usage: verify.py LEVEL_DIR"""
import glob
import json
import math
import sys
from carjam_sim import simulate

PALETTE = 6


def schema(L):
    errs = []
    for k in ("level", "diff", "time", "map"):
        if k not in L:
            errs.append("missing " + k)
    if L.get("diff") not in ("normal", "hard", "very hard"):
        errs.append("diff")
    m = L["map"]
    n = int(math.isqrt(len(m)))
    if n * n != len(m):
        errs.append("not square")
    ids = {"portal-in": [], "portal-out": [], "button": [], "gate": []}
    for i, c in enumerate(m):
        if c.get("t") not in ("I", "L", "T", "+"):
            errs.append("t@%d" % i)
        if not (0 <= c.get("r", -1) <= 3):
            errs.append("r@%d" % i)
        if not isinstance(c.get("props"), dict):
            errs.append("props@%d" % i)
            continue
        o = c.get("o")
        if "d" in c and o != "vehicle":
            errs.append("d on non-vehicle @%d" % i)
        p = c["props"]
        if "color" in p:
            lo = -1 if o == "home" else 0
            if not (lo <= p["color"] < PALETTE):
                errs.append("color@%d" % i)
        if "lock" in p and not isinstance(p["lock"], bool):
            errs.append("lock@%d" % i)
        if o == "vehicle":
            if p.get("timer") is not None and (not isinstance(p["timer"], int) or p["timer"] < 0):
                errs.append("timer@%d" % i)
        if o in ids:
            ids[o].append(p.get("id"))
    if sorted(ids["portal-in"]) != sorted(ids["portal-out"]) or len(set(ids["portal-in"])) != len(ids["portal-in"]):
        errs.append("portal pairs")
    if set(ids["button"]) != set(ids["gate"]):
        errs.append("button/gate ids")
    if not any(c.get("o") == "vehicle" for c in m) or not any(c.get("o") == "home" for c in m):
        errs.append("needs vehicle and home")
    return errs


def main():
    d = sys.argv[1]
    bad = 0
    for f in sorted(glob.glob(d + "/Level_[0-9][0-9][0-9].json")):
        L = json.load(open(f))
        M = json.load(open(f.replace(".json", ".meta.json")))
        e = schema(L)
        start = simulate(L)
        sol = simulate(L, M["solution_rot"])
        ok = not e and not start["win"] and sol["win"]
        bad += not ok
        print(f[-8:-5], "OK" if ok else "FAIL", e, "start_win" if start["win"] else "", "" if sol["win"] else "sol_fail %s" % (sol["crash"],))
    print("failures:", bad)


if __name__ == "__main__":
    main()
