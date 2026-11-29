using Birds.src.modules.composite;
using Birds.src.modules.controller;
using Birds.src.modules.controller.steering;
using Birds.src.modules.entity;
using Birds.src.modules.entity.collision_handling;
using System;
using System.Collections.Concurrent;

namespace Birds.src.events;

/// <summary>
/// Decides which modules are "simulation only" and therefore skipped on replica containers
/// (remote entities whose state comes from the server and is interpolated instead).
/// Collision detection, mass, radius, position-aggregation and draw modules still run.
/// </summary>
public static class ReplicaPolicy
{
  private static readonly Type[] SimulationOnlyBaseTypes =
  {
    typeof(MovementModule),
    typeof(SteeringModule),
    typeof(CohesionModule),
    typeof(FlockingCohesionModule),
    typeof(CohesiveGroupRotationModule),
    typeof(SubEntityVelocityReseter),
    typeof(CollisionHandlerModule),
  };

  private static readonly ConcurrentDictionary<Type, bool> Cache = new();

  public static bool IsSimulationOnly(ModuleBase module)
  {
    return Cache.GetOrAdd(module.GetType(), static type =>
    {
      foreach (var baseType in SimulationOnlyBaseTypes)
        if (baseType.IsAssignableFrom(type)) return true;
      return false;
    });
  }
}
