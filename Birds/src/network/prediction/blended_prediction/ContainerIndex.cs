using Birds.src.events;
using Birds.src.session.world;
using System.Collections.Generic;
using System.Linq;

namespace Birds.src.prediction.blended_prediciton;

public class ContainerIndex
{
  private readonly Dictionary<string, IModuleContainer> _containersById = new();
  private int _indexedControllerCount = -1;

  public bool TryGet(string containerId, out IModuleContainer container)
  {
    return _containersById.TryGetValue(containerId, out container);
  }

  public void RefreshIfWorldChanged(World world)
  {
    int controllerCount = world.Controllers.Count();

    if (controllerCount == _indexedControllerCount)
    {
      return;
    }

    _containersById.Clear();

    foreach (var controller in world.Controllers)
    {
      foreach (var container in controller.FlattenHierarchy())
      {
        _containersById[container.Id] = container;
      }
    }

    _indexedControllerCount = controllerCount;
  }
}