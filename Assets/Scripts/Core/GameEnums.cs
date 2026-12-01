namespace CatDogTD
{
    public enum TowerCategory
    {
        DogArcher,
        CatMage,
        StoneCat,
        KnightDog
    }

    public enum ElementType
    {
        None,
        Fire,
        Ice,
        Earth,
        Dark
    }

    /// <summary>
    /// Maps directly to the animation states: Shoot (Bắn), Slash (Chém), Throw (Ném).
    /// </summary>
    public enum AttackMotionType
    {
        Shoot = 0,
        Slash = 1,
        Throw = 2
    }

    public enum TargetPriority
    {
        First,
        Closest,
        Strongest
    }

    public enum GameState
    {
        Preparing,
        Playing,
        Paused,
        Victory,
        Defeat
    }
}
