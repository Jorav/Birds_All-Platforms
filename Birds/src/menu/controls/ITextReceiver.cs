namespace Birds.src.menu.controls;

public interface ITextReceiver
{
  void ReceiveCharacter(char character);
  void ReceiveBackspace();
}