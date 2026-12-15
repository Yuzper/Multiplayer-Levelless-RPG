using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerEquipmentManager : CharacterEquipmentManager
{
    PlayerManager player;
    public WeaponModelInstantiationSlot mainHandSlot;
    public WeaponModelInstantiationSlot offHandWeaponSlot;
    public WeaponModelInstantiationSlot offHandShieldSlot;

    [SerializeField] WeaponManager mainHandWeaponManager;
    [SerializeField] WeaponManager offHandWeaponManager;

    public GameObject mainHandWeaponModel;
    public GameObject offHandWeaponModel;

    // A quick fix for preventing the draw weapon sound of unarmed weapon to play when character spawns.
    private int playSoundCheck = 0;

    public SpellDrawingManager spellDrawingCanvas;

    protected override void Awake()
    {
        base.Awake();
        player = GetComponent<PlayerManager>();
        IntializeWeaponSlots();
    }

    protected override void Start()
    {
        base.Start();
        spellDrawingCanvas = SpellDrawingManager.instance;
        LoadWeaponOnBothHands();
    }

    // Getters
    public WeaponManager get_mainHandWeaponManager()
    {
        return mainHandWeaponManager;
    }

    public WeaponManager get_offHandWeaponManager()
    {
        return offHandWeaponManager;
    }



    private void IntializeWeaponSlots()
    {
        WeaponModelInstantiationSlot[] weaponSlots = GetComponentsInChildren<WeaponModelInstantiationSlot>();
        
        foreach (var weaponSlot in weaponSlots)
        {
            if (weaponSlot.weaponSlot == WeaponModelSlot.RightHand)
            {
                mainHandSlot = weaponSlot;
            }
            else if (weaponSlot.weaponSlot == WeaponModelSlot.LeftHandWeaponSlot)
            {
                offHandWeaponSlot = weaponSlot;
            }
            else if (weaponSlot.weaponSlot == WeaponModelSlot.LeftHandShieldSlot)
            {
                offHandShieldSlot = weaponSlot;
            }
        }
    }

    public void LoadWeaponOnBothHands()
    {
        LoadMainHandWeapon();
        LoadOffHandWeapon();
    }

    // RIGHT WEAPON
    public void LoadMainHandWeapon()
    {
        if (player.playerInventoryManager.currentMainHandWeapon != null)
        {
            // REMOVE OLD WEAPON
            mainHandSlot.UnloadWeapon();

            // BRING IN NEW WEAPON
            mainHandWeaponModel = Instantiate(player.playerInventoryManager.currentMainHandWeapon.weaponModel);
            mainHandSlot.LoadWeapon(mainHandWeaponModel);
            // ASSIGN WEAPONS DAMAGE, TO ITS COLLIDER
            mainHandWeaponManager = mainHandWeaponModel.GetComponent<WeaponManager>();
            mainHandWeaponManager.SetWeaponDamage(player, player.playerInventoryManager.currentMainHandWeapon);
            player.playerAnimatorManager.UpdateAnimatorController(player.playerInventoryManager.currentMainHandWeapon.weaponAnimator);

            // Play draw weapon sound
            DecideDrawWeaponSound(player.playerInventoryManager.currentMainHandWeapon);
        }
    }

    public void SwitchMainHandWeapon()
    {
        if (!player.IsOwner) return;
        // SWAPPING RESETS OUR ACTION FLAGS, SO DOING IT DURING AN ATTACK OR ROLL WOULD CUT THAT OFF HALFWAY
        if (player.isPerformingAction) return;

        // PLAY SWAPPING ANIMATION                               AnimationName ,isPerformingAction, applyRootMotion, canRotate, canMove
        player.playerAnimatorManager.PlayerTargetActionAnimation("Swap_Weapon_Right", false, false, true, true);

        WeaponItems selectedWeapon = null;

        if (player.playerInventoryManager.mainHandWeaponIndex < player.playerInventoryManager.weaponsInMainHandSlots.Length-1)
        {
            // ADD ONE TO OUR INDEX TO SWITCH TO THE NEXT WEAPON
            player.playerInventoryManager.mainHandWeaponIndex += 1;
        }

        else if (player.playerInventoryManager.mainHandWeaponIndex == player.playerInventoryManager.weaponsInMainHandSlots.Length-1)
        {
            // SUB ONE TO OUR INDEX TO SWITCH TO THE NEXT WEAPON
            player.playerInventoryManager.mainHandWeaponIndex = 0;
        }

        selectedWeapon = player.playerInventoryManager.weaponsInMainHandSlots[player.playerInventoryManager.mainHandWeaponIndex];
        player.playerNetworkManager.currentMainHandWeaponID.Value = player.playerInventoryManager.weaponsInMainHandSlots[player.playerInventoryManager.mainHandWeaponIndex].itemID;
        DecideDrawWeaponSound(selectedWeapon);

        // UI
        PlayerUIManager.instance.playerUIPopUpManager.SendWeaponDescriptionPopUp(selectedWeapon.name, selectedWeapon.itemDescription);
        
        if (selectedWeapon.weaponType == WeaponType.Unarmed)
        {
            TutorialManager.instance.TurnTutorialOn(TutorialType.Movement);
        }
        else if (selectedWeapon.weaponType == WeaponType.Staff || selectedWeapon.weaponType == WeaponType.Wand) // Toggles crosshair on/off
        {
            TutorialManager.instance.TurnTutorialOn(TutorialType.Spell);
            PlayerUIManager.instance.playerUIHudManager.ToggleCrosshairOn();
        }
        else
        {
            //spellDrawingCanvas.CloseSpellDrawingMenu();
            TutorialManager.instance.TurnTutorialOn(TutorialType.Melee);
            PlayerUIManager.instance.playerUIHudManager.ToggleCrosshairOff();
        }

        return;
    }

    // LEFT WEAPON
    public void LoadOffHandWeapon()
    {
        if (player.playerInventoryManager.currentOffHandWeapon != null)
        {
            // REMOVE OLD WEAPON
            if(offHandWeaponSlot.currentWeaponModel != null)
            {
                offHandWeaponSlot.UnloadWeapon();
            }
            if (offHandShieldSlot.currentWeaponModel != null)
            {
                offHandShieldSlot.UnloadWeapon();
            }


            // BRING IN NEW WEAPON
            offHandWeaponModel = Instantiate(player.playerInventoryManager.currentOffHandWeapon.weaponModel);

            switch (player.playerInventoryManager.currentOffHandWeapon.weaponModelType)
            {
                case WeaponModelType.Weapon:
                    offHandWeaponSlot.LoadWeapon(offHandWeaponModel);
                    break;
                case WeaponModelType.Shield:
                    offHandShieldSlot.LoadWeapon(offHandWeaponModel);
                    break;
                default: break;
            }

            // ASSIGN WEAPONS DAMAGE, TO ITS COLLIDER
            offHandWeaponManager = offHandWeaponModel.GetComponent<WeaponManager>();
            offHandWeaponManager.SetWeaponDamage(player, player.playerInventoryManager.currentOffHandWeapon);
            // Play draw weapon sound
            DecideDrawWeaponSound(player.playerInventoryManager.currentOffHandWeapon);
        }
    }

    public void SwitchOffHandWeapon()
    {
        if (!player.IsOwner) return;
        // SWAPPING RESETS OUR ACTION FLAGS, SO DOING IT DURING AN ATTACK OR ROLL WOULD CUT THAT OFF HALFWAY
        if (player.isPerformingAction) return;

        // PLAY SWAPPING ANIMATION                               AnimationName ,isPerformingAction, applyRootMotion, canRotate, canMove
        player.playerAnimatorManager.PlayerTargetActionAnimation("Swap_Weapon_Right", false, false, true, true);

        WeaponItems selectedWeapon = null;

        if (player.playerInventoryManager.offHandWeaponIndex < player.playerInventoryManager.weaponsInOffHandSlots.Length-1)
        {
            // ADD ONE TO OUR INDEX TO SWITCH TO THE NEXT WEAPON
            player.playerInventoryManager.offHandWeaponIndex += 1;
        }

        else if (player.playerInventoryManager.offHandWeaponIndex == player.playerInventoryManager.weaponsInOffHandSlots.Length-1)
        {
            // SUB ONE TO OUR INDEX TO SWITCH TO THE NEXT WEAPON
            player.playerInventoryManager.offHandWeaponIndex = 0;
        }

        selectedWeapon = player.playerInventoryManager.weaponsInOffHandSlots[player.playerInventoryManager.offHandWeaponIndex];
        player.playerNetworkManager.currentOffHandWeaponID.Value = player.playerInventoryManager.weaponsInOffHandSlots[player.playerInventoryManager.offHandWeaponIndex].itemID;
        DecideDrawWeaponSound(selectedWeapon);
        PlayerUIManager.instance.playerUIPopUpManager.SendWeaponDescriptionPopUp(selectedWeapon.name, selectedWeapon.itemDescription);
        return;
    }

    private void DecideDrawWeaponSound(WeaponItems selectedWeapon)
    {
        if (playSoundCheck > 2)
        {
            // Deciding draw weapon sound based on the weapon type.
            if (selectedWeapon.weaponType == WeaponType.OneHandedSword ||
                selectedWeapon.weaponType == WeaponType.TwoHandedSword ||
                selectedWeapon.weaponType == WeaponType.OneHandedAxe ||
                selectedWeapon.weaponType == WeaponType.TwoHandedAxe ||
                selectedWeapon.weaponType == WeaponType.OneHandedMace ||
                selectedWeapon.weaponType == WeaponType.TwoHandedMace)
            {
                player.playerSoundFXManager.PlayDrawSwordSFX();
            }
            else if (selectedWeapon.weaponType == WeaponType.Staff || selectedWeapon.weaponType == WeaponType.Wand)
            {
                player.playerSoundFXManager.PlayDrawStaffSFX();
            }
            else if (selectedWeapon.weaponType == WeaponType.Unarmed)
            {
                player.playerSoundFXManager.PlaySheathSwordSFX();
            }
        }
        
        if (playSoundCheck <= 2) // Again quick fix for preventing draw unarmed weapon sound on spawn.
        {
            playSoundCheck += 1;
        }
    }

    // DAMAGE COLLIDERS
    public void OpenDamageCollider()
    {
        // OPEN RIGHT WEAPON DAMAGE COLLIDER
        if (player.playerNetworkManager.isUsingMainHand.Value)
        {
            mainHandWeaponManager.meleeDamageCollider.EnableDamageCollider();
            player.characterSoundFXManager.PlaySoundFX(WorldSoundFXManager.instance.ChooseRandomSFXFromArray(player.playerInventoryManager.currentMainHandWeapon.whooshes));
        }
        // OPEN LEFT WEAPON DAMAGE COLLIDER
        else if (player.playerNetworkManager.isUsingOffHand.Value)
        {
            offHandWeaponManager.meleeDamageCollider.EnableDamageCollider();
            player.characterSoundFXManager.PlaySoundFX(WorldSoundFXManager.instance.ChooseRandomSFXFromArray(player.playerInventoryManager.currentOffHandWeapon.whooshes));
        }
    }

    public void CloseDamageCollider()
    {
        // CLOSE RIGHT WEAPON DAMAGE COLLIDER
        if (player.playerNetworkManager.isUsingMainHand.Value)
        {
            mainHandWeaponManager.meleeDamageCollider.DisableDamageCollider();
        }
        // CLOSE LEFT WEAPON DAMAGE COLLIDER
        else if (player.playerNetworkManager.isUsingOffHand.Value)
        {
            offHandWeaponManager.meleeDamageCollider.DisableDamageCollider();
        }
    }


}
