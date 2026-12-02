using Bus;
using MyPrint;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameManaging
{
    public class FinishLine : NetworkBusListener
    {
        [SerializeField] private GameManager _gameManager;
        
        public void OnTriggerEnter2D(Collider2D other)
        {
            if(!IsServer) return;

            if (other.TryGetComponent(out PlayerController pc))
            {
                _gameManager.PlayerPassTheLine(pc.NetworkObject);
                pc.stateMachine.ChangeState(PlayerController.PlayerStates.Desactivated);
            }
        }
    }
}