#!/usr/bin/env python3
"""
River Lord — Birlesik Ajan Tabanli Monte Carlo Denge Simulatoru (Sv.1 - Sv.999)
6 Kahramanli On/Arka Sira Takimi + 14 Fantastik Canavar + Rol/Zayiflik Karsitligi +
Ekonomi + Savas + Vigor + Elmas + Reklam + Beceri/Yildiz/Ekipman + Sigil Tower + Baglilik Telemetrisi
Not: Tum sonuclar simulasyonla dogrulanmis tasarim hesabidir; gercek oyuncu verisi degildir.
Koy meydaninda savas yoktur; koy binalari ve isciler hasar gormez.
"""

import math
import json
import csv
import random
from multiprocessing import Pool, cpu_count

# ============================================================================
# 1. ZAMAN EGRISI — Kesinlikle Monoton, Kirilmasiz S-Egrisi (Sv.1 -> Sv.999)
# ============================================================================
# Sv.1->2 (1 dk) + Sv.2->3 (4 dk) + Sv.3->4 (12 dk) + toplama/mobilya = ~45. dk Alfa Kurt (Ulgar)!
TIME_ANCHORS = [
    (1, 60),       # 1 dk
    (2, 270),      # 4.5 dk
    (3, 840),      # 14 dk  -> Han Sv.4 ~45. dk!
    (4, 2100),     # 35 dk
    (5, 4200),     # 1.17 sa
    (6, 7200),     # 2.0 sa
    (7, 10800),    # 3.0 sa
    (8, 14400),    # 4.0 sa
    (10, 21600),   # 6.0 sa
    (15, 32400),   # 9.0 sa
    (20, 43200),   # 12.0 sa
    (30, 54000),   # 15.0 sa
    (50, 64800),   # 18.0 sa
    (75, 72000),   # 20.0 sa
    (100, 77400),  # 21.5 sa
    (200, 81000),  # 22.5 sa
    (400, 84600),  # 23.5 sa
    (700, 86400),  # 24.0 sa
    (998, 88200),  # 24.5 sa
]

def han_time(L: int) -> float:
    L = max(1, min(998, L))
    for (a, ta), (b, tb) in zip(TIME_ANCHORS, TIME_ANCHORS[1:]):
        if a <= L <= b:
            f = (L - a) / (b - a)
            return math.exp(math.log(ta) + f * (math.log(tb) - math.log(ta)))
    return float(TIME_ANCHORS[-1][1])

HAN_TIME = [0.0] + [han_time(L) for L in range(1, 1000)]

# ============================================================================
# 2. EKONOMI VE KAYNAK FORMULLERI (Kesinlikle Monoton, Sifir Sahte Silme, Sifir Olu Kaynak)
# ============================================================================
def inn_income_base(L: int) -> float:
    return 70.0 * (L ** 1.22) * (1.0 + 0.004 * min(L, 300)) * (1.0 + 0.02 * (min(L, 30) - 1))

def _raw_han_gold(L: int) -> int:
    early = {1: 45, 2: 110, 3: 240, 4: 440, 5: 620}.get(L)
    if early is not None:
        return early
    hours = HAN_TIME[min(L, 998)] / 3600.0
    return round(0.54 * inn_income_base(L) * max(hours, 0.8))

HAN_GOLD = [0]
for _L in range(1, 1000):
    _g = _raw_han_gold(_L)
    if _L > 1 and _g < HAN_GOLD[-1]:
        _g = HAN_GOLD[-1]
    HAN_GOLD.append(_g)

def han_gold(L: int) -> int:
    return HAN_GOLD[max(1, min(999, L))]

EARLY_RES = {
    1: {"odun": 25, "tas": 0,  "balik": 18, "tahil": 0, "su": 0},
    2: {"odun": 42, "tas": 0,  "balik": 30, "tahil": 0, "su": 0},
    3: {"odun": 45, "tas": 10, "balik": 34, "tahil": 0, "su": 0},
    4: {"odun": 120,"tas": 35, "balik": 85, "tahil": 0, "su": 0},
}

def han_res(L: int) -> dict:
    if L in EARLY_RES:
        return dict(EARLY_RES[L])
    scale = (L ** 1.32) * (1.0 + L / 300.0)
    return {
        "odun":  round(26 * scale),
        "tas":   round(12 * scale),
        "balik": round(18 * scale),
        "tahil": round(14 * scale) if L >= 6 else 0,
        "su":    round(14 * scale) if L >= 6 else 0,
        "demir": round(10 * scale) if L >= 15 else 0,
    }

def seals_needed(L: int) -> int:
    if L < 3: return 0
    if L == 3: return 2
    return 2 + L // 4

BUILDINGS = [
    ("balikhane",  2, 1.0, "balik", 70.0, {"odun": 18}),
    ("oduncu",     3, 0.9, "odun",  65.0, {"odun": 14}),
    ("firin",      5, 0.9, "tahil", 50.0, {"odun": 20, "tas": 8}),
    ("kuyu",       5, 0.7, "su",    48.0, {"tas": 15}),
    ("tasocagi",   6, 0.9, "tas",   48.0, {"odun": 20}),
    ("depo",       7, 0.7, None,     0.0, {"odun": 25, "tas": 10}),
    ("gozetleme",  8, 0.8, None,     0.0, {"odun": 25}),
    ("demirci",    9, 1.0, "demir", 44.0, {"tas": 25, "odun": 15}),
    ("kisla",     10, 1.0, None,     0.0, {"odun": 25, "tas": 15, "tahil": 10}),
    ("pazar",     12, 0.8, None,     0.0, {"odun": 30, "balik": 10}),
    ("sur",       14, 0.9, None,     0.0, {"tas": 35, "odun": 15}),
    ("ahir",      30, 0.9, None,     0.0, {"odun": 40, "tahil": 20}),
    ("kule",      40, 1.0, None,     0.0, {"tas": 45, "demir": 15}),
    ("liman",    100, 1.0, None,     0.0, {"odun": 55, "tas": 40}),
]
BDEF = {b[0]: b for b in BUILDINGS}
BKEYS = [b[0] for b in BUILDINGS]

def b_gold(key: str, lv: int) -> int:
    if lv == 0:
        return round(0.18 * HAN_GOLD[max(1, BDEF[key][1])])
    return round(0.16 * BDEF[key][2] * HAN_GOLD[min(999, lv)])

def b_res(key: str, lv: int) -> dict:
    sc = (max(1, lv) ** 1.18) * (1.0 + lv / 350.0)
    return {k: round(v * sc) for k, v in BDEF[key][5].items()}

def b_time(key: str, lv: int) -> float:
    if lv == 0: return 10.0
    return max(15.0, 0.15 * HAN_TIME[min(998, lv)])

def b_slots(bl: int) -> int:
    if bl <= 0: return 0
    if bl < 15: return 1
    if bl < 40: return 2
    if bl < 80: return 3
    if bl < 160: return 4
    if bl < 320: return 5
    return 6

SLOT_MULT = (0.0, 1.0, 1.7, 2.15, 2.45, 2.70, 2.90)

def worker_mult(wl: int) -> float:
    return 1.0 + 0.04 * (wl - 1)

def blevel_mult(bl: int) -> float:
    return (max(1, bl) ** 1.18) * (1.0 + bl / 320.0)

FURN_N = 12
def furn_gold(f: int) -> int:
    return round(0.10 * HAN_GOLD[min(999, max(1, f + 1))])

def furn_res(f: int) -> dict:
    sc = ((f + 1) ** 1.18) * (1.0 + f / 350.0)
    return {"odun": round(10 * sc), "tas": round(5 * sc) if f >= 2 else 0, "balik": round(8 * sc)}

def worker_up_gold(wl: int) -> int:
    return round(18 * (wl ** 1.38))

def hero_up_gold(hl: int) -> int:
    return round(0.0085 * HAN_GOLD[min(999, max(1, hl))])

def skill_up_gold(sl: int, han: int) -> int:
    return round((0.08 + 0.025 * sl) * HAN_GOLD[min(999, max(1, han))])

def sword_cost(plus: int):
    nxt = plus + 1
    g = round(450 * (nxt ** 2.15))
    iron = round(14 * (nxt ** 1.55))
    stone = round(18 * (nxt ** 1.45))
    prob = 1.00 if nxt <= 5 else (0.95 if nxt <= 10 else (0.85 if nxt <= 15 else 0.75))
    return g, iron, stone, prob

