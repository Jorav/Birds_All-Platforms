using System.Collections.Generic;

namespace Birds.src.utility.factories.model.entity;

public class WorldEntityConfiguration
{
  public Dictionary<string, object> Properties { get; set; } = new();
  public List<ModuleConfigurationEntry> Modules { get; set; } = new();
}