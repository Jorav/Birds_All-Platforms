using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Birds.src.session.world;

public class WorldSnapshot
{
  public long Tick { get; init; }
  public List<ContainerSnapshot> Controllers { get; init; } = new();
  public List<ContainerSnapshot> Backgrounds { get; init; } = new();
  public List<ContainerSnapshot> Foregrounds { get; init; } = new();
}

public class ContainerSnapshot
{
  public string Id { get; init; }
  public Vector2 Position { get; init; }
  public Vector2 Velocity { get; init; }
  public float Rotation { get; init; }
  public List<ContainerSnapshot> Children { get; init; } = new();
}
