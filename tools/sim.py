import math, json
A = [(1,5),(2,8),(3,12),(4,600),(5,2700),(6,7200),(7,14400),(8,21600),(10,28800),(12,36000),(15,43200),(20,57600),(25,72000),(30,86400),(40,100800),(50,115200),(60,129600),(75,144000),(100,151200),(130,122400),(170,100800),(220,86400),(300,75600),(450,68400),(650,64800),(998,61200)]
def han_time(L):
    for (a,ta),(b,tb) in zip(A, A[1:]):
        if a <= L <= b:
            f=(L-a)/(b-a)
            return math.exp(math.log(ta)+f*(math.log(tb)-math.log(ta)))
    return A[-1][1]

def inn_income_base(L):
    # altin/saat, mobilya ve isci katkisi dahil beklenen han geliri (tasarim)
    return 70 * L ** 1.22 * (1 + 0.004 * min(L, 300)) * (1 + 0.02 * (min(L, 30) - 1))
def han_gold(L):
    early = {1: 40, 2: 70, 3: 110}.get(L)
    if early: return early
    if L <= 6: return round(110 * 1.5 ** (L - 3))
    hours = han_time(L) / 3600
    return round(0.40 * inn_income_base(L) * max(hours, 0.5))
HAN_RES_BASE = {"odun": 30, "tas": 12, "balik": 20}
EARLY_RES = {1: {"odun": 30, "tas": 0, "balik": 20}, 2: {"odun": 40, "tas": 0, "balik": 30}, 3: {"odun": 70, "tas": 20, "balik": 50}}
def han_res(L):
    if L in EARLY_RES: return dict(EARLY_RES[L])
    return {k: round(v * L**1.35 * (1 + L/300)) for k, v in HAN_RES_BASE.items()}
def seals_needed(L):
    if L < 3: return 0
    return 2 + L // 4

BUILDINGS = [
 ("balikhane", 2, 1.0, "balik", 70, {"odun": 20}),
 ("oduncu",    3, 0.9, "odun",  60, {"odun": 15}),
 ("firin",     5, 0.9, "tahil", 45, {"odun": 20, "tas": 8}),
 ("kuyu",      5, 0.6, "su",    40, {"tas": 15}),
 ("tasocagi",  6, 0.9, "tas",   45, {"odun": 20}),
 ("depo",      7, 0.7, None,     0, {"odun": 25, "tas": 10}),
 ("gozetleme", 8, 0.8, None,     0, {"odun": 25}),
 ("demirci",   9, 1.0, "demir", 20, {"tas": 25, "odun": 15}),
 ("kisla",    10, 1.0, None,     0, {"odun": 25, "tas": 15}),
 ("pazar",    12, 0.8, None,     0, {"odun": 30}),
 ("sur",      14, 1.1, None,     0, {"tas": 30, "odun": 10}),
 ("ahir",     30, 1.0, None,     0, {"odun": 30, "tas": 20}),
 ("kule",     40, 1.0, None,     0, {"tas": 40}),
 ("liman",   100, 1.2, None,     0, {"odun": 40, "tas": 30}),
]
BDEF = {b[0]: b for b in BUILDINGS}
def b_gold(key, L):
    f = BDEF[key][2]
    if L == 0: return round(25 * f)
    return round(max(25 * f, 0.16 * f * han_gold(max(1, L + 1))))
def b_res(key, L):
    return {k: round(v * (L+1)**1.32 * (1 + L/300)) for k, v in BDEF[key][5].items()}
def b_time(key, L):
    if L == 0:
        return 3.0 if BDEF[key][1] <= 6 else 20.0
    return max(3.0, 0.16 * han_time(L))
def slots(bl):
    return 1 + sum(1 for th in (3, 6, 10, 25, 60) if bl >= th)
SLOT_MULT = {0: 0, 1: 1.0, 2: 1.7, 3: 2.15, 4: 2.45, 5: 2.70, 6: 2.90}
def worker_mult(wl): return 1 + 0.04 * (min(wl, 30) - 1)
def blevel_mult(bl): return 1 + 0.12 * (bl - 1)

