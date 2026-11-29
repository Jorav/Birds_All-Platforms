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

public class HostGameMenu : MenuState
{
  private const int MaxPortLength = 5;

  private readonly TextInputBox _portField;
  private readonly MenuLabel _statusLabel;
  private readonly MultiplayerSessionLauncher _sessionLauncher;
  private bool _isStarting;

  public HostGameMenu(Game1 game, GraphicsDevice graphicsDevice, ContentManager content, Input input)
    : base(game, graphicsDevice, content, input)
  {
    this.input = input;
    _sessionLauncher = new MultiplayerSessionLauncher(game, graphicsDevice, input);

    Button startButton = new Button(
      SpriteFactory.GetSprite(ID_SPRITE.BUTTON, Vector2.Zero),
      input,
      Game1.font)
    {
      Text = "Start Hosting",
    };
    startButton.Click += StartHosting_Click;

    Button backButton = new Button(
      SpriteFactory.GetSprite(ID_SPRITE.BUTTON, Vector2.Zero),
      input,
      Game1.font)
    {
      Text = "Back",
    };
    backButton.Click += Back_Click;

    _portField = new TextInputBox(Rectangle.Empty, Game1.font, graphicsDevice, input)
    {
      Prompt = "Port: ",
      Text = NetworkSettings.DefaultPort.ToString(),
      MaxLength = MaxPortLength,
      AcceptsCharacter = char.IsDigit,
    };

    _statusLabel = new MenuLabel(Game1.font, Vector2.Zero);

    MenuFormLayout.Apply(new[] { _portField }, _statusLabel, 2, startButton.Dimensions);

    Sprite background = SpriteFactory.GetSprite(
        ID_SPRITE.BACKGROUND_GRAY,
        new Vector2(Game1.ScreenWidth / 2, Game1.ScreenHeight / 2),
        SpriteFactory.GetBackgroundScale(ID_SPRITE.BACKGROUND_GRAY)
    );

    components = new List<IComponent>()
    {
      background,
      new ButtonContainer(ID_POSITION.POSITION_MIDDLE, new List<Button> { startButton, backButton }),
      _portField,
      _statusLabel,
    };
  }

  private async void StartHosting_Click(object sender, EventArgs e)
  {
    if (_isStarting)
    {
      return;
    }

    if (!NetworkSettings.TryParsePort(_portField.Text, out int port))
    {
      _statusLabel.Text = "Invalid port";
      return;
    }

    _isStarting = true;

    try
    {
      _statusLabel.Text = "Starting server...";

      if (!await game.ServerManager.StartLocalServer())
      {
        _statusLabel.Text = "Could not start server (port in use?)";
        return;
      }

      _statusLabel.Text = "Connecting...";
      await _sessionLauncher.JoinAsync(NetworkSettings.LocalAddress, port);
    }
    catch (Exception exception)
    {
      game.ServerManager.StopLocalServer();
      _statusLabel.Text = $"Failed: {exception.Message}";
    }
    finally
    {
      _isStarting = false;
    }
  }

  private void Back_Click(object sender, EventArgs e)
  {
    game.ChangeState(new MainMenu(game, graphicsDevice, content, input));
  }
}