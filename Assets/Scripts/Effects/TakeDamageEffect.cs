using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

[CreateAssetMenu(menuName = "Character Effects/Instant Effects/Take Damage")]
public class TakeDamageEffect : InstantCharacterEffect
{
    public GameObject FloatingTextPrefab;

    [Header("Character Causing Damage")]
    public CharacterManager characterCausingDamage; // If the damage is caused by another characters attack it will be stored here

    [Header("Damage")]
    public float physicalDamage = 0; // Could be subdivided into standard, strike, slash and pierce
    public float magicDamage = 0;
    public float fireDamage = 0;
    public float lightningDamage = 0;
    public float holyDamage = 0;

    // Build ups, damage over time

    [Header("Final Damage")]
    private float finalDamageDealt = 0; // The damage the character takes after ALL calculations have been made

    [Header("Poise")]
    public float poiseDamage = 0;
    public bool poiseIsBroken = false; // If a character's poise is broken, they will be "Stunned" and play a damage animation

    [Header("Impact")]
    public bool isMeleeHit = false; // Hit by a weapon or an enemy's body (not a spell), so it freezes both characters and pushes the target back
    public bool hasPlayedImpact = false; // The machine that saw the hit plays the hit stop, camera shake and rumble right away, so it should not play them again

    [Header("Animation")]
    public bool playDamageAnimation = true;
    public bool manuallySelectDamageAnimation = false;
    public string damageAnimation;

    [Header("Sound FX")]
    public bool willPlayDamageSFX = true;
    public AudioClip elementalDamageSoundFX; // Used on top of regular SFX if there is elemental damage present (Magic/Fire/Lightning/Holy etc)

    [Header("Direction Damage Taken From")] // Might not have animations for this feature, might not be implemented currently
    public float angleHitFrom;
    public Vector3 contactPoint;

    public override void ProcessEffect(CharacterManager character)
    {
        if (character.characterNetworkManager.isInvulnerable.Value) return; // if invulnerable dont take damage 

        base.ProcessEffect(character);

        // If the character is dead, no additional damage effects should be processed
        if (character.isDead.Value) return;

        // Check for "Invulnerability"
        CalculateDamage(character);
        PlayImpact(character);
        PlayDirectionalBasedDamageAnimation(character);
        // Check for build ups (poison, bleeds)
        PlayDamageVFX(character);
        PlayDamageSFX(character);
        // IF character is AI check for new target if character causing damage is present
        SetAttackerAsTargetIfAI(character);
    }

    // AN ENEMY HIT BY SOMEONE IT HAS NOT NOTICED (FROM BEHIND OR FROM FAR AWAY) TURNS ON THEM, INSTEAD OF IGNORING THE HIT
    private void SetAttackerAsTargetIfAI(CharacterManager character)
    {
        // ONLY THE OWNER (THE SERVER FOR ENEMIES) RUNS THE ENEMY'S STATE MACHINE
        if (!character.IsOwner) return;
        if (characterCausingDamage == null) return;
        if (characterCausingDamage.isDead.Value) return;

        AICharacterManager aiCharacter = character as AICharacterManager;
        if (aiCharacter == null) return;

        // IF WE ARE ALREADY FIGHTING SOMEONE, WE KEEP OUR CURRENT TARGET
        if (aiCharacter.aICharacterCombatManager.currentTarget != null) return;

        if (!WorldUtilityManager.instance.CanIDamageThisTarget(aiCharacter.characterGroup, characterCausingDamage.characterGroup)) return;

        aiCharacter.aICharacterCombatManager.SetTarget(characterCausingDamage);
    }

    private void CalculateDamage(CharacterManager character)
    {
        // Every machine works out the final damage (it is only a sum of values every machine received),
        // so the floating damage text shows the right number for everyone, not just the owner
        finalDamageDealt = Mathf.RoundToInt(physicalDamage + magicDamage + fireDamage + lightningDamage + holyDamage);
        if (finalDamageDealt <= 0)
        {
            finalDamageDealt = 1; // Always deal at least 1 damage, might change later
        }

        if (!character.IsOwner) return; // Only owner can modify health and poise

        if (characterCausingDamage != null)
        {

        }

        character.characterNetworkManager.currentHealth.Value -= finalDamageDealt;

        
        character.characterStatsManager.totalPoiseDamage -= poiseDamage;

        float remainingPoise = character.characterStatsManager.basePoiseDefense +
            character.characterStatsManager.offensivePoiseBonus +
            character.characterStatsManager.totalPoiseDamage;

        if(remainingPoise <= 0)
        {
            poiseIsBroken = true;
        }

        character.characterStatsManager.poiseResetTimer = character.characterStatsManager.defaultPoiseResetTime;

    }

