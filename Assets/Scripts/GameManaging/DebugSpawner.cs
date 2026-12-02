using Unity.Netcode;
using UnityEngine;

public class DebugSpawner : MonoBehaviour
{
    void Start()
    {
        NetworkManager net =  GetComponent<NetworkManager>();
        net.StartHost();
        FindObjectOfType<PlayerController>().enabled = true;

    }
}
