using Microsoft.Xna.Framework;
using Birds.src.utility;
using System;
using Birds.src.modules.controller.steering;
using Birds.src.modules.controller;
using Birds.src.containers.controller;
using System.Collections.Generic;
using Birds.src.containers.entity;
using Birds.src.collision.BVH;
using Birds.src.modules.shared.collision_detection;
using Birds.src.player;

namespace Birds.src.factories;

public static class ControllerFactory
{
  public static Controller Create(List<IEntity> entities, ID_CONTROLLER id = ID_CONTROLLER.DEFAULT, IInputState input = null)
  {
    var c = CreateControllerInstance(entities, id);
    c.ControllerId = id;
    ConfigureModules(c, id, input);
    return c;
  }

  public static Controller Create(Vector2 position, int numberOfEntities, ID_CONTROLLER id, IInputState input = null)
  {
    var entities = CreateEntitiesForType(position, numberOfEntities, id);
    var c = Create(entities, id, input);
    c.Position.Value = position;
    if (id == ID_CONTROLLER.FOREGROUND_CLOUD)
      c.Scale.Value = 3;

    return c;
  }

  private static Controller CreateControllerInstance(List<IEntity> entities, ID_CONTROLLER id)
  {
    return id switch
    {
      ID_CONTROLLER.BACKGROUND_SUN => new Background(entities),
      ID_CONTROLLER.FOREGROUND_CLOUD => new Background(entities),
      _ => new Controller(entities)
    };
  }

  private static void ConfigureModules(Controller c, ID_CONTROLLER id, IInputState input)
  {
    switch (id)
    {
      case ID_CONTROLLER.DEFAULT:
        AddCorePhysicsModules(c);
        AddCollisionAndDraw(c);
        break;

      case ID_CONTROLLER.PLAYER:
        AddCorePhysicsModules(c);
        c.AddModule(new PlayerSteeringModule(input));
        c.AddModule(new FlockingCohesionModule());
        AddCollisionAndDraw(c);
        break;

      case ID_CONTROLLER.REMOTE_PLAYER:
        AddCorePhysicsModules(c);
        c.AddModule(new FlockingCohesionModule());
        c.AddModule(new RemotePlayerSteeringModule((NetworkInputState)input));
        AddCollisionAndDraw(c);
        break;

      case ID_CONTROLLER.CHASER_AI:
        AddCorePhysicsModules(c);
        c.AddModule(new ChaserSteeringModule());
        AddCollisionAndDraw(c);
        break;

      case ID_CONTROLLER.BACKGROUND_SUN:
      case ID_CONTROLLER.FOREGROUND_CLOUD:
        c.AddModule(new GroupRadiusModule());
        c.AddModule(new GroupDrawModule());
        break;

      default:
        throw new NotImplementedException($"No module configuration for {id}");
    }
  }

  private static void AddCorePhysicsModules(Controller c)
  {
    c.AddModule(new GroupCollisionClearer());
    c.AddModule(new GroupMassModule());
    c.AddModule(new GroupWeightedPositionModule());
    c.AddModule(new GroupMovementModule());
    c.AddModule(new GroupRotationModule());
    c.AddModule(new GroupRadiusModule());
  }

  private static void AddCollisionAndDraw(Controller c)
  {
    c.AddModule(new GroupCollisionDetectionModule(new AABBTree(), evaluateInternalCollisions: true));
    c.AddModule(new GroupDrawModule());
  }

  private static List<IEntity> CreateEntitiesForType(Vector2 position, int numberOfEntities, ID_CONTROLLER id)
  {
    return id switch
    {
      ID_CONTROLLER.BACKGROUND_SUN =>
          WorldEntityFactory.CreateEntities(position, numberOfEntities, ID_ENTITY.SUN, isBackground: true),
      ID_CONTROLLER.FOREGROUND_CLOUD =>
          WorldEntityFactory.CreateEntities(position, numberOfEntities, ID_ENTITY.CLOUD, isBackground: true),
      _ =>
          WorldEntityFactory.CreateEntities(position, numberOfEntities, ID_ENTITY.HULL_RECTANGULAR_BAD)
    };
  }
}