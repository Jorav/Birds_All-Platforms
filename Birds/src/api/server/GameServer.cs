using Birds.src.api.contracts;
using Birds.src.api.network;
using Birds.src.api.transport;
using Birds.src.containers.composite;
using Birds.src.containers.controller;
using Birds.src.containers.entity;
using Birds.src.network.sync;
using Birds.src.player;
using Birds.src.session.world;
using Birds.src.utility;
using Microsoft.Xna.Framework;
using System;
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

  private Dictionary<string, Queue<InputMessage>> _playerInputQueues = new();
  private Dictionary<string, Player> _players = new();
  private Dictionary<string, long> _lastProcessedSequenceNumbers = new();

  public GameServer(IServerNetworkTransport networkTransport)
  {
    _networkTransport = networkTransport;
    _world = new World();

    _networkTransport.InputReceived += OnInputReceived;
    _networkTransport.PlayerConnected += OnPlayerConnected;
    _networkTransport.PlayerDisconnected += OnPlayerDisconnected;
    _networkTransport.PlayerJoinRequested += OnPlayerJoinRequested;

    WorldInitializer.Initialize(_world);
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
    var player = new Player(playerId, networkInput);
    var playerController = _world.AddPlayer(networkInput);
    player.SetController(playerController);
    _players[playerId] = player;
    _lastProcessedSequenceNumbers[playerId] = 0;
    _playerInputQueues[playerId] = new Queue<InputMessage>();

    var snapshot = BuildWorldSnapshot(playerId, playerController);
    Debug.WriteLine($"[Server] Sending world snapshot to {playerId} ({snapshot.Controllers.Count} controllers)");
    _networkTransport.SendWorldSnapshot(snapshot, playerId);

    var newPlayerSpawnMsg = BuildSpawnMessage(playerController);
    newPlayerSpawnMsg.ControllerType = ID_CONTROLLER.REMOTE_PLAYER;
    foreach (var otherPlayerId in _players.Keys.Where(id => id != playerId))
    {
      Debug.WriteLine($"[Server] Notifying {otherPlayerId} of new player controller {playerController.Id}");
      _networkTransport.SendControllerSpawn(newPlayerSpawnMsg, otherPlayerId);
    }
  }

  private WorldSnapshotMessage BuildWorldSnapshot(string playerId, Controller playerController)
  {
    var ownSpawn = BuildSpawnMessage(playerController);
    ownSpawn.OwnerId = playerId;

    var snapshot = new WorldSnapshotMessage { OwnController = ownSpawn };

    foreach (var c in _world.Controllers.Where(c => c.Id != playerController.Id))
    {
      var spawnMsg = BuildSpawnMessage(c);
      if (c.ControllerId == ID_CONTROLLER.PLAYER)
        spawnMsg.ControllerType = ID_CONTROLLER.REMOTE_PLAYER;
      snapshot.Controllers.Add(spawnMsg);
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

  private void OnInputReceived(InputMessage input)
  {
    if (_playerInputQueues.TryGetValue(input.PlayerId, out var queue))
      queue.Enqueue(input);
  }

  private void OnPlayerConnected(string playerId)
  {
    Debug.WriteLine($"[Server] Player connected: {playerId}");
  }

  private void OnPlayerDisconnected(string playerId)
  {
    Debug.WriteLine($"[Server] Player disconnected: {playerId}");
    if (_players.TryGetValue(playerId, out var player))
    {
      _world.RemovePlayer(player.Controller);
      _players.Remove(playerId);
      _lastProcessedSequenceNumbers.Remove(playerId);
      _playerInputQueues.Remove(playerId);
    }
  }

  public void Update(GameTime gameTime)
  {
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

  private void ApplyPlayerInputs()
  {
    foreach (var kvp in _playerInputQueues)
    {
      string playerId = kvp.Key;
      Queue<InputMessage> queue = kvp.Value;

      if (_players.TryGetValue(playerId, out var player) && player.InputState is NetworkInputState networkInput)
      {
        if (queue.Count > 0)
        {
          var input = queue.Dequeue();
          networkInput.ApplyInput(input);
          _lastProcessedSequenceNumbers[playerId] = input.SequenceNumber;
        }
      }
    }
  }

  private void SendGameStateUpdates()
  {
    var dirtyContainers = HierarchySync.GetDirtyContainers(_world);

    foreach (var playerId in _players.Keys)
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

      if (message.ContainerUpdates.Count > 0)
        _networkTransport.SendGameState(message, playerId);
    }

    HierarchySync.ClearDirtyFlags(dirtyContainers);
  }
}
