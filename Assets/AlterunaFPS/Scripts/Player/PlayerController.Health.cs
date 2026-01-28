using System;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;


namespace AlterunaFPS
{
	public partial class PlayerController
	{
		[Header("Health")]
		public float MaxHealth = 100f;
		public Image healthBar;
		private Health _health;
		private int _lastSpawnIndex;

        /*private void InitializeHealth()
        {
            _health = GetComponent<Health>(); // Fix the health bar assignment
			if (healthBar == null)
			{ GameObject healthBarObj = GameObject.Find("HealthBarBg");
			if (healthBarObj != null) healthBar = healthBarObj.GetComponent<Image>();
				Debug.Log($"Health bar found: {healthBar != null}");
			} _health.OnDeath.AddListener(OnDeath);
			_health.OnHealthChanged.AddListener(UpdateHealthBarUI); _health.HealthPoints = MaxHealth; 
			UpdateHealthBarUI(_health.HealthPoints, MaxHealth);
			Debug.Log($"Initial health set: {_health.HealthPoints}/{MaxHealth}");
		}
        private void UpdateHealthBarUI(float current, float max)
        {
            if (healthBar == null) return;
            healthBar.fillAmount = current / max;
        }*/
        private void InitializeHealth()
        {
            _health = GetComponent<Health>();

            if (_health == null)
            {
                Debug.LogError("Health component not found!");
                return;
            }

            // Only the local player should set up and update the HUD health bar
            if (Avatar.IsMe)
            {
                if (healthBar == null)
                {
                    GameObject healthBarObj = GameObject.Find("HealthBarBg");
                    if (healthBarObj != null)
                    {
                        healthBar = healthBarObj.GetComponent<Image>();
                        Debug.Log($"Local player found health bar: {healthBar != null}");
                    }
                }
                _health.HealthPoints = MaxHealth;
                UpdateHealthBarUI(_health.HealthPoints, MaxHealth);
                // Only local player subscribes to health changes
                _health.OnHealthChanged.AddListener(UpdateHealthBarUI);
                UpdateHealthBarUI(_health.HealthPoints, MaxHealth);
            }
           
            _health.OnDeath.AddListener(OnDeath);
            _health.HealthPoints = MaxHealth;
            Debug.Log($"Initial health set: {_health.HealthPoints}/{MaxHealth}");
        }

        private void UpdateHealthBarUI(float current, float max)
        {
            // CRITICAL: Only update if this is our local player
            if (!Avatar.IsMe) return;

            if (healthBar == null) return;
            healthBar.fillAmount = current / max;
        }
        private void OnDeath(ushort senderID)
		{
			if (_possesed)
			{
				CinemachineVirtualCameraInstance.Instance.gameObject.SetActive(false);
				CinemachineVirtualCameraInstance.Instance.Follow(null);

					ScoreBoard.Instance.AddDeaths(Avatar.Possessor.Index, 1);
					ScoreBoard.Instance.AddKills(senderID, 1);
			}
			
			_health.HealthPoints = MaxHealth;
           

            if (_offline)
			{
				transform.position = Vector3.zero;
			}
			else
			{
				int spawnIndex = 0;
				int spawnLocationsCount = Multiplayer.AvatarSpawnLocations.Count;

				// get random spawn location
				if (spawnLocationsCount > 1)
				{
					do
					{
						spawnIndex = Random.Range(0, spawnLocationsCount);
					}
					while (_lastSpawnIndex == spawnIndex);
				}
				else if (spawnLocationsCount <= 0)
				{
					throw new IndexOutOfRangeException("AvatarSpawnLocations must be greater than zero.");
				}

				Transform spawn = Multiplayer.AvatarSpawnLocations.Count > 0 ? 
					Multiplayer.AvatarSpawnLocations[spawnIndex] : 
					Multiplayer.AvatarSpawnLocation;
				
				_controller.enabled = false;
				transform.position = spawn.position;
				transform.rotation = spawn.rotation;
				_cinemachineTargetYaw = _bodyRotate = spawn.rotation.eulerAngles.y;
				_controller.enabled = true;
			}
            _health.Commit();
            if (RespawnController.Instance != null)
                RespawnController.Respawn(gameObject);
		}
	}
}