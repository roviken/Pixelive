using System;

namespace Pixelive
{
    public struct PixeliveTownStride
    {
        public float Distance { get; private set; }

        // One cycle per 0.8 projected units. A reversal changes facing but keeps phase.
        public int Advance(bool moving, float projectedTravel)
        {
            if (!moving)
            {
                Distance = 0f;
                return -1;
            }
            Distance = (Distance + projectedTravel) % 0.8f;
            return Math.Min(3, (int)(Distance / 0.2f));
        }

        // At contact, the leading boot is nearer for south-facing poses.
        public static int NearSide(int dir, int swing)
        {
            return dir < 2 ? swing : -swing;
        }
    }
}
