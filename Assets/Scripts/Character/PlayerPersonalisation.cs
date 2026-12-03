
using System;
using Bus;
using TMPro;
using UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Controller
{
    public class PlayerPersonalisation : NetworkBusListener
    {
        [Header("Visual")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Color _nonOwnerColor = Color.white;

        [Header("Pseudo")]
        [SerializeField] private TextMeshProUGUI _nameText;

        private readonly NetworkVariable<FixedString32Bytes> _playerName = new NetworkVariable<FixedString32Bytes>("Player", NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public string PlayerName => _playerName.Value.ToString();

        public Action<ulong, string> OnPlayerNameUpdated;
        
        public override void OnNetworkSpawn()
        {
            _playerName.OnValueChanged += OnPlayerNameChanged;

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

            UpdateNameText(_playerName.Value);
        }

        public override void OnNetworkDespawn()
        {
            _playerName.OnValueChanged -= OnPlayerNameChanged;
        }

        private void UpdatePseudo(OnPlayerSendPseudo data)
        {
            if (data.ClientId != NetworkManager.Singleton.LocalClientId)
                return;

            ChangeName(data.Name.ToString());
        }

        public void ChangeName(string newName)
        {
            if (!IsOwner)
                return;

            _playerName.Value = new FixedString32Bytes(newName);
        }

        private void OnPlayerNameChanged(FixedString32Bytes previousValue, FixedString32Bytes newValue)
        {
            UpdateNameText(newValue);

            if (IsServer)
            {
                OnPlayerNameUpdated?.Invoke(OwnerClientId, newValue.ToString());
            }
        }

        private void UpdateNameText(FixedString32Bytes newName)
        {
            if (_nameText != null)
                _nameText.text = newName.ToString();
        }
        
        [Rpc(SendTo.Owner)]
        public void TeleportPlayerRpc(Vector3 position)
        {
            if (!IsOwner) return;

            transform.position = position;
            GetComponent<PlayerController>().stateMachine.ChangeState(PlayerController.PlayerStates.Idle);
        }
    }
}
