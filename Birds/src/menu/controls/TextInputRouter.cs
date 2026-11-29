using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Birds.src.menu.controls;

public class TextInputRouter
{
  public ITextReceiver ActiveReceiver { get; set; }

  public void Route(TextInputEventArgs eventArgs)
  {
    if (ActiveReceiver == null)
    {
      return;
    }

    if (eventArgs.Key == Keys.Back)
    {
      ActiveReceiver.ReceiveBackspace();
      return;
    }

    if (!char.IsControl(eventArgs.Character))
    {
      ActiveReceiver.ReceiveCharacter(eventArgs.Character);
    }
  }
}