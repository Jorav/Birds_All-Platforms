using Birds.src.api.contracts;
using Birds.src.api.network;
using Birds.src.containers.composite;
using Birds.src.containers.controller;
using Birds.src.containers.entity;
using Birds.src.session.world;
using Birds.src.utility;
using System.Linq;

namespace Birds.src.api.server;

public class SpawnMessageBuilder(World world)
{
  public WorldSnapshotMessage BuildWorldSnapshot(string playerId, Controller playerController, long tick)
  {
    var ownSpawn = BuildSpawnMessage(playerController);
    ownSpawn.OwnerId = playerId;

    var snapshot = new WorldSnapshotMessage
    {
      Tick = tick,
      OwnController = ownSpawn
    };

    foreach (var controller in world.Controllers.Where(other => other.Id != playerController.Id))
    {
      var spawnMessage = BuildSpawnMessage(controller);

      if (controller.ControllerId == ID_CONTROLLER.PLAYER)
      {
        spawnMessage.ControllerType = ID_CONTROLLER.REMOTE_PLAYER;
      }

      snapshot.Controllers.Add(spawnMessage);
    }

    foreach (var background in world.Backgrounds)
    {
      snapshot.Controllers.Add(BuildSpawnMessage(background));
    }

    foreach (var foreground in world.Foregrounds)
    {
      snapshot.Controllers.Add(BuildSpawnMessage(foreground));
    }

    return snapshot;
  }

  public ControllerSpawnMessage BuildRemotePlayerSpawn(Controller playerController)
  {
    var spawnMessage = BuildSpawnMessage(playerController);
    spawnMessage.OwnerId = null;
    spawnMessage.ControllerType = ID_CONTROLLER.REMOTE_PLAYER;
    return spawnMessage;
  }

  private static ControllerSpawnMessage BuildSpawnMessage(Controller controller)
  {
    var message = new ControllerSpawnMessage
    {
      Id = controller.Id,
      ControllerType = controller.ControllerId,
      Position = controller.Position.Value
    };

    foreach (var entity in controller.Entities)
    {
      if (entity is CompositeController composite)
      {
        message.Composites.Add(NetworkMessageFactory.CreateCompositeSpawnData(composite));
      }
      else if (entity is WorldEntity worldEntity)
      {
        message.DirectEntities.Add(new EntitySpawnData
        {
          Id = worldEntity.Id,
          EntityType = worldEntity.EntityID,
          Position = worldEntity.Position.Value,
          Velocity = worldEntity.Velocity.Value,
          Rotation = worldEntity.Rotation.Value
        });
      }
    }

    return message;
  }
}