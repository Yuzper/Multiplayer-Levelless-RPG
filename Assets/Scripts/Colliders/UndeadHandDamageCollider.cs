using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UndeadHandDamageCollider : DamageCollider
{
    protected override void Awake()
    {
        base.Awake();

        damageCollider = GetComponent<Collider>();

        // THE UNDEAD THIS HAND BELONGS TO (USUALLY ALREADY SET IN THE PREFAB)
        if (characterCausingDamage == null)
        {
            characterCausingDamage = GetComponentInParent<AICharacterManager>();
        }
    }


    protected override void GetBlockingDotValues(CharacterManager damageTarget)
    {
        directionFromAttackToDamageTarget = characterCausingDamage.transform.position - damageTarget.transform.position;
        dotValueFromAttackToDamageTarget = GetBlockingDotValueFromDirection(directionFromAttackToDamageTarget, damageTarget);
    }

    // ENEMY HITS GO THROUGH THE SERVER (SEE "DamageTarget" IN DamageCollider)
    protected override bool SendsDamageThroughServer()
    {
        return true;
    }
}
