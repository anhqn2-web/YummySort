namespace YummySort.Data
{
    /// <summary>
    /// Global states for the game lifecycle.
    /// </summary>
    public enum GameState
    {
        Loading,
        Playing,
        Paused,
        Win,
        Lose
    }

    /// <summary>
    /// Specific states for individual food items on the shelf or plate.
    /// </summary>
    public enum FoodState
    {
        Blocked,    // Cannot be picked up due to blockers
        Available,  // Free to be picked up
        Reserved,   // Transitioning to a plate
        OnPlate,    // Currently sitting on a plate
        Matched,    // Successfully matched with others
        Removed     // Fully cleared from the board
    }
}
