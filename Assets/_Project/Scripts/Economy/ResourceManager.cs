using System;
using UnityEngine;
using RiverLord.Core;

namespace RiverLord.Economy
{
    public enum ResourceType
    {
        Gold,
        Wood,
        Stone,
        Food,
        Diamonds,
        ForgeStones,
        HeroShards,
        Fish
    }

    [Serializable]
    public struct ResourceBundle
    {
        public long Gold;
        public long Wood;
        public long Stone;
        public long Food;
        public long Diamonds;
        public long ForgeStones;
        public long HeroShards;
        public long Fish;

        public ResourceBundle(long gold = 0, long wood = 0, long stone = 0, long food = 0,
            long diamonds = 0, long forgeStones = 0, long heroShards = 0, long fish = 0)
        {
            Gold = gold;
            Wood = wood;
            Stone = stone;
            Food = food;
            Diamonds = diamonds;
            ForgeStones = forgeStones;
            HeroShards = heroShards;
            Fish = fish;
        }
    }

    public sealed class ResourceManager : MonoBehaviour
    {
        private RiverLordSaveData _save;
        private float _productionTickAccumulator;

        private float _goldCarry;
        private float _woodCarry;
        private float _stoneCarry;
        private float _foodCarry;

        public void SyncFromSave(RiverLordSaveData save)
        {
            _save = save;
            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
            {
                long val = Get(type);
                GameEvents.RaiseResourceChanged(type, val, val);
            }
        }

        private void Update()
        {
            if (_save == null || GameManager.Instance == null) return;
            _productionTickAccumulator += Time.deltaTime;
            if (_productionTickAccumulator < 1f) return;

            float dt = _productionTickAccumulator;
            _productionTickAccumulator = 0f;

            var bMgr = GameManager.Instance.Buildings;
            var rMgr = GameManager.Instance.Research;
            if (bMgr == null) return;

            float mult = rMgr != null ? rMgr.GetProductionMultiplier() : 1f;
            var perMin = bMgr.GetTotalProductionPerMinute(mult);

            _goldCarry += (perMin.gold / 60f) * dt;
            _woodCarry += (perMin.wood / 60f) * dt;
            _stoneCarry += (perMin.stone / 60f) * dt;
            _foodCarry += (perMin.food / 60f) * dt;

            FlushCarry(ResourceType.Gold, ref _goldCarry);
            FlushCarry(ResourceType.Wood, ref _woodCarry);
            FlushCarry(ResourceType.Stone, ref _stoneCarry);
            FlushCarry(ResourceType.Food, ref _foodCarry);
        }

        private void FlushCarry(ResourceType type, ref float carry)
        {
            if (carry >= 1f)
            {
                long whole = (long)Mathf.Floor(carry);
                carry -= whole;
                Add(type, whole);
            }
        }

        public long Get(ResourceType type)
        {
            if (_save == null) return 0;
            return type switch
            {
                ResourceType.Gold => _save.Gold,
                ResourceType.Wood => _save.Wood,
                ResourceType.Stone => _save.Stone,
                ResourceType.Food => _save.Food,
                ResourceType.Diamonds => _save.Diamonds,
                ResourceType.ForgeStones => _save.ForgeStones,
                ResourceType.HeroShards => _save.HeroShards,
                ResourceType.Fish => _save.Fish,
                _ => 0
            };
        }

        public void Add(ResourceType type, long amount)
        {
            if (_save == null || amount == 0) return;
            long oldVal = Get(type);
            long newVal = Math.Max(0, oldVal + amount);
            if (type == ResourceType.Fish && amount > 0)
            {
                long cap = RiverLord.Economy.FishLoop.StorageCap(RiverLord.Economy.FishLoop.InnLevel(_save), RiverLord.Economy.FishLoop.StorehouseLevel(_save));
                if (oldVal >= cap) return;
                newVal = Math.Min(newVal, cap);
            }
            SetInternal(type, newVal);
            GameEvents.RaiseResourceChanged(type, oldVal, newVal);
        }

        public void AddBundle(ResourceBundle bundle)
        {
            if (bundle.Gold != 0) Add(ResourceType.Gold, bundle.Gold);
            if (bundle.Wood != 0) Add(ResourceType.Wood, bundle.Wood);
            if (bundle.Stone != 0) Add(ResourceType.Stone, bundle.Stone);
            if (bundle.Food != 0) Add(ResourceType.Food, bundle.Food);
            if (bundle.Diamonds != 0) Add(ResourceType.Diamonds, bundle.Diamonds);
            if (bundle.ForgeStones != 0) Add(ResourceType.ForgeStones, bundle.ForgeStones);
            if (bundle.HeroShards != 0) Add(ResourceType.HeroShards, bundle.HeroShards);
            if (bundle.Fish != 0) Add(ResourceType.Fish, bundle.Fish);
        }

        public bool CanAfford(ResourceBundle cost)
        {
            return Get(ResourceType.Gold) >= cost.Gold
                && Get(ResourceType.Wood) >= cost.Wood
                && Get(ResourceType.Stone) >= cost.Stone
                && Get(ResourceType.Food) >= cost.Food
                && Get(ResourceType.Diamonds) >= cost.Diamonds
                && Get(ResourceType.ForgeStones) >= cost.ForgeStones
                && Get(ResourceType.HeroShards) >= cost.HeroShards
                && Get(ResourceType.Fish) >= cost.Fish;
        }

        public bool TrySpend(ResourceBundle cost)
        {
            if (!CanAfford(cost)) return false;
            if (cost.Gold > 0) Add(ResourceType.Gold, -cost.Gold);
            if (cost.Wood > 0) Add(ResourceType.Wood, -cost.Wood);
            if (cost.Stone > 0) Add(ResourceType.Stone, -cost.Stone);
            if (cost.Food > 0) Add(ResourceType.Food, -cost.Food);
            if (cost.Diamonds > 0) Add(ResourceType.Diamonds, -cost.Diamonds);
            if (cost.ForgeStones > 0) Add(ResourceType.ForgeStones, -cost.ForgeStones);
            if (cost.HeroShards > 0) Add(ResourceType.HeroShards, -cost.HeroShards);
            if (cost.Fish > 0) Add(ResourceType.Fish, -cost.Fish);
            return true;
        }

        public bool TrySpendSingle(ResourceType type, long amount)
        {
            if (amount <= 0) return true;
            if (Get(type) < amount) return false;
            Add(type, -amount);
            return true;
        }

        public static string FormatCompact(long value)
        {
            if (value >= 1_000_000_000) return $"{value / 1_000_000_000.0:0.0}B";
            if (value >= 1_000_000) return $"{value / 1_000_000.0:0.0}M";
            if (value >= 10_000) return $"{value / 1_000.0:0.0}K";
            return value.ToString("N0");
        }

        private void SetInternal(ResourceType type, long value)
        {
            switch (type)
            {
                case ResourceType.Gold: _save.Gold = value; break;
                case ResourceType.Wood: _save.Wood = value; break;
                case ResourceType.Stone: _save.Stone = value; break;
                case ResourceType.Food: _save.Food = value; break;
                case ResourceType.Diamonds: _save.Diamonds = value; break;
                case ResourceType.ForgeStones: _save.ForgeStones = value; break;
                case ResourceType.HeroShards: _save.HeroShards = value; break;
                case ResourceType.Fish: _save.Fish = value; break;
            }
        }
    }
}
