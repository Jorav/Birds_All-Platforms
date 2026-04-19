using Birds.src.containers.controller;
using Birds.src.events;
using Birds.src.player;
using Birds.src.session.world;
using System.Linq;

namespace Birds.src.network.sync;

public static class ContainerFinder
{
  public static IModuleContainer FindById(World world, string id)
  {
    foreach (var controller in world.Controllers)
    {
      foreach (var container in controller.FlattenHierarchy())
      {
        if (container.Id == id) return container;
      }
    }
    return null;
  }

  public static bool IsInPlayerHierarchy(IModuleContainer container, Player player)
  {
    if (player?.Controller == null) return false;
    return player.Controller.FlattenHierarchy().Contains(container);
  }
}
