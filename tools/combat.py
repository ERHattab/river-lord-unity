import math, json, sim
RAR = {"N": 1.00, "R": 1.15, "SR": 1.35, "SSR": 1.60, "UR": 1.90}
STAR = {1: 1.00, 2: 1.10, 3: 1.22, 4: 1.36, 5: 1.52, 6: 1.70}
ROLE = {"Lord": (1.00, 1.00, 1.00), "Kalkan": (1.35, 0.75, 1.30), "Kilic": (1.00, 1.10, 1.00),
        "Yay": (0.80, 1.25, 0.80), "Mizrak": (1.05, 1.05, 0.95), "Destek": (0.95, 0.80, 1.00)}
def hero_stats(level, rar, role, star):
    hp0, atk0, df0 = 420, 42, 21
    g = (1 + 0.055 * (level - 1)) * RAR[rar] * STAR[star]
    rh, ra, rd = ROLE[role]
    return round(hp0 * g * rh), round(atk0 * g * ra), round(df0 * g * rd)
def power(hp, atk, df):
    return round(hp * 0.12 + atk * 4.0 + df * 2.5)
def weapon_bonus(plus):
    return 1 + 0.03 * plus + (0.10 * (plus // 5))
def gear_bonus(tier):
    return 1 + 0.04 * tier

def expected_star(L):
    if L < 10: return 1
    if L < 25: return 2
    if L < 50: return 3
    if L < 100: return 4
    if L < 300: return 5
    return 6
def expected_weapon(L):
    return min(20, L // 5) if L < 100 else min(20, 20)
def expected_gear(L):
    return min(15, L // 8)

def lord_power(L):
    hp, atk, df = hero_stats(L, "SSR", "Lord", expected_star(L))
    m = weapon_bonus(expected_weapon(L)) * gear_bonus(expected_gear(L))
    return power(round(hp * (1 + 0.02 * expected_gear(L))), round(atk * m), round(df * (1 + 0.03 * expected_gear(L))))

def hero_power(L, rar, role):
    hp, atk, df = hero_stats(L, rar, role, expected_star(L))
    m = weapon_bonus(max(0, expected_weapon(L) - 2)) * gear_bonus(expected_gear(L))
    return power(hp, round(atk * m), df)

def team_power(L):
    # Lord + 2 heroes: one SR one R early, later SSR/SR
    if L < 12:
        mates = [("R", "Kilic"), ("R", "Yay")]
    elif L < 40:
        mates = [("SR", "Kalkan"), ("R", "Yay")]
    elif L < 100:
        mates = [("SR", "Kalkan"), ("SR", "Yay")]
    else:
        mates = [("SSR", "Kalkan"), ("SR", "Yay")]
    p = lord_power(L) + sum(hero_power(L, r, ro) for r, ro in mates)
    # soldiers from barracks: small share
    soldiers = round(0.08 * p) if L >= 10 else 0
    return p + soldiers

CHAPTERS = [
 ("B1", 1, 6, "Ulgar"),
 ("B2", 7, 18, "Rusk"),
 ("B3", 19, 32, "Dagan"),
 ("B4", 33, 48, "Skarn"),
 ("B5", 49, 68, "Grimmor"),
 ("B6", 69, 85, "Sable Vane"),
 ("B7", 86, 100, "Varek"),
 ("F1", 101, 180, "Rakip Obalar"),
 ("F2", 181, 320, "Mustahkem Koyler"),
 ("F3", 321, 600, "Demir Kaleler"),
 ("F4", 601, 999, "Rakip Ulkeler"),
]

def boss_power(L, kind="boss"):
    base = team_power(L)
    mult = {"normal": 0.72, "elite": 0.88, "midboss": 0.95, "boss": 1.02, "final": 1.08}[kind]
    return round(base * mult)

def enemy_stats(L, kind="normal"):
    p = boss_power(L, kind)
    # split power into hp/atk/def
    hp = round(p * 3.2)
    atk = round(p * 0.16)
    df = round(p * 0.08)
    return hp, atk, df, p

if __name__ == "__main__":
    rows = []
    print("L lord team boss ratio")
    for L in [1,3,4,6,10,18,20,32,40,48,60,68,85,100,150,180,250,320,450,600,750,999]:
        tp = team_power(L); bp = boss_power(L, "boss")
        print(L, lord_power(L), tp, bp, round(bp / tp, 3))
        rows.append({"L": L, "lord": lord_power(L), "team": tp, "boss": bp})
    # ratio check across all levels for normal/elite/boss
    bad = 0
    for L in range(1, 1000):
        tp = team_power(L)
        for kind, lo, hi in (("normal", 0.60, 0.85), ("elite", 0.80, 0.98), ("boss", 0.95, 1.10)):
            r = boss_power(L, kind) / tp
            if not (lo <= r <= hi):
                bad += 1
    print("band disi", bad)
    json.dump(rows, open("combat_out.json", "w"))
