#!/usr/bin/env python3
"""
River Lord — Kalici Denge Dogrulama Test Paketi (Tek Komutta Calisir)
Calistirma: python3 /workspace/river-lord-gdd-20261226/balance_tests.py
Tum assert'ler gecerse exit code 0 doner; herhangi bir dengesizlikte hata verir.
Not: Tum sonuclar simulasyonla dogrulanmis tasarimdir; gercek oyuncu verisi degildir.
"""

import sys
import random
import balance_sim as bs

def test_curves_and_formulas():
    # 1. Zaman egrisi kesinlikle monoton (Sv.1..998) ve kirilma yok
    for L in range(1, 998):
        assert bs.HAN_TIME[L + 1] >= bs.HAN_TIME[L], f"Zaman egrisi geriye dustu: Sv.{L}->{L+1}"
        if L >= 10:
            ratio = bs.HAN_TIME[L + 1] / bs.HAN_TIME[L]
            assert ratio <= 1.20, f"Ani sure sicramasi Sv.{L}->{L+1}: {ratio:.3f}x"

    # 2. Altin maliyeti kesinlikle monoton (Sv.1..999)
    for L in range(1, 999):
        assert bs.HAN_GOLD[L + 1] >= bs.HAN_GOLD[L], f"Altin maliyeti geriye dustu: Sv.{L}->{L+1}"

    # 3. Dusman stat bolunmesi guc formuluyle ic tutarli (sapma < %0.1)
    eff = 0.12 * bs.K_HP + 4.0 * bs.K_ATK + 2.5 * bs.K_DF
    assert abs(eff - 1.0) < 0.001, f"Dusman stat formulu tutarsiz: {eff:.4f}"

    # 4. Kurt ailesi yariya indirildi: siradan canavar listesinde en fazla 2 kurt turu var
    wolf_mobs = [m for m in bs.MONSTERS if "wolf" in m[0].lower() or "wolf" in m[1].lower()]
    assert len(wolf_mobs) == 2, f"Kurt turu sayisi 2 olmali (yariya indirilmis), bulunan: {len(wolf_mobs)}"
    assert len(bs.MONSTERS) >= 14, f"En az 14 canavar turu bekleniyor: {len(bs.MONSTERS)}"

    # 5. Her slot acilisinda guc sicramasi sinirli (ani patlama veya duvar yok!)
    slot_bounds = {4: (1.10, 1.45), 15: (1.08, 1.35), 35: (1.06, 1.28), 65: (1.06, 1.26)}
    jumps_str = []
    for ul, (lo, hi) in slot_bounds.items():
        p0, p1 = bs.REF_TP[ul - 1], bs.REF_TP[ul]
        r = p1 / p0
        assert lo <= r <= hi, f"Slot acilis guc sicramasi hedef disi (Sv.{ul-1}->{ul}): {r:.3f}x (hedef {lo}-{hi})"
        jumps_str.append(f"Sv.{ul}:+{(r-1)*100:.1f}%")

    # 6. Nadirlik basina katki araligi (N/R/SR/SSR/UR anlamli ama N/R cop degil!)
    tiers = ["N", "R", "SR", "SSR", "UR"]
    for a, b in zip(tiers, tiers[1:]):
        step = bs.RAR[b] / bs.RAR[a]
        assert 1.07 <= step <= 1.15, f"Nadirlik adimi dengesiz ({a}->{b}): {step:.3f}x"
    assert bs.RAR["UR"] / bs.RAR["N"] <= 1.55, f"UR/N farki asiri: {bs.RAR['UR']/bs.RAR['N']:.2f}x"
    # 4★ N kahraman, 1★ SSR kahramani gecebilmeli -> N/R kahramanlar cop degil!
    n4 = bs.power_of(*bs.hero_stats(40, "N", "Kilic", 4, 4, 6, 1, 2)[:3])
    ssr1 = bs.power_of(*bs.hero_stats(40, "SSR", "Kilic", 1, 4, 6, 1, 2)[:3])
    assert n4 > ssr1, f"4★ N kahraman ({n4:.0f}) 1★ SSR ({ssr1:.0f})'i gecemedi — N/R cop riski!"

    print(f"[PASS] Egriler, 14 canavar (2 kurt), slot sicramalari ({', '.join(jumps_str)}) ve N/R/SR/SSR/UR dengesi dogrulandi.")

