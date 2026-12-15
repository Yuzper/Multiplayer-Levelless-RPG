using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerLocomotionManager : CharacterLocomotionManager
{
    PlayerManager player;

    [HideInInspector] public float verticalMovement;
    [HideInInspector] public float horizontalMovement;
    [HideInInspector] public float moveAmount;

    [Header("Movement Settings")]
    private Vector3 targetRotationDirection;
    [SerializeField] float walkingSpeed = 2f;
    [SerializeField] float runningSpeed = 5f;
    [SerializeField] float rotationSpeed = 15f;
    [SerializeField] float sprintingSpeed = 6.5f;
    [Tooltip("The blocking animations are slow walks, so if we move much faster than this while blocking our feet slide over the ground")]
    [SerializeField] float blockingSpeed = 2f;
    [Tooltip("How quickly we speed up, slow down and turn on the ground, in metres per second, per second. 45 takes us from standing still to running in about 0.1 seconds")]
    [SerializeField] float groundAcceleration = 45f;
    [SerializeField] int sprintingStaminaCost = 2;
    private Vector3 horizontalVelocity; // OUR CURRENT SPEED AND DIRECTION, WITHOUT UP AND DOWN. WE TAKE IT WITH US WHEN WE LEAVE THE GROUND

    [Header("Jump")]
    [SerializeField] float jumpHeight = 3;
    [Tooltip("How quickly we can change direction in the air, in metres per second, per second. Lower means a jump is more committed")]
    [SerializeField] float airAcceleration = 10f;
    [Tooltip("We never get faster in the air than we were on the ground, but if we were slower than this (a jump from standing still) we can still steer up to this speed")]
    [SerializeField] float freeFallSpeed = 2;
    private float maximumAirSpeed; // THE SPEED WE LEFT THE GROUND WITH

    [Header("Dodge")]
    private Vector3 rollDirection;
    [SerializeField] float dodgeStaminaCost = 25;
    public float smoothTime = 0.2f; // Adjust this value for the desired smoothness
    private Vector3 velocity = Vector3.zero;

    protected override void Awake()
    {
        base.Awake();

        player = GetComponent<PlayerManager>();
    }

    protected override void Update()
    {
        base.Update();
        if (player.IsOwner == true)
        {
            player.characterNetworkManager.verticalMovement.Value = verticalMovement;
            player.characterNetworkManager.horizontalMovement.Value = horizontalMovement;
            player.characterNetworkManager.moveAmount.Value = moveAmount;

            if (isRolling)
            {
                //player.characterController.Move(rollDirection * 1.5f * Time.deltaTime);
                //Debug.Log(rollDirection);
            }

        }
        else
        {
            verticalMovement = player.characterNetworkManager.verticalMovement.Value;
            horizontalMovement = player.characterNetworkManager.horizontalMovement.Value;
            moveAmount = player.characterNetworkManager.moveAmount.Value;

            // IF NOT LOCKED ON OR BLOCKING, PASS MOVE AMOUNT
            if ((!player.playerNetworkManager.isLockedOn.Value && !player.playerNetworkManager.isBlocking.Value) || player.playerLocomotionManager.isRolling || player.playerNetworkManager.isSprinting.Value)
            {
                player.playerAnimatorManager.UpdateAnimatorMovementParameters(0, moveAmount, player.playerNetworkManager.isSprinting.Value);
            }
            // IF LOCKED ON OR BLOCKING WE CAN MOVE SIDEWAYS AND BACKWARDS, SO PASS HORIZONTAL AND VERTICAL
            else
            {
                player.playerAnimatorManager.UpdateAnimatorMovementParameters(horizontalMovement, verticalMovement, player.playerNetworkManager.isSprinting.Value);
            }
        }
    }

    public void HandleAllMovement()
    {
        if (player.isDead.Value)
        {
            horizontalVelocity = Vector3.zero;
            return;
        }

        // FROZEN BY A HIT (SEE "StartHitStop"). WE KEEP OUR SPEED, AND CONTINUE WITH IT AFTERWARDS
        if (player.characterAnimatorManager.isInHitStop) return;

        if (player.characterLocomotionManager.canMove || player.playerLocomotionManager.canRotate)
        {
            GetMovementValues();
        }

        // WE MOVE EITHER ON THE GROUND OR IN THE AIR, NEVER BOTH AT ONCE. RUNNING, JUMPING AND FALLING USED TO EACH MOVE US IN THE AIR,
        // AND THEIR SPEEDS ADDED UP TO TWICE OUR RUNNING SPEED
        if (player.characterLocomotionManager.isGrounded)
        {
            HandleGroundMovement();
        }
        else
        {
            HandleAirMovement();
        }

        HandleRotation();
    }

    private void GetMovementValues()
    {
        verticalMovement = PlayerInputManager.instance.verticalInput;
        horizontalMovement = PlayerInputManager.instance.horizontalInput;
        moveAmount = PlayerInputManager.instance.moveAmount;
        // CLAMP THE MOVEMENTS FOR ANIMATION
    }

    // WHERE OUR MOVEMENT INPUT POINTS, SEEN FROM OUR CAMERA
    private Vector3 GetInputDirection()
    {
        Vector3 inputDirection = PlayerCamera.instance.transform.forward * verticalMovement;
        inputDirection += PlayerCamera.instance.transform.right * horizontalMovement;
        inputDirection.y = 0;
        inputDirection.Normalize();

        return inputDirection;
    }

    private float GetGroundSpeed()
    {
        if (player.playerNetworkManager.isBlocking.Value) return blockingSpeed;

        if (player.playerNetworkManager.isSprinting.Value) return sprintingSpeed;

        return PlayerInputManager.instance.moveAmount > 0.5f ? runningSpeed : walkingSpeed;
    }

    private void HandleGroundMovement()
    {
        if (!player.characterLocomotionManager.canMove)
        {
            // WITH ROOT MOTION THE ANIMATION MOVES US (SEE "RememberRootMotionVelocity"), WITHOUT IT WE STAND STILL
            if (!player.characterAnimatorManager.applyRootMotion)
            {
                horizontalVelocity = Vector3.zero;
            }

            return;
        }

        // OUR MOVE DIRECTION IS BASED ON OUR CAMERA FACING PERSPECTIVE & OUR MOVEMENT INPUTS
        Vector3 targetVelocity = GetInputDirection() * GetGroundSpeed();
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, groundAcceleration * Time.deltaTime);
        maximumAirSpeed = Mathf.Max(freeFallSpeed, horizontalVelocity.magnitude);

        player.characterController.Move(horizontalVelocity * Time.deltaTime);
    }

    // JUMPING AND FALLING: WE KEEP THE SPEED WE LEFT THE GROUND WITH, AND CAN ONLY STEER IT A LITTLE
    private void HandleAirMovement()
    {
        if (player.characterLocomotionManager.canMove)
        {
            Vector3 inputDirection = GetInputDirection();

            // WITHOUT ANY INPUT WE SIMPLY FLY ON
            if (inputDirection != Vector3.zero)
            {
                horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, inputDirection * maximumAirSpeed, airAcceleration * Time.deltaTime);
            }
        }
        // ROLLING OR ATTACKING OFF A LEDGE: THE ANIMATION IS STILL MOVING US
        else if (player.characterAnimatorManager.applyRootMotion)
        {
            return;
        }

        player.characterController.Move(horizontalVelocity * Time.deltaTime);
    }

    // WHILE AN ANIMATION MOVES US WE REMEMBER HOW FAST, SO A ROLL FLOWS INTO A RUN (OR A FALL) INSTEAD OF STARTING AGAIN FROM STANDING STILL
    public void RememberRootMotionVelocity(Vector3 rootMotion)
    {
        if (Time.deltaTime <= 0) return;

        rootMotion.y = 0;
        horizontalVelocity = rootMotion / Time.deltaTime;
        maximumAirSpeed = Mathf.Max(freeFallSpeed, horizontalVelocity.magnitude);
    }

    private void HandleRotation()
    {
        if (player.isDead.Value) return;

        if (player.characterLocomotionManager.useMouseForRotation && player.characterLocomotionManager.canRotate)
        {
            var cameraForward = PlayerCamera.instance.cameraObject.transform.forward;
            cameraForward.y = 0;
            cameraForward.Normalize();
            Quaternion targetRotation = Quaternion.LookRotation(cameraForward);
            player.transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);

            return;
        }

        if (!player.characterLocomotionManager.canRotate) return;

        if (player.playerNetworkManager.isLockedOn.Value)
        {
            if (player.playerNetworkManager.isSprinting.Value || player.playerLocomotionManager.isRolling)
            {
                Vector3 targetDirection = Vector3.zero;
                targetDirection = PlayerCamera.instance.cameraObject.transform.forward * verticalMovement;
                targetDirection += PlayerCamera.instance.cameraObject.transform.right * horizontalMovement;
                targetDirection.Normalize();
                targetDirection.y = 0;

                if (targetDirection == Vector3.zero)
                {
                    targetDirection = transform.forward;
                }
                Quaternion targetRotation = Quaternion.LookRotation(targetDirection);
                Quaternion finalRotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
                transform.rotation = finalRotation;
            }
            else
            {
                if (player.playerCombatManager.currentTarget == null) return;

                Vector3 targetDirection;
                targetDirection = player.playerCombatManager.currentTarget.transform.position - transform.position;
                targetDirection.y = 0;
                targetDirection.Normalize();

                Quaternion targetRotation = Quaternion.LookRotation(targetDirection);
                Quaternion finalRotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
                transform.rotation = finalRotation;
            }
        }
        else
        {
            targetRotationDirection = Vector3.zero;
            targetRotationDirection = PlayerCamera.instance.cameraObject.transform.forward * verticalMovement;
            targetRotationDirection = targetRotationDirection + PlayerCamera.instance.cameraObject.transform.right * horizontalMovement;
            targetRotationDirection.Normalize();
            targetRotationDirection.y = 0;


            if (targetRotationDirection == Vector3.zero)
            {
                targetRotationDirection = transform.forward;
            }

            Quaternion newRotation = Quaternion.LookRotation(targetRotationDirection);
            Quaternion targetRotation = Quaternion.Slerp(transform.rotation, newRotation, rotationSpeed * Time.deltaTime);
            transform.rotation = targetRotation;
        }
    }

    public void HandleSprinting()
    {
        if (player.isPerformingAction)
        {
            player.playerNetworkManager.isSprinting.Value = false;
            return;
        }

        // WE CAN NOT SPRINT WITH OUR GUARD UP
        if (player.playerNetworkManager.isBlocking.Value)
        {
            player.playerNetworkManager.isSprinting.Value = false;
            return;
        }

        // SOULS STYLE: WE CAN KEEP SPRINTING AS LONG AS WE HAVE ANY STAMINA LEFT
        if (player.playerNetworkManager.currentStamina.Value <= 0)
        {
            player.playerNetworkManager.isSprinting.Value = false;
            return;
        }

        //  IF WE ARE MOVING, SPRINTING IS TRUE
        if (moveAmount >= 0.5)
        {
            player.playerNetworkManager.isSprinting.Value = true;
        }
        //  IF WE ARE STATIONARY/MOVING SLOWLY SPRINTING IS FALSE
        else
        {
            player.playerNetworkManager.isSprinting.Value = false;
        }

        if (player.playerNetworkManager.isSprinting.Value)
        {
            player.playerNetworkManager.currentStamina.Value -= sprintingStaminaCost * Time.deltaTime;
        }
    }

    public void AttemptToPerformDodge()
    {
        if (player.isPerformingAction) return;
        //if (player.isDead.Value) return; // is this needed?

        // SOULS STYLE: ANY STAMINA LEFT IS ENOUGH TO DODGE. GOING BELOW 0 MEANS IT TAKES LONGER BEFORE WE CAN ACT AGAIN
        if (player.playerNetworkManager.currentStamina.Value <= 0)
        {
            PlayerUIManager.instance.playerUIPopUpManager.SendAbilityAndResourceErrorPopUp("Not Enough Stamina!", false, false, true);
            return;
        }

        // IF WE ARE MOVING WHEN WE ATTEMPT TO DODGE, WE PERFORM A ROLL
        if (PlayerInputManager.instance.moveAmount > 0)
        {
            rollDirection = PlayerCamera.instance.cameraObject.transform.forward * verticalMovement;
            rollDirection += PlayerCamera.instance.cameraObject.transform.right * horizontalMovement;
            rollDirection.y = 0;
            rollDirection.Normalize();

            if (rollDirection != Vector3.zero)
            {
                Quaternion playerRotation = Quaternion.LookRotation(rollDirection);
                player.transform.rotation = playerRotation;

                // PERFORM A ROLL ANIMATION
                player.playerAnimatorManager.PlayerTargetActionAnimation("Roll_forward", true, true, false, false);
                player.playerLocomotionManager.isRolling = true;
            }
        }
        else
        {
            // PERFORM A BACKSTEP ANIMATION
            player.playerAnimatorManager.PlayerTargetActionAnimation("Backstep", true, true);
        }
        player.playerNetworkManager.currentStamina.Value -= dodgeStaminaCost;

    }

    // Dance
    public void AttemptToPerformDance()
    {
        if (player.isPerformingAction) return;
        if (player.playerNetworkManager.isJumping.Value) return;
        if (!player.characterLocomotionManager.isGrounded) return;
        if (player.isDead.Value) return;

        player.playerAnimatorManager.PlayerTargetActionAnimation("Dance_04", false);
        player.isDancing = true;

    }

    // JUMP
    public void AttemptToPerformJump()
    {
        if (player.isPerformingAction) return;
        if (player.playerNetworkManager.isJumping.Value) return;
        if (!player.characterLocomotionManager.isGrounded) return;

        player.playerAnimatorManager.PlayerTargetActionAnimation("BasicMotions@Jump01 - Start", false, true, true, true);

        // HOW FAR WE JUMP FOLLOWS FROM HOW FAST WE ARE MOVING WHEN WE LEAVE THE GROUND (SEE "HandleAirMovement")
        player.playerNetworkManager.isJumping.Value = true;
    }

    public void ApplyJumpingVelocity()
    {
        yVelocity.y = Mathf.Sqrt(jumpHeight * -2 * gravityForce);

    }

    // REVIVAL
    public void AttemptToRevive()
    {
        if (!player.isDead.Value) return;

        player.ReviveCharacter(); // Actual revival

    }
}
