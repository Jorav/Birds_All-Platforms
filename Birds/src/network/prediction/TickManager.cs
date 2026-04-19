using System;

namespace Birds.src.prediction;

public class TickManager
{
  public long CurrentTick => _localTick + _serverTickOffset;
  private long _localTick;
  private long _serverTickOffset;

  public long CurrentSequenceNumber { get; private set; }

  public void IncrementTick() => _localTick++;

  public long NextSequenceNumber() => ++CurrentSequenceNumber;
  public void AdjustClock(long clientSentTick, long serverTickAtReceipt, long clientReceivedTick)
  {
    long roundTripTime = clientReceivedTick - clientSentTick;
    long latency = roundTripTime / 2;
    long targetServerTick = serverTickAtReceipt + latency;
    _serverTickOffset = targetServerTick - _localTick;
  }

  public void SynchronizeWithServer(long serverTick)
  {
    long delta = serverTick - CurrentTick;
    if (Math.Abs(delta) > 2)
    {
      _serverTickOffset += delta;
    }
  }
}
