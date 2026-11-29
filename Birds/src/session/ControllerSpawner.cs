using Birds.src.api.contracts;
using Birds.src.api.network;
using Birds.src.containers.controller;
using Birds.src.containers.entity;
using Birds.src.factories;
using Birds.src.player;
using Birds.src.session.world;
using Birds.src.utility;
using System.Collections.Generic;
using System.Linq;

namespace Birds.src.session;

public class ControllerSpawner(World world, Input input)
{
  public Controller Spawn(ControllerSpawnMessage message, bool isLocal)
  {
    var entities = CreateEntities(message);

    IInputState controllerInput = isLocal
        ? input
        : new NetworkInputState();

    var controller = ControllerFactory.Create(entities, message.ControllerType, controllerInput);
    controller.Id = message.Id;
    controller.Position.Value = message.Position;

    AddToWorld(controller, message.ControllerType);

    return controller;
  }

  private static List<IEntity> CreateEntities(ControllerSpawnMessage message)
  {
    var entities = new List<IEntity>();

    foreach (var entityData in message.DirectEntities)
    {
      var entity = WorldEntityFactory.GetEntity(entityData.Position, entityData.EntityType);
      entity.Velocity.Value = entityData.Velocity;
      entity.Rotation.Value = entityData.Rotation;
      entity.Id = entityData.Id;
      entities.Add(entity);
    }

    foreach (var compositeData in message.Composites)
    {
      var compositeEntities = NetworkMessageFactory.CreateEntitiesFromSpawnData(compositeData);
      var composite = CompositeControllerFactory.GetComposite(compositeEntities.Cast<IEntity>().ToList());
      composite.Id = compositeData.Id;
      composite.Position.Value = compositeData.SpawnPosition;
      entities.Add(composite);
    }

    return entities;
  }

  private void AddToWorld(Controller controller, ID_CONTROLLER controllerType)
  {
    switch (controllerType)
    {
      case ID_CONTROLLER.PLAYER:
      case ID_CONTROLLER.REMOTE_PLAYER:
        world.AddPlayerController(controller);
        break;
      case ID_CONTROLLER.BACKGROUND_SUN:
        world.Backgrounds.Add((Background)controller);
        break;
      case ID_CONTROLLER.FOREGROUND_CLOUD:
        world.Foregrounds.Add((Background)controller);
        break;
      default:
        world.AddController(controller);
        break;
    }
  }
}