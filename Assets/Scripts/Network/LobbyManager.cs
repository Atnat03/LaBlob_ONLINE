using System;
using Bus;
using MyPrint;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Network
{
    public class LobbyManager : MonoBusListener
    {
        [Header("UI")]
        [SerializeField] private GameObject _connectUI;
        
        [Header("Create")]
        [SerializeField] private Button _createGameButton;
        
        [Header("Join")]
        [SerializeField] private Button _joinGameButton;
        [SerializeField] private TMP_InputField _joinCodeInputField;
        
        [Header("Scene")]
        [SerializeField] private string _gameSceneName;
        
        private void OnEnable()
        {
            _createGameButton.onClick.AddListener(CreateGame);
            _joinGameButton.onClick.AddListener(JoinGame);
        }

        private void OnDisable()
        {
            _createGameButton.onClick.RemoveListener(CreateGame);
            _joinGameButton.onClick.RemoveListener(JoinGame);
        }

        private void Start()
        {
            _connectUI.SetActive(true);
        }

        private async void CreateGame()
        {
            try
            {
                await RelayManager.instance.CreateRelay();

                GoToGameScene();
            }
            catch (Exception e)
            {
                Debug.LogError(e);
            }
        }

        private async void JoinGame()
        {
            try
            {
                if (_joinCodeInputField.text == string.Empty)
                {
                    ABPrint.Print("You must enter a game code !", ABColor.Red);
                    return;
                }
            
                await RelayManager.instance.JoinRelay(_joinCodeInputField.text);
            
                GoToGameScene();
            }
            catch (Exception e)
            {
                Debug.LogError(e);
            }
        }

        private void GoToGameScene()
        {
            if (!NetworkManager.Singleton.IsServer)
            {
                Debug.Log("Client connected. Waiting for Host to load the game scene.");
                return;
            }

            _connectUI.SetActive(false);

            NetworkManager.Singleton.SceneManager.LoadScene(_gameSceneName, LoadSceneMode.Single);
        }

        public void QuitGame() => Application.Quit();
    }
}