def test_team_and_anti_dominant_strategy():
    # 1. Tek bina/kaynak spam'i Han yukseltmesini engeller (coklu kaynak zorunlulugu)
    r10 = bs.han_res(10)
    assert all(r10[k] > 0 for k in ("odun", "tas", "balik", "tahil", "su")), "Sv.10 Han coklu kaynak istemiyor!"

    # 2. Tek super kahraman (sadece Lord) spam'i gercek bossta kazanamaz (< %5 WR)
    rng = random.Random(42)
    solo = (bs.hero_stats(68, "SSR", "Lord", 3, 6, 15, 2, 2),)
    bp68 = bs.REF_TP[68] * 0.625
    solo_wr = sum(1 for _ in range(200) if bs.simulate_battle(solo, bp68, True, rng, 1.12, 1.0, "zirhli")[0]) / 200.0
    assert solo_wr < 0.05, f"Tek kahraman spam'i kazanabiliyor! solo_wr={solo_wr:.2f}"

    # 3. 6 slot dolu ama dusuk gelismis takim vs yuksek gelismis 3'lu takim karsilastirmasi mantikli:
    # Gelistirilmemis 6'li takim (1★, beceri Sv.1, ekipman 0) < yuksek gelismis 3'lu takim (4★, beceri Sv.7, kilic +15, T3/+3)!
    weak6, tp_w6 = bs.build_team(65, 65, star=1, skill_lv=1, w_plus=0, g_tier=0, g_plus=0, soldiers_bonus=0.0)
    strong3_full, _ = bs.build_team(65, 65, star=4, skill_lv=7, w_plus=15, g_tier=3, g_plus=3, soldiers_bonus=0.12)
    strong3 = strong3_full[:3]
    tp_s3 = sum(bs.power_of(u[0], u[1], u[2]) for u in strong3) * 1.12
    assert tp_s3 > tp_w6 * 1.15, f"Yuksek gelismis 3'lu ({tp_s3:.0f}) dusuk gelismis 6'liyi ({tp_w6:.0f}) gecemedi!"

    bp_mid = tp_s3 * 0.72
    wr_w6 = sum(1 for _ in range(200) if bs.simulate_battle(weak6, bp_mid, False, rng, 1.0, 1.0, "zirhli")[0]) / 200.0
    wr_s3 = sum(1 for _ in range(200) if bs.simulate_battle(strong3, bp_mid, False, rng, 1.12, 1.0, "zirhli")[0]) / 200.0
    assert wr_s3 > wr_w6 + 0.15, f"Gelismis 3'lu ({wr_s3:.2f}) gelismemis 6'lidan ({wr_w6:.2f}) belirgin iyi degil!"

    print(f"[PASS] Anti-baskin strateji: Tek Lord WR=%{solo_wr*100:.1f} | Gelismemis 6'li ({tp_w6:.0f}, WR=%{wr_w6*100:.1f}) < Gelismis 3'lu ({tp_s3:.0f}, WR=%{wr_s3*100:.1f}).")

