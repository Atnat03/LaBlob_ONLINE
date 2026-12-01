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

        private RelayManager relay;
        
        private void OnEnable()
        {
            relay = RelayManager.instance;

            if (relay == null)
            {
                ABPrint.Print("No RelayManager found !", ABColor.Red);
            }
            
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
            _ = relay.CreateRelay();
        }

        private void JoinGame()
        {
            if (_joinCodeInputField.text == string.Empty)
            {
                ABPrint.Print("You must enter a game code !", ABColor.Red);
            }
            
            _ = relay.JoinRelay(_joinCodeInputField.text);
        }
    }
}