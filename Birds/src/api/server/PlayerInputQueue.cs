using Birds.src.api.contracts;
using Birds.src.player;
using System.Collections.Generic;

namespace Birds.src.api.server;

public class PlayerInputQueue
{
  private readonly Queue<InputMessage> _pendingInputs = new();
  private long _lastEnqueuedSequenceNumber;

  public long LastProcessedSequenceNumber { get; private set; }
  public bool ProcessedNewInputThisTick { get; private set; }
  public InputMessage LastAppliedInput { get; private set; }

  public void Enqueue(InputMessage input)
  {
    if (input.SequenceNumber <= _lastEnqueuedSequenceNumber)
    {
      return;
    }

    _lastEnqueuedSequenceNumber = input.SequenceNumber;
    _pendingInputs.Enqueue(input);
  }

  public void ApplyNextInput(NetworkInputState networkInputState)
  {
    while (_pendingInputs.Count > NetworkSettings.MaxQueuedInputsPerPlayer)
    {
      _pendingInputs.Dequeue();
    }

    if (_pendingInputs.Count == 0)
    {
      ProcessedNewInputThisTick = false;
      return;
    }

    var input = _pendingInputs.Dequeue();
    networkInputState.ApplyInput(input);

    LastAppliedInput = input;
    LastProcessedSequenceNumber = input.SequenceNumber;
    ProcessedNewInputThisTick = true;
  }
}