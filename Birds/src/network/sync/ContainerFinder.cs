using Birds.src.containers.composite;
using Birds.src.containers.controller;
using Birds.src.containers.entity;
using Birds.src.events;
using Birds.src.player;
using Birds.src.session.world;
using System.Collections.Generic;
using System.Linq;

namespace Birds.src.network.sync;

public static class ContainerFinder
{
  public static IModuleContainer FindById(World world, string id)
  {
    var controller = world.Controllers.FirstOrDefault(c => c.Id == id);
    if (controller != null) return controller;

    foreach (var ctrl in world.Controllers)
    {
      var found = FindInControllerHierarchy(ctrl, id);
      if (found != null) return found;
    }

    return null;
  }

  private static IModuleContainer FindInControllerHierarchy(Controller controller, string id)
  {
    foreach (var entity in controller.Entities)
    {
      if (entity.Id == id) return entity as IModuleContainer;

      if (entity is CompositeController composite)
      {
        var worldEntity = composite.Entities.OfType<WorldEntity>().FirstOrDefault(we => we.Id == id);
        if (worldEntity != null) return worldEntity;
      }
    }

    return null;
  }

  public static bool IsInPlayerHierarchy(IModuleContainer container, Player player)
  {
    if (player?.Controller == null) return false;
    if (container == player.Controller) return true;

    return GetAllContainersInHierarchy(player.Controller).Contains(container);
  }

  private static List<IModuleContainer> GetAllContainersInHierarchy(Controller controller)
  {
    var containers = new List<IModuleContainer> { controller };

    foreach (var entity in controller.Entities)
    {
      containers.Add(entity as IModuleContainer);

      if (entity is CompositeController composite)
      {
        containers.AddRange(composite.Entities.OfType<WorldEntity>());
      }
    }

    return containers;
  }
}
