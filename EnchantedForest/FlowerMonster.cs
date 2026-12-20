using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace EnchantedForest
{
    public class FlowerMonster
    {
        public Vector2 Position;
        public readonly Point Size = new Point(32, 32);

        // how close the player needs to get before it reacts with a bite animation
        private const float DetectionRadius = 100f;

        // how long it waits after a bite animation before it's willing to play again
        private const float BiteCooldown = 1.0f;
        private float _cooldownTimer;

        // how big the sprite is drawn
        private static readonly Point DisplaySize = new Point(52, 52);

        // the idle (ground/rooted)
        private const float IdleFeetRatio = 13f / 15f;
        private const float BiteFeetRatio = 25f / 27f;

        private readonly SpriteAnimation _idleAnim;
        private readonly SpriteAnimation _biteAnim;
        private SpriteAnimation _currentAnim;

        // true while the bite animation is playing 
        public bool IsBiting { get; private set; }

        public Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, Size.X, Size.Y);

        public FlowerMonster(Vector2 position, Texture2D[] idleFrames, Texture2D[] biteFrames)
        {
            Position = position;
            _idleAnim = new SpriteAnimation(idleFrames, 0.18f);
            _biteAnim = new SpriteAnimation(biteFrames, 0.08f, loop: false);
            _currentAnim = _idleAnim;
        }

        // updates its own animation every frame
        public void Update(GameTime gameTime, Vector2 playerPosition)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (IsBiting)
            {
                _biteAnim.Update(gameTime);
                if (_biteAnim.IsFinished)
                {
                    IsBiting = false;
                    _currentAnim = _idleAnim;
                    _idleAnim.Reset();
                    _cooldownTimer = BiteCooldown;
                }
                return;
            }

            _idleAnim.Update(gameTime);

            if (_cooldownTimer > 0f)
            {
                _cooldownTimer -= dt;
                return;
            }

            if (Vector2.Distance(Position, playerPosition) <= DetectionRadius)
            {
                IsBiting = true;
                _biteAnim.Reset();
                _currentAnim = _biteAnim;
            }
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            float feetRatio = IsBiting ? BiteFeetRatio : IdleFeetRatio;
            int drawX = (int)Position.X + Size.X / 2 - DisplaySize.X / 2;
            int drawY = (int)Position.Y + Size.Y - (int)(DisplaySize.Y * feetRatio);
            Rectangle destination = new Rectangle(drawX, drawY, DisplaySize.X, DisplaySize.Y);

            spriteBatch.Draw(_currentAnim.CurrentFrame, destination, Color.White);
        }
    }
}