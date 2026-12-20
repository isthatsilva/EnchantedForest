using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace EnchantedForest
{
    // Lyra, the player-controlled forest guardian.
    public class Player
    {
        public Vector2 Position;
        private readonly float speed = 350f;

        // collision box
        public readonly Point Size = new Point(40, 56);

        // how big the sprite is drawn
        private static readonly Point DisplaySize = new Point(82, 90);

        // player's feet is on ground despite sprite's padding
        private const float FeetAnchorRatio = 198f / 201f;

        // --- Gravity / jumping ---------------------------------------------------
        // how fast Lyra accelerates downward
        private const float Gravity = 1500f;

        // upward speed applied the instant Lyra jumps
        private const float JumpSpeed = 650f;

        // current vertical speed: negative = moving up, positive = moving down
        private float _verticalVelocity;

        // jumping is only allowed while grounded
        private bool _isGrounded;

        // true only on the frame Lyra actually jumps
        public bool JustJumped { get; private set; }

        private KeyboardState _previousKeyboard;

        // --- Power-up effects ------------------------------------------------------
        // counts down while active; 0 or less means the effect isn't running
        private float _invincibleTimer;
        private float _speedBoostTimer;
        private float _speedBoostMultiplier = 1f;

        // true while invincible from a power-up
        public bool IsInvincible => _invincibleTimer > 0f;
        public float InvincibleSecondsLeft => System.Math.Max(0f, _invincibleTimer);
        public bool IsSpeedBoosted => _speedBoostTimer > 0f;
        public float SpeedBoostSecondsLeft => System.Math.Max(0f, _speedBoostTimer);

        public void ApplyInvincibility(float durationSeconds)
        {
            _invincibleTimer = durationSeconds;
        }

        public void ApplySpeedBoost(float durationSeconds, float multiplier)
        {
            _speedBoostTimer = durationSeconds;
            _speedBoostMultiplier = multiplier;
        }

        // --- animation ---------------------------------------------------------------
        private readonly SpriteAnimation _idleAnim;
        private readonly SpriteAnimation _runAnim;
        private readonly SpriteAnimation _jumpAnim;
        private SpriteAnimation _currentAnim;

        // which way the sprite is facing
        private SpriteEffects _facing = SpriteEffects.None;

        // bounding rectangle used for collision checks against hazards, enemies, etc
        public Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, Size.X, Size.Y);

        public Player(Texture2D[] idleFrames, Texture2D[] runFrames, Texture2D[] jumpFrames)
        {
            _idleAnim = new SpriteAnimation(idleFrames, 0.18f);
            _runAnim = new SpriteAnimation(runFrames, 0.08f);
            _jumpAnim = new SpriteAnimation(jumpFrames, 0.08f);
            _currentAnim = _idleAnim;
        }

        // moves Lyra to a fresh spot and clears her fall speed/grounded state
        public void ResetPosition(Vector2 position)
        {
            Position = position;
            _verticalVelocity = 0f;
            _isGrounded = false;
            _invincibleTimer = 0f;
            _speedBoostTimer = 0f;
            _speedBoostMultiplier = 1f;
        }

        // platforms is optional (defaults to null) so existing calls without it still compile
        public void Update(GameTime gameTime, int screenWidth, int screenHeight, IEnumerable<Rectangle> platforms = null)
        {
            KeyboardState keyboardState = Keyboard.GetState();
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            JustJumped = false;

            // --- Horizontal movement --------------------------------------------
            float horizontalDirection = 0f;
            if (keyboardState.IsKeyDown(Keys.A) || keyboardState.IsKeyDown(Keys.Left))
            {
                horizontalDirection = -1f;
            }
            if (keyboardState.IsKeyDown(Keys.D) || keyboardState.IsKeyDown(Keys.Right))
            {
                horizontalDirection = 1f;
            }

            if (horizontalDirection != 0f)
            {
                _facing = horizontalDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            }

            Position.X += horizontalDirection * speed * _speedBoostMultiplier * dt;

            // --- Jumping ----------------------------------------------------------
            // Space triggers a jump
            bool jumpPressed = keyboardState.IsKeyDown(Keys.Space) && _previousKeyboard.IsKeyUp(Keys.Space);
            if (jumpPressed && _isGrounded)
            {
                _verticalVelocity = -JumpSpeed;
                _isGrounded = false;
                JustJumped = true;
            }

            // --- Gravity ------------------------------------------------------------
            float previousFeetY = Position.Y + Size.Y;
            _verticalVelocity += Gravity * dt;
            Position.Y += _verticalVelocity * dt;
            float currentFeetY = Position.Y + Size.Y;

            // ground/platform state is re-evaluated fresh every frame
            _isGrounded = false;

            // --- Platform collision (one-way: only lands when falling onto the top) ---
            if (_verticalVelocity >= 0f && platforms != null)
            {
                foreach (Rectangle platform in platforms)
                {
                    bool horizontallyOverlapping = Position.X + Size.X > platform.Left && Position.X < platform.Right;
                    bool crossedTopThisFrame = previousFeetY <= platform.Top && currentFeetY >= platform.Top;

                    if (horizontallyOverlapping && crossedTopThisFrame)
                    {
                        Position.Y = platform.Top - Size.Y;
                        _verticalVelocity = 0f;
                        _isGrounded = true;
                        break;
                    }
                }
            }

            // --- Ground collision -----------------------------------------------------
            // flat floor at the bottom of the screen acts as a permanent backstop
            float groundY = screenHeight - Size.Y;
            if (!_isGrounded && Position.Y >= groundY)
            {
                Position.Y = groundY;
                _verticalVelocity = 0f;
                _isGrounded = true;
            }

            // --- Keep Lyra horizontally on screen -------------------------------------
            Position.X = MathHelper.Clamp(Position.X, 0, screenWidth - Size.X);

            // --- Power-up timers --------------------------------------------------
            if (_invincibleTimer > 0f) _invincibleTimer -= dt;

            if (_speedBoostTimer > 0f)
            {
                _speedBoostTimer -= dt;
                if (_speedBoostTimer <= 0f) _speedBoostMultiplier = 1f;
            }

            // pick which animation should be playing this frame
            SpriteAnimation nextAnim = !_isGrounded ? _jumpAnim : (horizontalDirection != 0f ? _runAnim : _idleAnim);
            if (nextAnim != _currentAnim)
            {
                nextAnim.Reset();
                _currentAnim = nextAnim;
            }
            _currentAnim.Update(gameTime);

            _previousKeyboard = keyboardState;
        }

        // draws Lyra's current animation frame
        public void Draw(SpriteBatch spriteBatch)
        {
            int drawX = (int)Position.X + Size.X / 2 - DisplaySize.X / 2;
            int drawY = (int)Position.Y + Size.Y - (int)(DisplaySize.Y * FeetAnchorRatio);
            Rectangle destination = new Rectangle(drawX, drawY, DisplaySize.X, DisplaySize.Y);

            Color tint = Color.White;
            if (IsInvincible && (int)(_invincibleTimer * 8) % 2 == 0)
            {
                tint = Color.DarkGoldenrod;
            }

            spriteBatch.Draw(_currentAnim.CurrentFrame, destination, null, tint, 0f, Vector2.Zero, _facing, 0f);
        }
    }
}