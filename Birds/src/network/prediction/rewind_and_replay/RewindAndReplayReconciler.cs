using Birds.src.api.contracts;
using Birds.src.player;
using Birds.src.session.world;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Birds.src.prediction.rewind_and_replay;

public class RewindAndReplayReconciler : ReconcilerBase
{
  private const int MaxSnapshots = 64;
  private readonly LinkedList<WorldSnapshot> _snapshots = new();
  private readonly GameTime _fixedGameTime = new(
      TimeSpan.Zero,
      TimeSpan.FromSeconds(Game1.timeStep)
  );

  public override void OnTick(World world, long tick)
  {
    _snapshots.AddLast(world.Capture(tick));
    while (_snapshots.Count > MaxSnapshots)
      _snapshots.RemoveFirst();
  }

  public override void OnServerState(
      GameStateMessage state,
      World world,
      Player localPlayer,
      InputBuffer inputBuffer,
      NetworkInputState localPlayerInput)
  {
    var snapshot = FindSnapshot(state.Tick);
    if (snapshot == null)
    {
      ApplyServerCorrections(state, world, localPlayer, skipLocalPlayer: false);
      ApplyRemotePlayerInputStates(state, world, localPlayer);
      inputBuffer.RemoveProcessedInputs(state.LastProcessedSequenceNumber);
      return;
    }

    world.Restore(snapshot);
    ApplyServerCorrections(state, world, localPlayer, skipLocalPlayer: false);
    ApplyRemotePlayerInputStates(state, world, localPlayer);

    foreach (var input in inputBuffer.GetInputsAfterTick(state.Tick))
    {
      localPlayerInput.ApplyInput(input);
      world.Update(_fixedGameTime);
    }

    inputBuffer.RemoveProcessedInputs(state.LastProcessedSequenceNumber);
  }

  private WorldSnapshot FindSnapshot(long tick)
  {
    var node = _snapshots.Last;
    while (node != null)
    {
      if (node.Value.Tick == tick) return node.Value;
      node = node.Previous;
    }
    return null;
  }
}
