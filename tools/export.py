import json, sim, combat
out = {"profiles": {}, "curve": [], "costs": [], "combat": []}
for p in sim.PROFILES:
    r = sim.run(p)
    reach = {str(k): round(v/86400, 3) for k, v in r["reach"].items()}
    mins = {}
    for m in [1,5,10,15,20,30,45,60,90,120,180,360,720,1440]:
        lv = max([k for k, v in r["reach"].items() if v <= m*60] or [1])
        mins[str(m)] = lv
    days = {}
    for d in [1,2,3,7,14,30,60,90,120,180,365,500,730,1000,1100]:
        lv = max([k for k, v in r["reach"].items() if v <= d*86400] or [1])
        days[str(d)] = lv
    out["profiles"][p] = {"reach": reach, "minutes": mins, "days": days, "spend_ratio": round(r["gold_out"]/r["gold_in"], 3),
        "avg_idle": round(r["avg_idle"], 2), "peak_session": round(r["peak_idle"], 2), "peak_any": round(r["peak_between"], 2),
        "flex_share": round(r["flex"]/r["gold_in"], 3), "final": r["final"]["han"], "ads": r["ads"]}
for L in range(1, 999):
    out["curve"].append({"L": L, "h": round(sim.han_time(L)/3600, 4)})
for L in [1,2,3,4,5,6,8,10,15,20,30,40,50,75,100,150,200,300,400,500,600,700,800,900,998]:
    out["costs"].append({"L": L, "sure_saat": round(sim.han_time(L)/3600, 3), "altin": sim.han_gold(L), "kaynak": sim.han_res(L), "muhur": sim.seals_needed(L),
        "bina_altin": sim.b_gold("balikhane", L), "bina_saat": round(sim.b_time("balikhane", L)/3600, 3)})
for L in [1,3,4,6,10,18,20,32,40,48,60,68,85,100,150,180,250,320,450,600,750,999]:
    hp, atk, df = combat.hero_stats(L, "SSR", "Lord", combat.expected_star(L))
    out["combat"].append({"L": L, "lord": combat.lord_power(L), "lord_hp": hp, "lord_atk": atk, "lord_def": df, "star": combat.expected_star(L), "weapon": combat.expected_weapon(L), "gear": combat.expected_gear(L),
        "team": combat.team_power(L), "boss": combat.boss_power(L, "boss"), "elite": combat.boss_power(L, "elite"), "normal": combat.boss_power(L, "normal")})
json.dump(out, open("gdd_data.json", "w"), ensure_ascii=False)
for p, v in out["profiles"].items():
    print(p, v["minutes"], v["days"], v["spend_ratio"], v["avg_idle"], v["peak_session"], v["flex_share"])
for c in out["costs"]:
    print(c)
