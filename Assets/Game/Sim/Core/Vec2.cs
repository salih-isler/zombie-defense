using System;
using Newtonsoft.Json;

namespace ZombieDefense.Sim
{
    /// <summary>Zemin düzleminde konum, metre. X doğu, Y kuzey.</summary>
    [JsonObject(MemberSerialization.OptIn)]
    public struct Vec2
    {
        [JsonProperty] public float X;
        [JsonProperty] public float Y;
        public Vec2(float x, float y) { X = x; Y = y; }

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float k) => new Vec2(a.X * k, a.Y * k);

        public float LengthSq => X * X + Y * Y;
        public float Length => (float)Math.Sqrt(LengthSq);
        public Vec2 Normalized { get { float l = Length; return l > 1e-6f ? this * (1f / l) : new Vec2(0, 0); } }
        public static float Distance(Vec2 a, Vec2 b) => (a - b).Length;
        public static float DistanceSq(Vec2 a, Vec2 b) => (a - b).LengthSq;
        public override string ToString() => $"({X:0.0}, {Y:0.0})";
    }
}
