using System;
using System.Collections;
using Bus;
using UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

public class PlayerController : NetworkBusListener
{
    [Header("References")]
    [SerializeField] PlayerInput playerInput;
    [SerializeField] private Transform playerFeet;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform modelTransform;
    
    [Header("FeedbacksVFXs")]
    [SerializeField] private ParticleSystem landParticles;
    [SerializeField] private ParticleSystem jumpDustParticles;

    [Header("Feedbacks sons")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip walk;
    [SerializeField] private AudioClip jump;
    [SerializeField] private AudioClip dash;
    [SerializeField] private AudioClip land;
    
    
    [Header("Settings")]
    [SerializeField] float groundDetectionDistance = .5f;
    [SerializeField] float inputDeadZone = 0.3f;
    [SerializeField] private float playerHeight;

    [Header("Movement")] 
    [SerializeField] private float gravityAccentuation;
    [SerializeField] float moveSpeed;
    [SerializeField] float jumpForce;
    [SerializeField] private float airMoveSpeed;
    [SerializeField] private float maxAirSpeed;
    [SerializeField] private float fastFallImpulse;
    [SerializeField] private float coyoteTime;
    [SerializeField] private float jumpBuffering;
    [SerializeField] private float wallDetectionDistance;
    [SerializeField] private float wallSlideDownwardForce = .5f;
    [SerializeField] private float timeToUnstickFromWall = .5f;
    [SerializeField] private Vector2 wallHookVector;
    [SerializeField] private Vector2 wallJumpVector;
    [SerializeField] private Vector2 wallLeapVector;
    [SerializeField] private float dashSpeed = 25;
    [SerializeField] private float dashDuration = .2f;
    [SerializeField] private float dashCooldown = .5f;
    
    public enum PlayerStates
    {
        Idle,
        Walking,
        Falling,
        WallHooking,
        Dashing,
        Desactivated
    }
    
    public StateMachine<PlayerStates> stateMachine = new StateMachine<PlayerStates>();
    private float _horizontalInput;
    private float _verticalInput;
    bool _grounded;
    RaycastHit2D _groundHit;
    private bool _jumpBuffered;
    private bool _coyoteTimed;
    private bool _justJumped;
    private int _wallDetected;
    private bool _justUnstickedFromWall;
    private bool _hasDash;
    private bool _inDashCooldown;
    

    public override void OnNetworkSpawn()
    {
        if(!IsOwner) return;

        base.OnNetworkSpawn();
        
        ListenToEvent<OnGameStateUpdate_EVENT>(UpdateRigidbody);
        
        stateMachine.Add( new State<PlayerStates>(
            PlayerStates.Idle,
            onEnter: OnEnterIdle,
            onUpdate: OnUpdateIdle,
            onFixedUpdate: OnFixedUpdateIdle
            ));
        
        stateMachine.Add(new State<PlayerStates>(
            PlayerStates.Walking,
            onEnter: OnEnterWalking,
            onUpdate: OnUpdateWalking,
            onFixedUpdate: OnFixedUpdateWalking
            ));
        
        stateMachine.Add(new State<PlayerStates>(
            PlayerStates.Falling,
            onEnter: OnEnterFalling,
            onUpdate: OnUpdateFalling,
            onFixedUpdate: OnFixedUpdateFalling,
            onExit: OnExitFalling
            ));
        
        stateMachine.Add(new State<PlayerStates>(
            PlayerStates.WallHooking,
            onEnter: OnEnterWallHooking,
            onUpdate: OnUpdateWallHooking,
            onFixedUpdate: OnFixedUpdateWallHooking,
            onExit: OnExitWallHooking
            ));

        stateMachine.Add(new State<PlayerStates>(
            PlayerStates.Dashing,
            onEnter: OnEnterDashing,
            onUpdate: OnUpdateDashing,
            onFixedUpdate: OnFixedUpdateDashing,
            onExit: OnExitDashing
            ));
        
        stateMachine.Add(new State<PlayerStates>(
            PlayerStates.Desactivated,
            onEnter: OnEnterDesactivated
            ));

        stateMachine.ChangeState(PlayerStates.Idle);
        
        animator.SetBool("isDead" , false);
    }

    private void UpdateRigidbody(OnGameStateUpdate_EVENT data)
    {
        rb.simulated = data.IsRunning;
    }

    #region unityFunctions

    
    private void OnEnable()
    {
        playerInput.actions["Jump"].performed += Jump;
        playerInput.actions["Dash"].performed += Dash;
    }

    void OnDisable()
    {
        playerInput.actions["Jump"].performed -= Jump;
        playerInput.actions["Dash"].performed -= Dash;
    }

    void Update()
    {
        if(!IsOwner) return;
        GetInputs();
        GetSituation();
        UpdateAnimatorRpc(new AnimtorData
        {
            speed =  Mathf.Abs(rb.linearVelocityX),
            verticalSpeed = rb.linearVelocityY,
            isFalling = stateMachine.currentState.iD == PlayerStates.Falling,
            slidingOnWall =  stateMachine.currentState.iD == PlayerStates.WallHooking,
            Grounded = _grounded,
            horizontalInput = _horizontalInput
        });
        
        stateMachine.Update();
    }


    private void GetSituation()
    {
        _grounded = Physics2D.Raycast(playerFeet.position, Vector2.down, groundDetectionDistance, ~LayerMask.GetMask("Player"));
        Debug.DrawLine(playerFeet.position, playerFeet.position  + Vector3.down * groundDetectionDistance, Color.red);

        _wallDetected = 0;
        if( Physics2D.Raycast(transform.position + Vector3.up * (playerHeight / 2), Vector2.right, wallDetectionDistance, ~LayerMask.GetMask("Player")) ||
            Physics2D.Raycast(transform.position - Vector3.up * (playerHeight / 2), Vector2.right, wallDetectionDistance, ~LayerMask.GetMask("Player"))) _wallDetected = 1;
        else if( Physics2D.Raycast(transform.position + Vector3.up * (playerHeight / 2), -Vector2.right, wallDetectionDistance, ~LayerMask.GetMask("Player")) ||
                 Physics2D.Raycast(transform.position - Vector3.up * (playerHeight / 2), -Vector2.right, wallDetectionDistance, ~LayerMask.GetMask("Player"))) _wallDetected = -1;
    }

    private void GetInputs()
    {
        _horizontalInput = 0;
        float rawInput = playerInput.actions["Move"].ReadValue<Vector2>().x;
        if(Mathf.Abs(rawInput) > 0.3f) _horizontalInput = rawInput;

        _verticalInput = 0;
        rawInput = playerInput.actions["Move"].ReadValue<Vector2>().y;
        if(Mathf.Abs(rawInput) > 0.3f) _verticalInput = rawInput;
    }
    
    [Rpc(SendTo.Everyone)]
    private void UpdateAnimatorRpc(AnimtorData data)
    {
        animator.SetFloat("speed", data.speed);
        animator.SetFloat("verticalSpeed", data.verticalSpeed);
        animator.SetBool("isFalling" , data.isFalling);
        animator.SetBool("slidingOnWall" , data.slidingOnWall);
        animator.SetBool("Gounded" , data.Grounded);

        Vector3 modelScale = modelTransform.localScale;
        modelScale.x *= modelTransform.localScale.x * data.horizontalInput >= 0 ? 1f : -1f;
        modelTransform.localScale = modelScale;
    }

    private struct AnimtorData : INetworkSerializable
    {
        public float speed;
        public float verticalSpeed;
        public bool isFalling;
        public bool slidingOnWall;
        public bool Grounded;
        public float horizontalInput;
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref speed);
            serializer.SerializeValue(ref verticalSpeed);
            serializer.SerializeValue(ref isFalling);
            serializer.SerializeValue(ref slidingOnWall);
            serializer.SerializeValue(ref Grounded);
            serializer.SerializeValue(ref horizontalInput);
        }
    }

    void FixedUpdate()
    {
        if(!IsOwner) return;

        stateMachine.FixedUpdate();
    }

    void LateUpdate()
    {
        if(!IsOwner) return;

        stateMachine.LateUpdate();
    }
    
    #endregion

    #region Idle

    void OnEnterIdle()
    {
        if (_jumpBuffered)
        {
            Jump();
        }

        if (_grounded)
        {
            _hasDash = true;
            PlayLandParticleRpc();
            audioSource.clip = land;
            audioSource.pitch = Random.Range(0.9f, 1.1f);
            audioSource.Play();
        }
    }

    void OnUpdateIdle()
    {
        if(!_grounded)
        {
            stateMachine.ChangeState(PlayerStates.Falling);
        }
        
        if (Mathf.Abs(_horizontalInput) > inputDeadZone)
        {
            stateMachine.ChangeState(PlayerStates.Walking);
        }
    }

    void OnFixedUpdateIdle()
    {
        if(!_justJumped) rb.linearVelocityX = 0f;
    }

    #endregion
    
    #region Walking
    
    void OnEnterWalking()
    {

    }
    
    void OnUpdateWalking()
    {
        if(!_grounded)
        {
            stateMachine.ChangeState(PlayerStates.Falling);
        }

        if (_horizontalInput == 0)
        {
            stateMachine.ChangeState(PlayerStates.Idle);
        }

        if (!audioSource.isPlaying)
        {
            audioSource.clip = walk;
            audioSource.pitch = Random.Range(0.9f, 1.1f);
            audioSource.Play();
        }
    }

    void OnFixedUpdateWalking()
    {
        rb.linearVelocityX = _horizontalInput * moveSpeed;
    }
    
    #endregion
    
    #region Falling

    private bool _fastFalled;
    void OnEnterFalling()
    {
        if(stateMachine.previousState.iD == PlayerStates.Walking) StartCoroutine(CoyoteTimeCoroutine());
    }
    void OnUpdateFalling()
    {
        if (_grounded && !_justJumped)
        {
            stateMachine.ChangeState(PlayerStates.Idle);
            return;
        }

        if (_wallDetected != 0 && !_justUnstickedFromWall)
        {
            stateMachine.ChangeState(PlayerStates.WallHooking);
        }

        if (_verticalInput < 0 && !_fastFalled)
        {
            rb.linearVelocityY = 0f;
            rb.AddForce( - Vector2.up * fastFallImpulse , ForceMode2D.Impulse);
            _fastFalled = true;
        }
    }

    void OnFixedUpdateFalling()
    {
        if (Mathf.Abs(rb.linearVelocityX) < maxAirSpeed || Mathf.Abs(rb.linearVelocityX + _horizontalInput) < Mathf.Abs(rb.linearVelocityX))
        {
            rb.AddForce(Vector2.right * (_horizontalInput * airMoveSpeed), ForceMode2D.Force);
        }
        rb.AddForce(Vector2.down * gravityAccentuation, ForceMode2D.Force);
    }

    void OnExitFalling(State<PlayerStates> nextState)
    {
        _fastFalled = false;
    }

    IEnumerator CoyoteTimeCoroutine()
    {
        _coyoteTimed = true;
        yield return new WaitForSeconds(coyoteTime);
        _coyoteTimed = false;
    }
    
    #endregion
    
    #region WallHooking
    
    private Coroutine _unsitckCoroutine;
    void OnEnterWallHooking()
    {
        rb.gravityScale = wallSlideDownwardForce;
        audioSource.clip = land;
        audioSource.pitch = Random.Range(0.9f, 1.1f);
        audioSource.Play();
    }
    void OnUpdateWallHooking()
    {
        if(_grounded || _wallDetected == 0)stateMachine.ChangeState(PlayerStates.Idle);
        if((_horizontalInput * _wallDetected) < 0 && _unsitckCoroutine == null) _unsitckCoroutine = StartCoroutine(UnstickFromWallCoroutine());
    }
    void OnFixedUpdateWallHooking()
    {
        
    }

    void OnExitWallHooking(State<PlayerStates> nextState)
    {
        rb.gravityScale = 1;
    }

    IEnumerator UnstickFromWallCoroutine()
    {
        float elaspedTime = 0;
        {
            while (elaspedTime < timeToUnstickFromWall && (_horizontalInput * _wallDetected) < 0)
            {
                elaspedTime += Time.deltaTime;
                yield return null;
            }

            if (elaspedTime >= timeToUnstickFromWall)
            {
                stateMachine.ChangeState(PlayerStates.Idle);
                StartCoroutine(JustUnsticked());
            }
            
            _unsitckCoroutine =  null;
        }
    }

    IEnumerator JustUnsticked()
    {
        _justUnstickedFromWall = true;
        yield return new WaitForSeconds(.3f);
        _justUnstickedFromWall = false;
    }
    
    #endregion

    #region Dashing

    float _elapsedTimeInDash = 0;
    private float _dashDirection;
    
    void OnEnterDashing()
    {
        _elapsedTimeInDash = 0;
        if (_horizontalInput != 0)
        {
            _dashDirection = _horizontalInput > 0 ? 1 : -1;
        }
        else
        {
            _dashDirection = modelTransform.localScale.x;
        }
        
        audioSource.clip = dash;
        audioSource.pitch = Random.Range(0.9f, 1.1f);
        audioSource.Play();
    }

    void OnUpdateDashing()
    {
        _elapsedTimeInDash +=  Time.deltaTime;
        if (_elapsedTimeInDash >= dashDuration)
        {
            stateMachine.ChangeState(PlayerStates.Idle);
        }
    }

    void OnFixedUpdateDashing()
    {
        rb.linearVelocity = new Vector2(_dashDirection * dashSpeed, 0);
    }

    void OnExitDashing(State<PlayerStates> nextState)
    {
        StartCoroutine(DashCoolDownCoroutine());
        rb.linearVelocity = new Vector2(_dashDirection * maxAirSpeed, 0);
    }

    IEnumerator DashCoolDownCoroutine()
    {
        _inDashCooldown = true;
        yield return new WaitForSeconds(dashCooldown);
        _inDashCooldown = false;
    }

    #endregion

    #region Desactivated

    [Rpc(SendTo.Everyone)]
    public void DesactivatedPlayerRpc()
    {
        stateMachine.ChangeState(PlayerStates.Desactivated);
    }
    
    void OnEnterDesactivated()
    {
        rb.linearVelocity = Vector2.zero;
    }

    #endregion
    
    #region PlayerAction
    
    void Jump(InputAction.CallbackContext context) => Jump();

    void Jump()
    {
        if (!IsOwner)   
        {
            return;
        }
        if (stateMachine.currentState.iD == PlayerStates.WallHooking)
        {
            if(_horizontalInput == 0) WallJump(wallJumpVector);
            else if((_horizontalInput * _wallDetected) > 0) WallJump(wallHookVector);
            else WallJump(wallLeapVector);
        }
        else if (_grounded || _coyoteTimed)
        {
            audioSource.clip = jump;
            audioSource.pitch = Random.Range(0.9f, 1.1f);
            audioSource.Play();
            PlayJumpDustParticleRpc();
            stateMachine.ChangeState(PlayerStates.Falling);
            rb.linearVelocityY = 0;
            rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
            _coyoteTimed = false;
            StartCoroutine(JustJumpedCoroutine());
        }
        else
        {
            StartCoroutine(JumpBufferingCoroutine());
        }
    }

    void WallJump(Vector2 projectionVector)
    {
        audioSource.clip = jump;
        audioSource.pitch = Random.Range(0.9f, 1.1f);
        audioSource.Play();
        PlayJumpDustParticleRpc();
        stateMachine.ChangeState(PlayerStates.Falling);
        rb.linearVelocityY = 0;
        rb.AddForce(new Vector2(projectionVector.x * -_wallDetected, projectionVector.y), ForceMode2D.Impulse);
        StartCoroutine(JustUnsticked());
    }


    [Rpc(SendTo.Everyone)]
    void PlayJumpDustParticleRpc()
    {
        jumpDustParticles.Play();
    }
    
    [Rpc(SendTo.Everyone)]
    void PlayLandParticleRpc()
    {
        landParticles.Play();
    }

    IEnumerator JustJumpedCoroutine()
    {
        _justJumped = true;
        yield return new WaitForSeconds(.2f);
        _justJumped = false;
    }

    IEnumerator JumpBufferingCoroutine()
    {
        _jumpBuffered = true;
        yield return new WaitForSeconds(jumpBuffering);
        _jumpBuffered = false;
    }
    
    void Dash(InputAction.CallbackContext context) => Dash();

    void Dash()
    {
        if ((stateMachine.currentState.iD == PlayerStates.Idle ||
             stateMachine.currentState.iD == PlayerStates.Walking ||
             stateMachine.currentState.iD == PlayerStates.Falling) &&
            _hasDash && !_inDashCooldown)
        {
            stateMachine.ChangeState(PlayerStates.Dashing);
        }
    }
    
    #endregion

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        
        Gizmos.DrawLine(transform.position + Vector3.up * playerHeight / 2 + Vector3.right * wallDetectionDistance, transform.position + Vector3.up * playerHeight / 2 - Vector3.right * wallDetectionDistance);
        Gizmos.DrawLine(transform.position - Vector3.up * playerHeight / 2 + Vector3.right * wallDetectionDistance, transform.position - Vector3.up * playerHeight / 2 - Vector3.right * wallDetectionDistance);

    }
}
