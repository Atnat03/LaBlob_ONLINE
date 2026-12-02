using Bus;
using TMPro;
using UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UIElements;

namespace Controller
{
    public class PlayerPersonalisation : NetworkBusListener
    {
        [Header("Visual")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Color _nonOwnerColor = Color.white;
        
        [Header("Pseudo")]
        [SerializeField] private TextMeshProUGUI _nameText;
        private string _playerName;
        public string PlayerName => _playerName;
        
        public override void OnNetworkSpawn()
        {
            if (!IsOwner)
            {
                _spriteRenderer.color = _nonOwnerColor;
            }
            else
            {
                _spriteRenderer.sortingOrder = 1;
                
                ListenToEvent<OnPlayerSendPseudo>(UpdatePseudo);

                ChangeName("Player " + Random.Range(0, 100));
            }
        }
        
        private void UpdatePseudo(OnPlayerSendPseudo data)
        {
            if (data.ClientId != NetworkManager.Singleton.LocalClientId) return;
            
            ChangeName(data.Name.Value);
        }
        
        public void ChangeName(string newName)
        {
            if (!IsOwner) return;
            _playerName = newName;
            
            ReplicateNewPlayerNameRpc(newName);
        }

        [Rpc(SendTo.Everyone)]
        private void ReplicateNewPlayerNameRpc(FixedString32Bytes newName)
        {
            _nameText.text = newName.Value;
        }
    }
}