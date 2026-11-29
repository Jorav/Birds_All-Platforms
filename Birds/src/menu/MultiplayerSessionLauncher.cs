using Birds.src.api.client;
using Birds.src.network;
using Birds.src.player;
using Birds.src.prediction.blended_prediciton;
using Birds.src.session;
using Microsoft.Xna.Framework.Graphics;
using System.Threading.Tasks;

namespace Birds.src.menu;

public class MultiplayerSessionLauncher(Game1 game, GraphicsDevice graphicsDevice, Input input)
{
  public async Task JoinAsync(string address, int port)
  {
    var networkTransport = new LiteNetLibClientTransport(address, port);

    var multiplayerSession = new MultiplayerSession(
        ClientSession.Current,
        input,
        graphicsDevice,
        networkTransport,
        new BlendedPredictionReconciler());

    try
    {
      await multiplayerSession.Initialize();
    }
    catch
    {
      await multiplayerSession.Disconnect();
      throw;
    }

    game.ChangeState(multiplayerSession);
  }
}