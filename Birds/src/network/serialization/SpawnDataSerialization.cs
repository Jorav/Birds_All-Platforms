using Birds.src.api.contracts;
using Birds.src.containers.composite.blueprints.parts;
using Birds.src.utility;
using LiteNetLib;
using LiteNetLib.Utils;

namespace Birds.src.network.serialization;

public static class SpawnDataSerialization
{
  public static void PutEntitySpawnData(this NetDataWriter writer, EntitySpawnData entity)
  {
    writer.Put(entity.Id);
    writer.Put((int)entity.EntityType);
    writer.PutVector2(entity.Position);
    writer.PutVector2(entity.Velocity);
    writer.Put(entity.Rotation);
  }

  public static EntitySpawnData GetEntitySpawnData(this NetPacketReader reader)
  {
    return new EntitySpawnData
    {
      Id = reader.GetString(),
      EntityType = (ID_ENTITY)reader.GetInt(),
      Position = reader.GetVector2(),
      Velocity = reader.GetVector2(),
      Rotation = reader.GetFloat()
    };
  }

  public static void PutCompositeSpawnData(this NetDataWriter writer, CompositeSpawnData composite)
  {
    writer.Put(composite.Id);
    writer.PutVector2(composite.SpawnPosition);

    writer.Put(composite.Entities.Count);
    foreach (var entity in composite.Entities)
    {
      writer.Put(entity.Id);
      writer.Put((int)entity.EntityType);
    }

    writer.Put(composite.Connections.Count);
    foreach (var connection in composite.Connections)
    {
      writer.Put(connection.EntityId1);
      writer.Put(connection.EntityId2);
      writer.Put(connection.LinkIndex1);
      writer.Put(connection.LinkIndex2);
    }

    writer.Put(composite.ServerEntityIdByBlueprintIndex.Count);
    foreach (var pair in composite.ServerEntityIdByBlueprintIndex)
    {
      writer.Put(pair.Key);
      writer.Put(pair.Value);
    }
  }

  public static CompositeSpawnData GetCompositeSpawnData(this NetPacketReader reader)
  {
    var composite = new CompositeSpawnData
    {
      Id = reader.GetString(),
      SpawnPosition = reader.GetVector2()
    };

    int entityCount = reader.GetInt();
    for (int index = 0; index < entityCount; index++)
    {
      composite.Entities.Add(new EntityPlacement
      {
        Id = reader.GetInt(),
        EntityType = (ID_ENTITY)reader.GetInt()
      });
    }

    int connectionCount = reader.GetInt();
    for (int index = 0; index < connectionCount; index++)
    {
      composite.Connections.Add(new Connection
      {
        EntityId1 = reader.GetInt(),
        EntityId2 = reader.GetInt(),
        LinkIndex1 = reader.GetInt(),
        LinkIndex2 = reader.GetInt()
      });
    }

    int mappingCount = reader.GetInt();
    for (int index = 0; index < mappingCount; index++)
    {
      int blueprintIndex = reader.GetInt();
      composite.ServerEntityIdByBlueprintIndex[blueprintIndex] = reader.GetString();
    }

    return composite;
  }
}