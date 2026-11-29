using Birds.src.visual;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Birds.src.menu.controls;

public class MenuLabel : IComponent
{
  private readonly FadingText _text;

  public string Text
  {
    get { return _text.Text; }
    set { _text.Text = value; }
  }

  public Vector2 Position
  {
    get { return _text.Position; }
    set { _text.Position = value; }
  }

  public MenuLabel(SpriteFont font, Vector2 position)
  {
    _text = new FadingText(string.Empty, position, font);
    _text.IsVisible = true;
  }

  public void Update(GameTime gameTime)
  {
  }

  public void Draw(SpriteBatch spriteBatch)
  {
    if (!string.IsNullOrEmpty(Text))
    {
      _text.Draw(spriteBatch);
    }
  }
}