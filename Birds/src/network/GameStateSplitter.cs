using Birds.src.api.contracts;
using Birds.src.api.transport;
using Birds.src.network.serialization;
using LiteNetLib.Utils;
using System.Collections.Generic;

namespace Birds.src.network;

public class GameStateSplitter
{
  private const int SafetyMarginBytes = 16;

  private readonly NetDataWriter _measuringWriter = new();

  public List<GameStateMessage> Split(GameStateMessage state, int maxPacketSize)
  {
    var parts = new List<GameStateMessage>();

    var currentPart = CreatePart(state, includeInputStates: true);
    parts.Add(currentPart);

    int budget = maxPacketSize - SafetyMarginBytes - MeasureHeader(currentPart);
    int usedBytes = 0;
    int headerWithoutInputs = -1;

    foreach (var update in state.ContainerUpdates.Values)
    {
      int updateSize = MeasureUpdate(update);

      if (usedBytes + updateSize > budget && currentPart.ContainerUpdates.Count > 0)
      {
        currentPart = CreatePart(state, includeInputStates: false);
        parts.Add(currentPart);

        if (headerWithoutInputs < 0)
        {
          headerWithoutInputs = MeasureHeader(currentPart);
        }

        budget = maxPacketSize - SafetyMarginBytes - headerWithoutInputs;
        usedBytes = 0;
      }

      currentPart.ContainerUpdates[update.Id] = update;
      usedBytes += updateSize;
    }

    return parts;
  }

  private static GameStateMessage CreatePart(GameStateMessage state, bool includeInputStates)
  {
    var part = new GameStateMessage
    {
      Tick = state.Tick,
      PlayerId = state.PlayerId,
      LastProcessedSequenceNumber = state.LastProcessedSequenceNumber,
      ProcessedNewInputThisTick = state.ProcessedNewInputThisTick
    };

    if (includeInputStates)
    {
      part.PlayerInputStates = state.PlayerInputStates;
    }

    return part;
  }

  private int MeasureHeader(GameStateMessage headerOnlyPart)
  {
    _measuringWriter.Reset();
    _measuringWriter.Put((byte)MessageType.GameState);
    _measuringWriter.PutGameStateMessage(headerOnlyPart);
    return _measuringWriter.Length;
  }

  private int MeasureUpdate(ContainerStateUpdate update)
  {
    _measuringWriter.Reset();
    _measuringWriter.PutContainerStateUpdate(update);
    return _measuringWriter.Length;
  }
}