def test_monte_carlo(n_runs=1000):
    summary = bs.run_monte_carlo(n_runs=n_runs)
    bs.export_artifacts(summary)

    for prof, d in summary.items():
        # Ilerleme & Sv.4 ~45 dk hedefi
        assert d["reach_999_pct"] == 100.0, f"{prof} Sv.999'a ulasamayan kosu var: %{d['reach_999_pct']}"
        assert 40.0 <= d["reach_4_min_avg"] <= 48.0, f"{prof} Sv.4 hedef (~45 dk) disi: {d['reach_4_min_avg']} dk"
        assert 65.0 <= d["reach_100_d_avg"] <= 130.0, f"{prof} Sv.100 hedef disi: {d['reach_100_d_avg']} gun"
        assert 880.0 <= d["reach_999_d_avg"] <= 1250.0, f"{prof} Sv.999 hedef disi: {d['reach_999_d_avg']} gun"

        # Altin dengesi (sahte flex_spent = 0, oturumlar arasi birikim <= 2.20x)
        assert d["spend_ratio_avg"] >= 0.985, f"{prof} altin harcama orani dusuk: {d['spend_ratio_avg']}"
        assert d["avg_end_idle"] <= 0.55, f"{prof} oturum sonu ortalama altin yuksek: {d['avg_end_idle']}x"
        assert d["peak_end_idle_p95"] <= 1.30, f"{prof} oturum sonu p95 altin yuksek: {d['peak_end_idle_p95']}x"
        assert d["peak_between_max"] <= 2.21, f"{prof} oturumlar arasi altin birikimi tavan ustu: {d['peak_between_max']}x"

        # 6 kaynagin tamami aktif kullaniliyor
        for rk, rv in d["res_spend_ratio"].items():
            assert rv >= 0.03, f"{prof} olu kaynak tespit edildi ({rk}): {rv}"

        # Vigor kullanimi
        assert d["vigor_util_avg"] >= 0.90, f"{prof} Vigor verimsiz: {d['vigor_util_avg']}"

        # Baglilik & Heyecan Telemetrisi (olu oturum ~%0, hedef gorunurlugu %100, ilk saat odul sikligi)
        assert d["dead_session_rate"] <= 0.02, f"{prof} olu oturum orani yuksek: %{d['dead_session_rate']*100:.2f}"
        assert d["avg_events_per_session"] >= 2.0, f"{prof} oturum basi anlamli olay az: {d['avg_events_per_session']}"
        assert d["goal_visibility_rate"] >= 0.995, f"{prof} hedef gorunurlugu eksik: %{d['goal_visibility_rate']*100:.2f}"
        assert d["first_hour_events_avg"] >= 15.0, f"{prof} ilk saat odul sikligi dusuk: {d['first_hour_events_avg']}"

        # Siradan / Seckin savaslar (yuksek ama %100 degil)
        assert 0.85 <= d["norm_wr"] <= 0.975, f"{prof} normal WR hedef disi: {d['norm_wr']}"
        assert 0.72 <= d["elit_wr"] <= 0.92, f"{prof} seckin WR hedef disi: {d['elit_wr']}"

        # 14 Canavarin tamami icin ilk karsilasma WR (belirgin ama duvar degil, %100 de degil)
        for mid, mwr in d["monster_first_wr"].items():
            assert 0.72 <= mwr <= 0.985, f"{prof} canavar ilk karsilasma WR hedef disi ({mid}): %{mwr*100:.1f}"

        # 11 Hikaye & Fetih Bossu: ilk deneme %60-%85
        for bname, wr in d["boss_first_wr"].items():
            assert 0.60 <= wr <= 0.85, f"{prof} boss WR hedef disi ({bname}): %{wr*100:.1f}"

        # Sigil Tower Aethel Boss Katlari (10..999): %58-%88
        for fl, wr in d["tower_boss_wr"].items():
            assert 0.58 <= wr <= 0.88, f"{prof} Tower Kat {fl} WR hedef disi: %{wr*100:.1f}"

        print(f"[PASS] {prof:10s}: Sv.4={d['reach_4_min_avg']}dk | Sv.100={d['reach_100_d_avg']}g | Sv.999={d['reach_999_d_avg']}g | "
              f"Altin={d['spend_ratio_avg']} (max {d['peak_between_max']}x) | OluOturum=%{d['dead_session_rate']*100:.2f} | "
              f"Boss=[{min(d['boss_first_wr'].values())*100:.1f}%..{max(d['boss_first_wr'].values())*100:.1f}%] | "
              f"Canavar=[{min(d['monster_first_wr'].values())*100:.1f}%..{max(d['monster_first_wr'].values())*100:.1f}%]")

    # Profiller arasi siralama ve reklam adaleti
    d_ca = summary["cok_aktif"]["reach_999_d_avg"]
    d_ak = summary["aktif"]["reach_999_d_avg"]
    d_rk = summary["reklamsiz"]["reach_999_d_avg"]
    d_hf = summary["hafif"]["reach_999_d_avg"]
    assert d_ca < d_ak < d_rk < d_hf, f"Profil siralamasi hatali: {d_ca}, {d_ak}, {d_rk}, {d_hf}"
    assert 910.0 <= d_ak <= 1170.0, f"Aktif Sv.999 hedef (~3 yil) disi: {d_ak} gun"
    ad_gain = (d_rk - d_ak) / d_rk
    assert 0.005 <= ad_gain <= 0.08, f"Reklam hizlandirmasi orantisiz: {ad_gain*100:.2f}%"
    print(f"[PASS] Profil siralamasi ve reklam adaleti dogrulandi (aktif vs reklamsiz farki: %{ad_gain*100:.2f}).")
    print(f"\n=== TUM DENGE TESTLERI BASARIYLA GECTI ({n_runs*4} MONTE CARLO KOSUSU) ===")

if __name__ == "__main__":
    n = int(sys.argv[1]) if len(sys.argv) > 1 else 1000
    test_curves_and_formulas()
    test_team_and_anti_dominant_strategy()
    test_monte_carlo(n_runs=n)
