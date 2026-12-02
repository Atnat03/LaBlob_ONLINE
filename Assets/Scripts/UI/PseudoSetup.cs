using Bus;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace UI
{
    public struct OnPlayerSendPseudo
    {
        public ulong ClientId;
        public FixedString32Bytes Name;
    }
    
    public class PseudoSetup : NetworkBusListener
    {
        [SerializeField] private GameObject _ui;
        [SerializeField] private TMP_InputField _inputField;

        public override void OnNetworkSpawn()
        {
            ListenToEvent<OnGameStateUpdate_EVENT>(UpdateState);
            
            if (!IsOwner)
            {
                Destroy(_inputField.gameObject);
            }
        }

        private void UpdateState(OnGameStateUpdate_EVENT data)
        {
            _ui.SetActive(!data.IsRunning);
        }

        public void SendInfoToMyClient()
        {
            InvokeEvent(new OnPlayerSendPseudo
                {
                    ClientId = NetworkManager.Singleton.LocalClientId,
                    Name = _inputField.text,
                }
            );
        }
    }
}