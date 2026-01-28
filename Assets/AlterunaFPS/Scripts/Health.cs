using Alteruna;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace AlterunaFPS
{
	
	public class Health : Synchronizable
    {

		public Health Parent;
		
		[Space]
		public EfxManager.ImpactType MaterialType = EfxManager.ImpactType.Stone;
    
        public float PenetrationResistance = 0.5f;
		public float DamageMultiplier = 50f;
		public float HealthPoints = 0f;
        public float MaxHealth = 100f;
        public UnityEvent<ushort> OnDeath;
        public UnityEvent<float, float> OnHealthChanged;

        // Only apply once per health family.
        private float _lastDamage;
		private int _lastDamageIndex;

        private Multiplayer _multiplayer;

        private void Start()
        {
            _multiplayer = FindObjectOfType<Multiplayer>();
        }
        public bool Alive
		{
			get
			{
				return HealthPoints > 0f;
			}
		}
        public override void AssembleData(Writer writer, byte LOD = 100)
        {
            writer.Write(HealthPoints);
            writer.Write(PenetrationResistance);
        }

        public override void DisassembleData(Reader reader, byte LOD = 100)
        {
            float newHealth = reader.ReadFloat();
            float newPenetration = reader.ReadFloat();

            // Only update if values actually changed to avoid infinite loops
            if (HealthPoints != newHealth)
            {
                HealthPoints = newHealth;
                OnHealthChanged?.Invoke(HealthPoints, 100f); // You might want to sync max health too
            }

            PenetrationResistance = newPenetration;
        }

        public void TakeDamage(ushort senderID, float damage) => TakeDamage(senderID, damage, Time.frameCount);
     
        private void TakeDamage(ushort senderID, float damage, int damageIndex)
		{

            if (_multiplayer == null)
                _multiplayer = FindObjectOfType<Multiplayer>();

            damage *= DamageMultiplier;
            if (!Alive) return;
            // Check if damage is already applied.
            if (_lastDamageIndex == damageIndex)
			{
				// Undo last damage before applying new damage.
				if (damage > _lastDamage)
					TakeDamage(senderID, -_lastDamage, damageIndex);
				// If new damage is less than last damage, ignore.
				else return;
			}
			_lastDamage = damage;
			_lastDamageIndex = damageIndex;
			
			// apply damage
			if (Parent != null)
			{
				Parent.TakeDamage(senderID, damage);
			}
			else if (Alive)
			{
				HealthPoints -= damage;
                OnHealthChanged?.Invoke(HealthPoints, MaxHealth);


                Debug.Log("Damage happened. Current Health: " + HealthPoints);

                if (transform.root.CompareTag("Player"))
                {
					ScoreBoard.Instance.AddScore(senderID, (int)damage);
				}

				if (HealthPoints <= 0f)
				{
                    Debug.Log($"Player died! Killer: {senderID}");
                    HealthPoints = 0f;
					OnDeath.Invoke(senderID);
				}
                Commit(); Debug.Log("Health changes committed to network");
            }
		}
	}
}