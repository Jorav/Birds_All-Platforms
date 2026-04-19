using Birds.src.api.client;
using Birds.src.api.contracts;
using Birds.src.api.transport;
using Birds.src.containers.composite;
using Birds.src.containers.controller;
using Birds.src.containers.entity;
using Birds.src.events;
using Birds.src.factories;
using Birds.src.api.network;
using Birds.src.network.sync;
using Birds.src.player;
using Birds.src.prediction;
using Birds.src.session.world;
using Birds.src.utility;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace Birds.src.session;

public class MultiplayerSession : GameSession
{
  private readonly Game1 _game;
  private readonly GraphicsDevice _graphicsDevice;
  private readonly IClientNetworkTransport _networkTransport;
  private readonly IReconciler _reconciler;

  private WorldRenderer _worldRenderer;
  private bool _isInitialized = false;
  private bool _worldSnapshotReceived = false;

  private readonly ConcurrentQueue<Action> _networkEventQueue = new();
  private readonly InputBuffer _inputBuffer = new();
  private readonly TickManager _tickManager = new();

  private TimeSpan _networkSendAccumulator = TimeSpan.Zero;
  private readonly TimeSpan _networkSendRate = TimeSpan.FromSeconds(1f / 20f);

  private readonly Action<GameStateMessage> _onStateReceived;
  private readonly Action<ControllerSpawnMessage> _onControllerSpawnReceived;
  private readonly Action<WorldSnapshotMessage> _onWorldSnapshotReceived;

  public MultiplayerSession(
      ClientSession session,
      Input input,
      Game1 game,
      GraphicsDevice graphicsDevice,
      IClientNetworkTransport networkTransport,
      IReconciler reconciler) : base(session, input)
  {
    _game = game;
    _graphicsDevice = graphicsDevice;
    _networkTransport = networkTransport;
    _reconciler = reconciler;

    _onStateReceived = state =>
        _networkEventQueue.Enqueue(() => OnGameStateReceived(state));
    _onControllerSpawnReceived = spawn =>
        _networkEventQueue.Enqueue(() => OnControllerSpawned(spawn));
    _onWorldSnapshotReceived = snapshot =>
        _networkEventQueue.Enqueue(() => OnWorldSnapshotReceived(snapshot));
  }

  public override async Task Initialize()
  {
    await Connect();
    SendPlayerJoin();

    int timeout = 0;
    while ((LocalPlayer == null || !_worldSnapshotReceived) && timeout < 100)
    {
      _networkTransport.PollEvents();
      ProcessNetworkQueue();
      await Task.Delay(50);
      timeout++;
    }

    if (LocalPlayer == null) throw new Exception("Timed out waiting for local player spawn");
    if (!_worldSnapshotReceived) throw new Exception("Timed out waiting for world snapshot");

    _worldRenderer = new WorldRenderer(world, LocalPlayer.Camera);
    _isInitialized = true;
  }

  public override async Task Connect()
  {
    _networkTransport.StateReceived += _onStateReceived;
    _networkTransport.ControllerSpawnReceived += _onControllerSpawnReceived;
    _networkTransport.WorldSnapshotReceived += _onWorldSnapshotReceived;

    await _networkTransport.Connect();
  }

  public override async Task Disconnect()
  {
    _networkTransport.StateReceived -= _onStateReceived;
    _networkTransport.ControllerSpawnReceived -= _onControllerSpawnReceived;
    _networkTransport.WorldSnapshotReceived -= _onWorldSnapshotReceived;

    await _networkTransport.Disconnect();
  }

  private void SendPlayerJoin()
  {
    _networkTransport.SendPlayerJoin(new PlayerJoinRequest
    {
      DisplayName = ClientSession.Current.DisplayName
    });
  }

  public override void Update(GameTime gameTime)
  {
    if (!_isInitialized) return;

    _tickManager.IncrementTick();

    _networkTransport.PollEvents();
    ProcessNetworkQueue();

    var currentInput = CaptureInput();
    _inputBuffer.AddInput(currentInput);

    _reconciler.OnTick(world, _tickManager.CurrentTick);

    world.Update(gameTime);
    LocalPlayer?.Update(gameTime);

    _networkSendAccumulator += gameTime.ElapsedGameTime;
    if (_networkSendAccumulator >= _networkSendRate)
    {
      _networkTransport.SendInput(currentInput);
      _networkSendAccumulator -= _networkSendRate;
    }
  }

