using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StompCollider : DamageCollider
{
    AIBossCharacterManager characterManager;
    AIGolemBossCombatManager combatManager;

    protected override void Awake()
    {
        base.Awake();

        characterManager = GetComponentInParent<AIBossCharacterManager>();
        combatManager = characterManager.aICharacterCombatManager as AIGolemBossCombatManager;
    }

    public void StompAttack()
    {
        Instantiate(combatManager.stompImpactVFX, transform.position, combatManager.stompImpactVFX.transform.rotation);

        DamageAllCharactersInRadius(characterManager, combatManager.stompAttackAOERadious, combatManager.stompDamage);
    }
}
