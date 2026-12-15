using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DamageCollider : MonoBehaviour
{
    [SerializeField]
    bool canCutGrass = false;

    GrassComputeScript grassComputeScript;

    [ConditionalHide("canCutGrass")]
    [SerializeField]
    float radius = 1f;

    [ConditionalHide("canCutGrass")]
    [SerializeField]
    Transform centerPointForRadius = null;

    private bool updateCuts;

    Vector3 cachedPos;


    [Header("Collider")]
    [SerializeField] protected Collider damageCollider;

    [Header("Attacking Character")]
    public CharacterManager characterCausingDamage; // (When calculating damage this is used to check for attackers damage modifiers, effetcs etc)

    [Header("Damage")]
    public float physicalDamage = 0; // Could be subdivided into standard, strike, slash and pierce
    public float magicDamage = 0;
    public float fireDamage = 0;
    public float lightningDamage = 0;
    public float holyDamage = 0;

    [Header("Poise")]
    public float poiseDamage = 0;

    [Header("Contact Point")]
    protected Vector3 contactPoint;

    [Header("Characters Damaged")]
    protected List<CharacterManager> charactersDamaged = new List<CharacterManager>();

    [Header("Block")]
    [Tooltip("How far to the side of where the target is facing an attack can come from and still be blocked, in degrees (90 = the whole front half)")]
    [SerializeField] protected float maximumBlockAngle = 65;
    protected Vector3 directionFromAttackToDamageTarget;
    protected float dotValueFromAttackToDamageTarget;

    protected virtual void Awake()
    {
        
    }

    protected virtual void OnTriggerEnter(Collider other)
    {
        CharacterManager damageTarget = other.GetComponentInParent<CharacterManager>();

        if (damageTarget != null)
        {
            // PREVENT DAMAGE OWN CHARACTER
            if (damageTarget == characterCausingDamage) return;

            contactPoint = other.gameObject.GetComponent<Collider>().ClosestPointOnBounds(transform.position);

            // Check if we can damage this target based on friendly fire
            if (WorldUtilityManager.instance.CanIDamageThisTarget(characterCausingDamage.characterGroup, damageTarget.characterGroup))
            {
                // Check if target is blocking
                CheckForBlock(damageTarget);

                DamageTarget(damageTarget);
            }
        }
    }

    protected virtual void CheckForBlock(CharacterManager damageTarget)
    {
        // if character already been damaged do nothing
        if (charactersDamaged.Contains(damageTarget)) return;

        GetBlockingDotValues(damageTarget);



        // check if they are facing correct direction to block successfuly
        if (damageTarget.characterNetworkManager.isBlocking.Value && dotValueFromAttackToDamageTarget >= Mathf.Cos(maximumBlockAngle * Mathf.Deg2Rad))
        {
            // add to damaged list to ensure we are not dameging them...
            charactersDamaged.Add(damageTarget);
            TakeBlockedDamageEffect damageEffect = Instantiate(WorldCharacterEffectsManager.instance.takeBlockedDamageEffect);
            damageEffect.physicalDamage = physicalDamage;
            damageEffect.magicDamage = magicDamage;
            damageEffect.fireDamage = fireDamage;
            damageEffect.lightningDamage = lightningDamage;
            damageEffect.holyDamage = holyDamage;
            damageEffect.poiseDamage = poiseDamage;
            // THE HARDER THE HIT, THE MORE STAMINA IT TAKES TO BLOCK IT (THE SHIELD'S STABILITY THEN REDUCES THIS)
            damageEffect.staminaDamage = physicalDamage + magicDamage + fireDamage + lightningDamage + holyDamage;
            damageEffect.contactPoint = contactPoint;
            damageEffect.characterCausingDamage = characterCausingDamage;
            

            // apply blocked character damage to target
            damageTarget.characterEffectsManager.ProcessInstantEffect(damageEffect);

        }

    }

    protected virtual void GetBlockingDotValues(CharacterManager damageTarget)
    {
        directionFromAttackToDamageTarget = transform.position - damageTarget.transform.position;
        dotValueFromAttackToDamageTarget = GetBlockingDotValueFromDirection(directionFromAttackToDamageTarget, damageTarget);
    }

    // RETURNS 1 IF THE ATTACK COMES FROM STRAIGHT IN FRONT OF THE TARGET, 0 FROM THE SIDE AND -1 FROM BEHIND.
    // WE IGNORE HEIGHT AND NORMALIZE THE DIRECTION, SO HOW FAR AWAY THE ATTACK IS NO LONGER CHANGES THE RESULT
    protected float GetBlockingDotValueFromDirection(Vector3 directionToAttack, CharacterManager damageTarget)
    {
        Vector3 targetForward = damageTarget.transform.forward;
        directionToAttack.y = 0;
        targetForward.y = 0;

        // THE ATTACK IS RIGHT ON TOP OF THE TARGET, SO WE COUNT IT AS COMING FROM THE FRONT
        if (directionToAttack.sqrMagnitude < 0.0001f)
            return 1;

        return Vector3.Dot(directionToAttack.normalized, targetForward.normalized);
    }

    protected virtual void DamageTarget(CharacterManager damageTarget)
    {
        // We don't want to damage the same target more than once in a single attack
        // So we add them to a list that checks before applying damage
        if (charactersDamaged.Contains(damageTarget)) return;

        charactersDamaged.Add(damageTarget);

        // WEAPONS AND ENEMY ATTACKS SEND THE HIT THROUGH THE SERVER, WHICH TELLS EVERY MACHINE TO APPLY IT
        if (SendsDamageThroughServer())
        {
            SendDamageThroughServer(damageTarget);
            return;
        }

        // SPELLS AND AREA DAMAGE APPLY THE HIT ON EVERY MACHINE THAT SEES IT (ONLY THE TARGET'S OWNER CHANGES ITS HEALTH)
        TakeDamageEffect damageEffect = Instantiate(WorldCharacterEffectsManager.instance.takeDamageEffect);
        damageEffect.physicalDamage = physicalDamage;
        damageEffect.magicDamage = magicDamage;
        damageEffect.fireDamage = fireDamage;
        damageEffect.lightningDamage = lightningDamage;
        damageEffect.holyDamage = holyDamage;
        damageEffect.poiseDamage = poiseDamage;
        damageEffect.contactPoint = contactPoint;
        // LETS AN ENEMY HIT BY A SPELL TURN AROUND AND FIGHT BACK
        damageEffect.characterCausingDamage = characterCausingDamage;

        damageTarget.characterEffectsManager.ProcessInstantEffect(damageEffect);

    }

    // RETURN TRUE TO SEND HITS THROUGH THE SERVER (WEAPONS AND ENEMY ATTACKS) INSTEAD OF APPLYING THEM LOCALLY (SPELLS)
    protected virtual bool SendsDamageThroughServer()
    {
        return false;
    }

    // ONLY ONE MACHINE MAY SEND A HIT, OTHERWISE IT IS APPLIED ONCE FOR EVERY MACHINE THAT SAW IT. BY DEFAULT THAT IS THE ATTACKER'S OWNER
    // Explanation: https://youtu.be/v8WNgipqbOs?si=gMGpO5drVUuAiXI_&t=998
    protected virtual bool IsThisMachineSendingTheHit(CharacterManager damageTarget)
    {
        return characterCausingDamage.IsOwner;
    }

    // WEAPONS OVERRIDE THIS SO SOME ATTACKS HIT HARDER THAN OTHERS (A HEAVY ATTACK DOES MORE THAN A LIGHT ONE)
    protected virtual float GetAttackDamageModifier()
    {
        return 1;
    }

    private void SendDamageThroughServer(CharacterManager damageTarget)
    {
        if (!IsThisMachineSendingTheHit(damageTarget)) return;

        float attackDamageModifier = GetAttackDamageModifier();

        DamageData damageData = new DamageData
        {
            physicalDamage = physicalDamage * attackDamageModifier,
            magicDamage = magicDamage * attackDamageModifier,
            fireDamage = fireDamage * attackDamageModifier,
            lightningDamage = lightningDamage * attackDamageModifier,
            holyDamage = holyDamage * attackDamageModifier,
            poiseDamage = poiseDamage * attackDamageModifier,
            angleHitFrom = Vector3.SignedAngle(characterCausingDamage.transform.forward, damageTarget.transform.forward, Vector3.up),
            contactPoint = contactPoint,
            sendingClientID = damageTarget.NetworkManager.LocalClientId
        };

        // FREEZE AND SHAKE RIGHT AWAY INSTEAD OF WHEN THE SERVER ANSWERS. FOR A JOINED PLAYER THE WEAPON WOULD ALREADY HAVE PASSED THROUGH THE TARGET BY THEN
        if (!damageTarget.isDead.Value && !damageTarget.characterNetworkManager.isInvulnerable.Value)
        {
            damageTarget.characterEffectsManager.PlayImpact(characterCausingDamage, damageData.poiseDamage, false);
        }

        damageTarget.characterNetworkManager.NotifyTheServerOfCharacterDamageServerRpc(
            damageTarget.NetworkObjectId,
            characterCausingDamage.NetworkObjectId,
            damageData);
    }

    // DAMAGES EVERY CHARACTER IN RANGE ONCE, EXCEPT THE ATTACKER ITSELF (USED BY STOMP ATTACKS)
    protected void DamageAllCharactersInRadius(CharacterManager attacker, float radius, float damage)
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, radius, WorldUtilityManager.instance.GetCharacterLayers());

        // A CHARACTER CAN HAVE SEVERAL COLLIDERS IN RANGE, BUT SHOULD ONLY BE HIT ONCE
        List<CharacterManager> charactersHitByThisAttack = new List<CharacterManager>();

        foreach (var collider in colliders)
        {
            CharacterManager character = collider.GetComponentInParent<CharacterManager>();

            if (character == null)
                continue;

            if (charactersHitByThisAttack.Contains(character))
                continue;

            //  WE DONT WANT THE ATTACKER TO HURT ITSELF WHEN IT STOMPS
            if (character == attacker)
                continue;

            charactersHitByThisAttack.Add(character);

            //  WE ONLY PROCESS DAMAGE IF THE CHARACTER "ISOWNER" SO THAT THEY ONLY GET DAMAGED IF THE ATTACK CONNECTS ON THEIR CLIENT
            //  MEANING IF YOU ARE HIT ON THE HOSTS SCREEN BUT NOT ON YOUR OWN, YOU WILL NOT BE HIT
            if (!character.IsOwner)
                continue;

            //  CHECK FOR BLOCK

            TakeDamageEffect damageEffect = Instantiate(WorldCharacterEffectsManager.instance.takeDamageEffect);
            damageEffect.physicalDamage = damage;
            damageEffect.poiseDamage = damage;

            character.characterEffectsManager.ProcessInstantEffect(damageEffect);
        }
    }

    public virtual void EnableDamageCollider()
    {
        damageCollider.enabled = true;
        grassComputeScript = GameObject.FindGameObjectWithTag("GrassComputeHolder")?.GetComponent<GrassComputeScript>();
        if (grassComputeScript != null)
        {
            updateCuts = true;
        }
        
    }

    public virtual void DisableDamageCollider()
    {
        damageCollider.enabled = false;
        updateCuts = false;
        charactersDamaged.Clear(); // WE RESET THE CHARACTERS THAT HAVE BEEN HIT WHEN WE RESET THE COLLIDER, SO THEY MAY BE HIT AGAIN.
    }


    void Update()
    {
        if (canCutGrass && updateCuts && transform.position != cachedPos)
        {
            grassComputeScript.UpdateCutBuffer(centerPointForRadius?.position ?? transform.position, radius);
            cachedPos = transform.position;
        }
    }


}
