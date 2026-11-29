using LiteNetLib;
using LiteNetLib.Utils;
using Microsoft.Xna.Framework;

namespace Birds.src.network.serialization;

public static class VectorSerialization
{
  public static void PutVector2(this NetDataWriter writer, Vector2 vector)
  {
    writer.Put(vector.X);
    writer.Put(vector.Y);
  }

  public static Vector2 GetVector2(this NetPacketReader reader)
  {
    float x = reader.GetFloat();
    float y = reader.GetFloat();
    return new Vector2(x, y);
  }
}