using Birds.src.api.contracts;
using LiteNetLib;
using LiteNetLib.Utils;

namespace Birds.src.network.serialization;

public static class GameStateSerialization
{
  public static void PutGameStateMessage(this NetDataWriter writer, GameStateMessage state)
  {
    writer.Put(state.Tick);
    writer.Put(state.PlayerId);
    writer.Put(state.LastProcessedSequenceNumber);
    writer.Put(state.ProcessedNewInputThisTick);

    writer.Put(state.ContainerUpdates.Count);
    foreach (var update in state.ContainerUpdates.Values)
    {
      writer.PutContainerStateUpdate(update);
    }

    writer.Put(state.PlayerInputStates.Count);
    foreach (var (controllerId, inputState) in state.PlayerInputStates)
    {
      writer.Put(controllerId);
      writer.PutInputMessage(inputState);
    }
  }

  public static GameStateMessage GetGameStateMessage(this NetPacketReader reader)
  {
    var gameState = new GameStateMessage
    {
      Tick = reader.GetLong(),
      PlayerId = reader.GetString(),
      LastProcessedSequenceNumber = reader.GetLong(),
      ProcessedNewInputThisTick = reader.GetBool()
    };

    int updateCount = reader.GetInt();
    for (int index = 0; index < updateCount; index++)
    {
      var update = reader.GetContainerStateUpdate();
      gameState.ContainerUpdates[update.Id] = update;
    }

    int inputStateCount = reader.GetInt();
    for (int index = 0; index < inputStateCount; index++)
    {
      string controllerId = reader.GetString();
      gameState.PlayerInputStates[controllerId] = reader.GetInputMessage();
    }

    return gameState;
  }

  public static void PutContainerStateUpdate(this NetDataWriter writer, ContainerStateUpdate update)
  {
    writer.Put(update.Id);

    writer.Put(update.Position.HasValue);
    if (update.Position.HasValue)
    {
      writer.PutVector2(update.Position.Value);
    }

    writer.Put(update.Velocity.HasValue);
    if (update.Velocity.HasValue)
    {
      writer.PutVector2(update.Velocity.Value);
    }

    writer.Put(update.Rotation.HasValue);
    if (update.Rotation.HasValue)
    {
      writer.Put(update.Rotation.Value);
    }
  }

  private static ContainerStateUpdate GetContainerStateUpdate(this NetPacketReader reader)
  {
    var update = new ContainerStateUpdate { Id = reader.GetString() };

    if (reader.GetBool())
    {
      update.Position = reader.GetVector2();
    }

    if (reader.GetBool())
    {
      update.Velocity = reader.GetVector2();
    }

    if (reader.GetBool())
    {
      update.Rotation = reader.GetFloat();
    }

    return update;
  }
}