using Birds.src.player;

namespace Birds.src.api.server;

public class ConnectedPlayer(Player player, NetworkInputState networkInputState)
{
  public Player Player { get; } = player;
  public NetworkInputState NetworkInputState { get; } = networkInputState;
  public PlayerInputQueue InputQueue { get; } = new();
}