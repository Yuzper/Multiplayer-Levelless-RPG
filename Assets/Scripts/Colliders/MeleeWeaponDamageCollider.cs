using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MeleeWeaponDamageCollider : DamageCollider
{
    [Header("Weapon Attack Modifiers")]
    public float unarmed_Melee_Attack_Modifier;
    public float light_Attack_01_Modifier;
    public float light_Attack_02_Modifier;
    public float light_Attack_03_Modifier;
    public float heavy_Attack_01_Modifier;
    public float heavy_Attack_02_Modifier;
    public float charge_Attack_01_Modifier;
    public float charge_Attack_02_Modifier;
    public float running_Attack_01_Modifier;
    public float rolling_Attack_01_Modifier;
    public float backstep_Attack_01_Modifier;

    protected override void Awake()
    {
        base.Awake();

        if (damageCollider == null)
        {
            damageCollider = GetComponent<Collider>();
        }
        damageCollider.enabled = false; // MELEE WEAPON COLLIDERS SHOULD BE DISABLED AT START, ONLY ENABLED WHEN ANIMATIONS ALLOW
    }

    protected override void GetBlockingDotValues(CharacterManager damageTarget)
    {
        directionFromAttackToDamageTarget = characterCausingDamage.transform.position - damageTarget.transform.position;
        dotValueFromAttackToDamageTarget = GetBlockingDotValueFromDirection(directionFromAttackToDamageTarget, damageTarget);
    }

    // WEAPON HITS GO THROUGH THE SERVER (SEE "DamageTarget" IN DamageCollider)
    protected override bool SendsDamageThroughServer()
    {
        return true;
    }

    // EACH ATTACK HAS ITS OWN MODIFIER, SO FOR EXAMPLE A HEAVY ATTACK HITS HARDER THAN A LIGHT ONE
    protected override float GetAttackDamageModifier()
    {
        switch (characterCausingDamage.characterCombatManager.currentAttackType)
        {
            case AttackType.UnarmedMeleeAttack:
                return unarmed_Melee_Attack_Modifier;
            case AttackType.LightAttack01:
                return light_Attack_01_Modifier;
            case AttackType.LightAttack02:
                return light_Attack_02_Modifier;
            case AttackType.LightAttack03:
                return light_Attack_03_Modifier;

            case AttackType.HeavyAttack01:
                return heavy_Attack_01_Modifier;
            case AttackType.HeavyAttack02:
                return heavy_Attack_02_Modifier;
            case AttackType.ChargedAttack01:
                return charge_Attack_01_Modifier;
            case AttackType.ChargedAttack02:
                return charge_Attack_02_Modifier;
            case AttackType.RunningAttack01:
                return running_Attack_01_Modifier;
            case AttackType.RollingAttack01:
                return rolling_Attack_01_Modifier;
            case AttackType.BackstepAttack01:
                return backstep_Attack_01_Modifier;

            default:
                return 1;
        }
    }
}
