using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace EnchantedForest
{
    // The 5 crystal colors that come with the sprite pack. Used both to pick which
    // frames a Crystal uses and to build the Content.Load path for each color's frames.
    public enum CrystalColor
    {
        Blue,
        Green,
        Pink,
        Purple,
        Red
    }

    // A collectible crystal shard (per the concept doc: "When a player touches a
    // crystal, it disappears and sound effect is played"). Cycles through 4 frames
    // to give it a gentle floating/pulsing animation while uncollected.
    public class Crystal
    {
        public Vector2 Position;
        public readonly Point Size = new Point(40, 40);

        // True once the player has touched this crystal. Game1 skips Update/Draw
        // (and can remove it from the list) once this flips to true.
        public bool IsCollected { get; private set; }

        // The 4 animation frames for this crystal's color, shared/loaded once by
        // Game1 and passed in rather than each crystal loading its own copies.
        private readonly Texture2D[] _frames;

        // How long each frame stays on screen before advancing to the next.
        private const float FrameDuration = 0.15f;
        private float _frameTimer;
        private int _frameIndex;

        public Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, Size.X, Size.Y);

        public Crystal(Vector2 position, Texture2D[] frames)
        {
            Position = position;
            _frames = frames;
        }

        public void Update(GameTime gameTime)
        {
            if (IsCollected) return;

            _frameTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_frameTimer >= FrameDuration)
            {
                _frameTimer -= FrameDuration;
                _frameIndex = (_frameIndex + 1) % _frames.Length;
            }
        }

        // Marks the crystal as collected. Called by Game1 when it detects the
        // player's bounds overlapping this crystal's bounds.
        public void Collect()
        {
            IsCollected = true;
            // TODO: trigger the crystal-collection sound effect here once audio exists.
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            if (IsCollected) return;

            spriteBatch.Draw(_frames[_frameIndex], Bounds, Color.White);
        }
    }
}
