using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;

public class PlayerManager : CharacterManager
{
    [HideInInspector] public PlayerAnimatorManager playerAnimatorManager;
    [HideInInspector] public PlayerLocomotionManager playerLocomotionManager;
    [HideInInspector] public PlayerNetworkManager playerNetworkManager;
    [HideInInspector] public PlayerSoundFXManager playerSoundFXManager;
    [HideInInspector] public PlayerStatsManager playerStatsManager;
    [HideInInspector] public PlayerInventoryManager playerInventoryManager;
    [HideInInspector] public PlayerEquipmentManager playerEquipmentManager;
    [HideInInspector] public PlayerCombatManager playerCombatManager;
    [HideInInspector] public PlayerSpellManager playerSpellManager;
    [HideInInspector] public PlayerInteractionManager playerInteractionManager;

    [Header("Respawn")]
    [SerializeField] float respawnDelay = 2; // EXTRA SECONDS TO WAIT AFTER THE DEATH ANIMATION, SO THE "YOU DIED" POP UP CAN FADE OUT BEFORE WE RESPAWN
    [SerializeField] Vector3 respawnPosition; // THE LAST SITE OF GRACE WE USED, OR WHERE WE LOADED IN IF WE HAVE NOT USED ONE YET

    protected override void Awake()
    {
        base.Awake();

        // THE PLAYER IS KEPT WHEN SCENES CHANGE (MAIN MENU -> WORLD). THIS USED TO BE IN CharacterManager, WHICH ALSO KEPT EVERY ENEMY
        DontDestroyOnLoad(gameObject);

        // DO MORE FOR PLAYER
        playerLocomotionManager = GetComponent<PlayerLocomotionManager>();
        playerAnimatorManager = GetComponent<PlayerAnimatorManager>();
        playerNetworkManager = GetComponent<PlayerNetworkManager>();
        playerSoundFXManager = GetComponent<PlayerSoundFXManager>();
        playerStatsManager = GetComponent<PlayerStatsManager>();
        playerInventoryManager = GetComponent<PlayerInventoryManager>();
        playerEquipmentManager = GetComponent<PlayerEquipmentManager>();
        playerCombatManager = GetComponent<PlayerCombatManager>();
        playerSpellManager = GetComponent<PlayerSpellManager>();
        playerInteractionManager = GetComponent<PlayerInteractionManager>();
    }

    protected override void Update()
    {
        base.Update();
        // IF WE DO NOT OWN THIS GAMEOBJECT, WE DO NOT CONTROL OR EDIT IT
        if (!IsOwner) return;

        // HANDLE ALL CHARACTER MOVEMENT
        playerLocomotionManager.HandleAllMovement();

        // SPELLS FLY TOWARDS OUR CROSSHAIR
        UpdateDirectionLooking();

        // REGEN MANA
        playerStatsManager.RegenerateMana();
        // REGEN STAMINA
        playerStatsManager.RegenerateStamina();
    }

    // TELLS EVERYONE WHERE OUR CROSSHAIR POINTS, SO OUR SPELLS FLY THE SAME WAY ON EVERY MACHINE
    private void UpdateDirectionLooking()
    {
        // THE PLAYER CAMERA KEEPS A REFERENCE TO ITS CAMERA, SO WE NO LONGER SEARCH FOR IT EVERY FRAME
        Camera playerCamera = PlayerCamera.instance.cameraObject;
        Vector3 crosshairScreenPosition = PlayerUIManager.instance.playerUIHudManager.crosshair.transform.position;
        Vector3 crosshairViewportPosition = playerCamera.ScreenToViewportPoint(crosshairScreenPosition);

        Ray ray = playerCamera.ViewportPointToRay(crosshairViewportPosition); // Points to the position of the UI crosshair element
        playerNetworkManager.directionLooking.Value = ray.direction;
    }

    protected override void LateUpdate()
    {
        if (!IsOwner) return;

        base.LateUpdate();

        PlayerCamera.instance.HandleAllCameraActions();
    }

    protected override void OnEnable()
    {
        base.OnEnable();


    }

    protected override void OnDisable()
    {
        base.OnDisable();

    }

