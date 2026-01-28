using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AlterunaFPS
{
    public class Frequency : MonoBehaviour
    {
        [Header("Frequency Settings")]
        public float MaxFrequency = 100f;
        public float FrequencyPoints = 0f;
        public float SpecialCost = 30f;
        public float SpecialDuration = 7f;
        public float ChannelingDuration = 10f;

        [Header("UI")]
        public Image frequencyBar;
        public Button channelButton;
        public Button specialAbilityButton;

        [Header("Ability Boost")]
        public float SpeedMultiplier = 4f;
        public float JumpMultiplier = 4f;
        public float ChannelingSlowMultiplier = 0.5f;

        [Header("Audio")]
        public AudioSource abilityAudioSource;
        public AudioClip abilityStartSound;
        public AudioClip abilityLoopSound; 
        public AudioClip abilityEndSound;
        public AudioClip channelingStartSound;
        public AudioClip channelingLoopSound; 
        public AudioClip channelingEndSound;

        [Header("Events")]
        public UnityEvent OnFrequencyEmpty;
        public UnityEvent OnFrequencyFull;
        public UnityEvent<float, float> OnFrequencyChanged;
        public UnityEvent OnAbilityStart;
        public UnityEvent OnAbilityEnd;
        public UnityEvent OnChannelingStart;
        public UnityEvent OnChannelingEnd;

        private bool isChanneling = false;
        private bool isUsingAbility = false;
        private float abilityTimer = 0f;
        private Coroutine channelingCoroutine;
        private Coroutine abilityAudioCoroutine; 
        private Coroutine channelingAudioCoroutine; 

        public void Awake()
        {
            frequencyBar = GameObject.Find("FrequencybarBg")?.GetComponent<Image>();
            FrequencyPoints = MaxFrequency;

            channelButton = GameObject.Find("channel")?.GetComponent<Button>();
            if (channelButton != null)
            {
                channelButton.onClick.AddListener(ToggleChanneling);
            }
            else
            {
                Debug.LogWarning("⚠️ Channel button not found in the scene!");
            }

            specialAbilityButton = GameObject.Find("specialAbility")?.GetComponent<Button>();
            if (specialAbilityButton != null)
            {
                specialAbilityButton.onClick.AddListener(UseSpecialAbility);
            }
            else
            {
                Debug.LogWarning("⚠️ Special Ability button not found in the scene!");
            }

            if (abilityAudioSource == null)
                abilityAudioSource = GetComponent<AudioSource>();

            UpdateFrequencyUI();
        }

        private void Update()
        {
            if (isUsingAbility)
            {
                abilityTimer -= Time.deltaTime;
                if (abilityTimer <= 0f)
                {
                    EndAbility();
                }
            }
        }

        public void AddFrequency(float amount)
        {
            float old = FrequencyPoints;
            FrequencyPoints = Mathf.Clamp(FrequencyPoints + amount, 0f, MaxFrequency);

            if (FrequencyPoints != old)
                OnFrequencyChanged.Invoke(FrequencyPoints, MaxFrequency);

            if (FrequencyPoints <= 0f)
                OnFrequencyEmpty.Invoke();
            else if (FrequencyPoints >= MaxFrequency)
                OnFrequencyFull.Invoke();

            UpdateFrequencyUI();
        }

        public void StartChanneling()
        {
            if (isUsingAbility)
            {
                Debug.Log("Cannot channel while using special ability!");
                return;
            }

            if (!isChanneling)
            {
                isChanneling = true;
                OnChannelingStart.Invoke();

                // Stop any existing audio coroutines
                if (channelingAudioCoroutine != null)
                    StopCoroutine(channelingAudioCoroutine);

                // Play channeling audio with duration
                channelingAudioCoroutine = StartCoroutine(PlayChannelingAudio());

                Debug.Log("Channeling started!");

                // Start channeling coroutine
                if (channelingCoroutine != null)
                    StopCoroutine(channelingCoroutine);
                channelingCoroutine = StartCoroutine(ChannelingRoutine());
            }
            else
            {
                StopChanneling();
            }
        }

        public void StopChanneling()
        {
            if (isChanneling)
            {
                isChanneling = false;
                OnChannelingEnd.Invoke();

                // Stop channeling audio
                StopChannelingAudio();

                Debug.Log("Channeling stopped!");

                if (channelingCoroutine != null)
                {
                    StopCoroutine(channelingCoroutine);
                    channelingCoroutine = null;
                }
            }
        }

        private IEnumerator ChannelingRoutine()
        {
            float timer = ChannelingDuration;

            while (timer > 0f && isChanneling)
            {
                AddFrequency(2 * Time.deltaTime);
                timer -= Time.deltaTime;
                yield return null;
            }

            if (isChanneling)
            {
                StopChanneling();
            }
        }

        
        private IEnumerator PlayChannelingAudio()
        {
            // Play start sound
            if (abilityAudioSource != null && channelingStartSound != null)
                abilityAudioSource.PlayOneShot(channelingStartSound);

            // Wait a moment before starting loop (optional)
            yield return new WaitForSeconds(0.1f);

            // Play looping sound for channeling duration
            if (abilityAudioSource != null && channelingLoopSound != null)
            {
                abilityAudioSource.clip = channelingLoopSound;
                abilityAudioSource.loop = true;
                abilityAudioSource.Play();
            }

            // Wait for channeling duration
            yield return new WaitForSeconds(ChannelingDuration);

        }

        
        private void StopChannelingAudio()
        {
            if (channelingAudioCoroutine != null)
            {
                StopCoroutine(channelingAudioCoroutine);
                channelingAudioCoroutine = null;
            }

            if (abilityAudioSource != null)
            {
                abilityAudioSource.Stop();
                abilityAudioSource.loop = false;

                // Play end sound
                if (channelingEndSound != null)
                    abilityAudioSource.PlayOneShot(channelingEndSound);
            }
        }

        public void ToggleChanneling()
        {
            if (isUsingAbility)
            {
                Debug.Log("Cannot channel while using special ability!");
                return;
            }

            if (!isChanneling)
            {
                StartChanneling();
            }
            else
            {
                StopChanneling();
            }
        }

        public void UseSpecialAbility()
        {
            if (isChanneling)
            {
                Debug.Log("Cannot use special ability while channeling!");
                return;
            }

            if (isUsingAbility) return;

            if (FrequencyPoints >= SpecialCost)
            {
                AddFrequency(-SpecialCost);
                isUsingAbility = true;
                abilityTimer = SpecialDuration;
                OnAbilityStart.Invoke();

                // Stop any existing audio coroutines
                if (abilityAudioCoroutine != null)
                    StopCoroutine(abilityAudioCoroutine);

                // Play ability audio with duration
                abilityAudioCoroutine = StartCoroutine(PlayAbilityAudio());

                Debug.Log("Special Ability Activated!");
            }
            else
            {
                Debug.Log("Not enough frequency to use ability!");
            }
        }

        // NEW METHOD: Handle ability audio with proper stopping
        private IEnumerator PlayAbilityAudio()
        {
            // Play start sound
            if (abilityAudioSource != null && abilityStartSound != null)
                abilityAudioSource.PlayOneShot(abilityStartSound);

            // Wait a moment before starting loop (optional)
            yield return new WaitForSeconds(0.5f);

            // Play looping sound for ability duration
            if (abilityAudioSource != null && abilityLoopSound != null)
            {
                abilityAudioSource.clip = abilityLoopSound;
                abilityAudioSource.loop = true;
                abilityAudioSource.Play();
            }

            // Wait for ability duration
            yield return new WaitForSeconds(SpecialDuration);

            
        }

        
        private void StopAbilityAudio()
        {
            if (abilityAudioCoroutine != null)
            {
                StopCoroutine(abilityAudioCoroutine);
                abilityAudioCoroutine = null;
            }

            if (abilityAudioSource != null)
            {
                abilityAudioSource.Stop();
                abilityAudioSource.loop = false;

                // Play end sound
                if (abilityEndSound != null)
                    abilityAudioSource.PlayOneShot(abilityEndSound);
            }
        }

        private void EndAbility()
        {
            isUsingAbility = false;
            OnAbilityEnd.Invoke();

            // Stop ability audio
            StopAbilityAudio();

            Debug.Log("Special Ability Ended!");
        }

        private void UpdateFrequencyUI()
        {
            if (frequencyBar != null)
                frequencyBar.fillAmount = FrequencyPoints / MaxFrequency;

            if (channelButton != null)
            {
                channelButton.image.color = isChanneling ? Color.green : Color.white;
                channelButton.interactable = !isUsingAbility;
            }

            if (specialAbilityButton != null)
            {
                specialAbilityButton.image.color = isUsingAbility ? Color.cyan : Color.white;
                specialAbilityButton.interactable = !isChanneling && !isUsingAbility;
            }
        }

        public bool IsAbilityActive() => isUsingAbility;
        public bool IsChanneling() => isChanneling;
        public float GetChannelingSlowMultiplier() => ChannelingSlowMultiplier;

        public void ResetFrequency()
        {
            FrequencyPoints = MaxFrequency;
            OnFrequencyChanged.Invoke(FrequencyPoints, MaxFrequency);
            UpdateFrequencyUI();
        }

        private void OnDestroy()
        {
            if (channelingCoroutine != null)
                StopCoroutine(channelingCoroutine);
            if (abilityAudioCoroutine != null)
                StopCoroutine(abilityAudioCoroutine);
            if (channelingAudioCoroutine != null)
                StopCoroutine(channelingAudioCoroutine);
        }
    }
}