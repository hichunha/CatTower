using UnityEngine;

namespace CatDogTD
{
    /// <summary>
    /// Holds the sliced CatArcher level-1 frames (cat standing on a separate tower base).
    /// Frame ranges (default): idle 0-3, walkLeft 4-7, walkRight 8-11, aim 12-15, draw 16-19, shoot 20-23.
    /// </summary>
    public sealed class CatArcherAnimSet : ScriptableObject
    {
        public Sprite towerBase;
        public Sprite[] idle;
        public Sprite[] walkLeft;
        public Sprite[] walkRight;
        public Sprite[] aim;
        public Sprite[] draw;
        public Sprite[] shoot;
    }
}