using UnityEngine;

namespace AlterunaFPS
{
    
    [RequireComponent(typeof(PlayerController), typeof(Frequency))]
    public class FrequencyAbilityBoost : MonoBehaviour
    {
        private PlayerController playerController;
        private Frequency frequency;

        private float baseMoveSpeed;
        private float baseSprintSpeed;
        private float baseJumpHeight;

        private void Awake()
        {
            playerController = GetComponent<PlayerController>();
            frequency = GetComponent<Frequency>();

            // store the original values
            baseMoveSpeed = playerController.MoveSpeed;
            baseSprintSpeed = playerController.SprintSpeed;
            baseJumpHeight = playerController.JumpHeight;
        }

        private void Update()
        {
            if (frequency.IsAbilityActive())
            {
                // Apply boost
                playerController.MoveSpeed = baseMoveSpeed * frequency.SpeedMultiplier;
                playerController.SprintSpeed = baseSprintSpeed * frequency.SpeedMultiplier;
                playerController.JumpHeight = baseJumpHeight * frequency.JumpMultiplier;
            }
            else if (frequency.IsChanneling())
            {
                // Apply slow during channeling
                playerController.MoveSpeed = baseMoveSpeed * frequency.GetChannelingSlowMultiplier();
                playerController.SprintSpeed = baseSprintSpeed * frequency.GetChannelingSlowMultiplier();
                playerController.JumpHeight = baseJumpHeight * frequency.GetChannelingSlowMultiplier();
            }
            else
            {
                // Reset to base values
                playerController.MoveSpeed = baseMoveSpeed;
                playerController.SprintSpeed = baseSprintSpeed;
                playerController.JumpHeight = baseJumpHeight;
            }
        }
    }
}
