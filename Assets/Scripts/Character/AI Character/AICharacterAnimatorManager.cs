using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AICharacterAnimatorManager : CharacterAnimatorManager
{
    AICharacterManager aiCharacter;

    protected override void Awake()
    {
        base.Awake();

        aiCharacter = GetComponent<AICharacterManager>();
    }
    private void OnAnimatorMove()
    {
        // host
        if(aiCharacter.IsOwner)
        {
            if(!aiCharacter.characterLocomotionManager.isGrounded)
            {
                return;
            }

            Vector3 velocity = aiCharacter.animator.deltaPosition;

            aiCharacter.characterController.Move(velocity);
            aiCharacter.transform.rotation *= aiCharacter.animator.deltaRotation;
        }
        else
        {
            // client
            // WE DO NOT APPLY ROOT MOTION HERE. CharacterManager.Update ALREADY MOVES AND ROTATES THIS A.I TOWARDS ITS NETWORK POSITION AND ROTATION.
            // MOVING IT WITH ROOT MOTION AND A SECOND SMOOTH DAMP (SHARING THE SAME VELOCITY) MADE ENEMIES JITTER ON CLIENTS.
            // HAVING THIS METHOD STILL MATTERS: IT STOPS THE ANIMATOR FROM MOVING THE A.I BY ITSELF
        }
    }
}