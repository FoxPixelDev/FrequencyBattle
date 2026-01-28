using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace AlterunaFPS
{
    public class worldhealthbar : MonoBehaviour
    {
        public Image fillImage;
        private Health _health;

        public void Init(Health health)
        {
            _health = health;
            _health.OnHealthChanged.AddListener(UpdateBar);
            UpdateBar(_health.HealthPoints, _health.MaxHealth);
        }

        private void UpdateBar(float current, float max)
        {
            fillImage.fillAmount = current / max;
        }
    }
}
