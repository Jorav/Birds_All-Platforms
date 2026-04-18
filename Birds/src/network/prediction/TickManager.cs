namespace Birds.src.prediction;

public class TickManager
{
  public long CurrentTick { get; private set; }
  public long CurrentSequenceNumber { get; private set; }

  public void IncrementTick()
  {
    CurrentTick++;
  }

  public long NextSequenceNumber()
  {
    return ++CurrentSequenceNumber;
  }

  public void SynchronizeWithServer(long serverTick)
  {
    if (serverTick > CurrentTick)
      CurrentTick = serverTick;
  }
}
