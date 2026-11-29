using Birds.src.api;
using Birds.src.api.contracts;
using Birds.src.api.transport;
using Birds.src.network.serialization;
using LiteNetLib;
using LiteNetLib.Utils;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Birds.src.network;

public class LiteNetLibClientTransport(
    string serverAddress,
    int serverPort) : IClientNetworkTransport
{
  private const int MaxConnectAttempts = 50;
  private const int ConnectPollIntervalMilliseconds = 100;

  private NetManager _netManager;
  private NetPeer _serverPeer;
  private EventBasedNetListener _listener;
  private bool _connected;

  public event Action<GameStateMessage> StateReceived;
  public event Action<ControllerSpawnMessage> ControllerSpawnReceived;
  public event Action<WorldSnapshotMessage> WorldSnapshotReceived;

  public async Task Connect()
  {
    _listener = new EventBasedNetListener();
    _netManager = new NetManager(_listener) { AutoRecycle = true };

    _listener.ConnectionRequestEvent += request => request.AcceptIfKey(NetworkSettings.ConnectionKey);
    _listener.PeerConnectedEvent += peer =>
    {
      Debug.WriteLine($"[Client] Connected to server: {peer.Address}");
      _serverPeer = peer;
      _connected = true;
    };
    _listener.PeerDisconnectedEvent += (peer, info) => { _connected = false; };
    _listener.NetworkReceiveEvent += OnNetworkReceive;

    _netManager.Start();
    _netManager.Connect(serverAddress, serverPort, NetworkSettings.ConnectionKey);

    int attempts = 0;
    while (!_connected && attempts < MaxConnectAttempts)
    {
      _netManager.PollEvents();
      await Task.Delay(ConnectPollIntervalMilliseconds);
      attempts++;
    }

    if (!_connected)
    {
      _netManager.Stop();
      throw new Exception($"Could not connect to {serverAddress}:{serverPort}");
    }
  }

  public async Task Disconnect()
  {
    _netManager?.Stop();
    await Task.Delay(100);
  }

  public void SendPlayerJoin(PlayerJoinRequest joinRequest)
  {
    if (_serverPeer == null)
    {
      return;
    }

    var writer = new NetDataWriter();
    writer.Put((byte)MessageType.PlayerJoinRequest);
    writer.PutPlayerJoinRequest(joinRequest);
    _serverPeer.Send(writer, DeliveryMethod.ReliableOrdered);
  }

  public void SendInputs(IReadOnlyList<InputMessage> inputs)
  {
    if (_serverPeer == null || inputs.Count == 0)
    {
      return;
    }

    var writer = new NetDataWriter();
    writer.Put((byte)MessageType.Input);
    writer.PutInputMessages(inputs);
    _serverPeer.Send(writer, DeliveryMethod.Unreliable);
  }

  public void PollEvents() => _netManager?.PollEvents();

  private void OnNetworkReceive(NetPeer peer, NetPacketReader reader, byte channel, DeliveryMethod deliveryMethod)
  {
    var messageType = (MessageType)reader.GetByte();

    switch (messageType)
    {
      case MessageType.GameState:
        StateReceived?.Invoke(reader.GetGameStateMessage());
        break;
      case MessageType.ControllerSpawn:
        ControllerSpawnReceived?.Invoke(reader.GetControllerSpawnMessage());
        break;
      case MessageType.WorldSnapshot:
        WorldSnapshotReceived?.Invoke(reader.GetWorldSnapshotMessage());
        break;
    }
  }
}