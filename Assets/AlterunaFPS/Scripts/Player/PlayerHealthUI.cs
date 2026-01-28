using Alteruna;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AlterunaFPS
{
    public class PlayerHealthUI : MonoBehaviour
    {
        [SerializeField] private Image healthBarFill;
        [SerializeField] private Canvas canvas;
        [SerializeField] private Camera playerCamera;

        private Health _health;
        private Alteruna.Avatar _avatar;

        private void Start()
        {
            _avatar = GetComponentInParent<Alteruna.Avatar>();
            _health = GetComponent<Health>();

            if (_avatar == null || _health == null)
            {
                Debug.LogError("Missing Avatar or Health component!");
                return;
            }

            // Only enable UI for local player
            if (_avatar.IsMe)
            {
                InitializeForLocalPlayer();
            }
            else
            {
                // Disable UI for remote players (they'll use world space UI)
                if (canvas != null)
                    canvas.gameObject.SetActive(false);
            }

            // Subscribe to health changes
            _health.OnHealthChanged.AddListener(UpdateHealthUI);
        }

        private void InitializeForLocalPlayer()
        {
            // Find the UI elements if not assigned
            if (healthBarFill == null)
            {
                // Look for UI in the scene, but with player-specific tags
                GameObject uiObj = GameObject.FindGameObjectWithTag("PlayerUI");
                if (uiObj != null)
                {
                    // Find health bar within the player UI
                    Transform healthBar = uiObj.transform.Find("HealthBar/Fill");
                    if (healthBar != null)
                        healthBarFill = healthBar.GetComponent<Image>();
                }
            }

            // Set up camera for render mode if needed
            if (canvas != null)
            {
                canvas.worldCamera = Camera.main;
                canvas.planeDistance = 1;
            }

            // Initial update
            UpdateHealthUI(_health.HealthPoints, _health.MaxHealth);
        }

        private void UpdateHealthUI(float currentHealth, float maxHealth)
        {
            // Only update if this is our local player
            if (_avatar != null && !_avatar.IsMe)
                return;

            if (healthBarFill != null)
            {
                float fillAmount = Mathf.Clamp01(currentHealth / maxHealth);
                healthBarFill.fillAmount = fillAmount;
            }
        }

        private void OnDestroy()
        {
            if (_health != null)
            {
                _health.OnHealthChanged.RemoveListener(UpdateHealthUI);
            }
        }
    }
}