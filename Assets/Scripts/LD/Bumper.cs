using System;
using UnityEngine;

public class Bumper : MonoBehaviour
{
    [SerializeField] private float force;


    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            other.GetComponent<Rigidbody2D>().AddForce(transform.up * force, ForceMode2D.Impulse);
        }
    }
}
