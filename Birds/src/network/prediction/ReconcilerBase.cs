using Birds.src.api.contracts;
using Birds.src.modules.controller.steering;
using Birds.src.network.sync;
using Birds.src.player;
using Birds.src.session.world;

namespace Birds.src.prediction;

public abstract class ReconcilerBase : IReconciler
{
  public abstract void OnTick(World world, long tick);

  public virtual void OnPostUpdate(World world, Player localPlayer, long sequenceNumber) { }

  public abstract void OnServerState(
      GameStateMessage state,
      World world,
      Player localPlayer,
      InputBuffer inputBuffer,
      NetworkInputState localPlayerInput);

  protected void ApplyServerCorrections(GameStateMessage state, World world, Player localPlayer, bool skipLocalPlayer)
  {
    foreach (var update in state.ContainerUpdates.Values)
    {
      var container = ContainerFinder.FindById(world, update.Id);
      if (container == null) continue;

      if (skipLocalPlayer && ContainerFinder.IsInPlayerHierarchy(container, localPlayer)) continue;

      if (update.Position.HasValue) container.Position.Value = update.Position.Value;
      if (update.Velocity.HasValue) container.Velocity.Value = update.Velocity.Value;
      if (update.Rotation.HasValue) container.Rotation.Value = update.Rotation.Value;
    }
  }

  protected void ApplyRemotePlayerInputStates(GameStateMessage state, World world, Player localPlayer)
  {
    foreach (var controller in world.Controllers)
    {
      if (localPlayer?.Controller == controller) continue;

      var steeringModule = controller.GetModule<RemotePlayerSteeringModule>();
      if (steeringModule == null) continue;

      if (state.PlayerInputStates.TryGetValue(controller.Id, out var inputState))
        steeringModule.InputState.ApplyInput(inputState);
    }
  }
}