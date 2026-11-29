using Birds.src.api.contracts;
using Birds.src.api.transport;
using Birds.src.events;
using Birds.src.network.sync;
using Birds.src.session.world;
using System.Linq;

namespace Birds.src.api.server;

public class StateBroadcaster(
    World world,
    IServerNetworkTransport networkTransport,
    PlayerRegistry playerRegistry)
{
  private int _stateSendCount;

  public void Broadcast(long tick)
  {
    if (playerRegistry.Count == 0)
    {
      return;
    }

    _stateSendCount++;
    bool isKeyframe = _stateSendCount % NetworkSettings.StateSendsBetweenKeyframes == 0;

    var containers = isKeyframe
        ? HierarchySync.GetAllContainers(world)
        : HierarchySync.GetDirtyContainers(world);

    if (containers.Count == 0)
    {
      return;
    }

    var updates = containers
        .Select(container => BuildUpdate(container, isKeyframe))
        .ToList();

    foreach (var receiver in playerRegistry.Players)
    {
      SendToPlayer(receiver, updates, tick);
    }

    HierarchySync.ClearDirtyFlags(containers);
  }

  private void SendToPlayer(ConnectedPlayer receiver, System.Collections.Generic.List<ContainerStateUpdate> updates, long tick)
  {
    var message = new GameStateMessage
    {
      Tick = tick,
      PlayerId = receiver.Player.Id,
      LastProcessedSequenceNumber = receiver.InputQueue.LastProcessedSequenceNumber,
      ProcessedNewInputThisTick = receiver.InputQueue.ProcessedNewInputThisTick
    };

    AddOtherPlayerInputs(message, receiver);

    foreach (var update in updates)
    {
      message.ContainerUpdates[update.Id] = update;
    }

    networkTransport.SendGameState(message, receiver.Player.Id);
  }

  private void AddOtherPlayerInputs(GameStateMessage message, ConnectedPlayer receiver)
  {
    foreach (var otherPlayer in playerRegistry.Players)
    {
      if (otherPlayer == receiver)
      {
        continue;
      }

      var lastInput = otherPlayer.InputQueue.LastAppliedInput;
      var controller = otherPlayer.Player.Controller;

      if (lastInput == null || controller == null)
      {
        continue;
      }

      message.PlayerInputStates[controller.Id] = lastInput;
    }
  }

  private static ContainerStateUpdate BuildUpdate(IModuleContainer container, bool includeAllValues)
  {
    var update = new ContainerStateUpdate { Id = container.Id };

    if (includeAllValues || container.Position.IsDirty)
    {
      update.Position = container.Position.Value;
    }

    if (includeAllValues || container.Velocity.IsDirty)
    {
      update.Velocity = container.Velocity.Value;
    }

    if (includeAllValues || container.Rotation.IsDirty)
    {
      update.Rotation = container.Rotation.Value;
    }

    return update;
  }
}