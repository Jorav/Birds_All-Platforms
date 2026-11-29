using Birds.src.api.contracts;
using LiteNetLib;
using LiteNetLib.Utils;

namespace Birds.src.network.serialization;

public static class PlayerJoinSerialization
{
  public static void PutPlayerJoinRequest(this NetDataWriter writer, PlayerJoinRequest request)
  {
    writer.Put(request.DisplayName);
  }

  public static PlayerJoinRequest GetPlayerJoinRequest(this NetPacketReader reader)
  {
    return new PlayerJoinRequest
    {
      DisplayName = reader.GetString()
    };
  }
}