    // WHEN ADDING TO NETWORK-SPAWN ALSO ADD TO ONNETWORK-DESPAWN
    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnectedCallback;

        // IF THIS IS THE PLAYER OBJECT OWNED BY THIS CLIENT
        if (IsOwner)
        {
            // FALLBACK RESPAWN POINT IN CASE NO SAVE DATA IS LOADED (E.G. WHEN PRESSING PLAY DIRECTLY IN A WORLD SCENE)
            respawnPosition = transform.position;

            PlayerCamera.instance.player = this;
            PlayerInputManager.instance.player = this;
            PlayerUIManager.instance.player = this;
            WorldSaveGameManager.instance.player = this;

            // UPDATES THE TOTAL AMOUNT OF HEALTH OR MANA WHEN THE STAT LINKED TO EITHER CHANGES
            playerNetworkManager.constitution.OnValueChanged += playerNetworkManager.SetNewMaxHealthValue;
            playerNetworkManager.intelligence.OnValueChanged += playerNetworkManager.SetNewMaxManaValue;
            playerNetworkManager.endurance.OnValueChanged += playerNetworkManager.SetNewMaxStaminaValue;

            // UPDATES UI STAT BARS WHEN A STAT CHANGES (HEALTH OR MANA ETC)
            playerNetworkManager.currentHealth.OnValueChanged += PlayerUIManager.instance.playerUIHudManager.SetNewHealthValue;
            playerNetworkManager.currentMana.OnValueChanged += PlayerUIManager.instance.playerUIHudManager.SetNewManaValue;
            playerNetworkManager.currentMana.OnValueChanged += playerStatsManager.ResetManaRegenTimer;
            playerNetworkManager.currentStamina.OnValueChanged += PlayerUIManager.instance.playerUIHudManager.SetNewStaminaValue;
            playerNetworkManager.currentStamina.OnValueChanged += playerStatsManager.ResetStaminaRegenTimer;
        }

        // ONLY UPDATE FLOATING HP BAR IF THIS CHARACTER IS NOT YOUR LOCAL PLAYERS CHARACTER (YOU DONT WANNA SEE A HP BAR FLOATING ABOVE YOUR OWN HEAD)
        if (!IsOwner)
        {
            characterNetworkManager.currentHealth.OnValueChanged += characterUIManger.OnHPChanged;
        }


        // STATS
        // Moved to CharacterManager
        //playerNetworkManager.currentHealth.OnValueChanged += playerNetworkManager.CheckHP;
        // Set Health based on Constitution
        if (IsOwner)
        {
            characterNetworkManager.maxHealth.Value = characterStatsManager.CalculateHealthBasedOnConstitution(characterNetworkManager.constitution.Value);
            characterNetworkManager.currentHealth.Value = characterNetworkManager.maxHealth.Value;
            // Set Mana based on Intelligence
            characterNetworkManager.maxMana.Value = characterStatsManager.CalculateManaBasedOnIntelligence(characterNetworkManager.intelligence.Value);
            characterNetworkManager.currentMana.Value = characterNetworkManager.maxMana.Value;
            // Set Stamina based on Endurance
            characterNetworkManager.maxStamina.Value = characterStatsManager.CalculateStaminaBasedOnEndurance(characterNetworkManager.endurance.Value);
            characterNetworkManager.currentStamina.Value = characterNetworkManager.maxStamina.Value;
        }

        // LOCK ON
        playerNetworkManager.isLockedOn.OnValueChanged += playerNetworkManager.OnIsLockedOnChanged;
        playerNetworkManager.currentTargetNetworkObjectID.OnValueChanged += playerNetworkManager.OnLockOnTargetIDChange;

        // EQUIPMENT
        playerNetworkManager.currentMainHandWeaponID.OnValueChanged += playerNetworkManager.OnCurrentMainHandWeaponIDChange;
        playerNetworkManager.currentOffHandWeaponID.OnValueChanged += playerNetworkManager.OnCurrentOffHandWeaponIDChange;
        playerNetworkManager.currentWeaponBeingUsed.OnValueChanged += playerNetworkManager.OnCurrentWeaponBeingUsedIDChange;
        playerNetworkManager.isBlocking.OnValueChanged += playerNetworkManager.OnIsBlockingChanged;

