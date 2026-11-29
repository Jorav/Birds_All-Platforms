using System;

namespace Birds.src.network;

public static class RuntimeContext
{
  [ThreadStatic] private static bool _isServer;

  public static bool IsServer
  {
    get => _isServer;
    set => _isServer = value;
  }
}
