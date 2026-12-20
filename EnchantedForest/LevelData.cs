using Microsoft.Xna.Framework;

namespace EnchantedForest
{
    // set up each level and difficulty of wolf
    public class LevelData
    {
        public Vector2 PlayerStart;
        public Vector2 WolfStart;

        // how fast the wolf chases once it notices the player
        // levels 2 and 3 use a higher value than level 1 for increasing difficulty
        public float WolfSpeed;

        // where each stationary flower monster hazard is placed
        public Vector2[] HazardPositions;

        // how many crystals to place this level - locations and colors are chosen
        // randomly from BuildCrystalSpawnZones() fresh every time the level loads
        public int CrystalCount;

        // how fast the moving floating platform slides back and forth, in pixels/sec
        // levels 2 and 3 use a higher value for increasing difficulty
        public float MovingPlatformSpeed;
    }
}