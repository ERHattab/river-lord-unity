using System.Collections.Generic;
using UnityEngine;
using RiverLord.Characters;

namespace RiverLord.World
{
    /// <summary>
    /// Keeps the village alive: villagers walking loops, workers gathering, horses in the stable yard.
    /// </summary>
    public sealed class VillageLifeDirector : MonoBehaviour
    {
        private readonly List<Walker> _walkers = new List<Walker>();

        private sealed class Walker
        {
            public CharacterRig rig;
            public Vector3[] path;
            public int index;
            public float speed;
        }

        public void Populate(Transform worldRoot)
        {
            SpawnWalker(worldRoot, "villager", new[]
            {
                new Vector3(-6f, 0f, -3f), new Vector3(-2f, 0f, -6f), new Vector3(3f, 0f, -4f), new Vector3(1f, 0f, -1f)
            }, 1.35f);
            SpawnWalker(worldRoot, "villager", new[]
            {
                new Vector3(7f, 0f, -3f), new Vector3(4f, 0f, -8f), new Vector3(-1f, 0f, -9f), new Vector3(5f, 0f, -5f)
            }, 1.2f);
            SpawnWalker(worldRoot, "mira", new[]
            {
                new Vector3(-9f, 0f, -2f), new Vector3(-7f, 0f, 1f), new Vector3(-4f, 0f, -1f)
            }, 1.15f);

            var workerA = ProceduralCharacterFactory.Spawn(worldRoot, "worker", new Vector3(-7.2f, 0f, 3.6f));
            workerA.animator?.PlayGather();
            var workerB = ProceduralCharacterFactory.Spawn(worldRoot, "worker", new Vector3(6.4f, 0f, 4.4f));
            workerB.animator?.PlayGather();

            var lordHorse = HorseFactory.Spawn(worldRoot, "Warhorse_Lord", new Vector3(-12.2f, 0f, -7.2f), new Color(0.28f, 0.18f, 0.12f), true, "lord");
            lordHorse.moving = false;
            var supply = HorseFactory.Spawn(worldRoot, "SupplyHorse", new Vector3(-14.4f, 0f, -6.4f), new Color(0.50f, 0.36f, 0.22f), false, "donkey");
            supply.moving = false;
            var cavalry = HorseFactory.Spawn(worldRoot, "CavalryHorse", new Vector3(12.5f, 0f, -8.5f), new Color(0.40f, 0.30f, 0.20f), true, "alparslan");
            cavalry.moving = false;
            var brown = HorseFactory.Spawn(worldRoot, "Warhorse_Brown", new Vector3(-11.0f, 0f, -9.0f), new Color(0.40f, 0.30f, 0.20f), true, "patrol");
            brown.moving = false;

            ProceduralCharacterFactory.Spawn(worldRoot, "char_female_casual", new Vector3(-5.6f, 0f, -5.4f));
            ProceduralCharacterFactory.Spawn(worldRoot, "char_female_dress", new Vector3(-4.2f, 0f, -6.6f));
            ProceduralCharacterFactory.Spawn(worldRoot, "char_male_shirt", new Vector3(5.8f, 0f, -5.8f));
            ProceduralCharacterFactory.Spawn(worldRoot, "char_male_long", new Vector3(6.6f, 0f, -7.2f));
            ProceduralCharacterFactory.Spawn(worldRoot, "warrior_cc0", new Vector3(1.2f, 0f, -9.6f));
        }

        public void SetRaidPanic(bool panic)
        {
            for (int i = 0; i < _walkers.Count; i++)
            {
                var w = _walkers[i];
                if (w?.rig?.animator == null) continue;
                if (panic) w.rig.animator.PlayFlee();
                else w.rig.animator.SetLocomotion(w.speed);
                w.speed = panic ? 3.6f : 1.25f;
            }
        }

        private void SpawnWalker(Transform parent, string id, Vector3[] path, float speed)
        {
            var rig = ProceduralCharacterFactory.Spawn(parent, id, path[0]);
            _walkers.Add(new Walker { rig = rig, path = path, index = 1, speed = speed });
        }

        private void Update()
        {
            for (int i = 0; i < _walkers.Count; i++)
            {
                var w = _walkers[i];
                if (w?.rig == null || w.path == null || w.path.Length == 0) continue;
                Vector3 target = w.path[w.index];
                Vector3 pos = w.rig.transform.position;
                Vector3 next = WalkableBounds.ClampToWalkable(Vector3.MoveTowards(pos, target, w.speed * Time.deltaTime));
                Vector3 delta = next - pos;
                w.rig.transform.position = next;
                if (delta.sqrMagnitude > 0.0001f)
                {
                    w.rig.transform.rotation = Quaternion.Slerp(w.rig.transform.rotation, Quaternion.LookRotation(delta.normalized), Time.deltaTime * 6f);
                }
                w.rig.animator?.SetLocomotion(w.speed);
                if (w.rig.mount != null) w.rig.mount.moving = true;
                if ((next - target).sqrMagnitude < 0.04f)
                {
                    w.index = (w.index + 1) % w.path.Length;
                }
            }
        }
    }
}
