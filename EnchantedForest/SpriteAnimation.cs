using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace EnchantedForest
{
    // plays through a fixed set of frames at a steady rate
    public class SpriteAnimation
    {
        private readonly Texture2D[] _frames;
        private readonly float _frameDuration;

        // if false, the animation stops on its last frame instead of looping
        public readonly bool Loop;

        private float _timer;
        private int _index;

        // true once a non-looping animation has reached and stayed on its last frame
        public bool IsFinished { get; private set; }

        public Texture2D CurrentFrame => _frames[_index];

        public SpriteAnimation(Texture2D[] frames, float frameDuration, bool loop = true)
        {
            _frames = frames;
            _frameDuration = frameDuration;
            Loop = loop;
        }

        public void Update(GameTime gameTime)
        {
            if (IsFinished) return;

            _timer += (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_timer < _frameDuration) return;

            _timer -= _frameDuration;
            _index++;

            if (_index >= _frames.Length)
            {
                if (Loop)
                {
                    _index = 0;
                }
                else
                {
                    _index = _frames.Length - 1;
                    IsFinished = true;
                }
            }
        }

        // restarts from the first frame
        public void Reset()
        {
            _timer = 0f;
            _index = 0;
            IsFinished = false;
        }
    }
}