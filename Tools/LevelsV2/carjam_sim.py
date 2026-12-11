"""CarJam runtime simulator, a Python port of the Unity rules (CarController, GridManager,
OilLeakSystem, DoorButtonTile, PortalTile, GameManager car collisions).

Coordinates: map index i -> (row, col) = divmod(i, n); row 0 is the TOP row of the JSON.
Directions: 0 N (row-1), 1 E (col+1), 2 S (row+1), 3 W (col-1). r rotates clockwise.
"""
import math

BASE = {"I": 0b0101, "L": 0b0011, "T": 0b0111, "+": 0b1111}  # bit d = open toward d at r=0
DR = [(-1, 0), (0, 1), (1, 0), (0, -1)]
SPEED = 2.0          # tiles per second
TURN = 0.1           # seconds per heading change
PORTAL_HALF = 0.13   # seconds shrink + grow
OIL_LIFE = 1.0
CAR_HALF_LEN = 0.25 + 0.06   # Car.prefab BoxCollider 0.3 x 0.5 (tile = 1), plus a safety margin
CAR_HALF_WID = 0.15 + 0.06
DT = 0.01


def is_open(t, r, d):
    return (BASE[t] >> ((d - r) % 4)) & 1 == 1


def opp(d):
    return (d + 2) % 4


def rel_priority(heading, d):
    if d == heading:
        return 0
    if d == (heading + 1) % 4:
        return 1
    if d == (heading + 3) % 4:
        return 2
    return 3


def _axes(h):
    v = DR[h]
    return (float(v[0]), float(v[1])), (float(-v[1]), float(v[0]))


def obb_overlap(a, c):
    """2D separating-axis test between two car boxes (heading-aligned)."""
    boxes = []
    for car in (a, c):
        f, s = _axes(car.heading)
        boxes.append((car.pos, f, s))
    d = (c.pos[0] - a.pos[0], c.pos[1] - a.pos[1])
    for _, f, s in boxes:
        for ax in (f, s):
            dist = abs(d[0] * ax[0] + d[1] * ax[1])
            ra = 0.0
            for _, f2, s2 in boxes:
                ra += CAR_HALF_LEN * abs(f2[0] * ax[0] + f2[1] * ax[1]) + CAR_HALF_WID * abs(s2[0] * ax[0] + s2[1] * ax[1])
            if dist > ra:
                return False
    return True


class Board:
    def __init__(self, level, rot=None):
        self.level = level
        self.map = level["map"]
        self.n = int(math.isqrt(len(self.map)))
        self.rot = list(rot) if rot is not None else [c["r"] for c in self.map]
        self.portal_dest = {}
        ins, outs = {}, {}
        for i, c in enumerate(self.map):
            if c.get("o") == "portal-in":
                ins[c["props"]["id"]] = i
            if c.get("o") == "portal-out":
                outs[c["props"]["id"]] = i
        for pid, i in ins.items():
            self.portal_dest[i] = outs.get(pid)
        self.open_doors = set()

    def obj(self, i):
        return self.map[i].get("o")

    def nb(self, i, d):
        r, c = divmod(i, self.n)
        r2, c2 = r + DR[d][0], c + DR[d][1]
        if 0 <= r2 < self.n and 0 <= c2 < self.n:
            return r2 * self.n + c2
        return None

    def open(self, i, d):
        return is_open(self.map[i]["t"], self.rot[i], d)

    def is_rock(self, i):
        return self.obj(i) == "rock"

    def can_enter_by_road(self, i):
        if i is None:
            return False
        o = self.obj(i)
        if o == "portal-out":
            return False
        if o == "gate" and self.map[i]["props"]["id"] not in self.open_doors:
            return False
        return True

    def arrival(self, i):
        return self.portal_dest.get(i) if self.obj(i) == "portal-in" else i

    def accepts(self, i, color):
        c = self.map[i]
        if c.get("o") != "home":
            return False
        hc = c.get("props", {}).get("color", -1)
        if hc is None:
            hc = -1
        return hc == -1 or hc == color

    def connected(self, a, d, b):
        return b is not None and self.open(a, d) and self.open(b, opp(d)) and self.can_enter_by_road(b)

    def bfs_home(self, start, blocked, color):
        """GridManager.TryGetShortestDistanceToHome."""
        if start is None or start == blocked or self.is_rock(start) or not self.can_enter_by_road(start):
            return None
        start = self.arrival(start)
        if start is None or start == blocked or self.is_rock(start):
            return None
        if self.accepts(start, color):
            return 0
        dist = {start: 0}
        q = [start]
        k = 0
        while k < len(q):
            cur = q[k]; k += 1
            if self.accepts(cur, color):
                return dist[cur]
            for d in range(4):
                nb = self.nb(cur, d)
                if nb is None or not self.can_enter_by_road(nb) or nb == blocked or self.is_rock(nb):
                    continue
                if not self.open(cur, d) or not self.open(nb, opp(d)):
                    continue
                nd = dist[cur] + 1
                nb = self.arrival(nb)
                if nb is None or nb == blocked or self.is_rock(nb) or nb in dist:
                    continue
                dist[nb] = nd
                q.append(nb)
        return None


