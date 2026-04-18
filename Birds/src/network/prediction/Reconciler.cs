using Birds.src.api.contracts;
using Birds.src.containers.controller;
using Birds.src.events;
using Birds.src.player;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Birds.src.prediction;

public class Reconciler
{
  private readonly StateSnapshot _snapshot = new();

  public void ReconcileState(Controller localController, GameStateMessage serverState, IEnumerable<InputMessage> unprocessedInputs, NetworkInputState inputState)
  {
    ApplyServerState(localController, serverState);
    ReplayInputs(localController, unprocessedInputs, inputState);
  }

  private void ApplyServerState(Controller controller, GameStateMessage serverState)
  {
    foreach (var container in controller.FlattenHierarchy())
    {
      if (serverState.ContainerUpdates.TryGetValue(container.Id, out var update))
      {
        if (update.Position.HasValue)
          container.Position.Value = update.Position.Value;
        if (update.Velocity.HasValue)
          container.Velocity.Value = update.Velocity.Value;
        if (update.Rotation.HasValue)
          container.Rotation.Value = update.Rotation.Value;
      }
    }
  }

  private void ReplayInputs(Controller controller, IEnumerable<InputMessage> inputs, NetworkInputState inputState)
  {
    foreach (var input in inputs)
    {
      inputState.ApplyInput(input);
      controller.Update(new GameTime(TimeSpan.FromSeconds(Game1.timeStep), TimeSpan.FromSeconds(Game1.timeStep)));
    }
  }
}
