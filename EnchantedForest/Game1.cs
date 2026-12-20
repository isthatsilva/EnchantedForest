using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;

namespace EnchantedForest;

public class Game1 : Game
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;

    // --- Screen dimensions -----------------------------------------------------
    private const int ScreenWidth = 1280;
    private const int ScreenHeight = 720;

    // --- Game state --------------------------------------------------------------
    // controls which Update/Draw branch runs each frame (main menu, playing, paused)
    // screens/modes the game can be in
    private GameState _state = GameState.MainMenu;
    private enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        LevelComplete, // shown after collecting every crystal in a level that isn't the last
        GameOver, // shown when a wolf catches the player
        Victory // shown after collecting every crystal in the final level
    }

    // --- Levels --------------------------------------------------------------------
    private List<LevelData> _levels;
    private int _currentLevelIndex;

    // shared randomizer for crystal color/location shuffling
    private readonly System.Random _random = new System.Random();

    // how long the player has been playing the current level
    private float _levelTimer;

    // what caused the current Game Over, so the overlay can say why
    private string _gameOverMessage = "GAME OVER";

    // the wolf currently mid-bite
    private Wolf _bitingWolf;

    // --- Entities ------------------------------------------------------------------
    private Player _player;
    private Companion _companion;
    private Background _background;
    private List<Wolf> _wolves;
    private List<FlowerMonster> _flowerMonsters;
    private List<Crystal> _crystals;
    private List<Platform> _platforms;
    private List<PowerUp> _powerUps;

    // how long each effect lasts once collected
    private const float InvincibilityDuration = 5f;
    private const float SpeedBoostDuration = 5f;
    private const float SpeedBoostMultiplier = 1.6f;

    // one 4-frame animation set per crystal color
    private Dictionary<CrystalColor, Texture2D[]> _crystalFrames;

    // Lyra's animation frames
    private Texture2D[] _playerIdleFrames;
    private Texture2D[] _playerRunFrames;
    private Texture2D[] _playerJumpFrames;

    // wolf animation frames
    private Texture2D[] _wolfIdleFrames;
    private Texture2D[] _wolfRunFrames;
    private Texture2D[] _wolfJumpFrames;
    private Texture2D[] _wolfBiteFrames;

    // Lumi's flutter animation frames
    private Texture2D[] _fairyFlutterFrames;

    // flower monster animation frames
    private Texture2D[] _flowerIdleFrames;
    private Texture2D[] _flowerBiteFrames;

    // power-up sprite, shared by every PowerUp instance
    private Texture2D _powerUpTexture;

    // background music and sound effects. Stay null if their asset files aren't
    // in the Content project yet - see LoadAudio for how that's handled
    private Song _backgroundMusic;
    private SoundEffect _jumpSound;
    private SoundEffect _powerUpSound;
    private SoundEffect _crystalSound;
    private SoundEffect _victorySound;

    // placeholder rectangle in this game (player, companion, wolf, vine, platforms)
    private Texture2D _pixel;
    private SpriteFont _font;
    private KeyboardState _previousKeyboard;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        _graphics.PreferredBackBufferWidth = ScreenWidth;
        _graphics.PreferredBackBufferHeight = ScreenHeight;
        _graphics.ApplyChanges();

        // --- Set up starting entities for a first playable slice of Level 1 -------
        _background = new Background();

        BuildLevels();
        base.Initialize();
    }

    private void BuildLevels()
    {
        _levels = new List<LevelData>
        {
            // --- Level 1: baseline difficulty -----------------------------------
            new LevelData
            {
                PlayerStart = new Vector2(100, ScreenHeight - 150),
                WolfStart = new Vector2(700, ScreenHeight - 88),
                WolfSpeed = 180f,
                HazardPositions = new[]
                {
                    new Vector2(500, ScreenHeight - 90)
                },
                CrystalCount = 3,
                MovingPlatformSpeed = 80f,
            },

            // --- Level 2: faster wolf, more hazards/crystals ----------------------
            new LevelData
            {
                PlayerStart = new Vector2(100, ScreenHeight - 150),
                WolfStart = new Vector2(900, ScreenHeight - 88),
                WolfSpeed = 260f,
                HazardPositions = new[]
                {
                    new Vector2(400, ScreenHeight - 90),
                    new Vector2(800, ScreenHeight - 90),
                },
                CrystalCount = 4,
                MovingPlatformSpeed = 110f,
            },

            // --- Level 3: fastest wolf, most hazards/crystals ---------------------
            new LevelData
            {
                PlayerStart = new Vector2(100, ScreenHeight - 150),
                WolfStart = new Vector2(1000, ScreenHeight - 88),
                WolfSpeed = 340f,
                HazardPositions = new[]
                {
                    new Vector2(350, ScreenHeight - 90),
                    new Vector2(650, ScreenHeight - 90),
                    new Vector2(950, ScreenHeight - 90),
                },
                CrystalCount = 5,
                MovingPlatformSpeed = 140f,
            },
        };
    }

    // builds the standard 3-platform layout
    private List<Platform> BuildStandardPlatforms(float movingPlatformSpeed)
    {
        var platforms = new List<Platform>();

        // ground platform
        platforms.Add(new Platform(
            new Vector2(0, ScreenHeight - 56),
            new Point(ScreenWidth, 56),
            new Color(76, 54, 38)));

        // static floating platform
        platforms.Add(new Platform(
            new Vector2(520, ScreenHeight - 176),
            new Point(160, 16),
            new Color(76, 54, 38)));

        // moving floating platform
        platforms.Add(new Platform(
            new Vector2(700, ScreenHeight - 296),
            new Point(160, 16),
            new Color(76, 54, 38),
            isMoving: true,
            moveSpeed: movingPlatformSpeed,
            moveRange: 300f));

        return platforms;
    }

    // spots crystals can spawn at
    private List<Vector2> BuildCrystalSpawnZones()
    {
        return new List<Vector2>
        {
            new Vector2(150, ScreenHeight - 96),
            new Vector2(450, ScreenHeight - 96),
            new Vector2(1100, ScreenHeight - 96),
            new Vector2(580, ScreenHeight - 216),  // just above the static platform
            new Vector2(850, ScreenHeight - 336),  // just above the moving platform's path
        };
    }

    // randomly picks `count` spawn zones and a random color for each
    private List<Crystal> GenerateCrystals(int count)
    {
        List<Vector2> zones = BuildCrystalSpawnZones();

        // shuffle
        for (int i = zones.Count - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (zones[i], zones[j]) = (zones[j], zones[i]);
        }

        var colors = (CrystalColor[])System.Enum.GetValues(typeof(CrystalColor));
        var crystals = new List<Crystal>();

        int spawnCount = System.Math.Min(count, zones.Count);
        for (int i = 0; i < spawnCount; i++)
        {
            CrystalColor color = colors[_random.Next(colors.Length)];
            crystals.Add(new Crystal(zones[i], _crystalFrames[color]));
        }

        return crystals;
    }

    // spawns one power-up at a random spot with a randomly chosen effect type
    private void SpawnPowerUp()
    {
        List<Vector2> zones = BuildCrystalSpawnZones();
        Vector2 spawnPosition = zones[_random.Next(zones.Count)];

        var types = (PowerUpType[])System.Enum.GetValues(typeof(PowerUpType));
        PowerUpType type = types[_random.Next(types.Length)];

        _powerUps.Add(new PowerUp(spawnPosition, type));
    }

    // grants whichever effect the given power-up type carries
    private void ApplyPowerUpEffect(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.Invincibility:
                _player.ApplyInvincibility(InvincibilityDuration);
                break;
            case PowerUpType.SpeedBoost:
                _player.ApplySpeedBoost(SpeedBoostDuration, SpeedBoostMultiplier);
                break;
        }
    }

    // loads frames named like "wolf_run_1".."wolf_run_8" into an array in order
    private Texture2D[] LoadFrameSequence(string filePrefix, int count)
    {
        var frames = new Texture2D[count];
        for (int i = 0; i < count; i++)
        {
            frames[i] = Content.Load<Texture2D>($"{filePrefix}{i + 1}");
        }
        return frames;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);

        // placeholder rectangle in this game (player, companion, wolf, vine, platforms)
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });

        // loads the 5-layer parallax forest background
        _background.LoadContent(Content);

        // load each crystal color's 4 animation frames
        _crystalFrames = new Dictionary<CrystalColor, Texture2D[]>();
        foreach (CrystalColor color in System.Enum.GetValues(typeof(CrystalColor)))
        {
            string colorName = color.ToString();
            string fileNamePrefix = colorName.ToLowerInvariant();
            var frames = new Texture2D[4];
            for (int i = 0; i < frames.Length; i++)
            {
                frames[i] = Content.Load<Texture2D>($"{fileNamePrefix}_crystal_000{i}");
            }
            _crystalFrames[color] = frames;
        }

        // load Lyra's animation frames and construct her now that they exist
        _playerIdleFrames = LoadFrameSequence("player_idle_", 4);
        _playerRunFrames = LoadFrameSequence("player_run_", 8);
        _playerJumpFrames = LoadFrameSequence("player_jump_", 4);
        _player = new Player(_playerIdleFrames, _playerRunFrames, _playerJumpFrames);

        // load the darkblue wolf's animation frames
        _wolfIdleFrames = LoadFrameSequence("ready_", 6);
        _wolfRunFrames = LoadFrameSequence("run_", 8);
        _wolfJumpFrames = LoadFrameSequence("jump_", 6);
        _wolfBiteFrames = LoadFrameSequence("bite_", 7);

        // load Lumi's flutter animation frames and construct her now that they exist
        _fairyFlutterFrames = LoadFrameSequence("fairy_idle_", 29);
        _companion = new Companion(Vector2.Zero, _fairyFlutterFrames);

        // load the flower monster's animation frames
        _flowerIdleFrames = LoadFrameSequence("flower_ground_", 7);
        _flowerBiteFrames = LoadFrameSequence("flower_bite_", 4);

        // load the power-up sprite
        _powerUpTexture = Content.Load<Texture2D>("powerup");

        // load audio (music + sound effects) - safe to call even before you've
        // added the actual audio files, see LoadAudio for details
        LoadAudio();

        LoadLevel(0);

        // Loads the HUD/menu font
        _font = Content.Load<SpriteFont>("DefaultFont");
    }

    // loads background music and sound effects
    // each one is wrapped in its own try-catch so a missing asset just leaves that field null instead of crashing the whole game
    // this is what lets you plug real audio files in later without touching this method again.
    private void LoadAudio()
    {
        try
        {
            _backgroundMusic = Content.Load<Song>("BackgroundMusic");
            MediaPlayer.IsRepeating = true;
            MediaPlayer.Volume = 1f;
            MediaPlayer.Play(_backgroundMusic);
            System.Diagnostics.Debug.WriteLine("BackgroundMusic loaded and playing.");
        }
        catch (System.Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"BackgroundMusic failed to load: {ex.GetType().Name} - {ex.Message}");
        }

        _jumpSound = TryLoadSoundEffect("JumpSound");
        _powerUpSound = TryLoadSoundEffect("PowerUpSound");
        _crystalSound = TryLoadSoundEffect("CrystalSound");
        _victorySound = TryLoadSoundEffect("VictorySound");
    }

    // loads one sound effect, returning null (instead of crashing) if its asset
    // isn't in the Content project yet
    private SoundEffect TryLoadSoundEffect(string assetName)
    {
        try
        {
            SoundEffect effect = Content.Load<SoundEffect>(assetName);
            System.Diagnostics.Debug.WriteLine($"{assetName} loaded.");
            return effect;
        }
        catch (System.Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"{assetName} failed to load: {ex.GetType().Name} - {ex.Message}");
            return null;
        }
    }

    private void LoadLevel(int index)
    {
        _currentLevelIndex = index;
        LevelData level = _levels[index];

        _player.ResetPosition(level.PlayerStart);
        _companion.Position = level.PlayerStart;

        _wolves = new List<Wolf>
        {
            new Wolf(level.WolfStart, _wolfIdleFrames, _wolfRunFrames, _wolfJumpFrames, _wolfBiteFrames, level.WolfSpeed)
        };
        _bitingWolf = null;

        _flowerMonsters = new List<FlowerMonster>();
        foreach (Vector2 hazardPosition in level.HazardPositions)
        {
            _flowerMonsters.Add(new FlowerMonster(hazardPosition, _flowerIdleFrames, _flowerBiteFrames));
        }

        _platforms = BuildStandardPlatforms(level.MovingPlatformSpeed);
        _crystals = GenerateCrystals(level.CrystalCount);
        _levelTimer = 0f;

        _powerUps = new List<PowerUp>();
        SpawnPowerUp();
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardState keyboard = Keyboard.GetState();

        // Gamepad Back always quits immediately
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
            Exit();

        switch (_state)
        {
            case GameState.MainMenu:
                UpdateMainMenu(keyboard);
                break;
            case GameState.Playing:
                UpdatePlaying(gameTime, keyboard);
                break;
            case GameState.Paused:
                UpdatePaused(keyboard);
                break;
            case GameState.LevelComplete:
                UpdateLevelComplete(keyboard);
                break;
            case GameState.GameOver:
                UpdateGameOver(keyboard);
                break;
            case GameState.Victory:
                UpdateVictory(keyboard);
                break;
        }
        _previousKeyboard = keyboard;
        base.Update(gameTime);
    }

    // returns true only on the first frame `key` transitions from up to down —prevents a held key from re-triggering an action every single frame
    private bool IsKeyPressed(KeyboardState current, Keys key)
    {
        return current.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);
    }

    private void UpdateMainMenu(KeyboardState keyboard)
    {
        // start (or restart) the game from level 1 when the player presses Enter on the main menu
        if (IsKeyPressed(keyboard, Keys.Enter))
        {
            LoadLevel(0);
            _state = GameState.Playing;
        }
    }

    private void UpdatePlaying(GameTime gameTime, KeyboardState keyboard)
    {
        // while a wolf is mid-bite, freeze everything else 
        if (_bitingWolf != null)
        {
            _bitingWolf.UpdateBite(gameTime);
            if (_bitingWolf.BiteFinished)
            {
                _gameOverMessage = "THE WOLF CAUGHT YOU";
                _state = GameState.GameOver;
                _bitingWolf = null;
            }
            return;
        }

        // pause the game when Escape is pressed during gameplay
        if (IsKeyPressed(keyboard, Keys.Escape))
        {
            _state = GameState.Paused;
            return;
        }

        _levelTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;

        // move the platforms first
        foreach (Platform platform in _platforms)
        {
            platform.Update(gameTime);
        }

        var platformBounds = new List<Rectangle>();
        foreach (Platform platform in _platforms)
        {
            platformBounds.Add(platform.Bounds);
        }

        _player.Update(gameTime, ScreenWidth, ScreenHeight, platformBounds);

        if (_player.JustJumped)
        {
            _jumpSound?.Play();
        }

        // carry the player along with whichever moving platform they're standing on
        foreach (Platform platform in _platforms)
        {
            if (!platform.IsMoving) continue;

            bool horizontallyOverlapping =
             _player.Position.X + _player.Size.X >
             platform.Bounds.Left && _player.Position.X < platform.Bounds.Right;
            
            bool standingOnTop = 
            System.Math.Abs(_player.Bounds.Bottom - platform.Bounds.Top) <= 2;

            if (horizontallyOverlapping && standingOnTop)
            {
                _player.Position.X += platform.DeltaX;
                break;
            }
        }

        _companion.Update(gameTime, _player.Position, _wolves, _flowerMonsters);

        foreach (Wolf wolf in _wolves)
        {
            wolf.Update(gameTime, _player.Position, platformBounds, ScreenWidth, ScreenHeight);
        }

        // --- Lose condition: a wolf catches the player -----------------------------
        // instead of ending the level immediately, trigger its bite animation and freeze the world
        foreach (Wolf wolf in _wolves)
        {
            if (!_player.IsInvincible && _player.Bounds.Intersects(wolf.Bounds))
            {
                wolf.StartBite();
                _bitingWolf = wolf;
                return;
            }
        }

        // --- Crystal collection ------------------------------------------------------
        foreach (Crystal crystal in _crystals)
        {
            crystal.Update(gameTime);

            if (!crystal.IsCollected && _player.Bounds.Intersects(crystal.Bounds))
            {
                crystal.Collect();
                _crystalSound?.Play();
            }
        }

        // --- Power-ups: one spawned per level (see LoadLevel), grant a random effect on touch ---
        foreach (PowerUp powerUp in _powerUps)
        {
            if (!powerUp.IsCollected && _player.Bounds.Intersects(powerUp.Bounds))
            {
                powerUp.Collect();
                ApplyPowerUpEffect(powerUp.Type);
                _powerUpSound?.Play();
            }
        }

        // --- Hazard: flower monsters sway in place and bite when the player gets close ---
        // the bite animation is purely visual
        foreach (FlowerMonster monster in _flowerMonsters)
        {
            monster.Update(gameTime, _player.Position);

            if (!_player.IsInvincible && _player.Bounds.Intersects(monster.Bounds))
            {
                _gameOverMessage = "THE FLOWER MONSTER BIT YOU";
                _state = GameState.GameOver;
                return;
            }
        }

        // --- Win condition: every crystal in this level has been collected ---------
        if (AllCrystalsCollected())
        {
            bool isFinalLevel = _currentLevelIndex == _levels.Count - 1;
            _state = isFinalLevel ? GameState.Victory : GameState.LevelComplete;

            if (isFinalLevel)
            {
                _victorySound?.Play();
            }
        }
    }

    private bool AllCrystalsCollected()
    {
        foreach (Crystal crystal in _crystals)
        {
            if (!crystal.IsCollected) return false;
        }
        return true;
    }

    private void UpdatePaused(KeyboardState keyboard)
    {
        // pressing Escape again resumes gameplay
        if (IsKeyPressed(keyboard, Keys.Escape))
        {
            _state = GameState.Playing;
            return;
        }

        // R restarts the current level from the beginning
        if (IsKeyPressed(keyboard, Keys.R))
        {
            LoadLevel(_currentLevelIndex);
            _state = GameState.Playing;
            return;
        }

        // Q quits back to the main menu
        if (IsKeyPressed(keyboard, Keys.Q))
        {
            _state = GameState.MainMenu;
        }
    }

    private void UpdateLevelComplete(KeyboardState keyboard)
    {
        // advance to the next level when the player presses Enter
        if (IsKeyPressed(keyboard, Keys.Enter))
        {
            LoadLevel(_currentLevelIndex + 1);
            _state = GameState.Playing;
        }
    }

    private void UpdateGameOver(KeyboardState keyboard)
    {
        // retry the same level on Enter
        if (IsKeyPressed(keyboard, Keys.Enter))
        {
            LoadLevel(_currentLevelIndex);
            _state = GameState.Playing;
        }
    }

    private void UpdateVictory(KeyboardState keyboard)
    {
        // return to main menu on Enter; pressing Enter again there restarts
        if (IsKeyPressed(keyboard, Keys.Enter))
        {
            _state = GameState.MainMenu;
        }
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);

        // PointClamp keeps the pixel-art background/sprites crisp when scaled up
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);

        switch (_state)
        {
            case GameState.MainMenu:
                DrawMainMenu();
                break;
            case GameState.Playing:
                DrawWorld();
                DrawHud();
                break;
            case GameState.Paused:
                DrawWorld();
                DrawHud();
                DrawPauseOverlay();
                break;
            case GameState.LevelComplete:
                DrawWorld();
                DrawHud();
                DrawLevelCompleteOverlay();
                break;
            case GameState.GameOver:
                DrawWorld();
                DrawHud();
                DrawGameOverOverlay();
                break;
            case GameState.Victory:
                DrawVictoryScreen();
                break;
        }
        _spriteBatch.End();
        base.Draw(gameTime);
    }

    // draws the forest scene
    private void DrawWorld()
    {
        _background.Draw(_spriteBatch, ScreenWidth, ScreenHeight, _player.Position.X);

        foreach (Platform platform in _platforms)
        {
            platform.Draw(_spriteBatch, _pixel);
        }

        foreach (FlowerMonster monster in _flowerMonsters)
        {
            monster.Draw(_spriteBatch);
        }

        foreach (Crystal crystal in _crystals)
        {
            crystal.Draw(_spriteBatch);
        }

        foreach (PowerUp powerUp in _powerUps)
        {
            powerUp.Draw(_spriteBatch, _powerUpTexture);
        }

        foreach (Wolf wolf in _wolves)
        {
            wolf.Draw(_spriteBatch);
        }

        _companion.Draw(_spriteBatch);
        _player.Draw(_spriteBatch);
    }

    // small top-left status: current level, crystals collected so far, and elapsed time
    private void DrawHud()
    {
        int collected = 0;
        foreach (Crystal crystal in _crystals)
        {
            if (crystal.IsCollected) collected++;
        }

        int totalSeconds = (int)_levelTimer;
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        DrawText($"Level {_currentLevelIndex + 1}", new Vector2(20, 20), Color.White);
        DrawText($"Crystals: {collected}/{_crystals.Count}", new Vector2(20, 50), Color.White);
        DrawText($"Time: {minutes}:{seconds:D2}", new Vector2(20, 80), Color.White);

        if (_player.IsInvincible)
        {
            DrawText($"INVINCIBLE: {_player.InvincibleSecondsLeft:F1}s", new Vector2(20, 110), Color.Yellow);
        }
        else if (_player.IsSpeedBoosted)
        {
            DrawText($"SPEED BOOST: {_player.SpeedBoostSecondsLeft:F1}s", new Vector2(20, 110), Color.Cyan);
        }
    }

    private void DrawMainMenu()
    {
        // a solid color screen stands in for real menu art/background until it exists
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, ScreenWidth, ScreenHeight), new Color(20, 40, 25));

        DrawCenteredText("ENCHANTED FOREST", ScreenHeight / 2 - 80, Color.White, 2f);
        DrawCenteredText("Press ENTER to start", ScreenHeight / 2 + 20, Color.LightGray);

        DrawCenteredText("Collect all crystals to win!", ScreenHeight / 2 + 60, Color.LightBlue);

        DrawCenteredText("CONTROLS", ScreenHeight / 2 + 100, Color.Yellow);
        DrawCenteredText("A/D or Arrow Keys - move", ScreenHeight / 2 + 120, Color.Yellow);
        DrawCenteredText("SPACE - jump", ScreenHeight / 2 + 145, Color.Yellow);
        DrawCenteredText("ESC - pause", ScreenHeight / 2 + 170, Color.Yellow);
    }

    private void DrawPauseOverlay()
    {
        // semi-transparent dark rectangle drawn over the (still-visible) game world
        Color overlay = new Color(0, 0, 0, 150);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, ScreenWidth, ScreenHeight), overlay);

        DrawCenteredText("PAUSED", ScreenHeight / 2 - 60, Color.White, 1.5f);
        DrawCenteredText("Press ESC to resume", ScreenHeight / 2, Color.LightGray);
        DrawCenteredText("Press R to restart the level", ScreenHeight / 2 + 30, Color.LightGray);
        DrawCenteredText("Press Q to quit to the main menu", ScreenHeight / 2 + 60, Color.LightGray);
    }

    private void DrawLevelCompleteOverlay()
    {
        Color overlay = new Color(0, 0, 0, 150);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, ScreenWidth, ScreenHeight), overlay);

        DrawCenteredText("LEVEL COMPLETE!", ScreenHeight / 2 - 20, Color.White, 1.5f);
        DrawCenteredText("Press ENTER for the next level", ScreenHeight / 2 + 20, Color.LightGray);
    }

    private void DrawGameOverOverlay()
    {
        // a reddish tint distinguishes Game Over from the neutral pause overlay
        Color overlay = new Color(80, 0, 0, 170);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, ScreenWidth, ScreenHeight), overlay);

        DrawCenteredText(_gameOverMessage, ScreenHeight / 2 - 20, Color.White, 1.5f);
        DrawCenteredText("Press ENTER to retry", ScreenHeight / 2 + 20, Color.LightGray);
    }

    private void DrawVictoryScreen()
    {
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, ScreenWidth, ScreenHeight), new Color(30, 60, 40));

        DrawCenteredText("THE FOREST HEART IS RESTORED!", ScreenHeight / 2 - 20, Color.White, 1.5f);
        DrawCenteredText("Press ENTER to return to the menu", ScreenHeight / 2 + 20, Color.LightGray);
    }

    private void DrawText(string text, Vector2 position, Color color, float scale = 1f)
    {
        if (_font == null) return;
        _spriteBatch.DrawString(_font, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

    // draws horizontally-centered text at the given Y position
    private void DrawCenteredText(string text, int y, Color color, float scale = 1f)
    {
        if (_font == null) return;

        Vector2 size = _font.MeasureString(text) * scale;
        DrawText(text, new Vector2((ScreenWidth - size.X) / 2, y), color, scale);
    }
}