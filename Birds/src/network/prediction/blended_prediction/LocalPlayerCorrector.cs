using Birds.src.api.contracts;
using Birds.src.containers.controller;
using Birds.src.events;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Birds.src.prediction.blended_prediciton;

public class LocalPlayerCorrector(CorrectionBlender correctionBlender)
{
  private readonly PredictionHistory _predictionHistory = new();
  private readonly Dictionary<string, int> _localContainerIndexById = new();
  private Controller _localController;
  private IModuleContainer[] _localContainers = Array.Empty<IModuleContainer>();

  public bool Owns(string containerId)
  {
    return _localContainerIndexById.ContainsKey(containerId);
  }

  public void UseController(Controller localController)
  {
    if (localController == _localController)
    {
      return;
    }

    _localController = localController;
    _localContainers = localController == null
        ? Array.Empty<IModuleContainer>()
        : localController.FlattenHierarchy().ToArray();

    _localContainerIndexById.Clear();

    for (int index = 0; index < _localContainers.Length; index++)
    {
      _localContainerIndexById[_localContainers[index].Id] = index;
    }

    _predictionHistory.Clear();
  }

  public void RecordPrediction(long sequenceNumber)
  {
    if (_localContainers.Length == 0 || sequenceNumber <= 0)
    {
      return;
    }

    _predictionHistory.Record(sequenceNumber, _localContainers);
  }

  public void Correct(GameStateMessage state)
  {
    if (!state.ProcessedNewInputThisTick)
    {
      return;
    }

    if (!_predictionHistory.TryGet(state.LastProcessedSequenceNumber, _localContainers.Length, out var predictedStates))
    {
      return;
    }

    foreach (var update in state.ContainerUpdates.Values)
    {
      if (!_localContainerIndexById.TryGetValue(update.Id, out int containerIndex))
      {
        continue;
      }

      var container = _localContainers[containerIndex];
      var predicted = predictedStates[containerIndex];

      if (update.Position.HasValue)
      {
        correctionBlender.CorrectPosition(container, update.Position.Value - predicted.Position);
      }

      if (update.Velocity.HasValue)
      {
        correctionBlender.CorrectVelocity(container, update.Velocity.Value - predicted.Velocity);
      }

      if (update.Rotation.HasValue)
      {
        correctionBlender.CorrectRotation(container, update.Rotation.Value - predicted.Rotation);
      }
    }
  }
}