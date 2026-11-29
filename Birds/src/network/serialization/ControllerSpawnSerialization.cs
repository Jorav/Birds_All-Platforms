using Birds.src.api.contracts;
using Birds.src.utility;
using LiteNetLib;
using LiteNetLib.Utils;

namespace Birds.src.network.serialization;

public static class ControllerSpawnSerialization
{
  public static void PutControllerSpawnMessage(this NetDataWriter writer, ControllerSpawnMessage message)
  {
    writer.Put(message.Id);
    writer.Put((int)message.ControllerType);
    writer.PutVector2(message.Position);

    writer.Put(message.OwnerId != null);
    if (message.OwnerId != null)
    {
      writer.Put(message.OwnerId);
    }

    writer.Put(message.DirectEntities.Count);
    foreach (var entity in message.DirectEntities)
    {
      writer.PutEntitySpawnData(entity);
    }

    writer.Put(message.Composites.Count);
    foreach (var composite in message.Composites)
    {
      writer.PutCompositeSpawnData(composite);
    }
  }

  public static ControllerSpawnMessage GetControllerSpawnMessage(this NetPacketReader reader)
  {
    var message = new ControllerSpawnMessage
    {
      Id = reader.GetString(),
      ControllerType = (ID_CONTROLLER)reader.GetInt(),
      Position = reader.GetVector2()
    };

    if (reader.GetBool())
    {
      message.OwnerId = reader.GetString();
    }

    int directEntityCount = reader.GetInt();
    for (int index = 0; index < directEntityCount; index++)
    {
      message.DirectEntities.Add(reader.GetEntitySpawnData());
    }

    int compositeCount = reader.GetInt();
    for (int index = 0; index < compositeCount; index++)
    {
      message.Composites.Add(reader.GetCompositeSpawnData());
    }

    return message;
  }
}