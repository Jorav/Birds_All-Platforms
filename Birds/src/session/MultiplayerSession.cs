using Birds.src.api.client;
using Birds.src.api.contracts;
using Birds.src.api.transport;
using Birds.src.player;
using Birds.src.prediction;
using Birds.src.session.world;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;

namespace Birds.src.session;

public class MultiplayerSession : GameSession
{
  private const int SnapshotWaitAttempts = 100;
  private const int SnapshotWaitIntervalMilliseconds = 50;

  private readonly GraphicsDevice _graphicsDevice;
  private readonly IClientNetworkTransport _networkTransport;
  private readonly IReconciler _reconciler;
  private readonly ControllerSpawner _controllerSpawner;
  private readonly InputSender _inputSender;
  private readonly InputBuffer _inputBuffer = new();
  private readonly TickManager _tickManager = new();
  private readonly ConcurrentQueue<Action> _networkEventQueue = new();

  private readonly Action<GameStateMessage> _onStateReceived;
  private readonly Action<ControllerSpawnMessage> _onControllerSpawnReceived;
  private readonly Action<WorldSnapshotMessage> _onWorldSnapshotReceived;

  private WorldRenderer _worldRenderer;
  private bool _isInitialized;
  private bool _worldSnapshotReceived;

  public MultiplayerSession(
      ClientSession session,
      Input input,
      GraphicsDevice graphicsDevice,
      IClientNetworkTransport networkTransport,
      IReconciler reconciler) : base(session, input)
  {
    _graphicsDevice = graphicsDevice;
    _networkTransport = networkTransport;
    _reconciler = reconciler;
    _controllerSpawner = new ControllerSpawner(world, input);
    _inputSender = new InputSender(networkTransport, input, _tickManager);

    _onStateReceived = state => _networkEventQueue.Enqueue(() => OnGameStateReceived(state));
    _onControllerSpawnReceived = spawn => _networkEventQueue.Enqueue(() => OnControllerSpawned(spawn));
    _onWorldSnapshotReceived = snapshot => _networkEventQueue.Enqueue(() => OnWorldSnapshotReceived(snapshot));
  }

  public override async Task Initialize()
  {
    await Connect();
    SendPlayerJoin();

    int attempts = 0;
    while ((LocalPlayer == null || !_worldSnapshotReceived) && attempts < SnapshotWaitAttempts)
    {
      _networkTransport.PollEvents();
      ProcessNetworkQueue();
      await Task.Delay(SnapshotWaitIntervalMilliseconds);
      attempts++;
    }

    if (LocalPlayer == null)
    {
      throw new Exception("Timed out waiting for local player spawn");
    }

    if (!_worldSnapshotReceived)
    {
      throw new Exception("Timed out waiting for world snapshot");
    }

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

  public override void Update(GameTime gameTime)
  {
    if (!_isInitialized)
    {
      return;
    }

    _tickManager.IncrementTick();

    _networkTransport.PollEvents();
    ProcessNetworkQueue();

    var currentInput = _inputSender.CaptureAndSend(localPlayerId, LocalPlayer.Camera);
    _inputBuffer.AddInput(currentInput);

    _reconciler.OnTick(world, _tickManager.CurrentTick);
    world.Update(gameTime);
    _reconciler.OnPostUpdate(world, LocalPlayer, currentInput.SequenceNumber);

    LocalPlayer.Update(gameTime);
  }

  public override void Draw(GameTime gameTime, SpriteBatch spriteBatch)
  {
    if (!_isInitialized)
    {
      return;
    }

    _graphicsDevice.Clear(Color.CornflowerBlue);
    _worldRenderer.Draw(spriteBatch);
  }

  private void SendPlayerJoin()
  {
    _networkTransport.SendPlayerJoin(new PlayerJoinRequest
    {
      DisplayName = ClientSession.Current.DisplayName
    });
  }

  private void ProcessNetworkQueue()
  {
    while (_networkEventQueue.TryDequeue(out var action))
    {
      action();
    }
  }

  private void OnWorldSnapshotReceived(WorldSnapshotMessage snapshot)
  {
    _tickManager.SynchronizeWithServer(snapshot.Tick);
    localPlayerId = snapshot.OwnController.OwnerId;

    OnControllerSpawned(snapshot.OwnController);

    foreach (var controllerSpawn in snapshot.Controllers)
    {
      OnControllerSpawned(controllerSpawn);
    }

    _worldSnapshotReceived = true;
  }

  private void OnControllerSpawned(ControllerSpawnMessage message)
  {
    bool isLocal = localPlayerId != null && message.OwnerId == localPlayerId;
    var controller = _controllerSpawner.Spawn(message, isLocal);

    if (!isLocal)
    {
      return;
    }

    var player = new Player(localPlayerId, input);
    player.SetController(controller);
    AddPlayer(player);
  }

  private void OnGameStateReceived(GameStateMessage state)
  {
    if (!_isInitialized || LocalPlayer?.Controller == null)
    {
      return;
    }

    _reconciler.OnServerState(state, world, LocalPlayer, _inputBuffer, null);
  }
}