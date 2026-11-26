using System;
using System.Collections.Generic;
using YummySort.Data;

namespace YummySort.Gameplay
{
    /// <summary>
    /// Pure C# representation of a food item's runtime state.
    /// Decoupled from Unity's MonoBehaviour for easier logic testing and state management.
    /// </summary>
    public class FoodRuntime
    {
        public string InstanceId { get; private set; }
        public FoodData Data { get; private set; }
        public List<string> BlockerInstanceIds { get; private set; }
        
        private FoodState _currentState;
        public FoodState CurrentState 
        { 
            get => _currentState;
            set 
            {
                if (_currentState != value)
                {
                    _currentState = value;
                    OnStateChanged?.Invoke(this, _currentState);
                }
            }
        }

        public event Action<FoodRuntime, FoodState> OnStateChanged;

        public FoodRuntime(FoodSpawnData spawnData, FoodData foodData)
        {
            InstanceId = spawnData.instanceId;
            Data = foodData;
            BlockerInstanceIds = new List<string>(spawnData.blockerInstanceIds);
            _currentState = BlockerInstanceIds.Count > 0 ? FoodState.Blocked : FoodState.Available;
        }
    }
}
