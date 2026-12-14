using UnityEngine;

namespace Game.Core
{
    public static class Stick
    {
        public static Vector2 Direction(Vector2 delta, float radius)
            => radius > 0 ? Vector2.ClampMagnitude(delta / radius, 1) : Vector2.zero;
    }
}
