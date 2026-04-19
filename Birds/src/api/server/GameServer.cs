using Birds.src.api.contracts;
using Birds.src.api.network;
using Birds.src.api.transport;
using Birds.src.containers.composite;
using Birds.src.containers.controller;
using Birds.src.containers.entity;
using Birds.src.factories;
using Birds.src.network.sync;
using Birds.src.player;
using Birds.src.session.world;
using Birds.src.utility;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Birds.src.api.server;

public class GameServer
{
  private readonly World _world;
  private readonly IServerNetworkTransport _networkTransport;
  private long _currentTick = 0;

  private TimeSpan _networkSendAccumulator = TimeSpan.Zero;
  private readonly TimeSpan _networkSendRate = TimeSpan.FromSeconds(1f / 20f);
  private readonly ConcurrentQueue<Action> _networkEventQueue = new();

  private readonly Dictionary<string, Queue<InputMessage>> _playerInputQueues = new();
  private readonly Dictionary<string, Player> _players = new();
  private readonly Dictionary<string, long> _lastProcessedSequenceNumbers = new();
  private readonly Dictionary<string, InputMessage> _lastReceivedInputs = new();

  public GameServer(IServerNetworkTransport networkTransport)
  {
    _networkTransport = networkTransport;
    _world = new World();
    _networkTransport.InputReceived += input =>
        _networkEventQueue.Enqueue(() => OnInputReceived(input));
    _networkTransport.PlayerConnected += playerId =>
        _networkEventQueue.Enqueue(() => OnPlayerConnected(playerId));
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

    _networkSendAccumulator += gameTime.ElapsedGameTime;
    if (_networkSendAccumulator >= _networkSendRate)
    {
      SendGameStateUpdates();
      _networkSendAccumulator -= _networkSendRate;
    }
  }

  private void ProcessNetworkQueue()
  {
    while (_networkEventQueue.TryDequeue(out var action))
      action();
  }

  private void OnPlayerJoinRequested(PlayerJoinRequest joinRequest, string playerId)
  {
    Debug.WriteLine($"[Server] OnPlayerJoinRequested: playerId {playerId} for {joinRequest.DisplayName}");

    if (_players.ContainsKey(playerId))
    {
      Debug.WriteLine($"[Server] Player {playerId} already exists, ignoring");
      return;
    }

    var networkInput = new NetworkInputState();
    var playerController = _world.AddPlayer(networkInput);

    var player = new Player(playerId, networkInput);
    player.SetController(playerController);

    _players[playerId] = player;
    _lastProcessedSequenceNumbers[playerId] = 0;
    _playerInputQueues[playerId] = new Queue<InputMessage>();

    var snapshot = BuildWorldSnapshot(playerId, playerController);
    Debug.WriteLine($"[Server] Sending world snapshot to {playerId} ({snapshot.Controllers.Count} controllers)");
    _networkTransport.SendWorldSnapshot(snapshot, playerId);

    var newPlayerSpawn = BuildSpawnMessage(playerController);
    newPlayerSpawn.OwnerId = null;
    newPlayerSpawn.ControllerType = ID_CONTROLLER.REMOTE_PLAYER;
    foreach (var otherId in _players.Keys.Where(id => id != playerId))
    {
      Debug.WriteLine($"[Server] Notifying {otherId} of new player {playerController.Id}");
      _networkTransport.SendControllerSpawn(newPlayerSpawn, otherId);
    }
  }

  private void OnPlayerConnected(string playerId)
  {
    Debug.WriteLine($"[Server] Player connected: {playerId}");
  }

  private void OnPlayerDisconnected(string playerId)
  {
    Debug.WriteLine($"[Server] Player disconnected: {playerId}");
    if (!_players.TryGetValue(playerId, out var player)) return;

    _world.RemovePlayer(player.Controller);
    _players.Remove(playerId);
    _lastProcessedSequenceNumbers.Remove(playerId);
    _playerInputQueues.Remove(playerId);
    _lastReceivedInputs.Remove(playerId);
  }

