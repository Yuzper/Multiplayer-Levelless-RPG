using System.Collections;
using System.Collections.Generic;
using UnityEngine;


    public class DurksStompCollider : DamageCollider
    {
        [SerializeField] AIDurkCharacterManager durkCharacterManager;

        protected override void Awake()
        {
            base.Awake();

            durkCharacterManager = GetComponentInParent<AIDurkCharacterManager>();
        }

        public void StompAttack()
        {
            Instantiate(durkCharacterManager.durkCombatManager.durkImpactVFX, transform.position, durkCharacterManager.durkCombatManager.durkImpactVFX.transform.rotation);

            DamageAllCharactersInRadius(durkCharacterManager, durkCharacterManager.durkCombatManager.stompAttackAOERadius, durkCharacterManager.durkCombatManager.stompDamage);
        }
    
}
