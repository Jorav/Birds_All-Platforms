using Birds.src.api;
using Birds.src.api.server;
using Birds.src.network;
using System;
using System.Threading;

namespace Birds.Server;

public class Program
{
  public static void Main(string[] args)
  {
    RuntimeContext.IsServer = true;

    using var cancellationTokenSource = new CancellationTokenSource();
    Console.CancelKeyPress += (_, eventArgs) =>
    {
      eventArgs.Cancel = true;
      cancellationTokenSource.Cancel();
    };

    new ServerRunner().Run(NetworkSettings.DefaultPort, cancellationTokenSource.Token);
  }
}