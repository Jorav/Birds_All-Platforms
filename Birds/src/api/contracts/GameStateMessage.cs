using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace Birds.src.api.contracts;

public class GameStateMessage
{
  public long Tick { get; set; }
  public string PlayerId { get; set; }
  public long LastProcessedSequenceNumber { get; set; }
  public bool ProcessedNewInputThisTick { get; set; }
  public Dictionary<string, ContainerStateUpdate> ContainerUpdates { get; set; } = new();
  public Dictionary<string, InputMessage> PlayerInputStates { get; set; } = new();
}

public class ContainerStateUpdate
{
  public string Id { get; set; }
  public Vector2? Position { get; set; }
  public Vector2? Velocity { get; set; }
  public float? Rotation { get; set; }
}