def gear_tier_cost(tier: int):
    nxt = tier + 1
    g = round(1800 * (nxt ** 2.10))
    iron = round(35 * (nxt ** 1.65))
    stone = round(30 * (nxt ** 1.55))
    return g, iron, stone

def gear_plus_cost(gp: int):
    nxt = gp + 1
    g = round(700 * (nxt ** 2.15))
    iron = round(18 * (nxt ** 1.55))
    stone = round(16 * (nxt ** 1.50))
    relic = 0 if nxt <= 10 else (nxt - 10) * 3
    prob = 1.00 if nxt <= 5 else (0.95 if nxt <= 10 else (0.85 if nxt <= 15 else 0.75))
    return g, iron, stone, relic, prob

# ============================================================================
# 3. 6 KAHRAMANLI TAKIM, ON/ARKA SIRA, YENIDEN DENGELENMIS NADIRLIK & BECERI
# ============================================================================
# Anlamli nadirlik farki ama N/R cop degil (UR/N = 1.48x; 4★ R > 1★ UR!)
RAR = {"N": 1.00, "R": 1.10, "SR": 1.22, "SSR": 1.35, "UR": 1.48}
STAR_MULT = {1: 1.00, 2: 1.10, 3: 1.22, 4: 1.36, 5: 1.52, 6: 1.70}
STAR_SHARDS_PARTY = {1: 55, 2: 160, 3: 380, 4: 850, 5: 1850}

def skill_mult(sl: int) -> float:
    return 1.0 + 0.03 * max(0, min(10, sl) - 1)  # Sv.1=1.00x -> Sv.10=1.27x

# (hp_m, atk_m, df_m, row, counter_tag)
# row: "front" (On Sira, 3 yuva) veya "back" (Arka Sira, 3 yuva)
# counter_tag: "alan" (suru'ye +%20), "kirici" (zirhli'ya +%20), "kontrol" (cevik'e +%20)
ROLE = {
    "Lord":   (1.02, 1.02, 1.00, "front", "alan"),
    "Kalkan": (1.36, 0.74, 1.32, "front", "alan"),
    "Mizrak": (1.06, 1.06, 0.96, "front", "kirici"),
    "Kilic":  (1.00, 1.12, 0.98, "front", "alan"),
    "Yay":    (0.80, 1.24, 0.80, "back",  "kontrol"),
    "Destek": (0.94, 0.84, 1.00, "back",  "kirici"),  # Savas ici KALKAN + SALDIRI destegi (sifaci/tedavi YOK!)
    "Su":     (0.86, 1.18, 0.86, "back",  "kontrol"),
}

# Kademeli 6 Slot Acilisi: (unlock_han, name, rar_early, rar_late, late_han, role)
TEAM_SLOTS = [
    (1,  "Lord",      "SSR", "SSR", 1,   "Lord"),
    (1,  "Aldric",    "SR",  "SR",  1,   "Kalkan"),
    (4,  "Seraphine", "SR",  "SR",  4,   "Yay"),
    (15, "Kael",      "R",   "SR",  60,  "Mizrak"),
    (35, "Lyra",      "SR",  "SSR", 120, "Destek"),
    (65, "Isolde",    "SSR", "UR",  100, "Su"),  # Sv.100'de Nyra (UR) uyanir
]
SLOT_UNLOCK_LEVELS = (1, 1, 4, 15, 35, 65)

def unlocked_slot_count(han: int) -> int:
    return sum(1 for ul in SLOT_UNLOCK_LEVELS if han >= ul)

