using Birds.src.containers.controller;
using Birds.src.events;
using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace Birds.src.prediction;

public class StateSnapshot
{
  public Dictionary<string, ContainerState> States { get; set; } = new();

  public void Capture(Controller controller)
  {
    States.Clear();
    var containers = controller.FlattenHierarchy();

    foreach (var container in containers)
    {
      States[container.Id] = new ContainerState
      {
        Position = container.Position.Value,
        Velocity = container.Velocity.Value,
        Rotation = container.Rotation.Value
      };
    }
  }

  public void Restore(Controller controller)
  {
    var containers = controller.FlattenHierarchy();

    foreach (var container in containers)
    {
      if (States.TryGetValue(container.Id, out var state))
      {
        container.Position.Value = state.Position;
        container.Velocity.Value = state.Velocity;
        container.Rotation.Value = state.Rotation;
      }
    }
  }

  public class ContainerState
  {
    public Vector2 Position { get; set; }
    public Vector2 Velocity { get; set; }
    public float Rotation { get; set; }
  }
}
