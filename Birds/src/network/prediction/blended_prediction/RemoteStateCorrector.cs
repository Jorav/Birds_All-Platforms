using Birds.src.api.contracts;
using Birds.src.modules.controller.steering;
using Birds.src.session.world;

namespace Birds.src.prediction.blended_prediciton;

public class RemoteStateCorrector(
    CorrectionBlender correctionBlender,
    ContainerIndex containerIndex,
    LocalPlayerCorrector localPlayerCorrector)
{
  public void Correct(GameStateMessage state, World world)
  {
    ApplyRemoteInputs(state, world);

    foreach (var update in state.ContainerUpdates.Values)
    {
      if (localPlayerCorrector.Owns(update.Id))
      {
        continue;
      }

      if (!containerIndex.TryGet(update.Id, out var container))
      {
        continue;
      }

      if (update.Position.HasValue)
      {
        correctionBlender.CorrectPosition(container, update.Position.Value - container.Position.Value);
      }

      if (update.Velocity.HasValue)
      {
        correctionBlender.CorrectVelocity(container, update.Velocity.Value - container.Velocity.Value);
      }

      if (update.Rotation.HasValue)
      {
        correctionBlender.CorrectRotation(container, update.Rotation.Value - container.Rotation.Value);
      }
    }
  }

  private static void ApplyRemoteInputs(GameStateMessage state, World world)
  {
    if (state.PlayerInputStates.Count == 0)
    {
      return;
    }

    foreach (var controller in world.Controllers)
    {
      var steeringModule = controller.GetModule<RemotePlayerSteeringModule>();

      if (steeringModule == null)
      {
        continue;
      }

      if (state.PlayerInputStates.TryGetValue(controller.Id, out var inputMessage))
      {
        steeringModule.InputState.ApplyInput(inputMessage);
      }
    }
  }
}