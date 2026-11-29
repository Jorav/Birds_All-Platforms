using Birds.src.player;
using Birds.src.visual;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace Birds.src.menu.controls;

public class TextInputField : IComponent, ITextReceiver
{
  private const double CaretBlinkIntervalMilliseconds = 500;

  private readonly ISprite _sprite;
  private readonly Input _input;
  private readonly TextInputRouter _textInputRouter;
  private readonly FadingText _displayText;
  private readonly string _label;
  private readonly int _maxLength;
  private readonly Func<char, bool> _acceptsCharacter;

  private Vector2 _position;
  private double _caretTimerMilliseconds;
  private bool _isCaretVisible;

  public string Value { get; private set; }

  public bool IsFocused => _textInputRouter.ActiveReceiver == this;

  public Vector2 Dimensions => new Vector2(_sprite.Width, _sprite.Height);

  public Vector2 Position
  {
    get { return _position; }
    set
    {
      _position = value;
      _sprite.Position = value;
      _displayText.Position = value + Dimensions / 2;
    }
  }

  private Rectangle Bounds => new Rectangle((int)_position.X, (int)_position.Y, (int)_sprite.Width, (int)_sprite.Height);

  public TextInputField(
      ISprite sprite,
      Input input,
      SpriteFont font,
      TextInputRouter textInputRouter,
      string label,
      string initialValue,
      int maxLength,
      Func<char, bool> acceptsCharacter)
  {
    _sprite = sprite;
    _sprite.Origin = Vector2.Zero;
    _input = input;
    _textInputRouter = textInputRouter;
    _label = label;
    _maxLength = maxLength;
    _acceptsCharacter = acceptsCharacter;

    Value = initialValue;
    _displayText = new FadingText(string.Empty, Vector2.Zero, font);
    _displayText.IsVisible = true;
  }

  public void Update(GameTime gameTime)
  {
    UpdateFocus();
    UpdateCaret(gameTime);
    _displayText.Text = $"{_label}: {Value}{(IsFocused && _isCaretVisible ? "|" : string.Empty)}";
  }

  public void Draw(SpriteBatch spriteBatch)
  {
    _sprite.Color = IsFocused ? Color.White : Color.LightGray;
    _sprite.Draw(spriteBatch);
    _displayText.Draw(spriteBatch);
  }

  public void ReceiveCharacter(char character)
  {
    if (Value.Length >= _maxLength || !_acceptsCharacter(character))
    {
      return;
    }

    Value += character;
  }

  public void ReceiveBackspace()
  {
    if (Value.Length > 0)
    {
      Value = Value.Substring(0, Value.Length - 1);
    }
  }

  private void UpdateFocus()
  {
    if (!_input.WasJustPressed)
    {
      return;
    }

    if (Bounds.Contains(_input.ScreenPosition.ToPoint()))
    {
      _textInputRouter.ActiveReceiver = this;
      _caretTimerMilliseconds = 0;
      _isCaretVisible = true;
    }
    else if (IsFocused)
    {
      _textInputRouter.ActiveReceiver = null;
    }
  }

  private void UpdateCaret(GameTime gameTime)
  {
    _caretTimerMilliseconds += gameTime.ElapsedGameTime.TotalMilliseconds;

    if (_caretTimerMilliseconds >= CaretBlinkIntervalMilliseconds)
    {
      _caretTimerMilliseconds = 0;
      _isCaretVisible = !_isCaretVisible;
    }
  }
}