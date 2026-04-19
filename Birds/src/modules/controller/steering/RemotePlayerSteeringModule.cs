using Birds.src.modules.controller.steering;
using Birds.src.player;
using Microsoft.Xna.Framework;

namespace Birds.src.modules.controller.steering;

public class RemotePlayerSteeringModule(NetworkInputState inputState) : SteeringModule()
{
  public NetworkInputState InputState { get; } = inputState;

  public override bool ShouldAccelerate => InputState.IsPressed;
  public override Vector2 PositionLookedAt => InputState.PositionGameCoords;
}
