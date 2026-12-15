using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CharacterLocomotionManager : MonoBehaviour
{
    CharacterManager character;

    [Header("Ground Check and Jumping")]
    [SerializeField] protected float gravityForce = -5.55f;
    [SerializeField] LayerMask groundLayer;
    [SerializeField] float groundCheckSphereRadius = 0.25f;
    [SerializeField] protected Vector3 yVelocity; // THE FORCE AT WHICH OUR CHARACTER IS PULLED UP OR DOWN (JUMPING or FALLING)
    [SerializeField] protected float groundedYVelocity = -20;
    [SerializeField] protected float fallStartYVelocity = -5;
    protected bool fallingVelocityHasBeenSet = false;
    protected float inAirTimer = 0;

    [Header("Knockback")]
    [Tooltip("How easily hits push this character back. 1 is normal, 0 means it never moves (bosses)")]
    [SerializeField] float knockbackMultiplier = 1;
    [Tooltip("How quickly a knockback slows down, in metres per second, per second. Higher gives a shorter, sharper push over the same distance")]
    [SerializeField] float knockbackDeceleration = 25;
    private Vector3 knockbackVelocity;

    [Header("Flags")]
    public bool isRolling = false;
    public bool isBackstepping = false;
    public bool canRotate = true;
    public bool canMove = true;
    public bool isGrounded = true;
    public bool useMouseForRotation = false;

    protected virtual void Awake()
    {
        character = GetComponent<CharacterManager>();
    }


    protected virtual void Update()
    {
        HandleGroundCheck();

        // THIS CHARACTER IS MOVED BY ANOTHER MACHINE, AND CharacterManager.Update ALREADY FOLLOWS ITS NETWORK POSITION, WHICH INCLUDES JUMPING AND FALLING.
        // OUR OWN GRAVITY ON TOP OF THAT PULLED IT AWAY FROM THERE EVERY FRAME, SO WE ONLY KEEP TRACK OF HOW LONG IT IS IN THE AIR (FOR THE FALLING ANIMATION)
        if (character.IsSpawned && !character.IsOwner)
        {
            if (isGrounded)
            {
                inAirTimer = 0;
            }
            else
            {
                inAirTimer += Time.deltaTime;
                character.animator.SetFloat("inAirTimer", inAirTimer);
            }

            return;
        }

        // WE ARE FROZEN BY A HIT. A KNOCKBACK FROM THAT HIT STARTS WHEN WE ARE LET GO
        if (character.characterAnimatorManager.isInHitStop) return;

        if (character.characterLocomotionManager.isGrounded)
        {
            if (yVelocity.y < 0)
            {
                inAirTimer = 0;
                fallingVelocityHasBeenSet = false;
                yVelocity.y = groundedYVelocity;
            }
        }
        else
        {
            if (!character.characterNetworkManager.isJumping.Value && !fallingVelocityHasBeenSet)
            {
                fallingVelocityHasBeenSet = true;
                yVelocity.y = fallStartYVelocity;
            }

            inAirTimer = inAirTimer + Time.deltaTime;
            character.animator.SetFloat("inAirTimer", inAirTimer);

            yVelocity.y += gravityForce * Time.deltaTime;
        }

        character.characterController.Move(yVelocity * Time.deltaTime + GetKnockbackMovement());
    }

    // PUSHES US OVER THE GIVEN DISTANCE (IN METRES), FAST AT FIRST AND THEN SLOWING DOWN.
    // ONLY THE OWNER MOVES A CHARACTER, EVERYONE ELSE FOLLOWS ITS NETWORK POSITION
    public void StartKnockback(Vector3 direction, float distance)
    {
        if (!character.IsOwner) return;

        direction.y = 0;
        distance *= knockbackMultiplier;

        if (distance <= 0 || direction == Vector3.zero) return;

        // THE SPEED WE NEED TO START WITH, TO COME TO A STOP AFTER EXACTLY THIS DISTANCE
        knockbackVelocity = direction.normalized * Mathf.Sqrt(2 * knockbackDeceleration * distance);
    }

    private Vector3 GetKnockbackMovement()
    {
        if (knockbackVelocity == Vector3.zero) return Vector3.zero;

        Vector3 startVelocity = knockbackVelocity;
        knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, knockbackDeceleration * Time.deltaTime);

        // USING THE AVERAGE SPEED OF THIS FRAME KEEPS THE DISTANCE THE SAME AT EVERY FRAME RATE
        Vector3 movement = (startVelocity + knockbackVelocity) * 0.5f * Time.deltaTime;

        if (!CanBeKnockedBack(movement))
        {
            knockbackVelocity = Vector3.zero;
            return Vector3.zero;
        }

        return movement;
    }

    protected virtual bool CanBeKnockedBack(Vector3 movement)
    {
        return true;
    }

    protected void HandleGroundCheck()
    {
        character.characterLocomotionManager.isGrounded = Physics.CheckSphere(character.transform.position, groundCheckSphereRadius, groundLayer);
    }
    
    // DRAWS OUR GROUND CHECK SPHERE IN SCENE VIEW
    
    /*
    protected void OnDrawGizmosSelected()
    {
        Gizmos.DrawSphere(character.transform.position, groundCheckSphereRadius);
    }
    */


    // Animation Events
    public void EnableCanRotate()
    {
        canRotate = true;
    }

    public void DisableCanRotate()
    {
        canRotate = false;
    }

}
