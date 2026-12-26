using System;
using System.Collections.Generic;
namespace UnityEngine {
  public class TextAsset { public string text; }
  public static class Resources { public static T Load<T>(string p) where T : class => null; }
  public class MonoBehaviour {}
  public static class JsonUtility { public static T FromJson<T>(string s) => default; }
  public static class Time { public static float deltaTime => 0f; }
}
namespace RiverLord.Core {
  public sealed class Res { public void Add(RiverLord.Economy.ResourceType t, long v) {} }
  public sealed class SaveManager { public static SaveManager Instance => null; public RiverLordSaveData Data => null; }
  [Serializable] public sealed class BuildingSaveEntry { public string Id; public int Level = 1; public int AssignedWorkers = 1; }
  public sealed class RiverLordSaveData {
    public List<BuildingSaveEntry> Buildings = new List<BuildingSaveEntry>();
    public long Fish = 50; public bool FishInitialized; public double FishFraction; public int WorkerLevel = 1; public long Gold;
  }
  public static class GameEvents { public static void RaiseResourceChanged(RiverLord.Economy.ResourceType t, long a, long b) {} }
  public sealed class GameManager { public static GameManager Instance => null; public Res Resources = new Res(); }
}
namespace RiverLord.Economy { public enum ResourceType { Fish, Gold } }
