using System;
using System.Collections.Generic;
using System.Linq;
using YummySort.Data;

namespace YummySort.Gameplay
{
    /// <summary>
    /// Handles the logic for matching 3 identical food items on the plate.
    /// </summary>
    public class MatchSystem
    {
        /// <summary>
        /// Fired when a match occurs, providing the list of matched items.
        /// </summary>
        public event Action<List<FoodRuntime>> OnMatchFound;

        /// <summary>
        /// Checks for matches within the provided list of food items.
        /// If 3 items with the same matchGroupId are found, they are processed.
        /// </summary>
        /// <returns>True if a match was processed.</returns>
        public bool CheckAndProcessMatches(List<FoodRuntime> plateItems, Action onMatchComplete)
        {
            var groups = plateItems
                .Where(f => f.CurrentState == FoodState.OnPlate)
                .GroupBy(f => f.Data.matchGroupId)
                .Where(g => g.Count() >= 3);

            bool matchOccurred = false;

            foreach (var group in groups)
            {
                var matchedInstances = group.Take(3).ToList();
                
                // Transition to Matched state
                foreach (var item in matchedInstances)
                {
                    item.CurrentState = FoodState.Matched;
                }

                OnMatchFound?.Invoke(matchedInstances);

                // Finalize removal
                foreach (var item in matchedInstances)
                {
                    item.CurrentState = FoodState.Removed;
                }

                matchOccurred = true;
            }

            if (matchOccurred)
            {
                onMatchComplete?.Invoke();
            }

            return matchOccurred;
        }
    }
}
