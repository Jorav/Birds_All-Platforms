using Birds.src.api.contracts;
using LiteNetLib;
using LiteNetLib.Utils;
using System.Collections.Generic;

namespace Birds.src.network.serialization;

public static class InputSerialization
{
  public static void PutInputMessage(this NetDataWriter writer, InputMessage input)
  {
    writer.Put(input.SequenceNumber);
    writer.Put(input.Tick);
    writer.Put(input.IsPressed);
    writer.PutVector2(input.PositionGameCoords);
    writer.PutVector2(input.CameraPosition);
    writer.Put(input.CameraZoom);
  }

  public static InputMessage GetInputMessage(this NetPacketReader reader)
  {
    return new InputMessage
    {
      SequenceNumber = reader.GetLong(),
      Tick = reader.GetLong(),
      IsPressed = reader.GetBool(),
      PositionGameCoords = reader.GetVector2(),
      CameraPosition = reader.GetVector2(),
      CameraZoom = reader.GetFloat()
    };
  }

  public static void PutInputMessages(this NetDataWriter writer, IReadOnlyList<InputMessage> inputs)
  {
    writer.Put((byte)inputs.Count);

    foreach (var input in inputs)
    {
      writer.PutInputMessage(input);
    }
  }

  public static List<InputMessage> GetInputMessages(this NetPacketReader reader)
  {
    int count = reader.GetByte();
    var inputs = new List<InputMessage>(count);

    for (int index = 0; index < count; index++)
    {
      inputs.Add(reader.GetInputMessage());
    }

    return inputs;
  }
}