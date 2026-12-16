namespace LastStand.Core.Math
{
    /// <summary>Axis-aligned rectangle, used for the camera view in spawn checks.</summary>
    public readonly struct Rect2
    {
        public readonly Float2 Min;
        public readonly Float2 Max;

        public Rect2(Float2 min, Float2 max)
        {
            Min = min;
            Max = max;
        }

        public static Rect2 FromCenter(Float2 center, Float2 size) =>
            new Rect2(center - size * 0.5f, center + size * 0.5f);

        public Float2 Center => (Min + Max) * 0.5f;
        public Float2 Size => Max - Min;

        public bool Contains(Float2 p) => p.X >= Min.X && p.X <= Max.X && p.Y >= Min.Y && p.Y <= Max.Y;

        public Rect2 Expanded(float margin) =>
            new Rect2(Min - new Float2(margin, margin), Max + new Float2(margin, margin));
    }
}
