using System.Collections.Generic;

namespace Birds.src.api.server;

public class PlayerRegistry
{
  private readonly Dictionary<string, ConnectedPlayer> _connectedPlayers = new();

  public int Count => _connectedPlayers.Count;

  public IEnumerable<ConnectedPlayer> Players => _connectedPlayers.Values;

  public bool Contains(string playerId)
  {
    return _connectedPlayers.ContainsKey(playerId);
  }

  public bool TryGet(string playerId, out ConnectedPlayer connectedPlayer)
  {
    return _connectedPlayers.TryGetValue(playerId, out connectedPlayer);
  }

  public void Add(ConnectedPlayer connectedPlayer)
  {
    _connectedPlayers[connectedPlayer.Player.Id] = connectedPlayer;
  }

  public bool Remove(string playerId, out ConnectedPlayer removedPlayer)
  {
    return _connectedPlayers.Remove(playerId, out removedPlayer);
  }
}