using Bus;
using Controller;
using Unity.Netcode;
using UnityEngine;

namespace GameManaging
{
    public class FinishLine : NetworkBusListener
    {
        [SerializeField] private GameManager _gameManager;

        public void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent(out PlayerController pc))
                return;

            if (!IsServer) return;

            PlayerPersonalisation personalisation = pc.GetComponent<PlayerPersonalisation>();
            _gameManager.PlayerPassTheLine(pc.NetworkObject, personalisation.PlayerName);
            pc.stateMachine.ChangeState(PlayerController.PlayerStates.Desactivated);
        }
    }
}