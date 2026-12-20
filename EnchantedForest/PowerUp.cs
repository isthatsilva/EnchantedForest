using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace EnchantedForest
{
    // What a power-up does once collected.
    public enum PowerUpType
    {
        Invincibility,
        SpeedBoost
    }

    // a collectible power-up that spawns at a random spot during play and grants a random temporary effect (invincibility or a speed boost)
    public class PowerUp
    {
        public Vector2 Position;
        public readonly Point Size = new Point(40, 40);
        public readonly PowerUpType Type;

        public bool IsCollected { get; private set; }

        public Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, Size.X, Size.Y);

        public PowerUp(Vector2 position, PowerUpType type)
        {
            Position = position;
            Type = type;
        }

        public void Collect()
        {
            IsCollected = true;
        }

        public void Draw(SpriteBatch spriteBatch, Texture2D texture)
        {
            if (IsCollected) return;
            spriteBatch.Draw(texture, Bounds, Color.White);
        }
    }
}