  public override void Draw(GameTime gameTime, SpriteBatch spriteBatch)
  {
    if (!_isInitialized) return;
    _graphicsDevice.Clear(Color.CornflowerBlue);
    _worldRenderer.Draw(spriteBatch);
  }

  private void ProcessNetworkQueue()
  {
    while (_networkEventQueue.TryDequeue(out var action))
      action();
  }

  private InputMessage CaptureInput()
  {
    return new InputMessage
    {
      PlayerId = localPlayerId,
      SequenceNumber = _tickManager.NextSequenceNumber(),
      Tick = _tickManager.CurrentTick,
      IsPressed = input.IsPressed,
      PositionGameCoords = input.PositionGameCoords,
      CameraPosition = LocalPlayer?.Camera?.Position ?? Vector2.Zero,
      CameraZoom = LocalPlayer?.Camera?.Zoom ?? 1f
    };
  }

  private void OnWorldSnapshotReceived(WorldSnapshotMessage snapshot)
  {
    _tickManager.SynchronizeWithServer(snapshot.Tick);
    localPlayerId = snapshot.OwnController.OwnerId;
    OnControllerSpawned(snapshot.OwnController);
    foreach (var controllerSpawn in snapshot.Controllers)
      OnControllerSpawned(controllerSpawn);
    _worldSnapshotReceived = true;
  }

  private void OnControllerSpawned(ControllerSpawnMessage msg)
  {
    var allEntities = new List<IEntity>();

    foreach (var entityData in msg.DirectEntities)
    {
      var entity = WorldEntityFactory.GetEntity(entityData.Position, entityData.EntityType);
      entity.Velocity.Value = entityData.Velocity;
      entity.Rotation.Value = entityData.Rotation;
      entity.Id = entityData.Id;
      allEntities.Add(entity);
    }

    foreach (var compositeData in msg.Composites)
    {
      var entities = NetworkMessageFactory.CreateEntitiesFromSpawnData(compositeData);
      var composite = CompositeControllerFactory.GetComposite(entities.Cast<IEntity>().ToList());
      composite.Id = compositeData.Id;
      composite.Position.Value = compositeData.SpawnPosition;
      allEntities.Add(composite);
    }

    bool isLocal = msg.OwnerId == localPlayerId;

    IInputState controllerInput = isLocal
        ? input
        : new NetworkInputState();

    var controller = ControllerFactory.Create(allEntities, msg.ControllerType, controllerInput);
    controller.Id = msg.Id;
    controller.Position.Value = msg.Position;

    if (isLocal)
    {
      var player = new Player(localPlayerId, input);
      player.SetController(controller);
      AddPlayer(player);
    }

    switch (msg.ControllerType)
    {
      case ID_CONTROLLER.PLAYER:
      case ID_CONTROLLER.REMOTE_PLAYER:
        world.AddPlayerController(controller);
        break;
      case ID_CONTROLLER.BACKGROUND_SUN:
        world.Backgrounds.Add((Background)controller);
        break;
      case ID_CONTROLLER.FOREGROUND_CLOUD:
        world.Foregrounds.Add((Background)controller);
        break;
      default:
        world.AddController(controller);
        break;
    }
  }

  private void OnGameStateReceived(GameStateMessage state)
  {
    if (!_isInitialized) return;

    var localPlayer = LocalPlayer;
    if (localPlayer?.Controller == null) return;

    Debug.WriteLine($"[Client] Server tick: {state.Tick}, Client tick: {_tickManager.CurrentTick}, Delta: {_tickManager.CurrentTick - state.Tick}");

    if (localPlayer.Controller.Position.Value != default)
    {
      if (state.ContainerUpdates.TryGetValue(localPlayer.Controller.Id, out var update) && update.Position.HasValue)
      {
        Debug.WriteLine($"[Client] Local player position - Client: {localPlayer.Controller.Position.Value}, Server: {update.Position.Value}, Diff: {Vector2.Distance(localPlayer.Controller.Position.Value, update.Position.Value)}");
      }
    }

    _reconciler.OnServerState(state, world, localPlayer, _inputBuffer, null);
  }

}
