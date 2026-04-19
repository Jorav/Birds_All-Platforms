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
  private GameServer _gameServer;
  private IServerNetworkTransport _networkTransport;

  public async Task Run(int port, CancellationToken token)
  {
    _networkTransport = new LiteNetLibServerTransport(port);
    _gameServer = new GameServer(_networkTransport);
    _networkTransport.Start();

    var tickInterval = TimeSpan.FromSeconds(Game1.timeStep);
    var sw = Stopwatch.StartNew();
    var nextTick = sw.Elapsed;

    while (!token.IsCancellationRequested)
    {
      _networkTransport.PollEvents();
      _gameServer.Update(new GameTime(sw.Elapsed, tickInterval));
      nextTick += tickInterval;

      var remaining = nextTick - sw.Elapsed;
      if (remaining > TimeSpan.FromMilliseconds(2))
        await Task.Delay(remaining - TimeSpan.FromMilliseconds(2), token).ConfigureAwait(false);

      while (sw.Elapsed < nextTick) { }
    }

    _networkTransport.Stop();
  }

}
