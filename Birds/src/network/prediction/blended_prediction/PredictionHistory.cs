using Birds.src.events;
using System;
using System.Collections.Generic;

namespace Birds.src.prediction.blended_prediciton;

public class PredictionHistory
{
  private const int Capacity = 128;

  private readonly long[] _sequenceNumbers = new long[Capacity];
  private readonly PredictedContainerState[][] _recordedStates = new PredictedContainerState[Capacity][];

  public void Record(long sequenceNumber, IReadOnlyList<IModuleContainer> containers)
  {
    int slot = (int)(sequenceNumber % Capacity);

    if (_recordedStates[slot] == null || _recordedStates[slot].Length != containers.Count)
    {
      _recordedStates[slot] = new PredictedContainerState[containers.Count];
    }

    _sequenceNumbers[slot] = sequenceNumber;

    for (int index = 0; index < containers.Count; index++)
    {
      var container = containers[index];

      _recordedStates[slot][index] = new PredictedContainerState
      {
        Position = container.Position.Value,
        Velocity = container.Velocity.Value,
        Rotation = container.Rotation.Value
      };
    }
  }

  public bool TryGet(long sequenceNumber, int containerCount, out PredictedContainerState[] states)
  {
    int slot = (int)(sequenceNumber % Capacity);
    states = _recordedStates[slot];

    return states != null
        && _sequenceNumbers[slot] == sequenceNumber
        && states.Length == containerCount;
  }

  public void Clear()
  {
    Array.Clear(_sequenceNumbers);
    Array.Clear(_recordedStates);
  }
}