using Birds.src.api.contracts;
using Birds.src.api.transport;
using LiteNetLib;
using LiteNetLib.Utils;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Birds.src.network;

public class LiteNetLibServerTransport(int port) : IServerNetworkTransport
{
  private NetManager _netManager;
  private EventBasedNetListener _listener;
  private Dictionary<string, NetPeer> _playerPeers = new();

  public event Action<string> PlayerConnected;
  public event Action<string> PlayerDisconnected;
  public event Action<InputMessage> InputReceived;
  public event Action<PlayerJoinRequest, string> PlayerJoinRequested;

  public void Start()
  {
    _listener = new EventBasedNetListener();
    _netManager = new NetManager(_listener) { AutoRecycle = true };

    _listener.ConnectionRequestEvent += request => request.AcceptIfKey("Birds");
    _listener.PeerConnectedEvent += peer =>
    {
      Debug.WriteLine($"[Server] Peer connected: {peer.Address} (id: {peer.Id})");
      PlayerConnected?.Invoke(peer.Id.ToString());
    };
    _listener.PeerDisconnectedEvent += (peer, info) =>
    {
      Debug.WriteLine($"[Server] Peer disconnected: {peer.Address}");
      if (_playerPeers.ContainsValue(peer))
      {
        var playerId = peer.Id.ToString();
        _playerPeers.Remove(playerId);
        PlayerDisconnected?.Invoke(playerId);
      }
    };
    _listener.NetworkReceiveEvent += OnNetworkReceive;
    _netManager.Start(port);
    Debug.WriteLine($"Game server started on port {port}");
  }

  public void Stop() => _netManager?.Stop();
  public void PollEvents() => _netManager?.PollEvents();

  public void SendGameState(GameStateMessage state, string playerId)
  {
    if (!_playerPeers.TryGetValue(playerId, out var peer)) return;

    var writer = new NetDataWriter();
    writer.Put((byte)MessageType.GameState);
    writer.PutGameStateMessage(state);

    peer.Send(writer, DeliveryMethod.Sequenced);
  }

  public void SendControllerSpawn(ControllerSpawnMessage message, string playerId)
  {
    if (!_playerPeers.TryGetValue(playerId, out var peer)) return;

    var writer = new NetDataWriter();
    writer.Put((byte)MessageType.ControllerSpawn);
    writer.PutControllerSpawnMessage(message);

    peer.Send(writer, DeliveryMethod.ReliableOrdered);
  }

  public void SendWorldSnapshot(WorldSnapshotMessage message, string playerId)
  {
    if (!_playerPeers.TryGetValue(playerId, out var peer)) return;

    var writer = new NetDataWriter();
    writer.Put((byte)MessageType.WorldSnapshot);
    writer.PutWorldSnapshotMessage(message);

    peer.Send(writer, DeliveryMethod.ReliableOrdered);
  }

  private void OnNetworkReceive(NetPeer peer, NetPacketReader reader, byte channel, DeliveryMethod deliveryMethod)
  {
    var messageType = (MessageType)reader.GetByte();
    Debug.WriteLine($"[Server] Received message type: {messageType} from peer: {peer.Id}");

    switch (messageType)
    {
      case MessageType.PlayerJoinRequest:
        HandlePlayerJoinRequest(peer, reader);
        break;
      case MessageType.Input:
        HandleInput(reader);
        break;
    }
  }

  private void HandlePlayerJoinRequest(NetPeer peer, NetPacketReader reader)
  {
    var request = reader.GetPlayerJoinRequest();
    string playerId = peer.Id.ToString();
    Debug.WriteLine($"[Server] PlayerJoinRequest from {request.DisplayName}, peer: {peer.Id}");
    _playerPeers[playerId] = peer;
    PlayerJoinRequested?.Invoke(request, playerId);
  }

  private void HandleInput(NetPacketReader reader)
  {
    var input = reader.GetInputMessage();
    InputReceived?.Invoke(input);
  }
}
