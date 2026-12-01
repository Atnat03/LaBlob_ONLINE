using System;
using Bus;
using MyPrint;
using NUnit.Framework.Internal.Filters;
using TMPro;
using Unity.Netcode;
using UnityEngine;

namespace UI
{
    public class GameManager : NetworkBusListener
    {
        [Header("References")]
        [SerializeField] private AudioSource _audioSource;
        
        [Header("Starting game")]
        [SerializeField] private GameObject _statingGameButton;
        private readonly NetworkVariable<bool> _isGameStarted = new NetworkVariable<bool>();
        
        [Header("CountDown")]
        [SerializeField] private TextMeshProUGUI _countDownText;
        [SerializeField] private int _secondeForCooldownBeforeStartTheGame = 5;
        [SerializeField] private Color[] _cooldownTextColors;
        [SerializeField] private AudioClip[] _cooldownSounds;
        private int _lastPlayedSecond = -1;
        private readonly NetworkVariable<float> _cooldownTimer = new NetworkVariable<float>();
        
        
        [Header("Timer")]
        [SerializeField] private TextMeshProUGUI _timerText;
        private readonly NetworkVariable<float> _currentTimer = new NetworkVariable<float>();
        
        public override void OnNetworkSpawn()
        {
            _currentTimer.OnValueChanged += UpdateTimer;
            _isGameStarted.OnValueChanged += UpdateGameState;
            _cooldownTimer.OnValueChanged += UpdateCooldown;
            
            _timerText.transform.parent.gameObject.SetActive(false);
            
            if (!IsServer)
            {
                Destroy(_statingGameButton);
            }
            else
            {
                _currentTimer.Value = 0;
            }
        }

        private void UpdateCooldown(float previousValue, float newValue)
        {
            _countDownText.gameObject.SetActive(newValue > 0);

            int currentSecond = Mathf.CeilToInt(newValue);

            _countDownText.text = (currentSecond).ToString();

            float t = 1f - newValue / _secondeForCooldownBeforeStartTheGame;

            int currentColor = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(0, _cooldownTextColors.Length - 1, t)), 0, _cooldownTextColors.Length - 1);

            _countDownText.color = _cooldownTextColors[currentColor];

            if (currentSecond != _lastPlayedSecond)
            {
                AudioClip clip = currentSecond == 0 ? _cooldownSounds[1] : _cooldownSounds[0];
                _audioSource.PlayOneShot(clip);

                _lastPlayedSecond = currentSecond;
            }
        }

        private void UpdateGameState(bool previousValue, bool newValue)
        {
            _timerText.transform.parent.gameObject.SetActive(newValue);
            InvokeEvent(new OnGameStateUpdate_EVENT { IsRunning = newValue, });
        }

        private void UpdateTimer(float previousValue, float newValue)
        {
            _timerText.text = newValue.ToString("F2");
        }

        private void Update()
        {
            if (!IsServer) return;

            if (_cooldownTimer.Value > 0)
            {
                float previousValue = _cooldownTimer.Value;

                _cooldownTimer.Value = Mathf.Max(0, _cooldownTimer.Value - Time.deltaTime);
                
                UpdateCooldown(previousValue, _cooldownTimer.Value);

                if (_cooldownTimer.Value <= 0)
                {
                    _isGameStarted.Value = true;
                }
            }

            if (!_isGameStarted.Value) return;

            _currentTimer.Value += Time.deltaTime;
        }

        #region Game States

        public void StartGame()
        {
            if (!IsServer) return;

            _lastPlayedSecond = -1;
            if (NetworkManager.Singleton.ConnectedClients.Count > 1)
            {
                _cooldownTimer.Value = _secondeForCooldownBeforeStartTheGame;
            }
            else
            {
                _isGameStarted.Value = true;
            }
            
            _statingGameButton.SetActive(false);
        }

        public void StopGame()
        {
          ChangeStateGame(false);  
        } 
        
        void ChangeStateGame(bool state)
        {
            if (!IsServer)
            {
                ResumeGameRpc(state);
                return;
            }

            _isGameStarted.Value = state;
        }

        [Rpc(SendTo.Server)]
        private void ResumeGameRpc(bool state) => ChangeStateGame(state);
        #endregion
    }
}