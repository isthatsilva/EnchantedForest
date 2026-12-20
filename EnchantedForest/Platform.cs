using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace EnchantedForest
{
    public class Platform
    {
        // top-left corner of the platform
        public Vector2 Position;

        public readonly Point Size;

        private readonly Color _color;

        // true if this platform slides back and forth between minX and maxX
        public readonly bool IsMoving;
        private readonly float _moveSpeed;
        private readonly float _minX;
        private readonly float _maxX;
        private int _direction = 1;

        // how far this platform moved horizontally last Update call
        public float DeltaX { get; private set; }

        public Platform(Vector2 position, Point size, Color color, bool isMoving = false, float moveSpeed = 0f, float moveRange = 0f)
        {
            Position = position;
            Size = size;
            _color = color;
            IsMoving = isMoving;
            _moveSpeed = moveSpeed;
            _minX = position.X;
            _maxX = position.X + moveRange;
        }

        public Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, Size.X, Size.Y);

        public void Update(GameTime gameTime)
        {
            DeltaX = 0f;
            if (!IsMoving) return;

            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            float previousX = Position.X;

            Position.X += _moveSpeed * _direction * dt;

            // bounce back and forth between the min/max range instead of wrapping
            if (Position.X >= _maxX)
            {
                Position.X = _maxX;
                _direction = -1;
            }
            else if (Position.X <= _minX)
            {
                Position.X = _minX;
                _direction = 1;
            }

            DeltaX = Position.X - previousX;
        }

        public void Draw(SpriteBatch spriteBatch, Texture2D pixel)
        {
            spriteBatch.Draw(pixel, Bounds, _color);
        }
    }
}