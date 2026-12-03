using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BackgroundPlayerSpawner : MonoBehaviour
{
    
    public Transform spawnpoint;
    public Transform endPoint;
    public GameObject playerPrefab;
    public float spawnFrequencyMin = 3;
    public float spawnFrequencyMax = 7;
    
    private float _spawnFrequency = 1;
    List<GameObject> _players = new List<GameObject>();


    float elapsedTime = 0;
    void Update()
    {
        elapsedTime += Time.deltaTime;
        if (elapsedTime > _spawnFrequency)
        {
            _spawnFrequency = Random.Range(spawnFrequencyMin, spawnFrequencyMax);
            elapsedTime = 0;
            _players.Add(Instantiate(playerPrefab, spawnpoint.position, spawnpoint.rotation));
        }

        foreach (var player in _players.ToList())
        {
            if (player.transform.position.x > endPoint.position.x)
            {
                _players.Remove(player);
                Destroy(player.gameObject);
            }
        }
    }
}
