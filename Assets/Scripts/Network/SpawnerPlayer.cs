using System;
using System.Collections.Generic;
using Bus;
using GameManaging;
using MyPrint;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Network
{
    public class SpawnerPlayer : NetworkBusListener
    {
        [SerializeField] GameObject _playerPrefab;
        [SerializeField] Transform _spawnPoint;
        
        public override void OnNetworkSpawn()
        {
            ABPrint.Print("Network Scene Loaded : ");
            
            if (!IsServer) return;
            NetworkManager.SceneManager.OnLoadComplete += OnSceneLoaded;
        }

        private void OnSceneLoaded(ulong clientId, string sceneName, LoadSceneMode loadSceneMode)
        {
            GameObject player = Instantiate(_playerPrefab, _spawnPoint.position, _spawnPoint.rotation);
                
            player.GetComponent<NetworkObject>().SpawnAsPlayerObject(clientId);
            
            InvokeEvent(new OnPlayerSpawn_EVENT
            {
                PlayerId = clientId,
            });
        }

        public override void OnNetworkDespawn()
        {
            if (!IsServer) return;
            if (NetworkManager != null && NetworkManager.SceneManager != null)
                NetworkManager.SceneManager.OnLoadComplete -= OnSceneLoaded;
        }
        }
}