using Birds.src.api.contracts;
using Birds.src.player;
using Birds.src.session.world;

namespace Birds.src.prediction.blended_prediciton;

public class BlendedPredictionReconciler : IReconciler
{
  private readonly ContainerIndex _containerIndex = new();
  private readonly CorrectionBlender _correctionBlender = new();
  private readonly LocalPlayerCorrector _localPlayerCorrector;
  private readonly RemoteStateCorrector _remoteStateCorrector;

  public BlendedPredictionReconciler()
  {
    _localPlayerCorrector = new LocalPlayerCorrector(_correctionBlender);
    _remoteStateCorrector = new RemoteStateCorrector(_correctionBlender, _containerIndex, _localPlayerCorrector);
  }

  public void OnTick(World world, long tick)
  {
    _correctionBlender.ApplyPendingCorrections();
  }

  public void OnPostUpdate(World world, Player localPlayer, long sequenceNumber)
  {
    _localPlayerCorrector.UseController(localPlayer?.Controller);
    _localPlayerCorrector.RecordPrediction(sequenceNumber);
  }

  public void OnServerState(
      GameStateMessage state,
      World world,
      Player localPlayer,
      InputBuffer inputBuffer,
      NetworkInputState localPlayerInput)
  {
    _containerIndex.RefreshIfWorldChanged(world);
    _localPlayerCorrector.UseController(localPlayer?.Controller);

    _localPlayerCorrector.Correct(state);
    _remoteStateCorrector.Correct(state, world);

    inputBuffer.RemoveProcessedInputs(state.LastProcessedSequenceNumber);
  }
}