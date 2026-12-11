"""Hand-off table (Markdown, Vietnamese) from LEVEL_DIR/*.meta.json. Usage: report.py LEVEL_DIR OUT.md"""
import json
import math
import sys

MECH_VI = {"rock": "đá", "lock": "khóa", "color": "màu", "portal": "portal", "oil": "dầu", "bomb": "bom", "button": "nút/cửa"}
DIFF_VI = {"normal": "N", "hard": "H", "very hard": "VH"}


def rc(i, n):
    r, c = divmod(i, n)
    return "(%d,%d)" % (r + 1, c + 1)


def main():
    d, out = sys.argv[1], sys.argv[2]
    rows = []
    detail = []
    for lv in range(2, 51):
        L = json.load(open("%s/Level_%03d.json" % (d, lv)))
        M = json.load(open("%s/Level_%03d.meta.json" % (d, lv)))
        m = L["map"]; n = int(math.isqrt(len(m)))
        s = M["score"]
        cars = sum(1 for c in m if c.get("o") == "vehicle")
        mech = ", ".join(MECH_VI[x] for x in s["mech"]) or "—"
        v2 = M.get("v2") or {}
        rows.append("| %d | %s | %d×%d | %d | %s | %ds | %s | %d | %d | %s |" % (
            lv, DIFF_VI[L["diff"]], n, n, cars, mech, L["time"], s["D"], s["rmin"], s["traps"],
            ("%.0f" % v2["e"]) if v2.get("valid") else "—"))
        clicks = []
        for i, c in enumerate(m):
            k = (M["solution_rot"][i] - c["r"]) % 4
            if k:
                clicks.append("%s×%d" % (rc(i, n), k))
        routes = []
        for start, route in M["routes"].items():
            routes.append("xe %s: %s" % (rc(int(start), n), " → ".join(rc(t, n) for t in route)))
        extra = ""
        if M.get("extra", {}).get("bigRoadTile") is not None:
            extra = " Ô gợi ý Big Road: %s." % rc(M["extra"]["bigRoadTile"], n)
        detail.append("**Level %d** (%s). Xoay theo chiều kim đồng hồ: %s. Tuyến: %s.%s" % (
            lv, VI.get(lv, M["note"]), ", ".join(clicks) or "không", "; ".join(routes), extra))
    with open(out, "w") as f:
        f.write("# CarJam LevelsV2 – bảng bàn giao\n\nTọa độ (hàng, cột) đếm từ 1, hàng 1 ở trên cùng. D = điểm v4, Bẫy = số bẫy nhánh, v2 = điểm tool HTML. Trạng thái: đã mô phỏng theo luật Unity, chưa chơi thử trên engine.\n\n")
        f.write("| Lv | Độ khó | Lưới | Xe | Cơ chế | Timer | D v4 | Rmin | Bẫy | v2 |\n| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |\n")
        f.write("\n".join(rows) + "\n\n## Lời giải\n\n" + "\n\n".join(detail) + "\n")


VI = {
2: "Hai xe cùng về một nhà chung, tránh đâm nhau", 3: "Hai xe hai màu, mỗi xe về nhà riêng", 4: "Ngã rẽ cạnh tranh, mở Big Road",
5: "Mở đá: đá chặn đường thẳng, đi vòng", 6: "Nhà gần nhất sai màu, xe phải đi xa hơn", 7: "Định hướng spawn, mở Booster 2",
8: "Hai tuyến cắt nhau tại một ô dùng chung", 9: "Tuyến dài nhiều ô xoay, mở Show Line", 10: "3 xe 2 màu, giao tuyến lệch thời gian",
11: "Relief: hai tuyến ngắn", 12: "Mở dầu: xe sau chạy vào vệt dầu", 13: "Dầu + màu, tuyến cắt nhau", 14: "Đá + ngã rẽ cạnh tranh",
15: "3 xe, vệt dầu ép thứ tự", 16: "Relief: một xe đường dài ít nhánh", 17: "3 màu, nhà sai màu trên đường", 18: "Xe rò dầu cắt ngang tuyến xe kia",
19: "Ô dùng chung bị đá ép", 20: "Tổng hợp chặng 2", 21: "Mở bom: số bước vừa đủ", 22: "Bom + đá: đường vòng vừa số bước",
23: "3 xe giao tuyến", 24: "Bom + màu", 25: "Bom + dầu", 26: "Mở portal", 27: "Portal + màu", 28: "Ngã rẽ cạnh tranh nhiều xe",
29: "Portal + bom", 30: "Tổng hợp chặng 3", 31: "Relief: hai xe nhà chung", 32: "Đá chia bàn 2 vùng màu", 33: "Portal đổi đường đi",
34: "4 xe dùng chung trục giữa", 35: "Bom + portal + màu", 36: "Mở đường khóa", 37: "Khóa + đá", 38: "Định hướng spawn + nhà màu",
39: "Khóa + dầu", 40: "Tổng hợp chặng 4", 41: "Relief: hai xe ngắn", 42: "Mở nút/cửa: xe A mở cửa cho xe B", 43: "Nút/cửa + màu",
44: "3 xe giao tuyến theo thời gian", 45: "Chuỗi nút → cửa qua đoạn khóa", 46: "Relief: hai xe nhà chung", 47: "Xe mở cửa là xe rò dầu",
48: "Bàn lớn không cơ chế, 3 màu", 49: "Xe bom chờ cửa mở", 50: "Tổng hợp cuối"}


if __name__ == "__main__":
    main()
