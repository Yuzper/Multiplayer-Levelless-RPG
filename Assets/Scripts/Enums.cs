using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enums : MonoBehaviour
{
    
}

                                                ////////////////////////
                                                /// NOTE ON ENUMS!!! ///
                                                ////////////////////////

// If we add in the middle of enum, we most likely have to check all references to that enum that its the correct field
// since adding in the middle of enum will serialize the fields differently now.
// Think of enum as it references indexes in the enum. So if we add a new index 2 all higher indexes will also go one up.

public enum CharacterSlot
{
    CharacterSlot_01,
    CharacterSlot_02,
    CharacterSlot_03,
    CharacterSlot_04,
    CharacterSlot_05,
    CharacterSlot_06,
    CharacterSlot_07,
    CharacterSlot_08,
    CharacterSlot_09,
    CharacterSlot_10,
    NO_SLOT

}

//TODO SETS; might want to extend the amount of charactergroups
// for example if we want enemies to be able to attack enemies
// or if players can attack players
// or if some enemies can attack some enemies... etc.
public enum CharacterGroup
{
    Team01, // is friendly (assumed to be player in general)
    Team02, // enemy
}
public enum WeaponModelSlot
{
    RightHand,
    LeftHandWeaponSlot,
    LeftHandShieldSlot
    // Right Hips
    // Left Hips
}

public enum WeaponModelType
{
    Weapon,
    Shield
}

public enum WeaponType
{
    Unarmed,
    FistWeapon,
    OneHandedSword,
    TwoHandedSword,
    OneHandedAxe,
    TwoHandedAxe,
    OneHandedMace,
    TwoHandedMace,
    Polearm,
    Dagger,
    Bow,
    Crossbow,
    Wand,
    Staff,
    ThrowingProjectile,
    Instrument,
    Misc
}

// THIS IS USED TO CALCULATE DAMAGE BASED ON ATTACK TYPE
public enum AttackType
{ // WHEN REORDING ENUMS ALL VALUES ON INDEXES HIGHER THAN THE ONE CHANGED WILL BE OFFSET!!!
    UnarmedMeleeAttack,
    LightAttack01,
    LightAttack02,
    LightAttack03,
    HeavyAttack01,
    HeavyAttack02,
    ChargedAttack01,
    ChargedAttack02,
    RunningAttack01,
    RollingAttack01,
    BackstepAttack01
}

public enum DamageIntensity
{
    Ping,
    Light,
    Medium,
    Heavy,
    Colossal
}

// WHICH SITUATION THE PLAYER IS IN, SO THE TUTORIAL MANAGER CAN SHOW THE MATCHING HINT
public enum TutorialType
{
    Movement,
    Melee,
    LockOn,
    Drawing,
    Spell
}

// EVERYTHING THE PLAYER CAN CHANGE THE KEY OF (SEE Utility_Keybinds)
public enum Keybind
{
    MoveForward,
    MoveBack,
    MoveLeft,
    MoveRight,
    LightAttack,
    HeavyAttack,
    HeavyAttackModifier,    // HELD TOGETHER WITH THE LIGHT ATTACK, IT MAKES A HEAVY ATTACK
    Block,
    Dodge,
    Sprint,
    Jump,
    LockOn,
    LockOnLeft,
    LockOnRight,
    Interact,
    SwitchOffHandWeapon,
    SwitchMainHandWeapon,
    DrawRune,
    Dance
}

// EVERY KEYBIND CAN HAVE ONE KEY IN EACH OF THESE. THE NAMES MUST MATCH THE "groups" OF THE BINDINGS IN PlayerControls
public enum KeybindSlot
{
    Key,
    Alternative,
    Controller
}