using System;
using System.Collections;
using System.Collections.Generic;
using Bus;
using Controller;
using TMPro;
using UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameManaging
{
    public struct OnPlayerSpawn_EVENT
    {
        public ulong PlayerId;
    }
    
    public class GameManager : NetworkBusListener
    {
        public int NumberRound => _numberOfRound;
        
        [Header("References")]
        [SerializeField] private AudioSource _audioSource;

        [Header("Rounds")]
        [SerializeField] private int _numberOfRound = 5;
        [SerializeField] private TextMeshProUGUI _roundText;
        private readonly NetworkVariable<int> _currentRound = new NetworkVariable<int>(0);
        
        [Header("Starting game")] 
        [SerializeField] private GameObject _statingGameButton;
        [SerializeField] private GameObject _textWaiting;
        private readonly NetworkVariable<bool> _isGameStarted = new NetworkVariable<bool>();
        
        [Header("CountDown")]
        [SerializeField] private TextMeshProUGUI _countDownText;
        [SerializeField] private int _secondeForCooldownBeforeStartTheGame = 5;
        [SerializeField] private Color[] _cooldownTextColors;
        private int _lastPlayedSecond = -1;
        private readonly NetworkVariable<float> _cooldownTimer = new NetworkVariable<float>();
        
        [Header("Timer")]
        [SerializeField] private TextMeshProUGUI _timerText;
        private readonly NetworkVariable<float> _currentTimer = new NetworkVariable<float>();
        
        [Header("Finish Line")]
        [SerializeField] private FinishRankElement _uiRankElement;
        [SerializeField] private Transform _uiRankParent;
        private HashSet<ulong> _playerAlreadyEnded = new HashSet<ulong>(); 
        private int _currentRank = 1;
        
        [Header("Timeout")]
        [SerializeField] private float _timeOutWhenFirstPassLine = 10;
        [SerializeField] private TextMeshProUGUI _timeoutText;
        private readonly NetworkVariable<float> _timeOutTimer = new NetworkVariable<float>();
        
        [Header("Replay")]
        [SerializeField] private float _timeBetweenRound = 3f;
        [SerializeField] private GameObject _nexRoundUI;
        [SerializeField] private Transform _spawnPosition;
        
        [Header("End Game")]
        [SerializeField] private GameObject _endGameUI;
        [SerializeField] private GameObject[] _objectToDesactivateWhenEnd;

        [Header("Sound")] 
        [SerializeField] private AudioSource _musiqueSource;
        [SerializeField] private AudioClip[] _cooldownSounds;
        [SerializeField] private AudioClip _gameOverClip;
        [SerializeField] private AudioClip _playerFinishClip;
        [SerializeField] private AudioClip _timeoutComingClip;
        [SerializeField] private AudioClip _timeoutTriggerClip;
        private bool _timeoutSoundComingAlreadyCalled = false;
        
        public Action OnEndGame;
        public Action OnLoadNewLD;
        
        public override void OnNetworkSpawn()
        {
            _currentTimer.OnValueChanged += UpdateTimer;
            _isGameStarted.OnValueChanged += UpdateGameState;
            _cooldownTimer.OnValueChanged += UpdateCooldown;
            _currentRound.OnValueChanged += CheckEndGame;
            _timeOutTimer.OnValueChanged += UpdateTimeoutTimer;
            
            _endGameUI.SetActive(false);
            _timerText.transform.parent.gameObject.SetActive(false);
            
            if (!IsServer)
            {
                Destroy(_statingGameButton);
                _textWaiting.SetActive(true);
            }
            else
            {
                _currentTimer.Value = 0;
                _isGameStarted.Value = false;
            }
        }

        private void UpdateCooldown(float previousValue, float newValue)
        {
            if (newValue > 0 && _textWaiting.activeSelf)
            {
                _textWaiting.SetActive(false);
            }
            
            _countDownText.gameObject.SetActive(newValue > 0);

            int currentSecond = Mathf.CeilToInt(newValue);

            _countDownText.text = (currentSecond).ToString();

            float t = 1f - newValue / _secondeForCooldownBeforeStartTheGame;

            int currentColor = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(0, _cooldownTextColors.Length - 1, t)), 0, _cooldownTextColors.Length - 1);

            _countDownText.color = _cooldownTextColors[currentColor];

            if (currentSecond != _lastPlayedSecond)
            {
                int soundIndex = currentSecond == 0 ? 0 : _secondeForCooldownBeforeStartTheGame - currentSecond + 1;

                AudioClip clip = _cooldownSounds[soundIndex];

                _audioSource.PlayOneShot(clip);

                _lastPlayedSecond = currentSecond;
            }
        }

        private void UpdateGameState(bool previousValue, bool newValue)
        {
            _timerText.transform.parent.gameObject.SetActive(newValue);
            InvokeEvent(new OnGameStateUpdate_EVENT { IsRunning = newValue, });

            _musiqueSource.pitch = newValue ? 1f : 0.75f;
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

            if (_currentRank > 1 && _timeOutTimer.Value > 0)
            {
                _timeOutTimer.Value -= Time.deltaTime;

                if (_timeOutTimer.Value <= 0)
                {
                    TimeOutForTheLastPlayers();
                }
            }
        }

        private void TimeOutForTheLastPlayers()
        {
            foreach (KeyValuePair<ulong, NetworkClient> player in NetworkManager.Singleton.ConnectedClients)
            {
                if (player.Value.PlayerObject.TryGetComponent(out PlayerController controller))
                {
                    controller.DesactivatedPlayerRpc();
                }
            }
            
            NextRound();
        }

        [Rpc(SendTo.Everyone)]
        private void PlayTimeoutSoundRpc()
        {
            _audioSource.PlayOneShot(_timeoutTriggerClip);
        }
        
        #region Game States

        public void StartGame()
        {
            if (!IsServer) return;

            OnLoadNewLD?.Invoke();
            
            _lastPlayedSecond = -1;
            
            if (NetworkManager.Singleton.ConnectedClients.Count > 1)
            {
                _cooldownTimer.Value = _secondeForCooldownBeforeStartTheGame;
            }
            else
            {
                _isGameStarted.Value = true;
            }
            

            _currentRound.Value = 1;
            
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
        
        #region Finish
        
        public void PlayerPassTheLine(ulong playerId, string playerName)
        {
            if (!IsServer) return;

            if (!_playerAlreadyEnded.Add(playerId)) return;

            if (_currentRank == 1)
            {
                _timeOutTimer.Value = _timeOutWhenFirstPassLine;
            }
            
            _audioSource.PlayOneShot(_playerFinishClip);
            
            InvokeEvent(new AddPlayerScore_EVENT
            {
                PlayerId = playerId,
                Rank = _currentRank
            });
            
            ReplicateUpdateRankRpc(playerName, _currentRank, _currentTimer.Value);
            
            _currentRank++;

            if (IsAllPlayerAreFinished())
            {
                NextRound();
            }
        }

        private void NextRound()
        {
            _currentRound.Value++;
            
            PlayTimeoutSoundRpc();
            
            if(_currentRound.Value <= _numberOfRound)
            {
                StartCoroutine(WaitForNextRoundRoutine());
                _currentRank = 1;
                _currentTimer.Value = 0;
                _playerAlreadyEnded.Clear();
            }
        }

        private void CheckEndGame(int previousValue, int newValue)
        {
            _roundText.text = "Round : " + newValue + "/" + _numberOfRound;
            
            if (newValue > _numberOfRound)
            {
                EndGame();
            }
        }
        
        private void EndGame()
        {
            OnEndGame?.Invoke();
            
            _endGameUI.SetActive(true);
            
            _audioSource.PlayOneShot(_gameOverClip);
            
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            foreach (var o in _objectToDesactivateWhenEnd)
            {
                o.SetActive(false);
            }
        }

        private IEnumerator WaitForNextRoundRoutine()
        {
            _isGameStarted.Value = false;

            ShowUIBetweenRoundRpc(true);
            
            yield return new WaitForSeconds(_timeBetweenRound / 2);
            
            TeleportAllPlayers();
            
            yield return new WaitForSeconds(_timeBetweenRound / 2);

            ShowUIBetweenRoundRpc(false);

            _cooldownTimer.Value = _secondeForCooldownBeforeStartTheGame;
        }

        private void TeleportAllPlayers()
        {
            if (!IsServer) return;
            
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;

                Vector3 spawnPosition = _spawnPosition.position;
                client.PlayerObject.GetComponent<PlayerPersonalisation>().TeleportPlayerRpc(spawnPosition);
            }
        }
        
        [Rpc(SendTo.Everyone)]
        private void ShowUIBetweenRoundRpc(bool state)
        {
            _nexRoundUI.SetActive(state);

            if (!state)
            {
                for (int i = 0; i < _uiRankParent.childCount; i++)
                {
                    Destroy(_uiRankParent.GetChild(i).gameObject);
                }
            }
        }
        
        [Rpc(SendTo.Everyone)]
        private void ReplicateUpdateRankRpc(FixedString32Bytes playerName, int rank, float time)
        {
            FinishRankElement instanceUI = Instantiate(_uiRankElement, _uiRankParent);
            instanceUI.Setup(rank, time, playerName.Value);
        }
        
        
        private bool IsAllPlayerAreFinished()
        {
            return _currentRank > NetworkManager.Singleton.ConnectedClients.Count;
        }

        #endregion
        
        #region Timeout
        
        private void UpdateTimeoutTimer(float previousValue, float newValue)
        {
            if(!_isGameStarted.Value) return;
            
            _timeoutText.gameObject.SetActive(newValue > 0);
            _timeoutText.text = "End of the round in " + newValue.ToString("F1");

            if (newValue <= _timeOutWhenFirstPassLine / 2 && !_timeoutSoundComingAlreadyCalled && newValue >= 0)
            {
                _timeoutSoundComingAlreadyCalled = true;
            }

            if (newValue < 0)
            {
                _timeoutSoundComingAlreadyCalled = false;
            }
        }
        
        #endregion
        
        #region End Game UI Button

        public void Quit()
        {
            NetworkManager.Singleton.Shutdown();
            Application.Quit();
        }

        public void GoBackMenu()
        {
            NetworkManager.Singleton.Shutdown();
            SceneManager.LoadScene("Lobby");
        }
        #endregion
    }
}