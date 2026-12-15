using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CharacterEffectsManager : MonoBehaviour
{
    CharacterManager character;

    [Header("VFX")]
    [SerializeField] GameObject bloodSplatterVFX;

    public virtual void Awake()
    {
        character = GetComponent<CharacterManager>();
    }

    public virtual void ProcessInstantEffect(InstantCharacterEffect effect)
    {
        effect.ProcessEffect(character);
    }

    // FREEZES US AND WHOEVER HIT US FOR A MOMENT. THE HARDER THE HIT, THE LONGER THE FREEZE
    public void PlayHitStop(CharacterManager characterCausingDamage, float poiseDamage)
    {
        float hitStopTime = WorldCharacterEffectsManager.instance.GetHitStopTime(poiseDamage);

        character.characterAnimatorManager.StartHitStop(hitStopTime);

        if (characterCausingDamage != null)
        {
            characterCausingDamage.characterAnimatorManager.StartHitStop(hitStopTime);
        }
    }

    // PUSHES US AWAY FROM WHOEVER HIT US
    public void PlayKnockback(CharacterManager characterCausingDamage, float poiseDamage, bool isStaggered)
    {
        if (characterCausingDamage == null) return;

        Vector3 direction = character.transform.position - characterCausingDamage.transform.position;
        float distance = WorldCharacterEffectsManager.instance.GetKnockbackDistance(poiseDamage, isStaggered);

        character.characterLocomotionManager.StartKnockback(direction, distance);
    }

    public void PlayBloodSplatterVFX(Vector3 contactPoint)
    {
        // IF WE MANUALLY HAVE PLACED A BLOOD SPLATTER VFX ON THIS MDEL, PLAY ITS VERSION.
        if (bloodSplatterVFX != null)
        {
            GameObject bloodSplatter = Instantiate(bloodSplatterVFX, contactPoint, Quaternion.identity);
        }
        // ELSE, USE THE GENERIC (DEFAULT VERSION) WE HAVE ELSEWHERE
        else
        {
            GameObject bloodSplatter = Instantiate(WorldCharacterEffectsManager.instance.bloodSplatterVFX, contactPoint, Quaternion.identity);
        }
    }

}
