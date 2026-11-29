using Microsoft.Xna.Framework;
using System;

namespace Birds.src.utility;

public static class SimClock
{
  [ThreadStatic] public static long Tick;
}

/// <summary>
/// Stateless, thread-safe, deterministic "random" values derived from (tick, ids, salt).
/// Replaces System.Random in simulation code.
/// </summary>
public static class SimRandom
{
  /// <summary>Stable across processes (string.GetHashCode is not).</summary>
  public static int HashId(string id)
  {
    if (id == null) return 0;
    uint h = 2166136261;
    foreach (char c in id)
    {
      h ^= c;
      h *= 16777619;
    }
    return (int)h;
  }

  public static float Float01(long tick, int a, int b, int salt = 0)
  {
    ulong x = (ulong)tick * 0x9E3779B97F4A7C15UL;
    x ^= (uint)a * 0xBF58476D1CE4E5B9UL;
    x ^= (uint)b * 0x94D049BB133111EBUL;
    x ^= (uint)salt * 0xD6E8FEB86659FD93UL;
    x ^= x >> 30; x *= 0xBF58476D1CE4E5B9UL;
    x ^= x >> 27; x *= 0x94D049BB133111EBUL;
    x ^= x >> 31;
    return (x >> 40) / 16777216f;
  }

  public static float Angle(long tick, int a, int b, int salt = 0)
      => Float01(tick, a, b, salt) * MathHelper.TwoPi;
}
