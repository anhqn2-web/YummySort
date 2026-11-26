using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YummySort.Data;
using YummySort.UI;

namespace YummySort.Gameplay
{
    /// <summary>
    /// Orchestrates a guided tutorial sequence.
    /// </summary>
    public class TutorialController : MonoBehaviour
    {
        public enum TutorialStep
        {
            None,
            HighlightFirst,
            WaitTransfer1,
            HighlightSecond,
            HighlightThird,
            Complete
        }

        private TutorialStep _currentStep = TutorialStep.None;
        private string _targetInstanceId;
        
        public event Action<Vector2> OnShowPointer;
        public event Action OnHidePointer;

        public bool IsTutorialActive => _currentStep != TutorialStep.None && _currentStep != TutorialStep.Complete;

        public void StartTutorial(List<string> stepInstanceIds)
        {
            _currentStep = TutorialStep.HighlightFirst;
            FoodItem.OnFoodSelected += HandleFoodSelected;
            SetStep(TutorialStep.HighlightFirst, stepInstanceIds[0]);
        }

        private void SetStep(TutorialStep step, string targetId)
        {
            _currentStep = step;
            _targetInstanceId = targetId;

            // Logic to find target position and fire event for UI pointer
            // This assumes we have a way to find the runtime/view by ID
            // In a real scenario, we'd query the LevelManager
        }

        private void HandleFoodSelected(FoodItem item)
        {
            if (!IsTutorialActive) return;

            if (item.CurrentRuntime.InstanceId != _targetInstanceId)
            {
                // Block tap or provide feedback
                return;
            }

            // Progress step
            // This is simplified; real logic would wait for state transitions
        }

        public bool CanTapItem(string instanceId)
        {
            if (!IsTutorialActive) return true;
            return instanceId == _targetInstanceId;
        }

        private void OnDestroy()
        {
            FoodItem.OnFoodSelected -= HandleFoodSelected;
        }
    }
}