class Car:
    def __init__(self, idx, board, cell):
        self.idx = idx
        self.start = idx
        p = cell.get("props") or {}
        self.color = p.get("color")
        if self.color is None:
            self.color = 0
        self.leak = bool(p.get("leak"))
        self.bomb = p.get("timer") or 0
        self.heading = (board.rot[idx] + (cell.get("d") or 0)) % 4
        self.tile = idx
        self.visits = {idx: 1}
        self.used = {}
        self.left_start = False
        self.done = False
        self.crashed = None
        self.pos = divmod(idx, board.n)
        self.pos = (float(self.pos[0]), float(self.pos[1]))
        self.target_home = None
        self.route = [idx]
        self.teleporting = False


class Sim:
    def __init__(self, level, rot=None, collide=True, trace=False):
        self.b = Board(level, rot)
        self.collide = collide
        self.t = 0.0
        self.oil = {}  # tile -> expiry
        self.cars = []
        colors = 0
        for i, c in enumerate(self.b.map):
            if c.get("o") == "vehicle":
                car = Car(i, self.b, c)
                if (c.get("props") or {}).get("color") is None:
                    car.color = colors % 6
                colors += 1
                self.cars.append(car)
        self.events = []
        self.result = None
        self.crash = None

    # ---- per-car coroutine, mirrors CarController.MovementLoop ----
    def hazardous(self, car, tile):
        return (not car.leak) and self.oil.get(tile, -1) > self.t

    def choose_exit(self, car):
        b = self.b
        if not car.left_start and car.tile == car.start:
            return car.heading
        tile = car.tile
        if car.visits.get(tile, 0) >= 2:
            used = car.used.setdefault(tile, set())
            fallback, unused_open, connected = [], [], []
            for d in range(4):
                if d == opp(car.heading) or d in used:
                    continue
                fallback.append(d)
                if not b.open(tile, d):
                    continue
                unused_open.append(d)
                if b.connected(tile, d, b.nb(tile, d)):
                    connected.append(d)
            for lst in (connected,):
                best = self.shortest(car, lst)
                if best is not None:
                    return best
            for lst in (connected, unused_open, fallback):
                if lst:
                    return min(lst, key=lambda d: rel_priority(car.heading, d))
            return None
        opn, con = [], []
        for d in range(4):
            if d == opp(car.heading) or not b.open(tile, d):
                continue
            opn.append(d)
            if b.connected(tile, d, b.nb(tile, d)):
                con.append(d)
        best = self.shortest(car, con)
        if best is not None:
            return best
        for lst in (con, opn):
            if lst:
                return min(lst, key=lambda d: rel_priority(car.heading, d))
        return car.heading

    def shortest(self, car, cands):
        best, bd, bp = None, None, None
        for d in cands:
            nb = self.b.nb(car.tile, d)
            if nb is None:
                continue
            dist = self.b.bfs_home(nb, car.tile, car.color)
            if dist is None:
                continue
            p = rel_priority(car.heading, d)
            if best is None or dist < bd or (dist == bd and p < bp):
                best, bd, bp = d, dist, p
        return best

    def wait(self, secs):
        end = self.t + secs - 1e-9
        while self.t < end:
            yield

    def report(self, car, reason):
        if self.crash is None:
            self.crash = (car.start, reason, round(self.t, 2))
            car.crashed = reason

    def car_loop(self, car):
        b = self.b
        while True:
            if self.hazardous(car, car.tile):
                self.report(car, "oil@%d" % car.tile); return
            d = self.choose_exit(car)
            if d is None:
                self.report(car, "no-exit@%d" % car.tile); return
            car.used.setdefault(car.tile, set()).add(d)
            if d != car.heading:
                yield from self.wait(TURN)
                if self.crash: return
            car.heading = d
            nxt = b.nb(car.tile, d)
            if car.leak:
                self.oil[car.tile] = self.t + OIL_LIFE
            if not (nxt is not None and b.connected(car.tile, d, nxt)):
                self.report(car, "edge@%d->%s" % (car.tile, nxt)); return
            if car.visits.get(nxt, 0) >= 2:
                self.report(car, "loop@%d" % nxt); return
            if b.is_rock(nxt):
                self.report(car, "rock@%d" % nxt); return
            car.target_home = nxt if b.accepts(nxt, car.color) else None
            car.moving_to = nxt
            # move center -> center
            r0, c0 = car.pos
            r1, c1 = divmod(nxt, b.n)
            dur = 1.0 / SPEED
            t0 = self.t
            charged = False
            while self.t < t0 + dur - 1e-9:
                f = min(1.0, (self.t - t0) / dur)
                car.pos = (r0 + (r1 - r0) * f, c0 + (c1 - c0) * f)
                if car.bomb and not charged and f >= 0.3:  # front of the car reaches the boundary
                    charged = True
                    car.bomb_left = getattr(car, "bomb_left", car.bomb) - 1
                    if car.bomb_left <= 0 and not b.accepts(nxt, car.color):
                        self.report(car, "bomb@%d" % nxt); return
                yield
                if self.crash: return
            if car.bomb and not charged:
                car.bomb_left = getattr(car, "bomb_left", car.bomb) - 1
                if car.bomb_left <= 0 and not b.accepts(nxt, car.color):
                    self.report(car, "bomb@%d" % nxt); return
            car.pos = (float(r1), float(c1))
            car.moving_to = None
            car.tile = nxt
            car.route.append(nxt)
            car.left_start = True
            car.visits[nxt] = car.visits.get(nxt, 0) + 1
            if self.hazardous(car, nxt):
                self.report(car, "oil@%d" % nxt); return
            if b.obj(nxt) == "button":
                b.open_doors.add(b.map[nxt]["props"]["id"])
            if b.obj(nxt) == "portal-in":
                dest = b.portal_dest.get(nxt)
                if dest is None or car.visits.get(dest, 0) >= 2:
                    self.report(car, "portal@%d" % nxt); return
                if car.leak:
                    self.oil[nxt] = self.t + OIL_LIFE
                car.teleporting = True
                yield from self.wait(PORTAL_HALF)
                if self.crash: return
                car.tile = dest
                car.route.append(dest)
                car.pos = tuple(float(x) for x in divmod(dest, b.n))
                car.visits[dest] = car.visits.get(dest, 0) + 1
                yield from self.wait(PORTAL_HALF)
                if self.crash: return
                car.teleporting = False
                if self.hazardous(car, car.tile):
                    self.report(car, "oil@%d" % car.tile); return
            if b.accepts(car.tile, car.color):
                car.done = True
                car.done_t = self.t
                return
            car.target_home = None

    def collisions(self):
        act = [c for c in self.cars if not c.done and not c.crashed and not c.teleporting]
        for i in range(len(act)):
            for j in range(i + 1, len(act)):
                a, c = act[i], act[j]
                if obb_overlap(a, c):
                    if a.target_home is not None and a.target_home == c.target_home:
                        continue
                    self.report(a, "collide %d/%d" % (a.start, c.start))
                    return

    def run(self, tmax=60.0):
        loops = [(c, self.car_loop(c)) for c in self.cars]
        alive = list(loops)
        while self.t < tmax:
            nxt = []
            for c, g in alive:
                try:
                    next(g)
                    nxt.append((c, g))
                except StopIteration:
                    pass
            alive = nxt
            if self.crash:
                break
            if self.collide:
                self.collisions()
                if self.crash:
                    break
            if all(c.done for c in self.cars):
                break
            if not alive:
                break
            self.t += DT
        win = self.crash is None and all(c.done for c in self.cars)
        return {
            "win": win,
            "crash": self.crash,
            "time": round(self.t, 2),
            "routes": {c.start: c.route for c in self.cars},
            "intent": {c.start: c.route + ([c.moving_to] if getattr(c, "moving_to", None) is not None else []) for c in self.cars},
        }


def simulate(level, rot=None, collide=True):
    return Sim(level, rot, collide).run()
