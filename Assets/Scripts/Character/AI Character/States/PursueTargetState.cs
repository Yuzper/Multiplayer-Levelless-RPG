using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[CreateAssetMenu(menuName = "A.I/States/PursueTarget")]
public class PursueTargetState : AIState
{
    [Header("Give Up")]
    [Tooltip("If our target gets further away than this, we stop chasing them and go back to wandering. Bosses never give up")]
    [SerializeField] float maximumChaseDistance = 30;

    public override AIState Tick(AICharacterManager aiCharacter)
    {

        // check if we are performing action (do nothing until action is complete)
        if (aiCharacter.isPerformingAction) return this;

        // check if target is null, if yes go back to Idle State
        if (aiCharacter.aICharacterCombatManager.currentTarget == null) return SwitchState(aiCharacter, aiCharacter.GetStateWithoutTarget());

        // IF OUR TARGET DIED OR GOT AWAY, FORGET THEM. BOSSES KEEP FIGHTING IN THEIR ARENA, SO THEY DO NOT GIVE UP ON DISTANCE
        // (WE MEASURE THE DISTANCE HERE, BECAUSE "distanceFromTarget" IS ONLY UPDATED AFTER THIS TICK AND CAN STILL BELONG TO AN OLD TARGET)
        CharacterManager target = aiCharacter.aICharacterCombatManager.currentTarget;
        bool targetGotAway = !(aiCharacter is AIBossCharacterManager) &&
            Vector3.Distance(aiCharacter.transform.position, target.transform.position) > maximumChaseDistance;

        if (target.isDead.Value || targetGotAway)
        {
            aiCharacter.aICharacterCombatManager.SetTarget(null);
            return SwitchState(aiCharacter, aiCharacter.GetStateWithoutTarget());
        }

        // make sure navmesh agent is active, if not -> enable it
        if (!aiCharacter.navmeshAgent.enabled)
        {
            aiCharacter.navmeshAgent.enabled = true;
        }

        // if our target is outside of character FOV, then pivot to face them
        // OPTION TO TURN OFFF
        if(aiCharacter.aICharacterCombatManager.enableTurnAnimations)
        {
            if (aiCharacter.aICharacterCombatManager.enableTurnAnimations && (aiCharacter.aICharacterCombatManager.viewableAngle < aiCharacter.aICharacterCombatManager.minimumFOV
                || aiCharacter.aICharacterCombatManager.viewableAngle > aiCharacter.aICharacterCombatManager.maximumFOV))
            {
                aiCharacter.aICharacterCombatManager.PivotTowardsTarget(aiCharacter);
            }
        }


        aiCharacter.aiCharacterLocomotionManager.RotateTowardsAgent(aiCharacter);

        if (aiCharacter.aICharacterCombatManager.distanceFromTarget <= aiCharacter.navmeshAgent.stoppingDistance)
        {
            return SwitchState(aiCharacter, aiCharacter.combatStance);
        }

        // of target is not reachable and they are too far away -> return home

        // PURSUE TARGET LOGIC
        // CALCULATING A PATH IS COSTLY, SO IT IS ONLY RECALCULATED A FEW TIMES A SECOND (SEE AICharacterLocomotionManager)
        aiCharacter.aiCharacterLocomotionManager.UpdatePathToTarget(aiCharacter);

        return this;
    }

}
