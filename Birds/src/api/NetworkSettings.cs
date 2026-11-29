namespace Birds.src.api;

public static class NetworkSettings
{
  public const int DefaultPort = 9050;
  public const string LocalAddress = "127.0.0.1";
  public const string ConnectionKey = "Birds";

  public const int InputRedundancy = 3;
  public const int MaxQueuedInputsPerPlayer = 4;

  public const int TicksBetweenStateSends = 2;
  public const int StateSendsBetweenKeyframes = 30;
  public const int MaxUpdatesPerStatePacket = 16;

  public const int MaxCatchUpTicks = 5;

  public static bool TryParsePort(string text, out int port)
  {
    return int.TryParse(text, out port) && port is >= 1 and <= 65535;
  }
}
