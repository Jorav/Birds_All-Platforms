namespace Birds.src.network.prediction;

public class TickManager
{
  public long CurrentTick { get; private set; }
  public long LastProcessedServerTick { get; set; }

  public void IncrementTick()
  {
    CurrentTick++;
  }

  public void SynchronizeWithServer(long serverTick)
  {
    CurrentTick = serverTick;
  }
}