def hero_stats(level: int, rar: str, role: str, star: int, skill_lv: int, w_plus: int, g_tier: int, g_plus: int):
    hp0, atk0, df0 = 420.0, 42.0, 21.0
    g = (1.0 + 0.055 * (level - 1)) * RAR[rar] * STAR_MULT[star] * skill_mult(skill_lv)
    rh, ra, rd, row, ctag = ROLE[role]
    w_mult = 1.0 + 0.03 * w_plus + 0.10 * (w_plus // 5)
    g_atk = (1.0 + 0.04 * g_tier) * (1.0 + 0.02 * g_plus)
    g_hp  = (1.0 + 0.06 * g_tier) * (1.0 + 0.03 * g_plus) * (1.0 + 0.02 * w_plus)
    g_df  = (1.0 + 0.06 * g_tier) * (1.0 + 0.03 * g_plus) * (1.0 + 0.02 * w_plus)
    return hp0 * g * rh * g_hp, atk0 * g * ra * w_mult * g_atk, df0 * g * rd * g_df, role, row, ctag

def power_of(hp: float, atk: float, df: float) -> float:
    return hp * 0.12 + atk * 4.0 + df * 2.5

def build_team(hl: int, han: int, star: int, skill_lv: int, w_plus: int, g_tier: int, g_plus: int, soldiers_bonus: float):
    units = []
    for idx, (ul, name, r_early, r_late, late_h, role) in enumerate(TEAM_SLOTS):
        if han < ul:
            break
        rar = r_late if han >= late_h else r_early
        # Yeni acilan yuvadaki kahraman 8 seviyede takima yetisir -> ani guc patlamasi olmaz!
        if idx >= 2 and han < ul + 8:
            ramp = 0.62 + 0.0475 * (han - ul)
            u_star = max(1, star - 1) if (han - ul) < 4 else star
            u_sl = max(1, skill_lv - 1)
        else:
            ramp = 1.0
            u_star = star
            u_sl = skill_lv
        wp = w_plus if idx == 0 else max(0, w_plus - 2)
        gp = g_plus if idx == 0 else max(0, g_plus - 2)
        hp, atk, df, r_name, row, ctag = hero_stats(hl, rar, role, u_star, u_sl, wp, g_tier, gp)
        units.append((hp * ramp, atk * ramp, df * ramp, r_name, row, ctag))
    team = tuple(units)
    tp = sum(power_of(u[0], u[1], u[2]) for u in team) * (1.0 + soldiers_bonus)
    return team, tp

def ref_team_power(L: int) -> float:
    star = 1 if L < 16 else (2 if L < 40 else (3 if L < 78 else (4 if L < 155 else (5 if L < 340 else 6))))
    sl = min(10, 1 + L // 12)
    wp = min(20, 0 if L < 10 else max(1, (L - 5) // 4))
    gt = min(15, 0 if L < 11 else max(1, (L - 6) // 26))
    gp = min(20, 0 if L < 16 else max(1, (L - 12) // 30))
    sb = 0.0
    if L >= 11:
        sb = 0.08 + 0.04 * (L >= 60) + 0.04 * (L >= 150) + 0.04 * (L >= 400) + min(0.08, L * 0.0003)
    _, tp = build_team(L, L, star, sl, wp, gt, gp, sb)
    return tp

REF_TP = [0.0] + [ref_team_power(L) for L in range(1, 1000)]

def tower_ref_lv(floor: int) -> int:
    return min(999, max(40, round(40 + (floor - 1) * (959.0 / 998.0))))

# Ic tutarli dusman stat bolunmesi: 0.12*2.25 + 4*0.125 + 2.5*0.092 = 1.000
K_HP, K_ATK, K_DF = 2.25, 0.125, 0.092

# ============================================================================
# 4. 14 FANTASTIK CANAVAR (Kurt ailesi yariya indirildi: sadece 2 kurt + Ulgar Boss!)
# ============================================================================
# (id, name_en, name_tr, region, lv_min, lv_max, first_lv, power_mult, tag, weakness, resist, arena, ability)
MONSTERS = [
    ("grey_wolf",     "Grey Wolf",            "Gri Kurt",             "Riverhold",          1,   6,   2,   1.040, "suru",   "Alan / Ates",    "Tekli Yakin",    "Tas Kopru & Orman Kenari",       "Suru atilimi (+%15 hiz)"),
    ("river_viper",   "River Viper",          "Dev Nehir Yilani",     "Riverhold / Road",   4,   14,  5,   0.838, "cevik",  "Su / Kontrol",   "Zehir / Doga",   "Kuru Nehir Yatagi",              "Zehirli isirik (2 tur hasar)"),
    ("road_bandit",   "Road Bandit",          "Yol Haydutu",          "Highwater Road",     7,   18,  8,   0.848, "cevik",  "Su / Kontrol",   "Ok / Menzilli",  "Tozlu Kervan Yolu",              "Kervan pususu (arka sira oku)"),
    ("dryland_troll", "Dryland Troll",        "Kuru Toprak Trolu",    "Road / Weirs",       12,  26,  16,  0.822, "cevik",  "Su / Kontrol",   "Fiziksel Ezme",  "Catlak Vadi Gecidi",             "Toprak savurmasi (on sira alan)"),
    ("dire_wolf",     "Dire Wolf",            "Ulukurt",              "Broken Weirs",       19,  32,  20,  0.814, "suru",   "Alan / Ates",    "Geri Itme",      "Kirik Bentler Kenari",           "Kizil uluma (saldiri +%15)"),
    ("stone_golem",   "Stone Golem",          "Tas Golem",            "Weirs / Gorge",      25,  42,  26,  0.794, "zirhli", "Kirici / Cekic", "Kesici Kilic",   "Bent Harabesi Arenasi",          "Kaya kabugu (savunma +%25)"),
    ("marsh_hag",     "Marsh Hag",            "Bataklik Cadisi",      "Reedsea",            33,  48,  34,  0.798, "suru",   "Alan / Ates",    "Buyu / Su",      "Sisli Sazlik Arenasi",           "Sis laneti (isabet -%12)"),
    ("shadow_raven",  "Shadow Raven",         "Golge Kuzgunu",        "Reedsea / Mistgate", 40,  60,  42,  0.790, "suru",   "Alan / Ates",    "Yakin Kalkan",   "Sazlik Gecidi",                  "Karanlik dalis (arka sira vurus)"),
    ("gorge_basilisk","Gorge Basilisk",       "Kanyon Basiliski",     "Stone Gorge",        49,  68,  50,  0.795, "cevik",  "Su / Kontrol",   "Zehir",          "Demir Kanyon Arenasi",           "Taslastiran bakis (1 tur yavaslama)"),
    ("iron_merc",     "Iron Mercenary",       "Demir Parali Askeri",  "Mistgate",           69,  85,  70,  0.744, "cevik",  "Su / Kontrol",   "Hafif Darbe",    "Sis Kapisi Kusatma Alani",       "Kalkan kirici mizrak"),
    ("well_sentinel", "Wellspring Sentinel",  "Kaynak Muhafizi",      "Wellspring",         86,  100, 88,  0.728, "zirhli", "Kirici / Cekic", "Su / Buz",       "Kaynak Vadisi Arenasi",          "Basincli su kalkan dalgasi"),
    ("ashen_raider",  "Ashen Raider",         "Kul Akincisi",         "Ashen Clans",        101, 180, 110, 0.728, "suru",   "Alan / Ates",    "Kalkan Duvari",  "Kul Obalari Ovasi",              "Cift balta hucumu"),
    ("stonewall_xbow","Stonewall Crossbowman","Sur Arbaletcisi",      "Stonewall Burghs",   181, 320, 200, 0.748, "cevik",  "Su / Kontrol",   "Agir Zirh",      "Tas Sur Disi Arenasi",           "Zirh delen arbalet yaylimi"),
    ("iron_jugg",     "Ironhold Juggernaut",  "Demir Kale Zirhlisi",  "Ironhold / Realms",  321, 999, 350, 0.742, "zirhli", "Kirici / Cekic", "Yay / Kesici",   "Demir Kale & Yuksek Havza",      "Mancinik destekli demir ezme"),
]

# 11 Hikaye & Fetih Bossu: (name, han_lv, kind, bmult, tag)
BOSSES = [
    ("Ulgar, Alpha Wolf",              4,   "boss",  0.774, "suru"),
    ("Rusk, Bandit Chief",            18,   "boss",  0.718, "cevik"),
    ("Dagan, Weir Captain",           32,   "boss",  0.694, "zirhli"),
    ("Skarn, Pack Leader",            48,   "boss",  0.670, "suru"),
    ("Grimmor, Iron Fang",            68,   "boss",  0.626, "zirhli"),
    ("Corvus Vane, Bannerlord",       85,   "boss",  0.623, "cevik"),
    ("Varek, Lord of the Wellspring",100,   "final", 0.615, "zirhli"),
    ("Kragor, Clan Chieftain",       180,   "boss",  0.622, "suru"),
    ("Vaelen, Burgh Commander",      320,   "boss",  0.645, "cevik"),
    ("Mordak, Iron Castellan",       600,   "boss",  0.648, "zirhli"),
    ("Emperor Cassian",              999,   "final", 0.650, "cevik"),
]

COUNTER_MAP = {"alan": "suru", "kirici": "zirhli", "kontrol": "cevik"}

def simulate_battle(team_units, boss_power: float, is_boss: bool, rng: random.Random,
                    soldiers_mult: float, morale: float = 1.0, enemy_tag: str = "cevik"):
    """
    Gercek tur bazli 6'li takim otomatik savas motoru:
    - On sira (front) once hedef alinir; arka sira (back) on sira dusunce veya alan darbesiyle vurulur.
    - Destek rolu SIFA VERMEZ; savas ici Kalkan (shield_hp) ve +%10 Saldiri destegi saglar.
    - Zayiflik karsitligi (alan->suru, kirici->zirhli, kontrol->cevik) +%18 hasar verir.
    - Kalabalik takimlara karsi boss/dusman coklu hedef (on sira bicme) uygular.
    """
    n = len(team_units)
    b_hp = boss_power * K_HP
    b_max = b_hp
    b_atk = boss_power * K_ATK
    b_df = boss_power * K_DF

    u_hp = [u[0] * soldiers_mult * morale for u in team_units]
    u_sh = [0.0 for _ in range(n)]  # Savas ici kalkan (tedavi/sifa yok!)
    u_atk = [u[1] * soldiers_mult * morale for u in team_units]
    u_df = [u[2] * soldiers_mult for u in team_units]
    u_role = [u[3] for u in team_units]
    u_row = [u[4] for u in team_units]
    u_ctag = [u[5] for u in team_units]
    phase_triggered = False

    def apply_dmg(idx: int, dmg: float):
        if u_sh[idx] > 0.0:
            ab = min(u_sh[idx], dmg)
            u_sh[idx] -= ab
            dmg -= ab
        u_hp[idx] -= dmg

    for rnd in range(1, 31):
        # Kalkan & Destek beceri turu (her 3 turda)
        has_tank = any(u_role[i] == "Kalkan" and u_hp[i] > 0 for i in range(n))
        has_sup = any(u_role[i] == "Destek" and u_hp[i] > 0 for i in range(n))
        tank_shield = 1.22 if (rnd % 3 == 0 and has_tank) else 1.0
        sup_atk_buff = 1.10 if (rnd % 3 == 0 and has_sup) else 1.0
        if rnd % 3 == 0 and has_sup:
            # Destek birimi tum yasayanlara gecici kalkan verir (can yenilemez!)
            sup_base = max(u_hp[i] for i in range(n) if u_role[i] == "Destek" and u_hp[i] > 0) * 0.08
            for i in range(n):
                if u_hp[i] > 0:
                    u_sh[i] = max(u_sh[i], sup_base)

        # Takim saldirisi
        for i in range(n):
            if u_hp[i] <= 0.0: continue
            skill = 1.50 if (rnd % 3 == 0) else 1.0
            crit = 1.50 if rng.random() < 0.17 else 1.0
            var = rng.uniform(0.80, 1.20)
            c_mult = 1.16 if COUNTER_MAP.get(u_ctag[i]) == enemy_tag else 1.0
            eff_atk = u_atk[i] * sup_atk_buff
            mit = eff_atk / (eff_atk + 0.62 * b_df)
            b_hp -= eff_atk * skill * crit * var * c_mult * mit
            if b_hp <= 0.0:
                return True, rnd

        # Boss %50 can faz alan saldirisi (kirmizi uyari dairesi)
        enrage = 1.0
        if is_boss and (not phase_triggered) and b_hp <= 0.50 * b_max:
            phase_triggered = True
            for i in range(n):
                if u_hp[i] <= 0.0: continue
                if rng.random() < 0.42:
                    eff_df = u_df[i] * tank_shield
                    mit = b_atk / (b_atk + 1.15 * eff_df)
                    apply_dmg(i, b_atk * 0.62 * rng.uniform(0.82, 1.18) * mit)
        if phase_triggered:
            enrage = 1.10

        # Dusman hedef secimi: once ON SIRA (front), on sira dusunce ARKA SIRA (back)
        alive = [i for i in range(n) if u_hp[i] > 0.0]
        if not alive:
            return False, rnd
        front_alive = [i for i in alive if u_row[i] == "front"]
        pool = front_alive if front_alive else alive

        # Kalabalik takimlara karsi on sira bicme (bosslarda hafif alan yan vurusu)
        hits = 1 if (not is_boss or n <= 2) else 2
        for h_i in range(hits):
            cur_alive = [i for i in range(n) if u_hp[i] > 0.0]
            if not cur_alive:
                return False, rnd
            f_al = [i for i in cur_alive if u_row[i] == "front"]
            c_pool = f_al if f_al else cur_alive
            if len(c_pool) == 1:
                target = c_pool[0]
            else:
                ws = [3.5 if u_role[i] == "Kalkan" else (2.0 if u_role[i] == "Lord" else 1.2) for i in c_pool]
                r = rng.random() * sum(ws)
                acc = 0.0; target = c_pool[-1]
                for idx, w in zip(c_pool, ws):
                    acc += w
                    if r <= acc:
                        target = idx; break
            dmg_scale = (0.78 if n >= 4 else 0.88) if h_i == 0 else (0.28 if n <= 4 else 0.36)
            b_crit = 1.45 if rng.random() < 0.14 else 1.0
            b_var = rng.uniform(0.78, 1.22)
            eff_df = u_df[target] * tank_shield
            mit = b_atk / (b_atk + 1.15 * eff_df)
            apply_dmg(target, b_atk * dmg_scale * enrage * b_crit * b_var * mit)

        if all(u_hp[i] <= 0.0 for i in range(n)):
            return False, rnd
    return False, 30

def fast_farm_win_prob(tp: float, bp: float, n_slots: int) -> float:
    center = 0.85 if n_slots <= 2 else (0.91 if n_slots == 3 else (0.95 if n_slots == 4 else (1.00 if n_slots == 5 else 1.03)))
    ratio = bp / max(1.0, tp)
    z = (center - ratio) * 30.0
    if z > 20.0: return 0.992
    if z < -20.0: return 0.008
    return 1.0 / (1.0 + math.exp(-z))

# ============================================================================
# 5. OYUNCU PROFILLERI (4 Profil x 1.000 Monte Carlo Kosusu = 4.000 Kosu)
# ============================================================================
PROFILES = {
    "cok_aktif": {
        "label": "Cok Aktif",
        "logins": [0.0, 3.0, 6.0, 9.5, 13.0, 16.5],
        "ads_cap": 6,
        "daily_gems": 22,
        "push_response_s": 1800.0,
        "wake_h": 18.0,
    },
    "aktif": {
        "label": "Aktif",
        "logins": [0.0, 4.5, 9.5, 14.5],
        "ads_cap": 4,
        "daily_gems": 18,
        "push_response_s": 4500.0,
        "wake_h": 17.5,
    },
    "hafif": {
        "label": "Hafif",
        "logins": [0.0, 11.0],
        "ads_cap": 1,
        "daily_gems": 12,
        "skip_second_prob": 0.45,
        "push_response_s": None,
        "wake_h": 14.0,
    },
    "reklamsiz": {
        "label": "Reklam Izlemeyen",
        "logins": [0.0, 4.5, 9.5, 14.5],
        "ads_cap": 0,
        "daily_gems": 18,
        "push_response_s": 4500.0,
        "wake_h": 17.5,
    },
}

AD_MIN = 6.0
OFFLINE_FULL_H = 8.0
OFFLINE_HALF_H = 8.0

def offline_eff_hours(gap_h: float) -> float:
    if gap_h <= OFFLINE_FULL_H:
        return gap_h
    extra = min(gap_h - OFFLINE_FULL_H, OFFLINE_HALF_H)
    return OFFLINE_FULL_H + 0.5 * extra

WORKER_THRESHOLDS = (2,3,4,5,6,7,8,9,10,12,14,16,18,20,25,30,35,40,45,50,60,70,80,90,100)

TUTORIAL_REWARDS = {
    2: (85.0,  45.0, 35.0, 12.0),
    3: (210.0, 65.0, 48.0, 18.0),
}

SHARD_MILESTONES = {
    15: 60, 38: 165, 75: 385, 150: 860, 330: 1860
}

# ============================================================================
# 6. OLAY TABANLI BIRLESIK SIMULATOR
# ============================================================================
FISH_SEGMENTS = []
FISH_SPEND = []
FISH_REWARD = []
FISH_FINAL = {}

def run_single(args):
    profile, seed, max_days = args
    rng = random.Random(seed)
    P = PROFILES[profile]

    t = 0.0
    end_t = max_days * 86400.0
    han = 1
    b = {k: 0 for k in BKEYS}
    furn = [0] * FURN_N
    seals = 0
    gold = 115.0
    res = {"odun": 65.0, "tas": 20.0, "balik": 50.0, "tahil": 0.0, "demir": 0.0, "su": 0.0}
    res_in = {k: 0.0 for k in res}
    res_out = {k: 0.0 for k in res}

    workers = 1; wl = 1; hl = 1; hero_star = 1; skill_lv = 1; shards = 0
    sword_plus = 0; sword_pity = 0
    gear_tier = 0; gear_plus = 0; gear_pity = 0
    relics = 0; warrior_lv = 0; fortify_lv = 0; mastery_lv = 0; reforge_lv = 0

    vigor = 120.0; vigor_spent_total = 0.0; vigor_regen_total = 0.0
    gems = 10.0; gems_in = 10.0; gems_out = 0.0; ads_total = 0

    han_busy_until = 0.0; han_target = None
    bq = []; builders = 1; claimed_tut = set(); claimed_ms = set()

    gold_in = 115.0; gold_out = 0.0
    gold_sinks = {"han": 0.0, "bina": 0.0, "mobilya": 0.0, "isci": 0.0, "kahraman": 0.0,
                  "beceri": 0.0, "kilic_ekipman": 0.0, "savasci_erzak": 0.0, "sur_ustalik": 0.0}

    reach = {1: 0.0}
    end_idle_sum = 0.0; end_idle_cnt = 0; peak_end_idle = 0.0; peak_between = 0.0

    boss_idx = 0; boss_first_win = {}; boss_attempts = {}; boss_tp_ratio = {}
    monster_first_win = {}
    norm_wins = 0; norm_tries = 0; elit_wins = 0; elit_tries = 0
    sess_ctr = 0; tower_floor = 0; tower_boss_wins = {}; tower_boss_tries = {}

    # Baglilik & Heyecan Telemetrisi
    total_sessions = 0; dead_sessions = 0; total_events = 0
    goal_visible_sessions = 0; first_hour_events = 0

    # Ilk 45-50 dk acilis oturumu (Sv.4 hedefi ~45. dk!)
    logins = [0.0, 90.0, 270.0, 540.0, 840.0, 1140.0, 1440.0, 1740.0, 2040.0, 2340.0, 2640.0, 2940.0]
    skip_p = P.get("skip_second_prob", 0.0)
    for d in range(max_days):
        for j, h in enumerate(P["logins"]):
            if d == 0 and h == 0.0: continue
            if j > 0 and skip_p > 0 and rng.random() < skip_p: continue
            jitter = rng.uniform(-1800.0, 1800.0)
            lt = max(3600.0 if d == 0 else d * 86400.0, d * 86400.0 + h * 3600.0 + jitter)
            if lt <= end_t:
                logins.append(lt)
    logins.sort()

    last_day = -1; ads_today = P["ads_cap"]; tower_entries_today = 5; morale_buff = 1.0
    push_resp = P["push_response_s"]; wake_h = P["wake_h"]
    li = 0

    def on_han_complete(new_han: int, comp_t: float):
        nonlocal han, builders, gold, gold_in, shards
        han = new_han
        reach[han] = comp_t
        if han in (30, 60): builders += 1
        if han in TUTORIAL_REWARDS and han not in claimed_tut:
            claimed_tut.add(han)
            tg, to, tb, tt = TUTORIAL_REWARDS[han]
            vault_cap = 2.2 * HAN_GOLD[han]
            ng = min(vault_cap, gold + tg)
            gold_in += max(0.0, ng - gold); gold = ng
            res["odun"] += to; res_in["odun"] += to
            res["balik"] += tb; res_in["balik"] += tb
            FISH_REWARD.append((comp_t, tb, res["balik"]))
            res["tas"] += tt; res_in["tas"] += tt
        if han in SHARD_MILESTONES and han not in claimed_ms:
            claimed_ms.add(han)
            shards += SHARD_MILESTONES[han]

    def advance_to(nt: float):
        nonlocal t, gold, gold_in, han_target, vigor, vigor_regen_total, peak_between
        dt = nt - t
        if dt <= 0.0: return
        gap_h = dt / 3600.0
        eff_h = offline_eff_hours(gap_h)

        FISH_SEGMENTS.append({
            "t0": t, "t1": nt, "eff_h": eff_h, "han": han,
            "fishery": b["balikhane"], "workers": workers, "wl": wl, "depo": b["depo"],
            "fish_before": res["balik"],
        })
        wm = worker_mult(wl)
        water_bonus = 2.0 if han >= 100 else 1.0
        rates = {
            "odun":  42.0 * (han ** 1.24),
            "tas":   14.0 * (han ** 1.24),
            "balik": 42.0 * (han ** 1.24),
            "tahil": (20.0 * (han ** 1.20) if b["firin"] >= 1 else 0.0),
            "demir": (6.0 * (han ** 1.15) if b["demirci"] >= 1 else 0.0),
            "su":    (16.0 * (han ** 1.18) * water_bonus if b["kuyu"] >= 1 else 0.0),
        }
        for k in BKEYS:
            lv = b[k]
            if lv >= 1:
                prod = BDEF[k][3]
                if prod:
                    s = min(b_slots(lv), workers)
                    r = BDEF[k][4] * blevel_mult(lv) * SLOT_MULT[s] * wm
                    if prod == "su": r *= water_bonus
                    rates[prod] += r

        depo = b["depo"]
        cap = 1500.0 * (1.0 + 0.35 * max(0, depo - 1)) * (1.0 + han ** 1.28) * 2.5
        FISH_SEGMENTS[-1]["rate"] = rates["balik"]
        FISH_SEGMENTS[-1]["cap"] = cap
        _fb = res["balik"]
        for k, r in rates.items():
            gain = r * eff_h
            if gain > 0.0:
                new_v = min(cap, res[k] + gain)
                res_in[k] += (new_v - res[k]); res[k] = new_v
        FISH_SEGMENTS[-1]["fish_after"] = res["balik"]

        furn_avg = sum(furn) / FURN_N
        inn_g = 70.0 * (han ** 1.22) * (1.0 + 0.004 * min(furn_avg, 300.0)) * (1.0 + 0.02 * (min(wl, 30) - 1))
        mkt_g = 0.20 * inn_g if b["pazar"] >= 1 else 0.0
        tax_g = 0.20 * inn_g * min(1.0, (han - 19) / 80.0) if han >= 20 else 0.0
        g_gain = (inn_g + mkt_g + tax_g) * eff_h
        vault_cap = 2.2 * HAN_GOLD[han]
        new_gold = min(vault_cap, gold + g_gain)
        actual_g = max(0.0, new_gold - gold)
        gold = new_gold; gold_in += actual_g

        old_v = vigor
        vigor = min(120.0, vigor + gap_h * 12.0)
        vigor_regen_total += (vigor - old_v)

        if han_target is not None and nt >= han_busy_until:
            nh = han_target; han_target = None
            on_han_complete(nh, han_busy_until)
        if bq:
            rem = []
            for bk, ft in bq:
                if nt >= ft: b[bk] += 1
                else: rem.append((bk, ft))
            bq[:] = rem

        if han >= 2:
            ratio = gold / HAN_GOLD[han]
            if ratio > peak_between: peak_between = ratio
        t = nt

    def spend_gold(amount: float, cat: str):
        nonlocal gold, gold_out
        gold -= amount; gold_out += amount; gold_sinks[cat] += amount

    def spend_res(cost_dict: dict):
        if cost_dict.get("balik", 0) > 0: FISH_SPEND.append((t, min(res["balik"], cost_dict["balik"])))
        for k, v in cost_dict.items():
            if v > 0: res[k] -= v; res_out[k] += v

    while li < len(logins):
        lt = logins[li]
        if push_resp is not None and han_target is not None and han >= 5:
            wake_t = han_busy_until + rng.uniform(0.3, 1.0) * push_resp
            hour_of_day = (wake_t % 86400.0) / 3600.0
            if t < wake_t < lt and hour_of_day <= wake_h:
                lt = wake_t
            else:
                li += 1
        else:
            li += 1

        prev_han = han
        gap_away_h = (lt - t) / 3600.0
        advance_to(lt)
        if gap_away_h >= 14.0:
            if b["demirci"] >= 1:
                catch_iron = 55.0 * (han ** 1.15)
                res["demir"] += catch_iron; res_in["demir"] += catch_iron
            if b["kule"] >= 1:
                relics += 12
        if han >= 999 and boss_idx >= len(BOSSES):
            break
        sess_ctr += 1
        total_sessions += 1
        sess_events = 0
        if han > prev_han:
            sess_events += 1

        # Her an en az 1 ulasilabilir hedef var mi? (Han < 999, Boss, Kule, Bina/Ekipman)
        if han < 999 or boss_idx < len(BOSSES) or tower_floor < 999:
            goal_visible_sessions += 1

        cur_day = int(t // 86400.0)
        if cur_day > last_day:
            if last_day >= 0:
                gems += P["daily_gems"]; gems_in += P["daily_gems"]
                shards += 2; sess_events += 1  # Gunluk giris serisi / gorev odulu
                if cur_day % 7 == 0 and han >= 20:
                    wk_g = 60 if profile == "cok_aktif" else (45 if profile in ("aktif", "reklamsiz") else 25)
                    gems += wk_g; gems_in += wk_g
                    shards += 8; sess_events += 1  # Haftalik siralama / gorev odulu
            last_day = cur_day
            ads_today = P["ads_cap"]
            tower_entries_today = 5

        workers = 1 + sum(1 for th in WORKER_THRESHOLDS if han >= th)
        n_slots = unlocked_slot_count(han)

        # ---- A. UPGRADE FIRST ----
        star_cap = 1 if han < 16 else (2 if han < 40 else (3 if han < 78 else (4 if han < 155 else (5 if han < 340 else 6))))
        while hero_star < star_cap and shards >= STAR_SHARDS_PARTY[hero_star]:
            shards -= STAR_SHARDS_PARTY[hero_star]
            hero_star += 1; sess_events += 1

        morale_buff = 1.0
        for _ in range(120):
            acted = False
            if hl < han:
                cg = hero_up_gold(hl) * min(n_slots, 6)
                if gold >= cg:
                    spend_gold(cg, "kahraman"); hl += 1; sess_events += 1; acted = True; continue

            skill_cap = min(10, 1 + han // 12)
            if skill_lv < skill_cap:
                cg = skill_up_gold(skill_lv, han)
                if gold >= cg:
                    spend_gold(cg, "beceri"); skill_lv += 1; sess_events += 1; acted = True; continue

            if b["demirci"] >= 1 and sword_plus < 20 and sword_plus < max(1, (han - 5) // 4):
                cg, c_iron, c_stone, prob = sword_cost(sword_plus)
                if gold >= cg and res["demir"] >= c_iron and res["tas"] >= c_stone:
                    eff_p = min(1.0, prob + 0.10 * sword_pity)
                    if rng.random() < eff_p:
                        spend_gold(cg, "kilic_ekipman"); spend_res({"demir": c_iron, "tas": c_stone})
                        sword_plus += 1; sword_pity = 0; sess_events += 1
                    else:
                        spend_gold(cg * 0.5, "kilic_ekipman"); spend_res({"demir": c_iron * 0.5, "tas": c_stone * 0.5})
                        sword_pity += 1
                    acted = True; continue

            if b["demirci"] >= 1 and gear_tier < 15 and gear_tier < max(1, (han - 6) // 26):
                cg, c_iron, c_stone = gear_tier_cost(gear_tier)
                if gold >= cg and res["demir"] >= c_iron and res["tas"] >= c_stone:
                    spend_gold(cg, "kilic_ekipman"); spend_res({"demir": c_iron, "tas": c_stone})
                    gear_tier += 1; sess_events += 1; acted = True; continue

            if b["demirci"] >= 1 and gear_plus < 20 and gear_plus < max(1, (han - 12) // 30):
                cg, c_iron, c_stone, c_rel, prob = gear_plus_cost(gear_plus)
                if gold >= cg and res["demir"] >= c_iron and res["tas"] >= c_stone and relics >= c_rel:
                    eff_p = min(1.0, prob + 0.10 * gear_pity)
                    if rng.random() < eff_p:
                        spend_gold(cg, "kilic_ekipman"); spend_res({"demir": c_iron, "tas": c_stone})
                        relics -= c_rel; gear_plus += 1; gear_pity = 0; sess_events += 1
                    else:
                        spend_gold(cg * 0.5, "kilic_ekipman"); spend_res({"demir": c_iron * 0.5, "tas": c_stone * 0.5})
                        relics -= c_rel // 2; gear_pity += 1
                    acted = True; continue

            if b["kisla"] >= 1 and warrior_lv < han - 5:
                cg = round(0.10 * HAN_GOLD[han]); gr_c = round(10 * (han ** 1.18))
                ir_c = round(4 * (han ** 1.10)) if han >= 15 else 0
                need_g = cg if han_target is not None else (cg + HAN_GOLD[han])
                if gold >= need_g and res["tahil"] >= gr_c and res["demir"] >= ir_c:
                    spend_gold(cg, "savasci_erzak"); spend_res({"tahil": gr_c, "demir": ir_c})
                    warrior_lv += 1; sess_events += 1; acted = True; continue

            if han_target is None and han < 999:
                need_s = seals_needed(han)
                cg = HAN_GOLD[han]; cr = han_res(han)
                if seals >= need_s and gold >= cg and all(res[k] >= v for k, v in cr.items()):
                    seals -= need_s; spend_gold(cg, "han"); spend_res(cr)
                    han_target = han + 1; han_busy_until = t + HAN_TIME[han]
                    sess_events += 1; acted = True; continue

            if han >= 2:
                i = min(range(FURN_N), key=lambda j: furn[j])
                if furn[i] < han:
                    cg = furn_gold(furn[i]); cr = furn_res(furn[i])
                    need_seals_now = (han_target is None and seals < seals_needed(han))
                    reserve_g = 0.0 if (han_target is not None or need_seals_now) else HAN_GOLD[han]
                    if gold >= cg + reserve_g and all(res[k] >= v for k, v in cr.items()):
                        spend_gold(cg, "mobilya"); spend_res(cr)
                        furn[i] += 1; seals += 1 + furn[i] // 10
                        sess_events += 1; acted = True; continue

            if len(bq) < builders:
                cands = []
                for k in BKEYS:
                    if han < BDEF[k][1]: continue
                    lv = b[k]
                    if lv >= han: continue
                    if any(q[0] == k for q in bq): continue
                    cands.append((0 if lv == 0 else 1, lv, k))
                cands.sort()
                for _, lv, k in cands:
                    cg = b_gold(k, lv); cr = b_res(k, lv)
                    reserve_g = 0.0 if (han_target is not None or lv == 0) else HAN_GOLD[han]
                    if gold >= cg + reserve_g and all(res[kk] >= v for kk, v in cr.items()):
                        spend_gold(cg, "bina"); spend_res(cr)
                        bt = b_time(k, lv)
                        if bt <= 60.0:
                            b[k] += 1
                            if k == "demirci" and b[k] == 1:
                                res["demir"] += 45.0; res_in["demir"] += 45.0
                        else:
                            bq.append((k, t + bt))
                        sess_events += 1; acted = True; break
                if acted: continue

            if wl < min(100, han):
                cg = worker_up_gold(wl) * min(workers, 12)
                w_cost = round(8 * (wl ** 1.25)) if han >= 6 else 0
                reserve_g = 0.0 if han_target is not None else HAN_GOLD[han] * 0.85
                if gold >= cg + reserve_g and res["su"] >= w_cost:
                    spend_gold(cg, "isci")
                    if w_cost > 0: spend_res({"su": w_cost})
                    wl += 1; sess_events += 1; acted = True; continue

            if b["demirci"] >= 1 and han >= 15 and reforge_lv < han:
                cg = round(0.18 * HAN_GOLD[han]); ir_c = round(5 * (han ** 1.12))
                soon = (han_target is not None and (han_busy_until - t) < 8 * 3600.0)
                reserve_g = (HAN_GOLD[han] * 0.75) if (han_target is None or soon) else 0.0
                if gold >= cg + reserve_g and res["demir"] >= ir_c:
                    spend_gold(cg, "kilic_ekipman"); spend_res({"demir": ir_c})
                    reforge_lv += 1; sess_events += 1; acted = True; continue

            if b["kisla"] >= 1 and warrior_lv < han:
                cg = round(0.16 * HAN_GOLD[han]); gr_c = round(10 * (han ** 1.18))
                ir_c = round(4 * (han ** 1.10)) if han >= 15 else 0
                soon = (han_target is not None and (han_busy_until - t) < 8 * 3600.0)
                reserve_g = 0.0 if (warrior_lv < han - 5) else ((HAN_GOLD[han] * 0.80) if (han_target is None or soon) else 0.0)
                if gold >= cg + reserve_g and res["tahil"] >= gr_c and res["demir"] >= ir_c:
                    spend_gold(cg, "savasci_erzak"); spend_res({"tahil": gr_c, "demir": ir_c})
                    warrior_lv += 1; morale_buff = 1.0; sess_events += 1; acted = True; continue

            if b["sur"] >= 1 and fortify_lv < han * 2:
                cg = round(0.20 * HAN_GOLD[han]); st_c = round(8 * (han ** 1.15))
                soon = (han_target is not None and (han_busy_until - t) < 8 * 3600.0)
                reserve_g = (HAN_GOLD[han] * 0.85) if (han_target is None or soon) else 0.0
                if gold >= cg + reserve_g and res["tas"] >= st_c:
                    spend_gold(cg, "sur_ustalik"); spend_res({"tas": st_c})
                    fortify_lv += 1; sess_events += 1; acted = True; continue

            if han >= 100 and mastery_lv < han * 3:
                cg = round(0.22 * HAN_GOLD[han])
                soon = (han_target is not None and (han_busy_until - t) < 8 * 3600.0)
                reserve_g = (HAN_GOLD[han] * 0.85) if (han_target is None or soon) else 0.0
                if gold >= cg + reserve_g:
                    spend_gold(cg, "sur_ustalik"); mastery_lv += 1; sess_events += 1; acted = True; continue

            if han >= 4 and gold > 1.05 * HAN_GOLD[han]:
                cg = round(0.20 * HAN_GOLD[han])
                if gold >= cg:
                    spend_gold(cg, "savasci_erzak")
                    f_c = min(res["balik"], round(5 * (han ** 1.1)))
                    w_c = min(res["su"], round(5 * (han ** 1.1)))
                    g_c = min(res["tahil"], round(5 * (han ** 1.1)))
                    spend_res({"balik": f_c, "su": w_c, "tahil": g_c})
                    morale_buff = 1.0; sess_events += 1; acted = True; continue

            break

        # ---- B. SPEND VIGOR ON 14 MONSTERS, 11 BOSSES & CAMPAIGN (AYRI ARENA!) ----
        sb = 0.0
        if b["kisla"] >= 1:
            tier_b = 0.08 + 0.04 * (han >= 60) + 0.04 * (han >= 150) + 0.04 * (han >= 400)
            sb = tier_b + min(0.08, warrior_lv * 0.0003)
        team, tp = build_team(hl, han, hero_star, skill_lv, sword_plus, gear_tier, gear_plus, sb)

        # Ilk canavar karsilasmalari (14 turun tamami icin gercek savas)
        for m in MONSTERS:
            mid, _, _, _, _, _, flv, mmult, mtag, _, _, _, _ = m
            if mid not in monster_first_win and han >= flv and vigor >= 6.0:
                vigor -= 6.0; vigor_spent_total += 6.0
                mp = REF_TP[flv] * mmult
                win, _ = simulate_battle(team, mp, False, rng, 1.0 + sb, morale_buff, mtag)
                monster_first_win[mid] = 1 if win else 0
                norm_tries += 1
                if win:
                    norm_wins += 1; sess_events += 1

        # Hikaye & Fetih Bosslari
        while boss_idx < len(BOSSES) and han >= BOSSES[boss_idx][1] and vigor >= 10.0:
            bname, blv, bkind, bmult, btag = BOSSES[boss_idx]
            vigor -= 10.0; vigor_spent_total += 10.0
            bp = REF_TP[blv] * bmult
            win, _ = simulate_battle(team, bp, True, rng, 1.0 + sb, morale_buff, btag)
            boss_attempts[bname] = boss_attempts.get(bname, 0) + 1
            if bname not in boss_first_win:
                boss_first_win[bname] = 1 if win else 0
                boss_tp_ratio[bname] = bp / max(1.0, tp)
            if win:
                shards += 12; gems += 80; gems_in += 80
                g_rew = 0.10 * HAN_GOLD[min(999, blv)]
                gold = min(2.2 * HAN_GOLD[han], gold + g_rew); gold_in += g_rew
                boss_idx += 1; sess_events += 1
            else:
                break

        reserve_v = 10.0 if (boss_idx < len(BOSSES) and han >= BOSSES[boss_idx][1]) else 0.0
        avail_v = vigor - reserve_v
        if avail_v >= 6.0:
            n_fights = int(avail_v // 6.6)
            n_norm = max(1, int(n_fights * 0.70))
            n_elit = max(0, n_fights - n_norm)
            spent_v = n_norm * 6.0 + n_elit * 8.0
            if spent_v > avail_v:
                n_elit = max(0, n_elit - 1)
                spent_v = min(avail_v, n_norm * 6.0 + n_elit * 8.0)
            vigor -= spent_v; vigor_spent_total += spent_v

            n_mult = 0.75 if n_slots <= 2 else (0.81 if n_slots == 3 else (0.85 if n_slots == 4 else (0.90 if n_slots == 5 else 0.93)))
            e_mult = n_mult + 0.048
            bp_n = REF_TP[han] * n_mult
            bp_e = REF_TP[han] * e_mult
            p_n = fast_farm_win_prob(tp * morale_buff, bp_n, n_slots)
            p_e = fast_farm_win_prob(tp * morale_buff, bp_e, n_slots)
            nw = sum(1 for _ in range(n_norm) if rng.random() < p_n)
            ew = sum(1 for _ in range(n_elit) if rng.random() < p_e)
            norm_tries += n_norm; norm_wins += nw
            elit_tries += n_elit; elit_wins += ew
            if nw + ew > 0:
                sess_events += 1
            shards += sum(1 for _ in range(nw) if rng.random() < 0.08) + sum(1 for _ in range(ew) if rng.random() < 0.16)
            if han >= 9 and (nw + ew) > 0:
                gain_i = nw * 2.0 * (1.0 + han * 0.08) + ew * 3.5 * (1.0 + han * 0.10)
                res["demir"] += gain_i; res_in["demir"] += gain_i

        # ---- C. SIGIL TOWER (Sv.40+, Kat 1..999 = Sv.40..999 olcekli) ----
        if b["kule"] >= 1 and tower_entries_today > 0:
            while tower_entries_today > 0:
                tower_entries_today -= 1
                nxt_fl = tower_floor + 1
                if nxt_fl > 999: break
                tref = tower_ref_lv(nxt_fl)
                if tref > han:
                    relics += 1 + (tower_floor // 30)
                    sess_events += 1
                    break
                is_tb = (nxt_fl % 10 == 0 or nxt_fl == 999)
                t_slots = unlocked_slot_count(tref)
                tmult = (0.670 if nxt_fl <= 15 else (0.619 if nxt_fl <= 120 else (0.628 if nxt_fl <= 250 else (0.642 if nxt_fl <= 650 else 0.646)))) if is_tb else (0.58 if nxt_fl <= 150 else 0.55)
                t_bp = REF_TP[tref] * tmult
                if is_tb:
                    win, _ = simulate_battle(team, t_bp, True, rng, 1.0 + sb, morale_buff, "zirhli")
                else:
                    win = (rng.random() < fast_farm_win_prob(tp * morale_buff, t_bp, n_slots))
                if nxt_fl in (10, 50, 100, 200, 400, 600, 800, 999):
                    tower_boss_tries[nxt_fl] = tower_boss_tries.get(nxt_fl, 0) + 1
                    if win:
                        tower_boss_wins[nxt_fl] = tower_boss_wins.get(nxt_fl, 0) + 1
                if win:
                    tower_floor = nxt_fl
                    relics += 3 if is_tb else 1
                    if is_tb:
                        shards += 4; gems += 25; gems_in += 25
                    sess_events += 1
                else:
                    break

        # ---- D. REWARDED ADS & GEMS ----
        if han_target is not None and han >= 5 and ads_today > 0:
            rem_min = (han_busy_until - t) / 60.0
            if rem_min > 10.0:
                use_ads = min(ads_today, 2 if profile == "cok_aktif" else 1)
                han_busy_until -= use_ads * AD_MIN * 60.0
                ads_today -= use_ads; ads_total += use_ads; sess_events += 1
                if han_busy_until <= t:
                    nh = han_target; han_target = None
                    on_han_complete(nh, t); sess_events += 1

        if han_target is not None and han >= 8 and gems >= 20.0:
            rem_min = (han_busy_until - t) / 60.0
            spend_g = min(int(gems // 10) * 10, int(rem_min // 60) * 10)
            if spend_g >= 10:
                han_busy_until -= (spend_g / 10.0) * 3600.0
                gems -= spend_g; gems_out += spend_g; sess_events += 1
                if han_busy_until <= t:
                    nh = han_target; han_target = None
                    on_han_complete(nh, t); sess_events += 1

        total_events += sess_events
        if t <= 3600.0:
            first_hour_events += sess_events
        if sess_events == 0:
            dead_sessions += 1

        if han >= 4:
            er = gold / HAN_GOLD[han]
            end_idle_sum += er; end_idle_cnt += 1
            if er > peak_end_idle: peak_end_idle = er

    FISH_FINAL["fish"] = res["balik"]; FISH_FINAL["t"] = t; FISH_FINAL["han"] = han
    return {
        "profile": profile,
        "final_han": han,
        "reach_4_min": reach.get(4, -1.0) / 60.0,
        "lv_day1": max((l for l, rt in reach.items() if rt <= 86400.0), default=1),
        "lv_day7": max((l for l, rt in reach.items() if rt <= 7 * 86400.0), default=1),
        "lv_day30": max((l for l, rt in reach.items() if rt <= 30 * 86400.0), default=1),
        "reach_100_d": reach.get(100, -1.0) / 86400.0,
        "reach_500_d": reach.get(500, -1.0) / 86400.0,
        "reach_999_d": reach.get(999, -1.0) / 86400.0,
        "spend_ratio": gold_out / max(1.0, gold_in),
        "avg_end_idle": end_idle_sum / max(1, end_idle_cnt),
        "peak_end_idle": peak_end_idle,
        "peak_between": peak_between,
        "gold_sinks": {k: v / max(1.0, gold_out) for k, v in gold_sinks.items()},
        "res_spend_ratio": {k: res_out[k] / max(1.0, res_in[k]) for k in res},
        "vigor_util": vigor_spent_total / max(1.0, vigor_regen_total + 120.0),
        "gems_in": gems_in, "gems_out": gems_out, "ads_total": ads_total,
        "hero_star": hero_star, "skill_lv": skill_lv, "sword_plus": sword_plus,
        "gear_tier": gear_tier, "gear_plus": gear_plus,
        "wl": wl, "tower_floor": tower_floor,
        "boss_first_win": boss_first_win, "boss_attempts": boss_attempts,
        "boss_tp_ratio": boss_tp_ratio,
        "monster_first_win": monster_first_win,
        "norm_wr": norm_wins / max(1, norm_tries),
        "elit_wr": elit_wins / max(1, elit_tries),
        "tower_boss_wins": tower_boss_wins, "tower_boss_tries": tower_boss_tries,
        "avg_events_per_session": total_events / max(1, total_sessions),
        "dead_session_rate": dead_sessions / max(1, total_sessions),
        "goal_visibility_rate": goal_visible_sessions / max(1, total_sessions),
        "first_hour_events": first_hour_events,
    }

def run_monte_carlo(n_runs=1000, max_days=1500):
    workers = min(cpu_count(), 8)
    summary = {}
    with Pool(workers) as pool:
        for pi, prof in enumerate(PROFILES.keys()):
            tasks = [(prof, 100000 * (pi + 1) + i, max_days) for i in range(n_runs)]
            res_list = pool.map(run_single, tasks)

            def avg(k): return sum(r[k] for r in res_list) / len(res_list)
            def p95(k):
                vs = sorted(r[k] for r in res_list)
                return vs[min(len(vs) - 1, int(0.95 * len(vs)))]

            boss_wr = {}
            boss_att = {}
            boss_rat = {}
            for bname, _, _, _, _ in BOSSES:
                ws = [r["boss_first_win"][bname] for r in res_list if bname in r["boss_first_win"]]
                ats = [r["boss_attempts"][bname] for r in res_list if bname in r["boss_attempts"]]
                rts = [r["boss_tp_ratio"][bname] for r in res_list if bname in r["boss_tp_ratio"]]
                boss_wr[bname] = round(sum(ws) / max(1, len(ws)), 4)
                boss_att[bname] = round(sum(ats) / max(1, len(ats)), 3)
                boss_rat[bname] = round(sum(rts) / max(1, len(rts)), 3)

            mon_wr = {}
            for m in MONSTERS:
                mid = m[0]
                ws = [r["monster_first_win"][mid] for r in res_list if mid in r["monster_first_win"]]
                mon_wr[mid] = round(sum(ws) / max(1, len(ws)), 4)

            t_wr = {}
            for fl in (10, 50, 100, 200, 400, 600, 800, 999):
                tw = sum(r["tower_boss_wins"].get(fl, 0) for r in res_list)
                tt = sum(r["tower_boss_tries"].get(fl, 0) for r in res_list)
                t_wr[str(fl)] = round(tw / max(1, tt), 4)

            sink_avg = {k: round(sum(r["gold_sinks"][k] for r in res_list) / len(res_list), 4)
                        for k in res_list[0]["gold_sinks"]}
            res_avg = {k: round(sum(r["res_spend_ratio"][k] for r in res_list) / len(res_list), 4)
                       for k in res_list[0]["res_spend_ratio"]}

            summary[prof] = {
                "n_runs": n_runs,
                "reach_999_pct": round(100.0 * sum(1 for r in res_list if r["final_han"] >= 999) / len(res_list), 2),
                "reach_4_min_avg": round(avg("reach_4_min"), 2),
                "lv_day1_avg": round(avg("lv_day1"), 1),
                "lv_day7_avg": round(avg("lv_day7"), 1),
                "lv_day30_avg": round(avg("lv_day30"), 1),
                "reach_100_d_avg": round(avg("reach_100_d"), 1),
                "reach_500_d_avg": round(avg("reach_500_d"), 1),
                "reach_999_d_avg": round(avg("reach_999_d"), 1),
                "reach_999_d_p95": round(p95("reach_999_d"), 1),
                "spend_ratio_avg": round(avg("spend_ratio"), 4),
                "avg_end_idle": round(avg("avg_end_idle"), 3),
                "peak_end_idle_p95": round(p95("peak_end_idle"), 3),
                "peak_between_max": round(max(r["peak_between"] for r in res_list), 3),
                "vigor_util_avg": round(avg("vigor_util"), 4),
                "ads_total_avg": round(avg("ads_total"), 1),
                "gold_sinks": sink_avg,
                "res_spend_ratio": res_avg,
                "norm_wr": round(avg("norm_wr"), 4),
                "elit_wr": round(avg("elit_wr"), 4),
                "boss_first_wr": boss_wr,
                "boss_avg_attempts": boss_att,
                "boss_power_ratio": boss_rat,
                "monster_first_wr": mon_wr,
                "tower_boss_wr": t_wr,
                "avg_events_per_session": round(avg("avg_events_per_session"), 2),
                "dead_session_rate": round(avg("dead_session_rate"), 4),
                "goal_visibility_rate": round(avg("goal_visibility_rate"), 4),
                "first_hour_events_avg": round(avg("first_hour_events"), 1),
            }
    return summary

def export_artifacts(summary: dict, out_dir: str = "/workspace/river-lord-gdd-20261226"):
    with open(f"{out_dir}/balance_summary.json", "w", encoding="utf-8") as f:
        json.dump(summary, f, ensure_ascii=False, indent=2)

    with open(f"{out_dir}/balance_levels.csv", "w", newline="", encoding="utf-8") as f:
        w = csv.writer(f)
        w.writerow(["han_lv", "slots", "han_time_sec", "han_time_hr", "han_gold", "odun", "tas", "balik", "tahil", "su", "demir", "seals", "ref_team_power"])
        for L in range(1, 1000):
            r = han_res(L)
            w.writerow([L, unlocked_slot_count(L), round(HAN_TIME[min(L, 998)], 1), round(HAN_TIME[min(L, 998)] / 3600.0, 3),
                        HAN_GOLD[L], r["odun"], r["tas"], r["balik"], r["tahil"], r["su"], r.get("demir", 0), seals_needed(L), round(REF_TP[L])])

    with open(f"{out_dir}/balance_bosses.csv", "w", newline="", encoding="utf-8") as f:
        w = csv.writer(f)
        w.writerow(["boss", "han_lv", "slots", "ref_team_power", "boss_power", "boss_hp", "boss_atk", "boss_def",
                    "wr_cok_aktif", "wr_aktif", "wr_reklamsiz", "wr_hafif"])
        for bname, blv, _, bmult, _ in BOSSES:
            bp = REF_TP[blv] * bmult
            w.writerow([bname, blv, unlocked_slot_count(blv), round(REF_TP[blv]), round(bp),
                        round(bp * K_HP), round(bp * K_ATK), round(bp * K_DF),
                        summary["cok_aktif"]["boss_first_wr"][bname],
                        summary["aktif"]["boss_first_wr"][bname],
                        summary["reklamsiz"]["boss_first_wr"][bname],
                        summary["hafif"]["boss_first_wr"][bname]])

    with open(f"{out_dir}/balance_monsters.csv", "w", newline="", encoding="utf-8") as f:
        w = csv.writer(f)
        w.writerow(["id", "name_en", "name_tr", "region", "lv_min", "lv_max", "first_lv", "power", "hp", "atk", "def",
                    "weakness", "resist", "arena", "ability", "wr_cok_aktif", "wr_aktif", "wr_reklamsiz", "wr_hafif"])
        for m in MONSTERS:
            mid, nen, ntr, reg, lmin, lmax, flv, mmult, mtag, wk, rs, ar, ab = m
            mp = REF_TP[flv] * mmult
            w.writerow([mid, nen, ntr, reg, lmin, lmax, flv, round(mp), round(mp * K_HP), round(mp * K_ATK), round(mp * K_DF),
                        wk, rs, ar, ab,
                        summary["cok_aktif"]["monster_first_wr"][mid],
                        summary["aktif"]["monster_first_wr"][mid],
                        summary["reklamsiz"]["monster_first_wr"][mid],
                        summary["hafif"]["monster_first_wr"][mid]])



if __name__ == "__main__":
    import sys
    prof = sys.argv[1] if len(sys.argv) > 1 else "aktif"
    seed = int(sys.argv[2]) if len(sys.argv) > 2 else 12345
    out = run_single((prof, seed, 400))
    json.dump({"profile": prof, "seed": seed, "segments": FISH_SEGMENTS, "spend": FISH_SPEND,
               "reward": FISH_REWARD, "final": FISH_FINAL, "summary": {k: out[k] for k in ("final_han", "lv_day1", "lv_day7", "lv_day30")}},
              open(sys.argv[3] if len(sys.argv) > 3 else "fish_trace.json", "w"))
    print("segments", len(FISH_SEGMENTS), "spends", len(FISH_SPEND), "rewards", len(FISH_REWARD), "final", FISH_FINAL)
