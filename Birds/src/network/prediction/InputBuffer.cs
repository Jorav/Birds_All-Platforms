using Birds.src.api.contracts;
using System.Collections.Generic;
using System.Linq;

namespace Birds.src.prediction;

public class InputBuffer
{
  private readonly List<InputMessage> _inputs = new();

  public void AddInput(InputMessage input)
  {
    _inputs.Add(input);
  }

  public void RemoveProcessedInputs(long lastProcessedSequenceNumber)
  {
    _inputs.RemoveAll(input => input.SequenceNumber <= lastProcessedSequenceNumber);
  }

  public IEnumerable<InputMessage> GetUnprocessedInputs()
  {
    return _inputs.ToList();
  }

  public void Clear()
  {
    _inputs.Clear();
  }
}
