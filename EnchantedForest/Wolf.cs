using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace EnchantedForest
{
    public class Wolf
    {
        public Vector2 Position;

        // how fast this wolf chases once it notices the player
        private readonly float _chaseSpeed;

        // how close the player needs to get before the wolf notices them
        private const float DetectionRadius = 200f;

        // how much higher than the wolf the player needs to be before the wolf chases
        private const float JumpTriggerHeight = 30f;

        // collision box
        public readonly Point Size = new Point(48, 32);

        // how big the sprite is actually drawn
        private static readonly Point DisplaySize = new Point(200, 200);

        // wolf's feet is on ground despite sprite's padding
        private const float FeetAnchorRatio = 0.76f;

        // --- gravity / jumping (same approach as Player) ---------------------------
        private const float Gravity = 1500f;

        private const float JumpSpeed = 700f;
        private float _verticalVelocity;
        private bool _isGrounded;

        // --- idle/walk patrol (while not chasing) -----------------------------------
        private enum PatrolState { Idle, Walking }
        private PatrolState _patrolState = PatrolState.Idle;
        private float _patrolTimer;
        private float _patrolPhaseDuration;
        private int _patrolDirection = 1;
        private readonly float _spawnX;
        private const float PatrolRange = 80f; // how far from spawn it wanders
        private const float PatrolWalkSpeed = 50f;
        private readonly System.Random _random = new System.Random();

        // --- animation ---------------------------------------------------------------
        private readonly SpriteAnimation _idleAnim;
        private readonly SpriteAnimation _runAnim;
        private readonly SpriteAnimation _walkAnim; // reuses run frames at a slower pace for patrolling
        private readonly SpriteAnimation _jumpAnim;
        private readonly SpriteAnimation _biteAnim;
        private SpriteAnimation _currentAnim;
        private bool _isChasing;

        // which way the sprite is facing
        private SpriteEffects _facing = SpriteEffects.None;

        // true from the moment the wolf catches the player until the bite animation finishes playing
        public bool IsBiting { get; private set; }
        public bool BiteFinished => _biteAnim.IsFinished;

        public Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, Size.X, Size.Y);

        public Wolf(Vector2 startPosition, Texture2D[] idleFrames, Texture2D[] runFrames,
            Texture2D[] jumpFrames, Texture2D[] biteFrames, float chaseSpeed = 180f)
        {
            Position = startPosition;
            _spawnX = startPosition.X;
            _chaseSpeed = chaseSpeed;

            _idleAnim = new SpriteAnimation(idleFrames, 0.15f);
            _runAnim = new SpriteAnimation(runFrames, 0.08f);
            _walkAnim = new SpriteAnimation(runFrames, 0.15f);
            _jumpAnim = new SpriteAnimation(jumpFrames, 0.08f);
            _biteAnim = new SpriteAnimation(biteFrames, 0.06f, loop: false);
            _currentAnim = _idleAnim;

            _patrolPhaseDuration = NextIdleDuration();
        }

        private float NextIdleDuration() => (float)(_random.NextDouble() * 1.5 + 1.0); // 1.0-2.5s
        private float NextWalkDuration() => (float)(_random.NextDouble() * 0.6 + 0.6); // 0.6-1.2s

        public void Update(GameTime gameTime, Vector2 playerPosition, IEnumerable<Rectangle> platforms, int screenWidth, int screenHeight)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            float distanceToPlayer = Vector2.Distance(Position, playerPosition);
            _isChasing = distanceToPlayer <= DetectionRadius;

            if (_isChasing)
            {
                float dx = playerPosition.X - Position.X;
                if (System.Math.Abs(dx) > 1f)
                {
                    float direction = System.Math.Sign(dx);
                    Position.X += direction * _chaseSpeed * dt;
                    _facing = direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                }

                // jump toward the player if they're noticeably above
                if (_isGrounded && playerPosition.Y < Position.Y - JumpTriggerHeight)
                {
                    _verticalVelocity = -JumpSpeed;
                    _isGrounded = false;
                }
            }
            else
            {
                // --- idle/walk patrol ---------------------------------------------
                // stand, walk, repeat
                _patrolTimer += dt;
                if (_patrolTimer >= _patrolPhaseDuration)
                {
                    _patrolTimer = 0f;
                    if (_patrolState == PatrolState.Idle)
                    {
                        _patrolState = PatrolState.Walking;
                        _patrolPhaseDuration = NextWalkDuration();

                        // turn around if wandering further would take it out of range
                        if (Position.X - _spawnX > PatrolRange) _patrolDirection = -1;
                        else if (Position.X - _spawnX < -PatrolRange) _patrolDirection = 1;
                    }
                    else
                    {
                        _patrolState = PatrolState.Idle;
                        _patrolPhaseDuration = NextIdleDuration();
                    }
                }

                if (_patrolState == PatrolState.Walking)
                {
                    Position.X += _patrolDirection * PatrolWalkSpeed * dt;
                    _facing = _patrolDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                }
            }

            // --- gravity ------------------------------------------------------------
            float previousFeetY = Position.Y + Size.Y;
            _verticalVelocity += Gravity * dt;
            Position.Y += _verticalVelocity * dt;
            float currentFeetY = Position.Y + Size.Y;

            _isGrounded = false;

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

            // flat floor backstop, same idea as Player
            float groundY = screenHeight - Size.Y;
            if (!_isGrounded && Position.Y >= groundY)
            {
                Position.Y = groundY;
                _verticalVelocity = 0f;
                _isGrounded = true;
            }

            Position.X = MathHelper.Clamp(Position.X, 0, screenWidth - Size.X);

            // pick which animation should be playing this frame
            SpriteAnimation nextAnim;
            if (!_isGrounded) nextAnim = _jumpAnim;
            else if (_isChasing) nextAnim = _runAnim;
            else if (_patrolState == PatrolState.Walking) nextAnim = _walkAnim;
            else nextAnim = _idleAnim;

            if (nextAnim != _currentAnim)
            {
                nextAnim.Reset();
                _currentAnim = nextAnim;
            }
            _currentAnim.Update(gameTime);
        }

        // starts the bite animation and freezes the wolf in place. Game1 stops
        // calling Update() and calls UpdateBite() instead once this fires
        public void StartBite()
        {
            IsBiting = true;
            _biteAnim.Reset();
            _currentAnim = _biteAnim;
        }

        // advances only the bite animation
        public void UpdateBite(GameTime gameTime)
        {
            _biteAnim.Update(gameTime);
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            int drawX = (int)Position.X + Size.X / 2 - DisplaySize.X / 2;
            int drawY = (int)Position.Y + Size.Y - (int)(DisplaySize.Y * FeetAnchorRatio);
            Rectangle destination = new Rectangle(drawX, drawY, DisplaySize.X, DisplaySize.Y);

            spriteBatch.Draw(_currentAnim.CurrentFrame, destination, null, Color.White, 0f, Vector2.Zero, _facing, 0f);
        }
    }
}