using Birds.src.api;
using Birds.src.factories;
using Birds.src.menu.controls;
using Birds.src.player;
using Birds.src.utility;
using Birds.src.visual;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace Birds.src.menu;

public class JoinGameMenu : MenuState
{
  private const int MaxAddressLength = 40;
  private const int MaxPortLength = 5;

  private readonly TextInputBox _addressField;
  private readonly TextInputBox _portField;
  private readonly MenuLabel _statusLabel;
  private readonly MultiplayerSessionLauncher _sessionLauncher;
  private bool _isJoining;

  public JoinGameMenu(Game1 game, GraphicsDevice graphicsDevice, ContentManager content, Input input)
    : base(game, graphicsDevice, content, input)
  {
    this.input = input;
    _sessionLauncher = new MultiplayerSessionLauncher(game, graphicsDevice, input);

    Button joinButton = new Button(
      SpriteFactory.GetSprite(ID_SPRITE.BUTTON, Vector2.Zero),
      input,
      Game1.font)
    {
      Text = "Join",
    };
    joinButton.Click += Join_Click;

    Button backButton = new Button(
      SpriteFactory.GetSprite(ID_SPRITE.BUTTON, Vector2.Zero),
      input,
      Game1.font)
    {
      Text = "Back",
    };
    backButton.Click += Back_Click;

    _addressField = new TextInputBox(Rectangle.Empty, Game1.font, graphicsDevice, input)
    {
      Prompt = "Address: ",
      Text = NetworkSettings.LocalAddress,
      MaxLength = MaxAddressLength,
      AcceptsCharacter = IsAddressCharacter,
    };

    _portField = new TextInputBox(Rectangle.Empty, Game1.font, graphicsDevice, input)
    {
      Prompt = "Port: ",
      Text = NetworkSettings.DefaultPort.ToString(),
      MaxLength = MaxPortLength,
      AcceptsCharacter = char.IsDigit,
      IsActive = false,
    };

    _statusLabel = new MenuLabel(Game1.font, Vector2.Zero);

    MenuFormLayout.Apply(new[] { _addressField, _portField }, _statusLabel, 2, joinButton.Dimensions);

    Sprite background = SpriteFactory.GetSprite(
        ID_SPRITE.BACKGROUND_GRAY,
        new Vector2(Game1.ScreenWidth / 2, Game1.ScreenHeight / 2),
        SpriteFactory.GetBackgroundScale(ID_SPRITE.BACKGROUND_GRAY)
    );

    components = new List<IComponent>()
    {
      background,
      new ButtonContainer(ID_POSITION.POSITION_MIDDLE, new List<Button> { joinButton, backButton }),
      _addressField,
      _portField,
      _statusLabel,
    };
  }

  private static bool IsAddressCharacter(char character)
  {
    return char.IsLetterOrDigit(character) || character == '.' || character == '-';
  }

  private async void Join_Click(object sender, EventArgs e)
  {
    if (_isJoining)
    {
      return;
    }

    if (string.IsNullOrWhiteSpace(_addressField.Text))
    {
      _statusLabel.Text = "Enter an address";
      return;
    }

    if (!NetworkSettings.TryParsePort(_portField.Text, out int port))
    {
      _statusLabel.Text = "Invalid port";
      return;
    }

    _isJoining = true;

    try
    {
      _statusLabel.Text = "Connecting...";
      await _sessionLauncher.JoinAsync(_addressField.Text, port);
    }
    catch (Exception exception)
    {
      _statusLabel.Text = $"Failed: {exception.Message}";
    }
    finally
    {
      _isJoining = false;
    }
  }

  private void Back_Click(object sender, EventArgs e)
  {
    game.ChangeState(new MainMenu(game, graphicsDevice, content, input));
  }
}