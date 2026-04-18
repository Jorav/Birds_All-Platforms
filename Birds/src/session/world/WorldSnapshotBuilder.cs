using Birds.src.containers.composite;
using Birds.src.containers.controller;
using Birds.src.containers.entity;
using Birds.src.events;
using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Linq;

namespace Birds.src.session.world;

public static class WorldSnapshotBuilder
{
  public static WorldSnapshot Capture(World world, long tick)
  {
    return new WorldSnapshot
    {
      Tick = tick,
      Controllers = world.Controllers.Select(CaptureContainer).ToList(),
      Backgrounds = world.Backgrounds.Select(c => CaptureContainer(c)).ToList(),
      Foregrounds = world.Foregrounds.Select(c => CaptureContainer(c)).ToList()
    };
  }

  public static void Restore(World world, WorldSnapshot snapshot)
  {
    RestoreContainers(world.Controllers, snapshot.Controllers);
    RestoreContainers(world.Backgrounds, snapshot.Backgrounds);
    RestoreContainers(world.Foregrounds, snapshot.Foregrounds);
  }

  private static ContainerSnapshot CaptureContainer(IModuleContainer container)
  {
    var snap = new ContainerSnapshot
    {
      Id = container.Id,
      Position = container.Position.Value,
      Velocity = container.Velocity.Value,
      Rotation = container.Rotation.Value
    };

    foreach (var entity in container.Entities)
    {
      snap.Children.Add(CaptureContainer(entity));
    }

    return snap;
  }

  private static void RestoreContainers(IEnumerable<IModuleContainer> containers, List<ContainerSnapshot> snapshots)
  {
    foreach (var snap in snapshots)
    {
      var container = containers.FirstOrDefault(c => c.Id == snap.Id);
      if (container != null)
        RestoreContainer(container, snap);
    }
  }

  private static void RestoreContainer(IModuleContainer container, ContainerSnapshot snap)
  {
    container.Position.Value = snap.Position;
    container.Velocity.Value = snap.Velocity;
    container.Rotation.Value = snap.Rotation;

    foreach (var childSnap in snap.Children)
    {
      var child = container.Entities
          .FirstOrDefault(e => e.Id == childSnap.Id);

      if (child != null)
        RestoreContainer(child, childSnap);
    }
  }
}