  private void OnInputReceived(InputMessage input)
  {
    if (_playerInputQueues.TryGetValue(input.PlayerId, out var queue))
      queue.Enqueue(input);
    _lastReceivedInputs[input.PlayerId] = input;
  }

  private void ApplyPlayerInputs()
  {
    foreach (var (playerId, queue) in _playerInputQueues)
    {
      if (!_players.TryGetValue(playerId, out var player)) continue;
      if (player.InputState is not NetworkInputState networkInput) continue;

      if (queue.Count > 0)
      {
        var input = queue.Dequeue();
        networkInput.ApplyInput(input);
        _lastProcessedSequenceNumbers[playerId] = input.SequenceNumber;
      }
    }
  }

  private void SendGameStateUpdates()
  {
    var dirtyContainers = HierarchySync.GetDirtyContainers(_world);
    if (dirtyContainers.Count == 0) return;

    foreach (var (playerId, player) in _players)
    {
      var message = new GameStateMessage
      {
        Tick = _currentTick,
        PlayerId = playerId,
        LastProcessedSequenceNumber = _lastProcessedSequenceNumbers.GetValueOrDefault(playerId, 0)
      };

      foreach (var container in dirtyContainers)
      {
        var update = new ContainerStateUpdate { Id = container.Id };
        if (container.Position.IsDirty) update.Position = container.Position.Value;
        if (container.Velocity.IsDirty) update.Velocity = container.Velocity.Value;
        if (container.Rotation.IsDirty) update.Rotation = container.Rotation.Value;
        message.ContainerUpdates[container.Id] = update;
      }

      foreach (var (otherPlayerId, otherPlayer) in _players)
      {
        if (otherPlayerId == playerId) continue;
        if (!_lastReceivedInputs.TryGetValue(otherPlayerId, out var lastInput)) continue;
        if (otherPlayer.Controller == null) continue;

        message.PlayerInputStates[otherPlayer.Controller.Id] = lastInput;
      }

      _networkTransport.SendGameState(message, playerId);
    }

    HierarchySync.ClearDirtyFlags(dirtyContainers);
  }

  private WorldSnapshotMessage BuildWorldSnapshot(string playerId, Controller playerController)
  {
    var ownSpawn = BuildSpawnMessage(playerController);
    ownSpawn.OwnerId = playerId;

    var snapshot = new WorldSnapshotMessage { OwnController = ownSpawn };

    foreach (var controller in _world.Controllers.Where(c => c.Id != playerController.Id))
    {
      var spawnMsg = BuildSpawnMessage(controller);
      if (controller.ControllerId == ID_CONTROLLER.PLAYER)
        spawnMsg.ControllerType = ID_CONTROLLER.REMOTE_PLAYER;
      snapshot.Controllers.Add(spawnMsg);
    }
    foreach (var bg in _world.Backgrounds)
    {
      snapshot.Controllers.Add(BuildSpawnMessage(bg));
    }
    foreach (var fg in _world.Foregrounds)
    {
      snapshot.Controllers.Add(BuildSpawnMessage(fg));
    }

    return snapshot;
  }

  private ControllerSpawnMessage BuildSpawnMessage(Controller controller)
  {
    var message = new ControllerSpawnMessage
    {
      Id = controller.Id,
      ControllerType = controller.ControllerId,
      Position = controller.Position.Value
    };

    foreach (var entity in controller.Entities)
    {
      if (entity is CompositeController composite)
      {
        message.Composites.Add(NetworkMessageFactory.CreateCompositeSpawnData(composite));
      }
      else if (entity is WorldEntity worldEntity)
      {
        message.DirectEntities.Add(new EntitySpawnData
        {
          Id = worldEntity.Id,
          EntityType = worldEntity.EntityID,
          Position = worldEntity.Position.Value,
          Velocity = worldEntity.Velocity.Value,
          Rotation = worldEntity.Rotation.Value
        });
      }
    }

    return message;
  }
}
