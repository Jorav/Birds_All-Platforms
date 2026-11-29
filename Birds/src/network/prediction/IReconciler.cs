using Birds.src.api.contracts;
using Birds.src.player;
using Birds.src.session.world;

namespace Birds.src.prediction;

public interface IReconciler
{
  void OnTick(World world, long tick);

  void OnPostUpdate(World world, Player localPlayer, long sequenceNumber);

  void OnServerState(
      GameStateMessage state,
      World world,
      Player localPlayer,
      InputBuffer inputBuffer,
      NetworkInputState localPlayerInput);
}