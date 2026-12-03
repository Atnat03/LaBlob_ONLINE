using Bus;
using Controller;
using Unity.Netcode;
using UnityEngine;

namespace GameManaging
{
    public class FinishLine : NetworkBusListener
    {
        private GameManager _gameManager;

        public void SetGameManager(GameManager gameManager)
        {
            _gameManager = gameManager;
        }
        
        public void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent(out PlayerController pc))
                return;

            RequestEndRpc(pc.NetworkObject);
        }

        [Rpc(SendTo.Server)]
        private void RequestEndRpc(NetworkObjectReference pcr)
        {
            pcr.TryGet(out NetworkObject net);
            
            PlayerPersonalisation personalisation = net.GetComponent<PlayerPersonalisation>();
            _gameManager.PlayerPassTheLine(personalisation.OwnerClientId, personalisation.PlayerName);
            net.GetComponent<PlayerController>().DesactivatedPlayerRpc();
        }
    }
}