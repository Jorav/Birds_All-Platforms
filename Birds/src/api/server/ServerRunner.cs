using Birds.src.api.transport;
using Birds.src.network;
using Microsoft.Xna.Framework;
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Birds.src.api.server;

public class ServerRunner
{
  private readonly TaskCompletionSource<bool> _startCompletionSource =
      new(TaskCreationOptions.RunContinuationsAsynchronously);

  public Task<bool> Started => _startCompletionSource.Task;

  public void Run(int port, CancellationToken token)
  {
    IServerNetworkTransport networkTransport = null;

    try
    {
      networkTransport = new LiteNetLibServerTransport(port);
      var gameServer = new GameServer(networkTransport);
      networkTransport.Start();
      _startCompletionSource.TrySetResult(true);

      RunLoop(networkTransport, gameServer, token);
    }
    catch
    {
      _startCompletionSource.TrySetResult(false);
      throw;
    }
    finally
    {
      networkTransport?.Stop();
    }
  }

  private static void RunLoop(IServerNetworkTransport networkTransport, GameServer gameServer, CancellationToken token)
  {
    var tickInterval = TimeSpan.FromSeconds(Game1.timeStep);
    var stopwatch = Stopwatch.StartNew();
    var previousElapsed = stopwatch.Elapsed;
    var accumulatedTime = TimeSpan.Zero;

    while (!token.IsCancellationRequested)
    {
      var currentElapsed = stopwatch.Elapsed;
      accumulatedTime += currentElapsed - previousElapsed;
      previousElapsed = currentElapsed;

      networkTransport.PollEvents();

      int ticksThisIteration = 0;

      while (accumulatedTime >= tickInterval && ticksThisIteration < NetworkSettings.MaxCatchUpTicks)
      {
        gameServer.Update(new GameTime(stopwatch.Elapsed, tickInterval));
        accumulatedTime -= tickInterval;
        ticksThisIteration++;
      }

      if (accumulatedTime >= tickInterval)
      {
        accumulatedTime = TimeSpan.Zero;
      }

      Thread.Sleep(1);
    }
  }
}