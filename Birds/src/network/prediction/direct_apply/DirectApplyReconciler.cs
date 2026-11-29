using Birds.src.api.contracts;
using Birds.src.player;
using Birds.src.session.world;

namespace Birds.src.prediction.direct_apply;

public class DirectApplyReconciler : ReconcilerBase
{
  public override void OnTick(World world, long tick) { }

  public override void OnServerState(
      GameStateMessage state,
      World world,
      Player localPlayer,
      InputBuffer inputBuffer,
      NetworkInputState localPlayerInput)
  {
    ApplyServerCorrections(state, world, localPlayer, skipLocalPlayer: false);
    ApplyRemotePlayerInputStates(state, world, localPlayer);
    inputBuffer.RemoveProcessedInputs(state.LastProcessedSequenceNumber);
  }
}
