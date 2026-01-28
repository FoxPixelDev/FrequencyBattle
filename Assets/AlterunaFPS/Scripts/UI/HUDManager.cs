using UnityEngine;
using UnityEngine.UI;

namespace AlterunaFPS
{
    public class HUDManager : MonoBehaviour
    {
        public static HUDManager Instance;

        [Header("HUD")]
        public Image healthBar;

        private Health _boundHealth;

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public void BindHealth(Health health)
        {
            if (_boundHealth != null)
                _boundHealth.OnHealthChanged.RemoveListener(UpdateHealth);

            _boundHealth = health;
            _boundHealth.OnHealthChanged.AddListener(UpdateHealth);

            UpdateHealth(_boundHealth.HealthPoints, _boundHealth.MaxHealth);
            Debug.Log("HUD bound to LOCAL player health");
        }

        private void UpdateHealth(float current, float max)
        {
            if (healthBar != null)
                healthBar.fillAmount = current / max;
        }
    }
}
