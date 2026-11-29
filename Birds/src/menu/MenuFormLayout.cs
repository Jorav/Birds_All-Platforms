using Birds.src.menu.controls;
using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace Birds.src.menu;

public static class MenuFormLayout
{
  private const float Spacing = 10f;
  private const float FieldHeight = 40f;
  private const float StatusOffset = 30f;

  public static void Apply(
      IReadOnlyList<TextInputBox> fields,
      MenuLabel statusLabel,
      int buttonCount,
      Vector2 buttonDimensions)
  {
    float centerX = Game1.ScreenWidth / 2f;
    float buttonsHeight = buttonCount * buttonDimensions.Y + (buttonCount - 1) * Spacing;
    float buttonsTop = Game1.ScreenHeight / 2f - buttonsHeight / 2f;
    float nextFieldBottom = buttonsTop - Spacing;

    for (int index = fields.Count - 1; index >= 0; index--)
    {
      float fieldTop = nextFieldBottom - FieldHeight;

      fields[index].Rectangle = new Rectangle(
          (int)(centerX - buttonDimensions.X / 2f),
          (int)fieldTop,
          (int)buttonDimensions.X,
          (int)FieldHeight);

      nextFieldBottom = fieldTop - Spacing;
    }

    statusLabel.Position = new Vector2(centerX, buttonsTop + buttonsHeight + StatusOffset);
  }
}