using System;
namespace G02
{
    // Portable, restorable demo RNG; never used for room credentials.
    public sealed class StableRandom
    {
        public uint State;
        public StableRandom(int seed) { State=unchecked((uint)seed)+1; if(State==0)State=1; }
        public int Next(int max) { if(max<=0)throw new ArgumentOutOfRangeException("max");return (int)(NextDouble()*max); }
        public double NextDouble() { uint x=State; x^=x<<13;x^=x>>17;x^=x<<5;State=x;return x/4294967296.0; }
    }
    public enum BotDifficulty { Easy, Normal, Hard }
}
