using Birds.src.api.contracts;
using LiteNetLib;
using LiteNetLib.Utils;

namespace Birds.src.network.serialization;

public static class WorldSnapshotSerialization
{
  public static void PutWorldSnapshotMessage(this NetDataWriter writer, WorldSnapshotMessage snapshot)
  {
    writer.Put(snapshot.Tick);
    writer.PutControllerSpawnMessage(snapshot.OwnController);

    writer.Put(snapshot.Controllers.Count);
    foreach (var controller in snapshot.Controllers)
    {
      writer.PutControllerSpawnMessage(controller);
    }
  }

  public static WorldSnapshotMessage GetWorldSnapshotMessage(this NetPacketReader reader)
  {
    var snapshot = new WorldSnapshotMessage
    {
      Tick = reader.GetLong(),
      OwnController = reader.GetControllerSpawnMessage()
    };

    int controllerCount = reader.GetInt();
    for (int index = 0; index < controllerCount; index++)
    {
      snapshot.Controllers.Add(reader.GetControllerSpawnMessage());
    }

    return snapshot;
  }
}