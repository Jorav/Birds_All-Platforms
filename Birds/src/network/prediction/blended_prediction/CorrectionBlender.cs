using Birds.src.events;
using Birds.src.modules.composite;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Birds.src.prediction.blended_prediciton;

public class CorrectionBlender
{
  private const float BlendFractionPerTick = 0.1f;
  private const float RemainingErrorCutoff = 0.01f;
  private const float PositionDeadZone = 0.5f;
  private const float PositionSnapDistance = 128f;
  private const float VelocityDeadZone = 0.05f;
  private const float RotationSnapAngle = 1f;

  private readonly Dictionary<IModuleContainer, PendingCorrection> _pendingCorrections = new();

  public void CorrectPosition(IModuleContainer container, Vector2 error)
  {
    var pending = GetPending(container);
    float errorLength = error.Length();

    if (errorLength > PositionSnapDistance)
    {
      container.Position.Value += error;
      pending.Position = Vector2.Zero;
      return;
    }

    pending.Position = errorLength < PositionDeadZone ? Vector2.Zero : error;
  }

  public void CorrectVelocity(IModuleContainer container, Vector2 error)
  {
    var pending = GetPending(container);
    pending.Velocity = error.Length() < VelocityDeadZone ? Vector2.Zero : error;
  }

  public void CorrectRotation(IModuleContainer container, float error)
  {
    float wrappedError = MathHelper.WrapAngle(error);

    if (Math.Abs(wrappedError) <= RotationSnapAngle)
    {
      return;
    }

    container.Rotation.Value += wrappedError;
    container.GetModule<CohesiveGroupRotationModule>()?.AcceptExternalRotation();
  }

  public void ApplyPendingCorrections()
  {
    foreach (var (container, pending) in _pendingCorrections)
    {
      if (pending.Position != Vector2.Zero)
      {
        container.Position.Value += TakeStep(ref pending.Position);
      }

      if (pending.Velocity != Vector2.Zero)
      {
        container.Velocity.Value += TakeStep(ref pending.Velocity);
      }
    }
  }

  private static Vector2 TakeStep(ref Vector2 remainingError)
  {
    var step = remainingError * BlendFractionPerTick;
    remainingError -= step;

    if (remainingError.LengthSquared() < RemainingErrorCutoff * RemainingErrorCutoff)
    {
      step += remainingError;
      remainingError = Vector2.Zero;
    }

    return step;
  }

  private PendingCorrection GetPending(IModuleContainer container)
  {
    if (!_pendingCorrections.TryGetValue(container, out var pending))
    {
      pending = new PendingCorrection();
      _pendingCorrections[container] = pending;
    }

    return pending;
  }

  private class PendingCorrection
  {
    public Vector2 Position;
    public Vector2 Velocity;
  }
}