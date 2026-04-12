using Birds.src.containers.composite;
using Birds.src.containers.controller;
using Birds.src.containers.entity;
using Birds.src.events;
using Birds.src.session.world;
using System.Collections.Generic;
using System.Linq;

namespace Birds.src.network.sync;

public static class HierarchySync
{
  public static List<IModuleContainer> GetDirtyContainers(World world)
  {
    var containers = new List<IModuleContainer>();

    foreach (var controller in world.Controllers)
    {
      if (IsDirty(controller))
        containers.Add(controller);

      AddDirtyEntitiesFromController(controller, containers);
    }

    return containers;
  }

  private static void AddDirtyEntitiesFromController(Controller controller, List<IModuleContainer> containers)
  {
    foreach (var entity in controller.Entities)
    {
      if (entity is CompositeController composite)
      {
        if (IsDirty(composite))
          containers.Add(composite);

        foreach (var worldEntity in composite.Entities.OfType<WorldEntity>())
        {
          if (IsDirty(worldEntity))
            containers.Add(worldEntity);
        }
      }
      else if (entity is WorldEntity worldEntity && IsDirty(worldEntity))
      {
        containers.Add(worldEntity);
      }
    }
  }

  private static bool IsDirty(IModuleContainer container)
  {
    return container.Position.IsDirty || container.Velocity.IsDirty || container.Rotation.IsDirty;
  }

  public static void ClearDirtyFlags(List<IModuleContainer> containers)
  {
    foreach (var container in containers)
    {
      container.Position.ClearDirty();
      container.Velocity.ClearDirty();
      container.Rotation.ClearDirty();
    }
  }
}