FURN_N = 12
def furn_gold(f): return round(0.025 * han_gold(max(1, f + 1)) + 8 * (f + 1))
def furn_res(f): return {"odun": round(6 * (f + 1) ** 1.3), "balik": round(4 * (f + 1) ** 1.3)}
def worker_up_gold(wl): return round(0.06 * han_gold(max(3, wl * 3)))
def hero_up_gold(hl): return round(0.05 * han_gold(max(3, hl)))
def weapon_gold(p): return round(0.05 * han_gold(max(3, min(998, 5 * (p + 1)))))

PROFILES = {
 "aktif":  {"logins": [0.0, 1.5, 5.0, 9.0, 13.0], "ads": 6, "stay": 0.6},
 "normal": {"logins": [0.0, 6.0, 12.0], "ads": 2, "stay": 0.33},
 "hafif":  {"logins": [0.0, 10.0], "ads": 0, "stay": 0.25},
}
AD_MIN = 6
OFFLINE_FULL_H = 12
OFFLINE_HALF_H = 12
def offline_factor_hours(gap_h):
    if gap_h <= OFFLINE_FULL_H: return gap_h
    extra = min(gap_h - OFFLINE_FULL_H, OFFLINE_HALF_H)
    return OFFLINE_FULL_H + 0.5 * extra

DAYS = 1250
DT = 60.0

