using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace EnchantedForest
{
    // Lumi, the AI-controlled fairy companion. She follows Lyra around the level and flashes a warning color whenever a wolf or flower monster gets close
    public class Companion
    {
        public Vector2 Position;

        // how quickly Lumi "catches up" to her follow target; higher = snappier follow
        private const float FollowSmoothing = 4f;

        // Lumi hovers slightly above and behind Lyra instead of sitting on top of her
        private static readonly Vector2 FollowOffset = new Vector2(-30, -40);

        // Distance within which a wolf or flower monster counts as a "nearby danger"
        private const float DangerRadius = 180f;

        // drawn size - scaled up from the sprite sheet's tiny native ~17x16 canvas
        // so she's actually visible on screen
        public readonly Point Size = new Point(40, 40);

        private readonly Color _warningColor = Color.OrangeRed;

        // continuously-looping flutter animation built from every real fairy pose
        // in the sprite sheet (sparkle specks were filtered out)
        private readonly SpriteAnimation _flutterAnim;

        // tracks elapsed time so the warning tint can blink instead of staying solid
        private float _flashTimer;
        private bool _isWarning;

        public Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, Size.X, Size.Y);

        public Companion(Vector2 startPosition, Texture2D[] flutterFrames)
        {
            Position = startPosition;
            _flutterAnim = new SpriteAnimation(flutterFrames, 0.09f);
        }

        // follows the player and checks the given wolves and flower monsters to decide whether to warn
        public void Update(GameTime gameTime, Vector2 playerPosition, IEnumerable<Wolf> wolves, IEnumerable<FlowerMonster> flowerMonsters)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            // --- Follow behavior -------------------------------------------------
            // Lumi trails behind player naturally
            Vector2 target = playerPosition + FollowOffset;
            Position = Vector2.Lerp(Position, target, MathHelper.Clamp(FollowSmoothing * dt, 0f, 1f));

            // --- Danger detection --------------------------------------------------
            _isWarning = false;
            foreach (Wolf wolf in wolves)
            {
                if (Vector2.Distance(Position, wolf.Position) <= DangerRadius)
                {
                    _isWarning = true;
                    break;
                }
            }

            if (!_isWarning)
            {
                foreach (FlowerMonster monster in flowerMonsters)
                {
                    if (Vector2.Distance(Position, monster.Position) <= DangerRadius)
                    {
                        _isWarning = true;
                        break;
                    }
                }
            }

            _flashTimer += dt;
            _flutterAnim.Update(gameTime);
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            // blink between normal and warning tint roughly twice a second while in danger.
            // tints the sprite itself rather than swapping textures, since there's only
            // one fairy animation to work with
            Color tint = Color.White;
            if (_isWarning && (int)(_flashTimer * 4) % 2 == 0)
            {
                tint = _warningColor;
            }

            spriteBatch.Draw(_flutterAnim.CurrentFrame, Bounds, tint);
        }
    }
}