    private void PlayImpact(CharacterManager character)
    {
        if (!isMeleeHit)
        {
            // A boss stomp only shakes the camera of the player it hit
            character.characterEffectsManager.PlayShakeAndRumble(null, poiseDamage, false);
            return;
        }

        if (!hasPlayedImpact)
        {
            character.characterEffectsManager.PlayImpact(characterCausingDamage, poiseDamage, false);
        }

        // Only does something for the owner, who moves the character and is the only one who knows if its poise is broken
        character.characterEffectsManager.PlayKnockback(characterCausingDamage, poiseDamage, poiseIsBroken);
    }

    private void PlayDamageVFX(CharacterManager character)
    {
        character.characterEffectsManager.PlayBloodSplatterVFX(contactPoint);
        SpawnFloatingDamageText();
    }

    private void SpawnFloatingDamageText()
    {
        var txt = Instantiate(FloatingTextPrefab, contactPoint, Quaternion.identity);
        txt.GetComponent<TextMeshPro>().text = finalDamageDealt.ToString();
    }

    private void PlayDamageSFX(CharacterManager character)
    {
        AudioClip physicalDamageSFX = WorldSoundFXManager.instance.ChooseRandomSFXFromArray(WorldSoundFXManager.instance.physicalDamageSFX);

        character.characterSoundFXManager.PlaySoundFX(physicalDamageSFX);
        character.characterSoundFXManager.PlayDamageGrunt();
    }

    private void PlayDirectionalBasedDamageAnimation(CharacterManager character)
    {
        if (!character.IsOwner) return;
        
        if (character.isDead.Value) return;

        if (poiseIsBroken)
        {
            if (angleHitFrom >= 145 && angleHitFrom <= 180)
            {
                // Play front animation
                damageAnimation = character.characterAnimatorManager.GetRandomAnimationFromList(character.characterAnimatorManager.forward_Medium_Damage);
            }
            else if (angleHitFrom <= -145 && angleHitFrom >= -180)
            {
                // Play front animation
                damageAnimation = character.characterAnimatorManager.GetRandomAnimationFromList(character.characterAnimatorManager.forward_Medium_Damage);
            }
            else if (angleHitFrom >= -45 && angleHitFrom <= 45)
            {
                // Play back animation
                damageAnimation = character.characterAnimatorManager.GetRandomAnimationFromList(character.characterAnimatorManager.forward_Medium_Damage);
            }
            else if (angleHitFrom > -145 && angleHitFrom <= -45)
            {
                // Play left animation
                damageAnimation = character.characterAnimatorManager.GetRandomAnimationFromList(character.characterAnimatorManager.left_Medium_Damage);
            }
            else if (angleHitFrom >= 45 && angleHitFrom < 145)
            {
                //Play right animation
                damageAnimation = character.characterAnimatorManager.GetRandomAnimationFromList(character.characterAnimatorManager.right_Medium_Damage);
            }
        } 
        else
        {
            if (angleHitFrom >= 145 && angleHitFrom <= 180)
            {
                // Play front animation
                damageAnimation = character.characterAnimatorManager.GetRandomAnimationFromList(character.characterAnimatorManager.forward_Ping_Damage);
            }
            else if (angleHitFrom <= -145 && angleHitFrom >= -180)
            {
                // Play front animation
                damageAnimation = character.characterAnimatorManager.GetRandomAnimationFromList(character.characterAnimatorManager.forward_Ping_Damage);
            }
            else if (angleHitFrom >= -45 && angleHitFrom <= 45)
            {
                // Play back animation
                damageAnimation = character.characterAnimatorManager.GetRandomAnimationFromList(character.characterAnimatorManager.forward_Ping_Damage);
            }
            else if (angleHitFrom > -145 && angleHitFrom <= -45)
            {
                // Play left animation
                damageAnimation = character.characterAnimatorManager.GetRandomAnimationFromList(character.characterAnimatorManager.left_Ping_Damage);
            }
            else if (angleHitFrom >= 45 && angleHitFrom < 145)
            {
                //Play right animation
                damageAnimation = character.characterAnimatorManager.GetRandomAnimationFromList(character.characterAnimatorManager.right_Ping_Damage);
            }
        }
        


        character.characterAnimatorManager.lastAnimationPlayed = damageAnimation;


        if(poiseIsBroken)
        {
            // IF WE ARE POISE BROKEN  RESTRICT MOVEMENT (canRotate and canMove is false)
            character.characterAnimatorManager.PlayerTargetActionAnimation(damageAnimation, true);
        }
        else
        {
            // IF WE ARE NOT POISE BROKEN, ONLY PLAY A FLINCH AND CONTINUE WHAT WE WERE DOING
            character.characterAnimatorManager.PlayFlinchAnimation(damageAnimation);
        }

        
        
    }

}