def run(profile, days=DAYS):
    P = PROFILES[profile]
    global TRACE
    TRACE = []
    t = 0.0
    end = days * 86400.0
    han = 1
    b = {k: 0 for k in BDEF}
    furn = [0] * FURN_N
    seals = 0
    gold = 120.0
    res = {"odun": 60.0, "tas": 20.0, "balik": 40.0, "tahil": 0.0, "demir": 0.0, "su": 0.0}
    workers = 1
    wl = 1
    heroes = 1
    hl = 1
    weapon = 0
    han_busy_until = 0.0
    han_target = None
    bq = []
    builders = 1
    gold_in = 0.0; gold_out = 0.0
    reach = {1: 0.0}
    daily = []
    day_gold_in = 0.0; day_gold_out = 0.0
    idle_samples = []
    peak_idle_ratio = 0.0
    peak_between = 0.0
    global PEAKS
    PEAKS = []
    ads_used_total = 0
    flex_spent = [0.0]
    login_times = []
    for d in range(days + 1):
        for h in P["logins"]:
            login_times.append(d * 86400 + h * 3600)
    login_times = sorted(x for x in login_times if x <= end)
    li = 0
    last_login = 0.0
    session_until = -1
    day_idx = 0
    ads_today = P["ads"]
    seal_block = 0; res_block = 0; sessions = 0
    while t < end:
        nt = min(t + DT, end)
        logged = False
        if li < len(login_times) and login_times[li] <= nt:
            nt = login_times[li]; li += 1; logged = True
            session_until = nt + P["stay"] * 3600
        elif t < session_until:
            logged = True
            nt = min(nt, session_until) if session_until > t else nt
        dt = nt - t
        rates = {k: 0.0 for k in res}
        for k, lv in b.items():
            prod = BDEF[k][3]
            if lv >= 1 and prod:
                s = min(slots(lv), workers)
                rates[prod] += BDEF[k][4] * blevel_mult(lv) * SLOT_MULT[s] * worker_mult(wl)
        furn_avg = sum(furn) / FURN_N
        inn_gold_h = 70 * han ** 1.22 * (1 + 0.004 * min(furn_avg, 300)) * (1 + 0.02 * (wl - 1))
        market = 0.25 * inn_gold_h if b["pazar"] >= 1 else 0.0
        tax = 0.0
        if han >= 20:
            tax = 0.30 * inn_gold_h * min(1.0, (han - 19) / 80)
        hours = dt / 3600
        rates["balik"] += 45 * han ** 1.25   # Lord oltasi + kiyi toplama
        rates["odun"] += 45 * han ** 1.25
        rates["tas"] += 12 * han ** 1.25
        for k in res:
            res[k] += rates[k] * hours
        g = (inn_gold_h + market + tax) * hours
        gold += g; gold_in += g; day_gold_in += g
        depo = b["depo"]
        cap = 1500 * (1 + 0.35 * max(0, depo - 1)) * (1 + han ** 1.2) * 2
        for k in res:
            if res[k] > cap: res[k] = cap
        if han_target is not None and nt >= han_busy_until:
            han = han_target; han_target = None
            reach[han] = nt
            if han in (30, 60): builders = builders + 1
        for item in list(bq):
            if nt >= item[1]:
                b[item[0]] += 1
                bq.remove(item)
        peak_between = max(peak_between, gold / max(1, han_gold(han)))
        if gold / max(1, han_gold(han)) > 3 and t > 86400: PEAKS.append((round(t/86400,2), han, round(gold), han_gold(han), han_target))
        t = nt
        if int(t // 86400) > day_idx:
            daily.append({"gun": day_idx + 1, "han": han, "altin": round(gold), "gelir": round(day_gold_in), "gider": round(day_gold_out), "sonraki_maliyet": han_gold(han)})
            day_idx = int(t // 86400)
            day_gold_in = 0.0; day_gold_out = 0.0
            ads_today = P["ads"]
        if not logged:
            continue
        sessions += 1
        gap_h = (t - last_login) / 3600
        new_login = gap_h > P["stay"] + 0.01
        last_login = t
        if not new_login: gap_h = 0
        if gap_h > OFFLINE_FULL_H:
            eff = offline_factor_hours(gap_h)
            loss = 1 - eff / gap_h
            for k in res:
                res[k] = max(0.0, res[k] - loss * rates[k] * gap_h)
            gl = loss * (inn_gold_h + market + tax) * gap_h
            gold = max(0.0, gold - gl); gold_in -= gl; day_gold_in -= gl
        workers = 1 + sum(1 for th in (2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 14, 16, 18, 20, 25, 30, 35, 40, 45, 50, 60, 70, 80, 90, 100) if han >= th)
        heroes = 1 + sum(1 for th in (4, 6, 9, 12, 16, 20, 25, 30, 40, 50, 60, 75, 90, 100) if han >= th)
        for _ in range(600):
            acted = False
            if han >= 2 and (han_target is not None or seals >= seals_needed(han) or True) and seals >= seals_needed(han) + 3:
                i = min(range(FURN_N), key=lambda j: furn[j])
                if furn[i] < han:
                    cg = furn_gold(furn[i]); cr = furn_res(furn[i])
                    hr = han_res(han) if han_target is None else {}
                    if gold >= cg + (han_gold(han) if han_target is None else 0) and all(res[k] >= v + hr.get(k, 0) for k, v in cr.items()):
                        gold -= cg; gold_out += cg; day_gold_out += cg
                        for k, v in cr.items(): res[k] -= v
                        furn[i] += 1; seals += 1 + furn[i] // 10; acted = True
                        continue
            if han >= 2 and seals < seals_needed(han) and han_target is None:
                i = min(range(FURN_N), key=lambda j: furn[j])
                if furn[i] < han:
                    cg = furn_gold(furn[i]); cr = furn_res(furn[i])
                    if gold >= cg and all(res[k] >= v for k, v in cr.items()):
                        gold -= cg; gold_out += cg; day_gold_out += cg
                        for k, v in cr.items(): res[k] -= v
                        furn[i] += 1; seals += 1 + furn[i] // 10
                        continue
            if han_target is None and han < 999:
                if t < 26*3600: TRACE.append((round(t/3600,2), han, round(gold), han_gold(han), seals, seals_needed(han), {k: round(v) for k,v in res.items()}, han_res(han), dict(b)))
                need = seals_needed(han)
                cg = han_gold(han); cr = han_res(han)
                if seals < need:
                    seal_block += 1
                elif gold < cg or any(res.get(k, 0) < v for k, v in cr.items()):
                    res_block += 1
                else:
                    seals -= need
                    gold -= cg; gold_out += cg; day_gold_out += cg
                    for k, v in cr.items(): res[k] -= v
                    han_target = han + 1
                    han_busy_until = t + han_time(han)
                    acted = True
                    continue
            free = builders - len(bq)
            if free > 0:
                cands = []
                for k, lv in b.items():
                    if han < BDEF[k][1]: continue
                    if lv >= han: continue
                    if any(q[0] == k for q in bq): continue
                    cands.append((lv, k))
                cands.sort()
                for lv, k in cands:
                    cg = b_gold(k, lv); cr = b_res(k, lv)
                    hr = han_res(han) if han_target is None else {}
                    if gold >= cg + (han_gold(han) if han_target is None else 0) and all(res.get(kk, 0) >= v + hr.get(kk, 0) for kk, v in cr.items()):
                        gold -= cg; gold_out += cg; day_gold_out += cg
                        for kk, v in cr.items(): res[kk] -= v
                        bq.append((k, t + b_time(k, lv)))
                        acted = True
                        break
                if acted: continue
            if wl < 30 and wl < han:
                cg = worker_up_gold(wl) * workers
                if gold >= cg + han_gold(han) * 0.6:
                    gold -= cg; gold_out += cg; day_gold_out += cg
                    wl += 1; acted = True; continue
            if hl < han:
                cg = hero_up_gold(hl) * heroes
                if gold >= cg + han_gold(han) * 0.6:
                    gold -= cg; gold_out += cg; day_gold_out += cg
                    hl += 1; acted = True; continue
            if weapon < min(200, han) and b["demirci"] >= 1 and han >= 9:
                cg = weapon_gold(weapon)
                if gold >= cg + han_gold(han) * 0.5 and res["demir"] >= weapon * 2:
                    gold -= cg; gold_out += cg; day_gold_out += cg
                    res["demir"] -= weapon * 2
                    weapon += 1; acted = True; continue
            break
        if han_target is not None and ads_today > 0:
            use = min(ads_today, 2)
            ads_today -= use; ads_used_total += use
            han_busy_until -= use * AD_MIN * 60
            if t >= han_busy_until:
                han = han_target; han_target = None
                reach[han] = t
        nxt = han_gold(han)
        if gold > 1.3 * nxt:
            spend = gold - 1.3 * nxt
            gold -= spend; gold_out += spend; day_gold_out += spend
            flex_spent[0] += spend
        ratio = gold / nxt
        idle_samples.append(ratio)
        peak_idle_ratio = max(peak_idle_ratio, ratio)
    print("DBG", profile, "seal", seals, "furn", furn, "res", {k: round(v) for k,v in res.items()}, "gold", round(gold), "han_target", han_target, "bq", bq)
    return {"profile": profile, "reach": reach, "daily": daily, "gold_in": gold_in, "gold_out": gold_out,
            "avg_idle": sum(idle_samples) / max(1, len(idle_samples)), "peak_idle": peak_idle_ratio, "peak_between": peak_between,
            "ads": ads_used_total, "flex": flex_spent[0], "seal_block": seal_block, "res_block": res_block, "sessions": sessions,
            "final": {"han": han, "b": b, "wl": wl, "hl": hl, "weapon": weapon, "gold": gold, "seals": seals, "furn": furn, "workers": workers}}

if __name__ == "__main__":
    out = {}
    for p in PROFILES:
        r = run(p)
        out[p] = r
        print("==", p, "final han", r["final"]["han"], "harcama/gelir", round(r["gold_out"] / r["gold_in"], 3),
              "ort bosta", round(r["avg_idle"], 2), "tepe bosta", round(r["peak_idle"], 2), "reklam", r["ads"], "muhur blok", r["seal_block"], "kaynak blok", r["res_block"])
        for L in [2,3,4,5,6,8,10,15,20,30,40,50,75,100,150,200,300,400,500,600,700,800,900,999]:
            if L in r["reach"]:
                print("  sv", L, "gun", round(r["reach"][L] / 86400, 2))
        print("  final", r["final"])
    json.dump({p: {"reach": {str(k): v for k, v in out[p]["reach"].items()}, "daily": out[p]["daily"]} for p in out}, open("sim_out.json", "w"))
