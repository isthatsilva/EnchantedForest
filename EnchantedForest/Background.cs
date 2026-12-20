using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace EnchantedForest
{
    // renders the 5-layer parallax forest background
    public class Background
    {
        private Texture2D[] _layers;

        // how far each layer shifts relative to the player, back layer to front layer
        private readonly float[] _parallaxFactors = { 0.02f, 0.05f, 0.10f, 0.18f, 0.30f };

        // loads all 5 background layers
        public void LoadContent(ContentManager content)
        {
            _layers = new Texture2D[5];
            for (int i = 0; i < _layers.Length; i++)
            {
                _layers[i] = content.Load<Texture2D>($"background_{i + 1}");
            }
        }

        // draws every layer back-to-front, each tiled to fully cover the screen
        public void Draw(SpriteBatch spriteBatch, int screenWidth, int screenHeight, float playerX)
        {
            for (int i = 0; i < _layers.Length; i++)
            {
                DrawLayer(spriteBatch, _layers[i], _parallaxFactors[i], screenWidth, screenHeight, playerX);
            }
        }

        private void DrawLayer(SpriteBatch spriteBatch, Texture2D layer, float parallaxFactor,
            int screenWidth, int screenHeight, float playerX)
        {
            float scale = (float)screenHeight / layer.Height;
            int scaledWidth = (int)(layer.Width * scale);
            if (scaledWidth <= 0) return;

            float rawOffset = -(playerX * parallaxFactor) % scaledWidth;
            if (rawOffset > 0) rawOffset -= scaledWidth;

            for (float x = rawOffset; x < screenWidth; x += scaledWidth)
            {
                spriteBatch.Draw(layer, new Rectangle((int)x, 0, scaledWidth, screenHeight), Color.White);
            }
        }
    }
}