        // FLAGS
        playerNetworkManager.isChargingMainHandAttack.OnValueChanged += playerNetworkManager.OnIsChargingAttackChanged;
        playerNetworkManager.isHoldingDownSpell.OnValueChanged += playerNetworkManager.OnIsHoldingDownSpellChanged;


        // UPON CONNECTING, IF WE ARE THE OWNER OF THIS CHARACTER, BUT WE ARE NOT THE SERVER, RELOAD OUR CHRACTER DATA TO THIS NEWLY INSTANTIATED CHARACTER
        // WE DON'T RUN THIS IF WE ARE THE SERVER, BECAUSE SINCE THEY ARE THE HOST, THEY ARE ALREADY LOADED IN AND DON'T NEED TO RELOAD THEIR DATA
        if (IsOwner && !IsServer)
        {
            LoadGameDataFromCurrentCharacterData(ref WorldSaveGameManager.instance.currentCharacterData);
        }
    }

    // WHEN ADDING TO NETWORK-SPAWN ALSO ADD TO ONNETWORK-DESPAWN
    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();
        NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnectedCallback;

        // IF THIS IS THE PLAYER OBJECT OWNED BY THIS CLIENT
        if (IsOwner)
        {
            // UPDATES THE TOTAL AMOUNT OF HEALTH OR MANA WHEN THE STAT LINKED TO EITHER CHANGES
            playerNetworkManager.constitution.OnValueChanged -= playerNetworkManager.SetNewMaxHealthValue;
            playerNetworkManager.intelligence.OnValueChanged -= playerNetworkManager.SetNewMaxManaValue;
            playerNetworkManager.endurance.OnValueChanged -= playerNetworkManager.SetNewMaxStaminaValue;

            // UPDATES UI STAT BARS WHEN A STAT CHANGES (HEALTH OR MANA ETC)
            playerNetworkManager.currentHealth.OnValueChanged -= PlayerUIManager.instance.playerUIHudManager.SetNewHealthValue;
            playerNetworkManager.currentMana.OnValueChanged -= PlayerUIManager.instance.playerUIHudManager.SetNewManaValue;
            playerNetworkManager.currentMana.OnValueChanged -= playerStatsManager.ResetManaRegenTimer;
            playerNetworkManager.currentStamina.OnValueChanged -= PlayerUIManager.instance.playerUIHudManager.SetNewStaminaValue;
            playerNetworkManager.currentStamina.OnValueChanged -= playerStatsManager.ResetStaminaRegenTimer;
        }

        if (!IsOwner)
        {
            characterNetworkManager.currentHealth.OnValueChanged -= characterUIManger.OnHPChanged;
        }


        // STATS
        //playerNetworkManager.currentHealth.OnValueChanged -= playerNetworkManager.CheckHP;

        // LOCK ON
        playerNetworkManager.isLockedOn.OnValueChanged -= playerNetworkManager.OnIsLockedOnChanged;
        playerNetworkManager.currentTargetNetworkObjectID.OnValueChanged -= playerNetworkManager.OnLockOnTargetIDChange;

        // EQUIPMENT
        playerNetworkManager.currentMainHandWeaponID.OnValueChanged -= playerNetworkManager.OnCurrentMainHandWeaponIDChange;
        playerNetworkManager.currentOffHandWeaponID.OnValueChanged -= playerNetworkManager.OnCurrentOffHandWeaponIDChange;
        playerNetworkManager.currentWeaponBeingUsed.OnValueChanged -= playerNetworkManager.OnCurrentWeaponBeingUsedIDChange;
        playerNetworkManager.isBlocking.OnValueChanged -= playerNetworkManager.OnIsBlockingChanged;

        // FLAGS
        playerNetworkManager.isChargingMainHandAttack.OnValueChanged -= playerNetworkManager.OnIsChargingAttackChanged;
        playerNetworkManager.isHoldingDownSpell.OnValueChanged -= playerNetworkManager.OnIsHoldingDownSpellChanged;
        
    }

    private void OnClientConnectedCallback(ulong clientID)
    {
        WorldGameSessionManager.instance.AddPlayerToActivePlayersList(this);

        // IF WE ARE THE SERVER, WE ARE THE HOST, SO WE DONT NEED TO LOAD PLAYERS TO SYNC THEM
        // YOU ONLY NEED TO LOAD OTHER PLAYERS GEAR TO SYNC IT IF YOU JOIN A GAME THATS ALREADY BEEN ACTIVE WITHOUT YOU BEING PRESENT
        if (!IsServer && IsOwner)
        {
            foreach (var player in WorldGameSessionManager.instance.players)
            {
                if (player != this)
                {
                    player.LoadOtherPlayersCharacterWhenJoiningServer();
                }
            }
        }
    }

    public override IEnumerator ProcessDeathEvent(bool manuallySelectDeathAnimation = false)
    {
        if (IsOwner)
        {
            PlayerUIManager.instance.playerUIPopUpManager.SendYouDiedPopUp();
        }

        // RUN THE BASE DEATH EVENT (DEATH ANIMATION, THEN A 4 SECOND WAIT) BEFORE WE CONTINUE
        yield return base.ProcessDeathEvent(manuallySelectDeathAnimation);

        if (IsOwner)
        {
            yield return new WaitForSeconds(respawnDelay);

            // ONLY RESPAWN IF WE WERE NOT REVIVED IN THE MEANTIME (E.G. WITH THE DEBUG REVIVE KEY)
            if (isDead.Value)
            {
                RespawnAtLastSiteOfGrace();
            }
        }
    }

    // CALLED WHEN THE PLAYER USES A SITE OF GRACE, AND WHEN SAVE DATA IS LOADED
    public void SetRespawnPosition(Vector3 newRespawnPosition)
    {
        respawnPosition = newRespawnPosition;
    }

    // SOULS-LIKE RESPAWN: BACK TO THE LAST SITE OF GRACE WITH FULL HEALTH, MANA AND STAMINA, AND THE ENEMIES RESET
    private void RespawnAtLastSiteOfGrace()
    {
        // UNLOCK, SO THE CAMERA DOES NOT KEEP LOOKING AT THE ENEMY THAT KILLED US
        if (playerNetworkManager.isLockedOn.Value)
        {
            playerCombatManager.SetTarget(null);
            PlayerCamera.instance.ClearLockOnTargets();
            playerNetworkManager.isLockedOn.Value = false;
        }

        // THE CHARACTER CONTROLLER CAN OVERRIDE A POSITION CHANGE WHILE IT IS ENABLED, SO WE TURN IT OFF WHILE WE MOVE THE PLAYER
        characterController.enabled = false;
        transform.position = respawnPosition;
        characterController.enabled = true;

        ReviveCharacter();

        // RESET THE ENEMIES (AND BOSSES) LIKE RESTING AT A SITE OF GRACE DOES. THIS ONLY HAPPENS WHEN THE HOST DIES,
        // SO A CO-OP CLIENT DYING DOES NOT RESET THE WORLD FOR THE HOST (SEE "ResetAllCharacters")
        WorldAIManager.instance.ResetAllCharacters();
    }
    
    public override void ReviveCharacter()
    {
        base.ReviveCharacter();

        if (IsOwner)
        {
            isDead.Value = false;
            playerNetworkManager.currentHealth.Value = playerNetworkManager.maxHealth.Value;
            playerNetworkManager.currentMana.Value = playerNetworkManager.maxMana.Value;
            playerNetworkManager.currentStamina.Value = playerNetworkManager.maxStamina.Value;

            // Play rebirth effects
            playerAnimatorManager.PlayerTargetActionAnimation("Empty", false);

        }
    }

    // SAVES VARIABLES, STATS ETC TO THE SAVE FILE DATA
    public void SaveGameDataToCurrentCharacterData(ref CharacterSaveData currentCharacterData)
    {
        //currentCharacterData.sceneIndex = SceneManager.GetActiveScene().buildIndex;
        currentCharacterData.sceneIndex = GetSceneIndex();

        currentCharacterData.characterName = playerNetworkManager.characterName.Value.ToString();
        currentCharacterData.xPosition = transform.position.x;
        currentCharacterData.yPosition = transform.position.y;
        currentCharacterData.zPosition = transform.position.z;

        currentCharacterData.currentHealth = playerNetworkManager.currentHealth.Value;
        currentCharacterData.currentMana = playerNetworkManager.currentMana.Value;
        currentCharacterData.currentStamina = playerNetworkManager.currentStamina.Value;

        currentCharacterData.intelligence = playerNetworkManager.intelligence.Value;
        currentCharacterData.constitution = playerNetworkManager.constitution.Value;
        currentCharacterData.endurance = playerNetworkManager.endurance.Value;
        currentCharacterData.fortitude = playerNetworkManager.fortitude.Value;
    }

    public void LoadGameDataFromCurrentCharacterData(ref CharacterSaveData currentCharacterData)
    {
        playerNetworkManager.characterName.Value = currentCharacterData.characterName;
        Vector3 myPosition = new Vector3(currentCharacterData.xPosition, currentCharacterData.yPosition, currentCharacterData.zPosition);
        transform.position = myPosition;
        // UNTIL WE USE A SITE OF GRACE, WE RESPAWN WHERE WE LOADED IN
        SetRespawnPosition(myPosition);

        playerNetworkManager.intelligence.Value = currentCharacterData.intelligence;
        playerNetworkManager.constitution.Value = currentCharacterData.constitution;
        playerNetworkManager.endurance.Value = currentCharacterData.endurance;
        playerNetworkManager.fortitude.Value = currentCharacterData.fortitude;

        playerNetworkManager.maxHealth.Value = playerStatsManager.CalculateHealthBasedOnConstitution(currentCharacterData.constitution);
        playerNetworkManager.maxMana.Value = playerStatsManager.CalculateManaBasedOnIntelligence(currentCharacterData.intelligence);
        playerNetworkManager.maxStamina.Value = playerStatsManager.CalculateStaminaBasedOnEndurance(currentCharacterData.endurance);
        playerNetworkManager.currentHealth.Value = currentCharacterData.currentHealth;
        playerNetworkManager.currentMana.Value = currentCharacterData.currentMana;
        // OLD SAVES CAN HOLD MORE STAMINA THAN THE NEW MAXIMUM, SO WE NEVER LOAD MORE THAN THE MAXIMUM
        playerNetworkManager.currentStamina.Value = Mathf.Min(currentCharacterData.currentStamina, playerNetworkManager.maxStamina.Value);
        PlayerUIManager.instance.playerUIHudManager.SetMaxManaValue(playerNetworkManager.maxMana.Value);
        PlayerUIManager.instance.playerUIHudManager.SetMaxStaminaValue(playerNetworkManager.maxStamina.Value);

    }

    // IS USED TO RETURN THE CURRENT SCENE ID EXCEPT WHEN IT IS THE MAIN MENU ID, FIXED BUG IN "NEWGAME" FUNCTION IN "WORLDSAVEGAMEMANAGER"
    private int GetSceneIndex()
    {
        int buildId = SceneManager.GetActiveScene().buildIndex;
        if (buildId != 0) // Main menu ID
        {
            return buildId;
        }
        else
        {
            return 1; // Default to the first Game Scene that is not Main Menu
        }
    }

    // USED IF YOU JOIN AN ACTIVE SESSION, THEN YOU LOAD THE CURRENT EQUIPMENT FOR THE OTHER PLAYERS ON YOUR END
    public void LoadOtherPlayersCharacterWhenJoiningServer()
    {
        // SYNC WEAPONS
        playerNetworkManager.OnCurrentMainHandWeaponIDChange(0, playerNetworkManager.currentMainHandWeaponID.Value);
        playerNetworkManager.OnCurrentOffHandWeaponIDChange(0, playerNetworkManager.currentOffHandWeaponID.Value);

        // sync block
        playerNetworkManager.OnIsBlockingChanged(false, playerNetworkManager.isBlocking.Value);

        // ARMOR

        // LOCK ON
        if (playerNetworkManager.isLockedOn.Value)
        {
            playerNetworkManager.OnLockOnTargetIDChange(0, playerNetworkManager.currentTargetNetworkObjectID.Value);
        }
    }


}

