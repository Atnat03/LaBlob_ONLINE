using System;
using Bus;
using MyPrint;
using UI;
using UnityEngine;

namespace Controller
{
    public class PlayerControllerActivation : NetworkBusListener
    {
        [Header("References")]
        [SerializeField] private PlayerController _playerController;
        
        public override void OnNetworkSpawn()
        {
            ListenToEvent<OnGameStateUpdate_EVENT>(UpdateControllerState);
            
            _playerController.enabled = false;
        }

        private void UpdateControllerState(OnGameStateUpdate_EVENT data)
        {
            ABPrint.Print("UpdateControllerState : " + data.IsRunning);
            _playerController.enabled = data.IsRunning;
        }
    }
}