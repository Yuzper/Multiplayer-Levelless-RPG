using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class AICharacterLocomotionManager : CharacterLocomotionManager
{
    [Header("Path To Target")]
    [Tooltip("How often we recalculate our NavMesh path to our target, in seconds. Doing it every physics tick was costly with many enemies chasing at once")]
    [SerializeField] float pathUpdateInterval = 0.2f;
    private float timeOfNextPathUpdate = 0;

    // USED BY THE PURSUE TARGET AND COMBAT STANCE STATES. BETWEEN UPDATES THE AGENT KEEPS FOLLOWING ITS LAST PATH
    public void UpdatePathToTarget(AICharacterManager aiCharacter)
    {
        // IF THE AGENT HAS NO PATH (FOR EXAMPLE AN ATTACK CLEARED IT) WE MAKE ONE RIGHT AWAY, SO WE NEVER STAND STILL WAITING
        if (Time.time < timeOfNextPathUpdate && aiCharacter.navmeshAgent.hasPath)
            return;

        timeOfNextPathUpdate = Time.time + pathUpdateInterval;

        NavMeshPath path = new NavMeshPath();
        aiCharacter.navmeshAgent.CalculatePath(aiCharacter.aICharacterCombatManager.currentTarget.transform.position, path);
        aiCharacter.navmeshAgent.SetPath(path);
    }

    // ENEMIES CAN ONLY WALK ON THE NAVMESH, SO WE STOP A KNOCKBACK AT ITS EDGE INSTEAD OF PUSHING THEM OFF A LEDGE THEY CAN NOT GET BACK FROM.
    // WITHOUT A NAVMESH UNDER THEM (A TEST SCENE) THERE IS NO EDGE TO STOP AT
    protected override bool CanBeKnockedBack(Vector3 movement)
    {
        if (!NavMesh.SamplePosition(transform.position, out NavMeshHit startPoint, 1, NavMesh.AllAreas)) return true;

        return !NavMesh.Raycast(startPoint.position, startPoint.position + movement, out NavMeshHit edge, NavMesh.AllAreas);
    }

    public void RotateTowardsAgent(AICharacterManager aiCharacter)
    {
        if (aiCharacter.aiCharacterNetworkManager.isMoving.Value)
        {
            aiCharacter.transform.rotation = aiCharacter.navmeshAgent.transform.rotation;
        }
    }
}
