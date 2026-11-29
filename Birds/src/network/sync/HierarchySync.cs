using Birds.src.containers.composite;
using Birds.src.containers.entity;
using Birds.src.events;
using Birds.src.session.world;
using System.Collections.Generic;
using System.Linq;

namespace Birds.src.network.sync;

public static class HierarchySync
{
  public static List<IModuleContainer> GetAllContainers(World world)
  {
    return EnumerateContainers(world).ToList();
  }

  public static List<IModuleContainer> GetDirtyContainers(World world)
  {
    return EnumerateContainers(world).Where(IsDirty).ToList();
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

  private static IEnumerable<IModuleContainer> EnumerateContainers(World world)
  {
    foreach (var controller in world.Controllers)
    {
      yield return controller;

      foreach (var entity in controller.Entities)
      {
        if (entity is CompositeController composite)
        {
          yield return composite;

          foreach (var childEntity in composite.Entities.OfType<WorldEntity>())
          {
            yield return childEntity;
          }
        }
        else if (entity is WorldEntity worldEntity)
        {
          yield return worldEntity;
        }
      }
    }
  }

  private static bool IsDirty(IModuleContainer container)
  {
    return container.Position.IsDirty || container.Velocity.IsDirty || container.Rotation.IsDirty;
  }
}