using System;
using UnityEngine;

public class Bumper : MonoBehaviour
{
    [SerializeField] private float force;


    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
           
            other.GetComponent<PlayerController>().stateMachine.ChangeState(PlayerController.PlayerStates.Idle);
            
            
            Rigidbody2D rb = other.GetComponent<Rigidbody2D>();
            
            rb.linearVelocityY = 0;
            rb.AddForce(transform.up * force, ForceMode2D.Impulse);
            
            
            
        }
    }
}
