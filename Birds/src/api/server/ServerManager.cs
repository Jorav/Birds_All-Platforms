using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Birds.src.api.server;

public class ServerManager
{
  private const int Port = 9050;

  private ServerRunner _runner;
  private Thread _thread;
  private CancellationTokenSource _cts;

  public bool IsRunning { get; private set; }
  public string GetLocalServerAddress() => "127.0.0.1";
  public int GetLocalServerPort() => Port;

  public async Task<bool> StartLocalServer()
  {
    if (IsRunning) return true;

    _cts = new CancellationTokenSource();
    _runner = new ServerRunner();
    var runner = _runner;
    var token = _cts.Token;

    _thread = new Thread(() =>
    {
      try { runner.Run(Port, token); }
      catch (Exception ex) { Debug.WriteLine($"Server thread failed: {ex.Message}"); }
    })
    {
      IsBackground = true,
      Name = "Birds.GameServer",
      Priority = ThreadPriority.AboveNormal
    };
    _thread.Start();

    var finished = await Task.WhenAny(runner.Started, Task.Delay(5000));
    bool ok = finished == runner.Started && runner.Started.Result;

    if (!ok)
    {
      Debug.WriteLine("Local server failed to start");
      Teardown();
      return false;
    }

    IsRunning = true;
    return true;
  }

  public void StopLocalServer()
  {
    if (!IsRunning) return;
    Teardown();
    IsRunning = false;
  }

  private void Teardown()
  {
    _cts?.Cancel();
    _thread?.Join(2000);
    _cts?.Dispose();
    _cts = null;
    _thread = null;
    _runner = null;
  }
}
