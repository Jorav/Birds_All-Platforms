using Birds.src.api;
using Birds.src.api.contracts;
using Birds.src.api.transport;
using Birds.src.player;
using Birds.src.prediction;
using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace Birds.src.session;

public class InputSender(
    IClientNetworkTransport networkTransport,
    Input input,
    TickManager tickManager)
{
  private readonly List<InputMessage> _recentInputs = new(NetworkSettings.InputRedundancy + 1);

  public InputMessage CaptureAndSend(string playerId, Camera camera)
  {
    var currentInput = new InputMessage
    {
      PlayerId = playerId,
      SequenceNumber = tickManager.NextSequenceNumber(),
      Tick = tickManager.CurrentTick,
      IsPressed = input.IsPressed,
      PositionGameCoords = input.PositionGameCoords,
      CameraPosition = camera?.Position ?? Vector2.Zero,
      CameraZoom = camera?.Zoom ?? 1f
    };

    _recentInputs.Add(currentInput);

    while (_recentInputs.Count > NetworkSettings.InputRedundancy)
    {
      _recentInputs.RemoveAt(0);
    }

    networkTransport.SendInputs(_recentInputs);

    return currentInput;
  }
}