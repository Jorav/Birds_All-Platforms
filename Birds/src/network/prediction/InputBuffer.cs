using Birds.src.api.contracts;
using System.Collections.Generic;
using System.Linq;

namespace Birds.src.prediction;

public class InputBuffer
{
  private readonly LinkedList<InputMessage> _inputs = new();

  public void AddInput(InputMessage input)
  {
    _inputs.AddLast(input);
  }

  public void RemoveProcessedInputs(long lastProcessedSequenceNumber)
  {
    while (_inputs.First != null && _inputs.First.Value.SequenceNumber <= lastProcessedSequenceNumber)
      _inputs.RemoveFirst();
  }

  public IEnumerable<InputMessage> GetInputsAfterTick(long tick)
  {
    var node = _inputs.First;
    while (node != null && node.Value.Tick <= tick)
      node = node.Next;

    while (node != null)
    {
      yield return node.Value;
      node = node.Next;
    }
  }

  public void Clear() => _inputs.Clear();
}
