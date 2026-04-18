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
  private readonly bool _isHost;

  private WorldRenderer _worldRenderer;
  private bool _isInitialized = false;
  private bool _worldSnapshotReceived = false;
  private long _lastReceivedServerTick = -1;

  private readonly InputBuffer _inputBuffer = new();
  private readonly Reconciler _reconciler = new();
  private readonly TickManager _tickManager = new();

  private TimeSpan _networkSendAccumulator = TimeSpan.Zero;
  private readonly TimeSpan _networkSendRate = TimeSpan.FromSeconds(1f / 20f);

  public MultiplayerSession(
      ClientSession session,
      Input input,
      Game1 game,
      GraphicsDevice graphicsDevice,
      IClientNetworkTransport networkTransport,
      bool isHost = false) : base(session, input)
  {
    _game = game;
    _graphicsDevice = graphicsDevice;
    _networkTransport = networkTransport;
    _isHost = isHost;
  }

  public override async Task Initialize()
  {
    await Connect();
    SendPlayerJoin();

    int timeout = 0;
    while ((LocalPlayer == null || !_worldSnapshotReceived) && timeout < 100)
    {
      _networkTransport.PollEvents();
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
    await _networkTransport.Connect();
    _networkTransport.StateReceived += OnGameStateReceived;
    _networkTransport.ControllerSpawnReceived += OnControllerSpawned;
    _networkTransport.WorldSnapshotReceived += OnWorldSnapshotReceived;
  }

  private void SendPlayerJoin()
  {
    _networkTransport.SendPlayerJoin(new PlayerJoinRequest
    {
      DisplayName = ClientSession.Current.DisplayName
    });
  }

  private void OnWorldSnapshotReceived(WorldSnapshotMessage snapshot)
  {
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

    Controller controller = ControllerFactory.Create(allEntities, msg.ControllerType,
        msg.OwnerId == localPlayerId ? input : null);
    controller.Id = msg.Id;
    controller.Position.Value = msg.Position;

    if (msg.OwnerId == localPlayerId)
    {
      var player = new Player(localPlayerId, input);
      player.SetController(controller);
      AddPlayer(player);
    }

    switch (msg.ControllerType)
    {
      case ID_CONTROLLER.BACKGROUND_SUN:
        world.Backgrounds.Add((Background)controller);
        break;
      case ID_CONTROLLER.FOREGROUND_CLOUD:
        world.Foregrounds.Add((Background)controller);
        break;
      case ID_CONTROLLER.PLAYER:
      case ID_CONTROLLER.REMOTE_PLAYER:
        world.AddPlayerController(controller);
        break;
      default:
        world.AddController(controller);
        break;
    }
  }

  private void OnGameStateReceived(GameStateMessage gameState)
  {
    if (!_isInitialized) return;

    if (gameState.Tick <= _lastReceivedServerTick) return;
    _lastReceivedServerTick = gameState.Tick;

    _tickManager.SynchronizeWithServer(gameState.Tick);
    _inputBuffer.RemoveProcessedInputs(gameState.LastProcessedSequenceNumber);

    if (LocalPlayer != null)
    {
      var unprocessedInputs = _inputBuffer.GetUnprocessedInputs();
      var networkInput = new NetworkInputState();
      _reconciler.ReconcileState(LocalPlayer.Controller, gameState, unprocessedInputs, networkInput);
    }

    ApplyGameStateToOtherEntities(gameState);
  }

  private void ApplyGameStateToOtherEntities(GameStateMessage gameState)
  {
    long ticksBehind = _tickManager.CurrentTick - gameState.Tick;
    if (ticksBehind < 0) ticksBehind = 0;

    foreach (var update in gameState.ContainerUpdates.Values)
    {
      var container = ContainerFinder.FindById(world, update.Id);
      if (container == null) continue;

      bool isLocalPlayer = ContainerFinder.IsInPlayerHierarchy(container, LocalPlayer);

      if (!isLocalPlayer)
      {
        if (update.Position.HasValue)
        {
          Vector2 extrapolatedPosition = update.Position.Value;
          if (update.Velocity.HasValue)
          {
            extrapolatedPosition += update.Velocity.Value * ticksBehind;
          }
          container.Position.Value = extrapolatedPosition;
        }
        if (update.Velocity.HasValue) container.Velocity.Value = update.Velocity.Value;
        if (update.Rotation.HasValue) container.Rotation.Value = update.Rotation.Value;
      }
    }
  }

  public override void Update(GameTime gameTime)
  {
    if (!_isInitialized) return;

    _tickManager.IncrementTick();
    _networkTransport.PollEvents();

    var currentInput = new InputMessage
    {
      PlayerId = localPlayerId,
      SequenceNumber = _tickManager.NextSequenceNumber(),
      IsPressed = input.IsPressed,
      PositionGameCoords = input.PositionGameCoords,
      CameraPosition = LocalPlayer?.Camera?.Position ?? Vector2.Zero,
      CameraZoom = LocalPlayer?.Camera?.Zoom ?? 1f
    };

    _inputBuffer.AddInput(currentInput);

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

  public override async Task Disconnect()
  {
    _networkTransport.StateReceived -= OnGameStateReceived;
    _networkTransport.ControllerSpawnReceived -= OnControllerSpawned;
    _networkTransport.WorldSnapshotReceived -= OnWorldSnapshotReceived;
    await _networkTransport.Disconnect();
  }
}
