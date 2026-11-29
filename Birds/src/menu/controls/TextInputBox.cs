using Birds.src.player;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;

namespace Birds.src.menu.controls;

public class TextInputBox : IComponent
{
  private const double CursorBlinkIntervalSeconds = 0.5;

  private readonly SpriteFont font;
  private readonly Texture2D background;
  private readonly Input input;
  private bool _showCursor;
  private double _cursorTimer;
  private KeyboardState _prevKeyState;

  public string Text { get; set; } = "";
  public string Prompt { get; set; } = "";
  public int MaxLength { get; set; } = int.MaxValue;
  public Func<char, bool> AcceptsCharacter { get; set; }
  public Rectangle Rectangle { get; set; }
  public bool IsActive { get; set; }

  public TextInputBox(Rectangle bounds, SpriteFont font, GraphicsDevice graphicsDevice, Input input = null)
  {
    Rectangle = bounds;
    this.font = font;
    this.input = input;
    background = new Texture2D(graphicsDevice, 1, 1);
    background.SetData(new[] { Color.White });
    IsActive = true;
  }

  public void Update(GameTime gameTime)
  {
    UpdateFocus();

    KeyboardState currentKeyState = Keyboard.GetState();

    if (IsActive)
    {
      UpdateCursor(gameTime);

      foreach (Keys key in currentKeyState.GetPressedKeys())
      {
        if (_prevKeyState.IsKeyUp(key))
        {
          HandleKeyPress(key);
        }
      }
    }

    _prevKeyState = currentKeyState;
  }

  public void Draw(SpriteBatch spriteBatch)
  {
    spriteBatch.Draw(background, Rectangle, IsActive ? Color.White : Color.Gray);
    string display = Prompt + Text + (IsActive && _showCursor ? "|" : "");
    spriteBatch.DrawString(font, display, new Vector2(Rectangle.X + 5, Rectangle.Y + 5), Color.Black);
  }

  private void UpdateFocus()
  {
    if (input == null || !input.WasJustPressed)
    {
      return;
    }

    IsActive = Rectangle.Contains(input.ScreenPosition.ToPoint());
  }

  private void UpdateCursor(GameTime gameTime)
  {
    _cursorTimer += gameTime.ElapsedGameTime.TotalSeconds;

    if (_cursorTimer >= CursorBlinkIntervalSeconds)
    {
      _showCursor = !_showCursor;
      _cursorTimer = 0;
    }
  }

  private void HandleKeyPress(Keys key)
  {
    if (key == Keys.Back)
    {
      if (Text.Length > 0)
      {
        Text = Text.Substring(0, Text.Length - 1);
      }

      return;
    }

    if (!TryGetCharacter(key, out char character))
    {
      return;
    }

    if (Text.Length >= MaxLength)
    {
      return;
    }

    if (AcceptsCharacter != null && !AcceptsCharacter(character))
    {
      return;
    }

    Text += character;
  }

  private static bool TryGetCharacter(Keys key, out char character)
  {
    if (key >= Keys.A && key <= Keys.Z)
    {
      character = (char)('A' + (key - Keys.A));
      return true;
    }

    if (key >= Keys.D0 && key <= Keys.D9)
    {
      character = (char)('0' + (key - Keys.D0));
      return true;
    }

    if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
    {
      character = (char)('0' + (key - Keys.NumPad0));
      return true;
    }

    switch (key)
    {
      case Keys.Space:
        character = ' ';
        return true;
      case Keys.OemPeriod:
      case Keys.Decimal:
        character = '.';
        return true;
      case Keys.OemMinus:
      case Keys.Subtract:
        character = '-';
        return true;
      default:
        character = '\0';
        return false;
    }
  }
}