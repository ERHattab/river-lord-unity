using UnityEngine;

namespace RiverLord.World
{
    /// <summary>
    /// Dry-ground walk limits for the riverside valley. The water strip is off-limits
    /// except on the bridge deck, and boss combat stays on the north arena bank.
    /// </summary>
    public static class WalkableBounds
    {
        public const float RiverSouthEdge = 6.35f;
        public const float RiverNorthEdge = 13.70f;
        public const float BridgeHalfWidth = 1.55f;
        public const float NorthBankMinZ = 14.15f;
        public const float ArenaMinX = -8.5f;
        public const float ArenaMaxX = 8.5f;
        public const float ArenaMaxZ = 22.8f;

        public static bool IsRiverStrip(Vector3 position)
        {
            return position.z > RiverSouthEdge && position.z < RiverNorthEdge;
        }

        public static bool IsOnBridge(Vector3 position)
        {
            return IsRiverStrip(position) && Mathf.Abs(position.x) <= BridgeHalfWidth;
        }

        public static bool IsOnWater(Vector3 position)
        {
            return IsRiverStrip(position) && Mathf.Abs(position.x) > BridgeHalfWidth;
        }

        public static Vector3 ClampToWalkable(Vector3 position)
        {
            if (!IsOnWater(position))
            {
                if (IsOnBridge(position))
                {
                    position.x = Mathf.Clamp(position.x, -BridgeHalfWidth, BridgeHalfWidth);
                }
                return position;
            }

            if (Mathf.Abs(position.x) <= BridgeHalfWidth + 0.55f)
            {
                position.x = Mathf.Clamp(position.x, -BridgeHalfWidth, BridgeHalfWidth);
                return position;
            }

            float toSouth = position.z - RiverSouthEdge;
            float toNorth = RiverNorthEdge - position.z;
            position.z = toSouth <= toNorth ? RiverSouthEdge - 0.08f : RiverNorthEdge + 0.08f;
            return position;
        }

        public static Vector3 ClampToArena(Vector3 position)
        {
            position.x = Mathf.Clamp(position.x, ArenaMinX, ArenaMaxX);
            position.z = Mathf.Clamp(position.z, NorthBankMinZ, ArenaMaxZ);
            return ClampToWalkable(position);
        }
    }

    /// <summary>
    /// Late-applied clamp so joystick dashes, AI steps, hit recoil, and cutscene lerps
    /// never leave a character standing on the river.
    /// </summary>
    public sealed class WalkClamp : MonoBehaviour
    {
        public bool ArenaOnly;

        private void LateUpdate()
        {
            Vector3 pos = transform.position;
            Vector3 clamped = ArenaOnly ? WalkableBounds.ClampToArena(pos) : WalkableBounds.ClampToWalkable(pos);
            clamped.y = pos.y;
            transform.position = clamped;
        }
    }
}
