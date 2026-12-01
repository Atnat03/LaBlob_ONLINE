using System;
using Bus;
using MyPrint;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Network
{
    public class LobbyManager : MonoBusListener
    {
        [Header("Create")]
        [SerializeField] private Button _createGameButton;
        
        [Header("Join")]
        [SerializeField] private Button _joinGameButton;
        [SerializeField] private TMP_InputField _joinCodeInputField;
        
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

        private void CreateGame()
        {
            _ = RelayManager.instance.CreateRelay();
        }

        private void JoinGame()
        {
            if (_joinCodeInputField.text == string.Empty)
            {
                ABPrint.Print("You must enter a game code !", ABColor.Red);
            }
            
            _ = RelayManager.instance.JoinRelay(_joinCodeInputField.text);
        }
    }
}