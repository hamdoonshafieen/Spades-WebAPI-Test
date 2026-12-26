using UnityEngine;

namespace Spades.Runtime
{
    /// <summary>Places cards in local canvas units. Seats run bottom, left, top, right.</summary>
    internal static class CardLayout
    {
        // Reserve room for the outer cards. Cap spacing so short hands stay together.
        internal static Vector2 HandPosition(int index, int count, float width, out float rotation)
        {
            // Normalize the fan from -1 to +1 and center a lone card.
            float t = count > 1 ? 2f * index / (count - 1) - 1f : 0f;
            float span = Mathf.Min(88f * (count - 1), Mathf.Max(320f, width - 184f));
            rotation = -10f * t;
            return new Vector2(t * span * 0.5f, -34f * t * t);
        }

        internal static Vector2 GetTrickSlotOffset(int seat)
        {
            return seat switch
            {
                0 => new Vector2(0f, -86f),
                1 => new Vector2(-115f, 10f),
                2 => new Vector2(0f, 100f),
                3 => new Vector2(115f, 10f),
                _ => Vector2.zero
            };
        }

        internal static float GetTrickSlotRotation(int seat)
        {
            return seat switch
            {
                0 => -2f,
                1 => 8f,
                2 => 3f,
                3 => -7f,
                _ => 0f
            };
        }
    }
}
