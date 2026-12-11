"""Level plan 2-50 (mirrors the plan doc). Each entry: grid n, cars, homes, mechanics, target score."""


def car(color, home, **kw):
    d = {"color": color, "home": home}
    d.update(kw)
    return d


TIER = {"N": (0, 50), "H": (50, 70), "VH": (70, 101)}

PLAN = {
    2: dict(tier="N", D=20, n=4, cars=[car(0, 0), car(1, 0)], homes=[-1], scr=(2, 3), branch=0.1, note="Hai xe cung ve mot nha chung, tranh dam nhau"),
    3: dict(tier="N", D=24, n=4, cars=[car(0, 0), car(1, 1)], homes=[0, 1], scr=(2, 4), branch=0.15, note="Hai xe hai mau, moi xe ve nha rieng"),
    4: dict(tier="N", D=28, n=5, cars=[car(0, 0, len=(5, 9))], homes=[0], scr=(3, 5), branch=0.4, booster="bigRoad", note="Nga re canh tranh; mo Big Road"),
    5: dict(tier="N", D=24, n=4, cars=[car(0, 0, len=(4, 7))], homes=[0], rocks=2, scr=(2, 4), branch=0.2, note="Mo da: da chan duong thang, di vong"),
    6: dict(tier="N", D=32, n=5, cars=[car(0, 0), car(1, 1)], homes=[0, 1], scr=(4, 7), branch=0.3, note="Nha gan sai mau, xe phai di xa hon"),
    7: dict(tier="N", D=33, n=5, cars=[car(0, 0, len=(5, 9))], homes=[0], rocks=3, scr=(4, 7), branch=0.3, spawn=True, booster="freeze", note="Dinh huong spawn; mo Booster 2"),
    8: dict(tier="N", D=37, n=5, cars=[car(0, 0), car(1, 1, via=0)], homes=[0, 1], scr=(5, 7), branch=0.3, disjoint=False, note="O dung chung phuc vu 2 tuyen"),
    9: dict(tier="N", D=40, n=5, cars=[car(0, 0, len=(8, 12))], homes=[0], rocks=3, scr=(6, 9), branch=0.3, booster="showLine", note="Tuyen dai nhieu o xoay; mo Show Line"),
    10: dict(tier="H", D=58, n=6, cars=[car(0, 0), car(1, 1, via=0), car(0, 0)], homes=[0, 1], rocks=3, scr=(10, 14), branch=0.55, disjoint=False, note="3 xe 2 mau, giao tuyen lech thoi gian"),
    11: dict(tier="N", D=24, n=4, cars=[car(0, 0), car(1, 1)], homes=[0, 1], scr=(2, 3), branch=0.1, note="Relief: hai tuyen ngan"),
    12: dict(tier="N", D=28, n=5, cars=[car(0, 0, leak=True), car(1, 1, via=0)], homes=[0, 1], scr=(2, 4), branch=0.2, disjoint=False, need="oil", note="Mo dau: xe sau chay vao vet dau"),
    13: dict(tier="N", D=38, n=5, cars=[car(2, 0, leak=True), car(1, 1, via=0)], homes=[0, 1], scr=(4, 7), branch=0.3, disjoint=False, need="oil", note="Dau + mau, tuyen cat nhau"),
    14: dict(tier="N", D=43, n=6, cars=[car(0, 0), car(3, 1)], homes=[0, 1], rocks=4, scr=(6, 9), branch=0.45, note="Da + nga re canh tranh"),
    15: dict(tier="H", D=60, n=6, cars=[car(0, 0, leak=True), car(1, 1, via=0), car(2, 2)], homes=[0, 1, 2], rocks=3, scr=(9, 13), branch=0.55, disjoint=False, need="oil", note="3 xe, vet dau ep thu tu"),
    16: dict(tier="N", D=28, n=5, cars=[car(0, 0, len=(7, 11))], homes=[0], scr=(4, 6), branch=0.15, note="Relief: mot xe duong dai it nhanh"),
    17: dict(tier="N", D=42, n=6, cars=[car(0, 0), car(1, 1), car(4, 2)], homes=[0, 1, 4], scr=(6, 9), branch=0.3, note="3 mau, nha sai mau tren duong"),
    18: dict(tier="N", D=44, n=6, cars=[car(5, 0, leak=True), car(1, 1, via=0)], homes=[5, 1], scr=(6, 9), branch=0.35, disjoint=False, need="oil", note="Xe ro dau cat ngang tuyen xe kia"),
    19: dict(tier="N", D=47, n=6, cars=[car(0, 0), car(1, 1, via=0)], homes=[0, 1], rocks=4, scr=(7, 10), branch=0.35, disjoint=False, note="O dung chung bi da ep"),
    20: dict(tier="VH", D=74, n=7, cars=[car(0, 0, leak=True), car(1, 1, via=0), car(2, 2), car(3, 3)], homes=[0, 1, 2, 3], rocks=4, scr=(14, 18), branch=0.55, disjoint=False, need="oil", note="Tong hop chang 2"),
    21: dict(tier="N", D=26, n=4, cars=[car(0, 0, bomb=0, len=(4, 7))], homes=[0], scr=(2, 4), branch=0.3, need="bomb", note="Mo bom: so buoc vua du"),
    22: dict(tier="N", D=36, n=5, cars=[car(0, 0, bomb=0, len=(6, 9))], homes=[0], rocks=3, scr=(4, 7), branch=0.4, need="bomb", note="Bom + da: duong vong vua so buoc"),
    23: dict(tier="N", D=42, n=6, cars=[car(0, 0), car(1, 1, via=0), car(2, 2)], homes=[0, 1, 2], scr=(6, 9), branch=0.35, disjoint=False, note="3 xe giao tuyen"),
    24: dict(tier="N", D=45, n=6, cars=[car(0, 0, bomb=0), car(1, 1)], homes=[0, 1], scr=(6, 9), branch=0.4, need="bomb", note="Bom + mau"),
    25: dict(tier="H", D=60, n=6, cars=[car(0, 0, bomb=0), car(1, 1, leak=True), car(2, 2, via=1)], homes=[0, 1, 2], scr=(10, 14), branch=0.55, disjoint=False, need="bomb", note="Bom + dau"),
    26: dict(tier="N", D=26, n=4, cars=[car(0, 0)], homes=[0], portal={"car": 0}, scr=(2, 4), branch=0.2, note="Mo portal"),
    27: dict(tier="N", D=38, n=5, cars=[car(0, 0), car(1, 1)], homes=[0, 1], portal={"car": 0}, scr=(4, 7), branch=0.3, note="Portal + mau"),
    28: dict(tier="N", D=43, n=6, cars=[car(0, 0), car(1, 1), car(2, 2)], homes=[0, 1, 2], scr=(6, 9), branch=0.5, note="Nga re canh tranh nhieu xe"),
    29: dict(tier="N", D=46, n=6, cars=[car(0, 0, bomb=0), car(1, 1)], homes=[0, 1], portal={"car": 0}, scr=(6, 9), branch=0.35, need="bomb", note="Portal + bom"),
    30: dict(tier="VH", D=74, n=7, cars=[car(0, 0), car(1, 1), car(2, 2)], homes=[0, 1, 2], portal={"car": 1}, rocks=4, scr=(13, 18), branch=0.45, disjoint=False, note="Tong hop chang 3"),
    31: dict(tier="N", D=30, n=5, cars=[car(0, 0), car(1, 0)], homes=[-1], scr=(3, 5), branch=0.2, note="Relief: hai xe nha chung"),
    32: dict(tier="N", D=40, n=6, cars=[car(0, 0), car(1, 1)], homes=[0, 1], rocks=5, scr=(6, 8), branch=0.35, note="Da chia ban 2 vung mau"),
    33: dict(tier="N", D=44, n=6, cars=[car(0, 0), car(1, 1)], homes=[0, 1], portal={"car": 1}, scr=(6, 9), branch=0.35, note="Portal doi topology"),
    34: dict(tier="N", D=47, n=6, cars=[car(0, 0), car(1, 1), car(0, 0), car(1, 1, via=0)], homes=[0, 1], scr=(2, 4), branch=0.15, disjoint=False, note="4 xe dung chung truc"),
    35: dict(tier="H", D=62, n=7, cars=[car(0, 0, bomb=0), car(1, 1), car(2, 2)], homes=[0, 1, 2], portal={"car": 1}, scr=(10, 14), branch=0.55, disjoint=False, note="Bom + portal + mau"),
    36: dict(tier="N", D=30, n=5, cars=[car(0, 0, len=(5, 9))], homes=[0], lock=3, scr=(3, 5), branch=0.35, note="Mo duong khoa"),
    37: dict(tier="N", D=41, n=6, cars=[car(0, 0), car(1, 1)], homes=[0, 1], lock=3, rocks=3, scr=(6, 8), branch=0.35, note="Khoa + da"),
    38: dict(tier="N", D=44, n=6, cars=[car(0, 0), car(1, 1), car(2, 2)], homes=[0, 1, 2], scr=(7, 9), branch=0.35, spawn=True, note="Dinh huong spawn + nha mau"),
    39: dict(tier="N", D=45, n=6, cars=[car(0, 0, leak=True), car(1, 1, via=0)], homes=[0, 1], lock=3, scr=(4, 7), branch=0.35, disjoint=False, need="oil", note="Khoa + dau"),
    40: dict(tier="VH", D=75, n=7, cars=[car(0, 0, bomb=1), car(1, 1), car(2, 2)], homes=[0, 1, 2], portal={"car": 1}, lock=4, scr=(14, 18), branch=0.55, disjoint=False, note="Tong hop chang 4"),
    41: dict(tier="N", D=30, n=5, cars=[car(0, 0), car(1, 1)], homes=[0, 1], scr=(3, 5), branch=0.2, note="Relief: hai xe ngan"),
    42: dict(tier="N", D=33, n=5, cars=[car(0, 0), car(1, 1)], homes=[0, 1], button=(0, 1), scr=(3, 5), branch=0.2, need="button", note="Mo nut/cua"),
    43: dict(tier="N", D=42, n=6, cars=[car(0, 0), car(4, 1)], homes=[0, 4], button=(0, 1), scr=(6, 8), branch=0.35, need="button", note="Nut/cua + mau"),
    44: dict(tier="N", D=45, n=6, cars=[car(0, 0), car(1, 1, via=0), car(2, 2, via=0)], homes=[0, 1, 2], scr=(4, 7), branch=0.15, disjoint=False, note="3 xe giao tuyen theo thoi gian"),
    45: dict(tier="H", D=64, n=7, cars=[car(0, 0), car(1, 1), car(2, 2)], homes=[0, 1, 2], button=(0, 1), lock=3, rocks=3, scr=(10, 14), branch=0.55, disjoint=False, need="button", note="Chuoi nut cua qua doan khoa"),
    46: dict(tier="N", D=32, n=5, cars=[car(0, 0), car(1, 0)], homes=[-1], scr=(3, 5), branch=0.25, note="Relief: hai xe nha chung"),
    47: dict(tier="N", D=45, n=6, cars=[car(0, 0, leak=True), car(1, 1, via=0)], homes=[0, 1], button=(0, 1), scr=(6, 9), branch=0.35, need="button", note="Xe mo cua la xe ro dau"),
    48: dict(tier="N", D=45, n=7, cars=[car(0, 0), car(1, 1), car(2, 2)], homes=[0, 1, 2], scr=(4, 7), branch=0.35, note="Ban lon khong co che, 3 mau"),
    49: dict(tier="N", D=46, n=6, cars=[car(0, 0), car(1, 1, bomb=1)], homes=[0, 1], button=(0, 1), scr=(4, 7), branch=0.2, need="button", note="Xe bom cho cua mo"),
    50: dict(tier="VH", D=78, n=7, cars=[car(0, 0, leak=True), car(1, 1, via=0), car(2, 2, bomb=1), car(3, 3)], homes=[0, 1, 2, 3], button=(0, 1), portal={"car": 3}, scr=(14, 18), branch=0.55, disjoint=False, need="button", note="Tong hop cuoi"),
}

INTRO_RELIEF = {2, 3, 4, 5, 11, 12, 16, 21, 26, 31, 36, 41, 42, 46}
