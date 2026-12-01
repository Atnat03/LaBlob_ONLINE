using Bus;
using Network;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace UI
{
    public class GameCodeUISetup : NetworkBusListener
    {
        [Header("UI")]
        [SerializeField] private TextMeshProUGUI _textGameCode;
        
        private readonly NetworkVariable<FixedString32Bytes> _gameCode = new();
        
        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                _gameCode.Value = RelayManager.LastJoinCode;
            }

            UpdateUIText();
        }

        private void UpdateUIText()
        {
            _textGameCode.text = _gameCode.Value.Value;
        }
    }
}