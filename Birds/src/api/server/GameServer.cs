using Birds.src.api.contracts;
using Birds.src.api.transport;
using Birds.src.player;
using Birds.src.session.world;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;

namespace Birds.src.api.server;

public class GameServer
{
  private readonly World _world = new();
  private readonly IServerNetworkTransport _networkTransport;
  private readonly PlayerRegistry _playerRegistry = new();
  private readonly SpawnMessageBuilder _spawnMessageBuilder;
  private readonly StateBroadcaster _stateBroadcaster;
  private readonly ConcurrentQueue<Action> _networkEventQueue = new();
  private long _currentTick;

  public GameServer(IServerNetworkTransport networkTransport)
  {
    _networkTransport = networkTransport;
    _spawnMessageBuilder = new SpawnMessageBuilder(_world);
    _stateBroadcaster = new StateBroadcaster(_world, _networkTransport, _playerRegistry);

    _networkTransport.InputReceived += input =>
        _networkEventQueue.Enqueue(() => OnInputReceived(input));
    _networkTransport.PlayerDisconnected += playerId =>
        _networkEventQueue.Enqueue(() => OnPlayerDisconnected(playerId));
    _networkTransport.PlayerJoinRequested += (request, playerId) =>
        _networkEventQueue.Enqueue(() => OnPlayerJoinRequested(request, playerId));

    WorldInitializer.Initialize(_world);
  }

  public void Update(GameTime gameTime)
  {
    ProcessNetworkQueue();
    ApplyPlayerInputs();

    _world.Update(gameTime);
    _currentTick++;

    if (_currentTick % NetworkSettings.TicksBetweenStateSends == 0)
    {
      _stateBroadcaster.Broadcast(_currentTick);
    }
  }

  private void ProcessNetworkQueue()
  {
    while (_networkEventQueue.TryDequeue(out var action))
    {
      action();
    }
  }

  private void ApplyPlayerInputs()
  {
    foreach (var connectedPlayer in _playerRegistry.Players)
    {
      connectedPlayer.InputQueue.ApplyNextInput(connectedPlayer.NetworkInputState);
    }
  }

  private void OnPlayerJoinRequested(PlayerJoinRequest joinRequest, string playerId)
  {
    Debug.WriteLine($"[Server] Join requested: {playerId} ({joinRequest.DisplayName})");

    if (_playerRegistry.Contains(playerId))
    {
      return;
    }

    var networkInputState = new NetworkInputState();
    var playerController = _world.AddPlayer(networkInputState);

    var player = new Player(playerId, networkInputState);
    player.SetController(playerController);
    _playerRegistry.Add(new ConnectedPlayer(player, networkInputState));

    var snapshot = _spawnMessageBuilder.BuildWorldSnapshot(playerId, playerController, _currentTick);
    _networkTransport.SendWorldSnapshot(snapshot, playerId);

    var remotePlayerSpawn = _spawnMessageBuilder.BuildRemotePlayerSpawn(playerController);

    foreach (var otherPlayer in _playerRegistry.Players.Where(other => other.Player.Id != playerId))
    {
      _networkTransport.SendControllerSpawn(remotePlayerSpawn, otherPlayer.Player.Id);
    }
  }

  private void OnPlayerDisconnected(string playerId)
  {
    Debug.WriteLine($"[Server] Player disconnected: {playerId}");

    if (_playerRegistry.Remove(playerId, out var removedPlayer))
    {
      _world.RemovePlayer(removedPlayer.Player.Controller);
    }
  }

  private void OnInputReceived(InputMessage input)
  {
    if (_playerRegistry.TryGet(input.PlayerId, out var connectedPlayer))
    {
      connectedPlayer.InputQueue.Enqueue(input);
    }
  }
}