using Birds.src.api;
using Birds.src.api.contracts;
using Birds.src.api.transport;
using Birds.src.network.serialization;
using LiteNetLib;
using LiteNetLib.Utils;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Birds.src.network;

public class LiteNetLibServerTransport(int port) : IServerNetworkTransport
{
  private readonly Dictionary<string, NetPeer> _playerPeers = new();
  private readonly GameStateSplitter _gameStateSplitter = new();

  private NetManager _netManager;
  private EventBasedNetListener _listener;

  public event Action<string> PlayerConnected;
  public event Action<string> PlayerDisconnected;
  public event Action<InputMessage> InputReceived;
  public event Action<PlayerJoinRequest, string> PlayerJoinRequested;

  public void Start()
  {
    _listener = new EventBasedNetListener();
    _netManager = new NetManager(_listener) { AutoRecycle = true };

    _listener.ConnectionRequestEvent += request => request.AcceptIfKey(NetworkSettings.ConnectionKey);
    _listener.PeerConnectedEvent += OnPeerConnected;
    _listener.PeerDisconnectedEvent += OnPeerDisconnected;
    _listener.NetworkReceiveEvent += OnNetworkReceive;

    if (!_netManager.Start(port))
    {
      throw new InvalidOperationException($"Could not bind UDP port {port}");
    }

    Debug.WriteLine($"Game server started on port {port}");
  }

  public void Stop() => _netManager?.Stop();

  public void PollEvents() => _netManager?.PollEvents();

  public void SendGameState(GameStateMessage state, string playerId)
  {
    if (!_playerPeers.TryGetValue(playerId, out var peer))
    {
      return;
    }

    int maxPacketSize = peer.GetMaxSinglePacketSize(DeliveryMethod.Sequenced);

    foreach (var part in _gameStateSplitter.Split(state, maxPacketSize))
    {
      Send(peer, MessageType.GameState, DeliveryMethod.Sequenced, writer => writer.PutGameStateMessage(part));
    }
  }

  public void SendControllerSpawn(ControllerSpawnMessage message, string playerId)
  {
    SendToPlayer(playerId, MessageType.ControllerSpawn, DeliveryMethod.ReliableOrdered, writer => writer.PutControllerSpawnMessage(message));
  }

  public void SendWorldSnapshot(WorldSnapshotMessage message, string playerId)
  {
    SendToPlayer(playerId, MessageType.WorldSnapshot, DeliveryMethod.ReliableOrdered, writer => writer.PutWorldSnapshotMessage(message));
  }

  private void SendToPlayer(string playerId, MessageType messageType, DeliveryMethod deliveryMethod, Action<NetDataWriter> writeBody)
  {
    if (_playerPeers.TryGetValue(playerId, out var peer))
    {
      Send(peer, messageType, deliveryMethod, writeBody);
    }
  }

  private static void Send(NetPeer peer, MessageType messageType, DeliveryMethod deliveryMethod, Action<NetDataWriter> writeBody)
  {
    var writer = new NetDataWriter();
    writer.Put((byte)messageType);
    writeBody(writer);
    peer.Send(writer, deliveryMethod);
  }

  private void OnPeerConnected(NetPeer peer)
  {
    Debug.WriteLine($"[Server] Peer connected: {peer.Address} (id: {peer.Id})");
    PlayerConnected?.Invoke(peer.Id.ToString());
  }

  private void OnPeerDisconnected(NetPeer peer, DisconnectInfo disconnectInfo)
  {
    Debug.WriteLine($"[Server] Peer disconnected: {peer.Address} ({disconnectInfo.Reason})");

    if (!_playerPeers.ContainsValue(peer))
    {
      return;
    }

    var playerId = peer.Id.ToString();
    _playerPeers.Remove(playerId);
    PlayerDisconnected?.Invoke(playerId);
  }

  private void OnNetworkReceive(NetPeer peer, NetPacketReader reader, byte channel, DeliveryMethod deliveryMethod)
  {
    var messageType = (MessageType)reader.GetByte();

    switch (messageType)
    {
      case MessageType.PlayerJoinRequest:
        HandlePlayerJoinRequest(peer, reader);
        break;
      case MessageType.Input:
        HandleInput(peer, reader);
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

  private void HandleInput(NetPeer peer, NetPacketReader reader)
  {
    string playerId = peer.Id.ToString();

    foreach (var input in reader.GetInputMessages())
    {
      input.PlayerId = playerId;
      InputReceived?.Invoke(input);
    }
  }
}