using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using RiverLord.Core;
using RiverLord.Economy;

static class Replay {
  static double Stock(RiverLordSaveData s) => s.Fish + s.FishFraction;
  static void SetStock(RiverLordSaveData s, double v) {
    if (v < 0) v = 0;
    s.Fish = (long)Math.Floor(v + 1e-9);
    s.FishFraction = Math.Max(0, v - s.Fish);
  }
  static int Main(string[] args) {
    var data = JsonSerializer.Deserialize<FishLoopData>(File.ReadAllText(args[0]), new JsonSerializerOptions { IncludeFields = true });
    FishLoop.OverrideDataForTests(data);
    using var doc = JsonDocument.Parse(File.ReadAllText(args[1]));
    var segs = doc.RootElement.GetProperty("segments");
    var save = new RiverLordSaveData();
    FishLoop.EnsureSave(save);
    int[] days = {1,7,30,90,365};
    var csProdAt = new Dictionary<int,double>(); var pyProdAt = new Dictionary<int,double>();
    var csStockAt = new Dictionary<int,double>(); var pyStockAt = new Dictionary<int,double>();
    double csProd = 0, pyProd = 0, prevAfter = 50.0, pyStock = 50.0;
    bool first = true;
    foreach (var s in segs.EnumerateArray()) {
      double t0 = s.GetProperty("t0").GetDouble(), t1 = s.GetProperty("t1").GetDouble();
      double before = s.GetProperty("fish_before").GetDouble(), after = s.GetProperty("fish_after").GetDouble();
      double net = (first ? before - 50.0 : before - prevAfter);
      first = false;
      // events at t0: snapshot days with t0 <= T < t1 see post-event, pre-production state
      SetStock(save, Stock(save) + net);
      pyStock = before;
      foreach (int d in days) {
        double T = d * 86400.0;
        if (t0 <= T && T < t1 && !csStockAt.ContainsKey(d)) {
          csStockAt[d] = Stock(save); pyStockAt[d] = pyStock; csProdAt[d] = csProd; pyProdAt[d] = pyProd;
        }
      }
      int han = s.GetProperty("han").GetInt32(), fl = s.GetProperty("fishery").GetInt32();
      int workers = s.GetProperty("workers").GetInt32(), wl = s.GetProperty("wl").GetInt32(), depo = s.GetProperty("depo").GetInt32();
      save.WorkerLevel = wl;
      save.Buildings = new List<BuildingSaveEntry> {
        new BuildingSaveEntry{ Id="riverhold_inn", Level=han },
        new BuildingSaveEntry{ Id="driftnet_fishery", Level=fl, AssignedWorkers=workers },
        new BuildingSaveEntry{ Id="storehouse", Level=depo },
      };
      double eff = s.GetProperty("eff_h").GetDouble();
      double cur = Stock(save);
      double gain = FishLoop.TotalFishPerHour(save) * eff;
      double cap = FishLoop.StorageCap(han, depo);
      csProd += cur >= cap ? 0 : Math.Min(cap, cur + gain) - cur;
      FishLoop.Produce(save, eff * 3600.0);
      pyProd += after - before;
      prevAfter = after;
      foreach (int d in days) {
        double T = d * 86400.0;
        if (Math.Abs(t1 - T) < 1e-6 && !csStockAt.ContainsKey(d)) {
          csStockAt[d] = Stock(save); pyStockAt[d] = after; csProdAt[d] = csProd; pyProdAt[d] = pyProd;
        }
      }
    }
    Console.WriteLine("day\tpy_produced\tcs_produced\tdiff%\tpy_stock\tcs_stock\tstock_diff%");
    foreach (int d in days) {
      double py = pyProdAt[d], cs = csProdAt[d], ps = pyStockAt[d], ss = csStockAt[d];
      Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0}\t{1:F2}\t{2:F2}\t{3:F4}\t{4:F2}\t{5:F2}\t{6:F4}", d, py, cs, 100*(cs-py)/py, ps, ss, 100*(ss-ps)/ps));
    }
    return 0;
  }
}
