using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class CharacterAnimatorManager : MonoBehaviour
{
    CharacterManager character;

    [Header("Flags")]
    public bool applyRootMotion = false;

    [Header("Hit Stop")]
    [Tooltip("After a hit stop we can not be frozen again for this long, in seconds. Without it, hitting a group (or a boss being hit by several players) would freeze us over and over")]
    [SerializeField] float timeBetweenHitStops = 0.25f;
    [HideInInspector] public bool isInHitStop = false;
    private float hitStopTimer = 0;
    private float timeOfNextHitStop = 0;

    [Header("Damage Animations")]
    public string lastAnimationPlayed;


    //PING HIT REACTIONS
    [SerializeField] string hit_Forward_Animation_Ping_01 = "hit_Forward_Animation_Ping_01";
    [SerializeField] string hit_Forward_Animation_Ping_02 = "hit_Forward_Animation_Ping_02";

    [SerializeField] string hit_Right_Animation_Ping_01 = "hit_Right_Animation_Ping_01";
    [SerializeField] string hit_Right_Animation_Ping_02 = "hit_Right_Animation_Ping_02";

    [SerializeField] string hit_Left_Animation_Ping_01 = "hit_Left_Animation_Ping_01";
    [SerializeField] string hit_Left_Animation_Ping_02 = "hit_Left_Animation_Ping_02";
    public List<string> forward_Ping_Damage = new List<string>();
    public List<string> right_Ping_Damage = new List<string>();
    public List<string> left_Ping_Damage = new List<string>();

    // MEDIUM HIT REACTIONS
    [SerializeField] string hit_Forward_Animation_Medium_01 = "hit_Forward_Animation_Medium_01";
    [SerializeField] string hit_Forward_Animation_Medium_02 = "hit_Forward_Animation_Medium_02";
    
    [SerializeField] string hit_Right_Animation_Medium_01 = "hit_Right_Animation_Medium_01";
    [SerializeField] string hit_Right_Animation_Medium_02 = "hit_Right_Animation_Medium_02";
    
    [SerializeField] string hit_Left_Animation_Medium_01 = "hit_Left_Animation_Medium_01";
    [SerializeField] string hit_Left_Animation_Medium_02 = "hit_Left_Animation_Medium_02";

    public List<string> forward_Medium_Damage = new List<string>();
    public List<string> right_Medium_Damage = new List<string>();
    public List<string> left_Medium_Damage = new List<string>();



    protected virtual void Awake()
    {
        character = GetComponent<CharacterManager>();
    }

    protected virtual void Start()
    {
        forward_Medium_Damage.Add(hit_Forward_Animation_Medium_01);
        forward_Medium_Damage.Add(hit_Forward_Animation_Medium_02);

        left_Medium_Damage.Add(hit_Left_Animation_Medium_01);
        left_Medium_Damage.Add(hit_Left_Animation_Medium_02);

        right_Medium_Damage.Add(hit_Right_Animation_Medium_01);
        right_Medium_Damage.Add(hit_Right_Animation_Medium_02);

        // PING
        forward_Ping_Damage.Add(hit_Forward_Animation_Ping_01);
        forward_Ping_Damage.Add(hit_Forward_Animation_Ping_02);

        left_Ping_Damage.Add(hit_Left_Animation_Ping_01);
        left_Ping_Damage.Add(hit_Left_Animation_Ping_02);

        right_Ping_Damage.Add(hit_Right_Animation_Ping_01);
        right_Ping_Damage.Add(hit_Right_Animation_Ping_02);
    }

    // FREEZES THIS CHARACTER FOR A MOMENT WHEN A HIT LANDS, SO THE HIT FEELS HEAVY. ONLY THIS CHARACTER'S ANIMATOR STOPS, NOT THE GAME'S TIME,
    // SO NOBODY ELSE IN THE SESSION NOTICES
    public void StartHitStop(float duration)
    {
        if (duration <= 0) return;
        if (isInHitStop || Time.time < timeOfNextHitStop) return;

        isInHitStop = true;
        hitStopTimer = duration;
        character.animator.speed = 0;
    }

    // CALLED EVERY FRAME BY CharacterManager
    public void HandleHitStop()
    {
        if (!isInHitStop) return;

        if (hitStopTimer > 0)
        {
            hitStopTimer -= Time.deltaTime;
            return;
        }

        isInHitStop = false;
        timeOfNextHitStop = Time.time + timeBetweenHitStops;
        character.animator.speed = 1;
    }

    public string GetRandomAnimationFromList(List<string> animationList)
    {
        List<string> finalList = new List<string>();

        foreach (var item in animationList)
        {
            finalList.Add(item);
        }

        // CHECK IF WE HAVE ALREADY PLAYED THE SELECTED ANIMATION
        finalList.Remove(lastAnimationPlayed);
        for (int i = finalList.Count -1; i> -1; i--)
        {
            if (finalList[i] == null)
            {
                finalList.RemoveAt(i);
            }
        }

        // IF THE LIST ONLY HELD THE ANIMATION WE JUST PLAYED, ALLOW IT TO PLAY AGAIN (PICKING FROM AN EMPTY LIST THROWS AN ERROR)
        if (finalList.Count == 0)
        {
            finalList = animationList.FindAll(item => item != null);

            if (finalList.Count == 0)
            {
                Debug.LogError("Animation list is empty on " + gameObject.name + ", assign animations to it in the inspector");
                return string.Empty;
            }
        }

        int randomValue = Random.Range(0, finalList.Count);

        return finalList[randomValue];
    }

    public void UpdateAnimatorMovementParameters(float horizontalMovement, float verticalMovement, bool isSprinting)
    {
        float snappedHorizontal = horizontalMovement;
        float snappedVertical = verticalMovement;

        // Snap Horizontal
        if (horizontalMovement > 0 && horizontalMovement <= 0.5f)
        {
            snappedHorizontal = 0.5f;
        }
        else if (horizontalMovement > 0.5f && horizontalMovement <= 1)
        {
            snappedHorizontal = 1;
        }
        else if (horizontalMovement < 0 && horizontalMovement >= -0.5f)
        {
            snappedHorizontal = -0.5f;
        }
        else if (horizontalMovement < -0.5f && horizontalMovement >= -1)
        {
            snappedHorizontal = -1;
        }
        else
        {
            snappedHorizontal = 0;
        }


        // Snap Vertical
        if (verticalMovement > 0 && verticalMovement <= 0.5f)
        {
            snappedVertical = 0.5f;
        }
        else if (verticalMovement > 0.5f && verticalMovement <= 1)
        {
            snappedVertical = 1;
        }
        else if (verticalMovement < 0 && verticalMovement >= -0.5f)
        {
            snappedVertical = -0.5f;
        }
        else if (verticalMovement < -0.5f && verticalMovement >= -1)
        {
            snappedVertical = -1;
        }
        else
        {
            snappedVertical = 0;
        }
        if (isSprinting)
        {
            snappedVertical = 2;
        }

        character.animator.SetFloat("Horizontal", snappedHorizontal, 0.1f, Time.deltaTime);
        character.animator.SetFloat("Vertical", snappedVertical, 0.1f, Time.deltaTime);
    }

    public virtual void PlayerTargetActionAnimation(
        string targetAnimation,
        bool isPerformingAction,
        bool applyRootMotion = true,
        bool canRotate = false,
        bool canMove = false)
    {
        this.applyRootMotion = applyRootMotion;
        character.animator.CrossFade(targetAnimation, 0.2f);
        // CAN BE USED TO STOP CHARACTER FROM ATTEMPTING NEW ACTIONS
        // FOR EXAMPLE, IF YOU GET DAMAGED, AND BEGIN PERFORMING A DAMAGE ANIMATION
        // THIS FLAG WILL TURN TRUE IF YOU ARE STUNNED
        // WE CAN THEN CHECK FOR THIS BEFORE ATTEMPING NEW ACTIONS
        character.isPerformingAction = isPerformingAction;
        character.characterLocomotionManager.canRotate = canRotate;
        character.characterLocomotionManager.canMove = canMove;

        // TELL SERVER/HOST WE PLAYED AN ANIMATION, AND TO PLAY THAT ANIMATION FOR EVERYBODY ELSE PRESENT
        character.characterNetworkManager.NotifyTheServerOfActionAnimationServerRpc(NetworkManager.Singleton.LocalClientId, targetAnimation, applyRootMotion);
    
    }

    // A HIT THAT DOES NOT BREAK OUR POISE. IT ONLY PLAYS ON THE PING LAYER, ON TOP OF WHATEVER WE ARE DOING, SO UNLIKE "PlayerTargetActionAnimation"
    // IT LEAVES THE ACTION FLAGS ALONE. RESETTING THEM LET US WALK AROUND (AND ATTACK AGAIN) IN THE MIDDLE OF A SWING
    public virtual void PlayFlinchAnimation(string targetAnimation)
    {
        character.animator.CrossFade(targetAnimation, 0.2f);

        // TELL SERVER/HOST WE PLAYED AN ANIMATION, AND TO PLAY THAT ANIMATION FOR EVERYBODY ELSE PRESENT
        character.characterNetworkManager.NotifyTheServerOfActionAnimationServerRpc(NetworkManager.Singleton.LocalClientId, targetAnimation, applyRootMotion);
    }

    public virtual void PlayerTargetAttackActionAnimation(
        WeaponItems weapon,
        AttackType attackType,
        string targetAnimation,
        bool isPerformingAction,
        bool applyRootMotion = true,
        bool canRotate = false,
        bool canMove = false)
    {
        // KEEP TRACK OF LAST ATTACK PERFORMED (FOR COMBOS)
        // KEEP TRACK OF CURRENT ATTACK TYPE (LIGHT, HEAVY, ETC)
        character.characterCombatManager.currentAttackType = attackType;
        character.characterCombatManager.lastAttackAnimationPerformed = targetAnimation;
        UpdateAnimatorController(weapon.weaponAnimator);
        this.applyRootMotion = applyRootMotion;
        character.animator.CrossFade(targetAnimation, 0.2f);
        character.isPerformingAction = isPerformingAction;
        character.characterLocomotionManager.canRotate = canRotate;
        character.characterLocomotionManager.canMove = canMove;

        // TELL SERVER/HOST WE PLAYED AN ANIMATION, AND TO PLAY THAT ANIMATION FOR EVERYBODY ELSE PRESENT
        character.characterNetworkManager.NotifyTheServerOfAttackActionAnimationServerRpc(NetworkManager.Singleton.LocalClientId, targetAnimation, applyRootMotion);

    }


    public void UpdateAnimatorController(AnimatorOverrideController weaponAnimator)
    {
        character.animator.runtimeAnimatorController = weaponAnimator;
    }
}
