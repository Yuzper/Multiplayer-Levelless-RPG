using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.Text;

public class PlayerInputManager : MonoBehaviour
{
    public static PlayerInputManager instance;
    public PlayerManager player;
    PlayerControls playerControls;

    [Header("CAMERA MOVEMENT INPUT")]
    [SerializeField] Vector2 cameraInput;
    public float cameraVerticalInput;
    public float cameraHorizontalInput;
    // THE MOUSE TELLS US HOW FAR IT MOVED AND A STICK HOW FAST WE SHOULD TURN (FROM -1 TO 1), SO WE KEEP THEM APART
    [SerializeField] Vector2 stickInput;
    public Vector2 cameraStickInput;

    [Header("LOCK ON INPUT")]
    [SerializeField] bool lockOnInput;
    [SerializeField] bool lockOnRightInput;
    [SerializeField] bool lockOnLeftInput;
    private Coroutine lockOnCoroutine;

    [Header("PLAYER MOVEMENT INPUT")]
    [SerializeField] Vector2 movementInput;
    public float verticalInput;
    public float horizontalInput;
    public float moveAmount;

    [Header("PLAYER ACTION INPUT")]
    [SerializeField] bool dodgeInput = false;
    [SerializeField] bool jumpInput = false;
    [SerializeField] bool sprint_Input = false;

    [SerializeField] bool danceInput = false;
    [SerializeField] bool revivalInput = false;
    
    [SerializeField] bool actionNumber1Input = false;
    [SerializeField] bool actionNumber2Input = false;
    [SerializeField] bool actionNumber3Input = false;
    [SerializeField] bool actionNumber4Input = false;
    [SerializeField] bool actionNumber5Input = false;
    [SerializeField] bool actionNumber6Input = false;
    [SerializeField] bool actionNumber7Input = false;
    [SerializeField] bool actionNumber8Input = false;
    [SerializeField] bool actionNumber9Input = false;

    [SerializeField] bool interactionInput = false;

    [Header("Mouse Attack Inputs")]
    [SerializeField] bool mainHandAttackInput = false;
    [SerializeField] bool mainHandHeavyAttackInput = false;
    [SerializeField] bool mainHandChargeAttackInput = false;
    [SerializeField] bool offHandActionInput = false;

    [Header("QUED INPUTS")]
    [SerializeField] private bool input_Que_Is_Active = false;
    [SerializeField] float default_Que_Input_Time = 0.35f;
    [SerializeField] float que_Input_Timer = 0;
    [SerializeField] bool que_RB_Input = false;
    [SerializeField] bool que_RT_Input = false;
    [SerializeField] bool que_Dodge_Input = false;

    [Header("CONTROLLER RUMBLE")]
    [Tooltip("1 is normal, lower is weaker. Set to 0 to turn rumble off")]
    [SerializeField] float rumbleMultiplier = 1;
    [Tooltip("How long the controller rumbles after the weakest hit, in seconds")]
    [SerializeField] float minimumRumbleTime = 0.12f;
    [Tooltip("How long the controller rumbles after the hardest hit, in seconds")]
    [SerializeField] float maximumRumbleTime = 0.3f;
    private Gamepad rumblingGamepad; // EMPTY WHEN NOTHING IS RUMBLING
    private float rumbleStrength = 0;
    private float rumbleTimer = 0;

    [Header("UI")]
    [SerializeField] bool escapeMenuInput = false;
    public EscapeMenuManager escapeMenu;

    [Header("DRAWING SPELL")]

    public bool isDrawing = false;
    public bool doneDrawing = false;

    public EffectFollowMouse uiDrawingObject;

    public OnnxInferenceBarracuda onnxModel;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        DontDestroyOnLoad(gameObject);

        // WHEN THE SCENE CHANGES, RUN THIS LOGIC
        SceneManager.activeSceneChanged += SceneManager_activeSceneChanged;
        
        instance.enabled = false;


        if (playerControls != null)
        {
            DisableControls();
        }
        escapeMenu = EscapeMenuManager.instance;
    }
    
    private void SceneManager_activeSceneChanged(Scene oldScene, Scene newScene)
    {
        // IF WE ARE LOADING INTO OUR WORLD SCENE, ENABLE OUR PLAYER CONTROLS
        //if (newScene.buildIndex == WorldSaveGameManager.instance.GetWorldSceneIndex())
        if (newScene.buildIndex != 0)
        {
            instance.enabled = true;

            if (playerControls != null)
            {
                playerControls.Enable();
            }

            // LOCK AND HIDE THE CURSOR WHILE PLAYING, SO MOVING THE CAMERA NEVER DRAGS IT OUT OF THE WINDOW
            // (IT IS UNLOCKED AGAIN WHILE DRAWING A RUNE AND WHILE THE ESCAPE MENU IS OPEN)
            Cursor.lockState = CursorLockMode.Locked;
        }
        // OTHERWISE WE MUST BE AT THE MAIN MENU, DISABLE OUR PLAYERS CONTROLS
        // THIS IS SO OUR PLAYER CANT MOVE AROUND IF WE ENTER THINGS LIKE A CHARACTER CREATION MENU ETC...
        else
        {
            instance.enabled = false;

            if (playerControls != null)
            {
                DisableControls();
            }

            // THE MAIN MENU NEEDS A FREE, VISIBLE CURSOR
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    // WHILE THE ESCAPE MENU IS OPEN, CLICKS AND KEYS ARE MEANT FOR THE MENU, SO WE TURN OFF ACTIONS (ATTACKS, DODGE, ETC.) AND SPELL DRAWING.
    // MOVEMENT STAYS ON, BECAUSE THE GAME DOES NOT PAUSE IN MULTIPLAYER
    public void SetPlayerActionsEnabled(bool actionsEnabled)
    {
        if (playerControls == null) return;

        if (actionsEnabled)
        {
            playerControls.PlayerActions.Enable();
            playerControls.PlayerSpellcasting.Enable();
        }
        else
        {
            // DISABLING AN ACTION MAP CANCELS HELD INPUTS (SPRINT, BLOCK, DRAWING), SO THE PLAYER DOES NOT GET STUCK DOING THEM
            playerControls.PlayerActions.Disable();
            playerControls.PlayerSpellcasting.Disable();
        }
    }

    private void OnEnable()
    {
        if (playerControls == null)
        {
            playerControls = new PlayerControls();

            // USE THE KEYS THE PLAYER CHOSE IN THE SETTINGS MENU, AND KEEP FOLLOWING THEM WHEN THEY CHANGE
            ApplyChosenKeys();
            Utility_Keybinds.OnKeybindsChanged += ApplyChosenKeys;

            playerControls.PlayerMovement.Movement.performed += i => movementInput = i.ReadValue<Vector2>();
            playerControls.PlayerMovement.Movement.canceled += i => movementInput = Vector2.zero;
            playerControls.PlayerCamera.Movement.performed += ReadCameraInput;
            // SHIFT BY DEFAULT: A QUICK TAP DODGES (WHEN RELEASED), HOLDING IT SPRINTS. THE TAP AND HOLD TIMES ARE THE "Tap" AND "Hold" INTERACTIONS IN PlayerControls
            // A DODGE PRESSED WHILE WE ARE STILL BUSY IS QUED, SO IT HAPPENS AS SOON AS THE CURRENT ACTION ENDS
            playerControls.PlayerActions.Dodge.performed += i => { dodgeInput = true; QueInput(ref que_Dodge_Input); };
            playerControls.PlayerActions.Jump.performed += i => jumpInput = true;

            // Lock on input
            playerControls.PlayerActions.LockOn.performed += i => lockOnInput = true;
            playerControls.PlayerActions.SeekRightLockOnTarget.performed += i => lockOnRightInput = true;
            playerControls.PlayerActions.SeekLeftLockOnTarget.performed += i => lockOnLeftInput = true;

            //  HOLDING THE INPUT, SETS THE BOOL TO TRUE
            playerControls.PlayerActions.Sprint.performed += i => sprint_Input = true;
            //  RELEASING THE INPUT, SETS THE BOOL TO FALSE
            playerControls.PlayerActions.Sprint.canceled += i => sprint_Input = false;

            // Other Actions
            playerControls.PlayerActions.Dance.performed += i => danceInput = true;
            playerControls.PlayerActions.Revival.performed += i => revivalInput = true;
            playerControls.PlayerActions.ActionNumber1.performed += i => actionNumber1Input = true;
            playerControls.PlayerActions.ActionNumber2.performed += i => actionNumber2Input = true;
            playerControls.PlayerActions.ActionNumber3.performed += i => actionNumber3Input = true;
            playerControls.PlayerActions.ActionNumber4.performed += i => actionNumber4Input = true;
            playerControls.PlayerActions.ActionNumber5.performed += i => actionNumber5Input = true;
            playerControls.PlayerActions.ActionNumber6.performed += i => actionNumber6Input = true;
            playerControls.PlayerActions.ActionNumber7.performed += i => actionNumber7Input = true;
            playerControls.PlayerActions.ActionNumber8.performed += i => actionNumber8Input = true;
            playerControls.PlayerActions.ActionNumber9.performed += i => actionNumber9Input = true;

            playerControls.PlayerActions.Interact.performed += i => interactionInput = true;

            // Mouse Attack Actions
            // THE PLAYER CAN CHANGE THESE KEYS, SO NEVER CHECK FOR A CERTAIN KEY HERE, ASK Utility_Keybinds INSTEAD. BY DEFAULT:
            // LEFT MOUSE: LIGHT ATTACK. CTRL + LEFT MOUSE: HEAVY ATTACK (HOLD TO CHARGE), SO A LEFT CLICK WITH CTRL HELD IS NOT ALSO A LIGHT ATTACK
            // RIGHT MOUSE: BLOCK IF OUR OFF HAND HOLDS SOMETHING (A SHIELD FOR EXAMPLE), OTHERWISE HEAVY ATTACK (SEE "DoesSharedKeyBlock"). B ALWAYS BLOCKS
            playerControls.PlayerActions.MainHandAttack.performed += i => { if (!Utility_Keybinds.IsHeld(Keybind.HeavyAttackModifier)) mainHandAttackInput = true; };
            playerControls.PlayerActions.MainHandHeavyAttack.performed += i => { if (!IsHeavyAttackKeyBlocking(i)) mainHandHeavyAttackInput = true; };
            playerControls.PlayerActions.MainHandChargeAttack.performed += i => { if (!IsHeavyAttackKeyBlocking(i)) mainHandChargeAttackInput = true; };
            playerControls.PlayerActions.MainHandChargeAttack.canceled += i => mainHandChargeAttackInput = false;
            playerControls.PlayerActions.OffHandAction.performed += i => { if (IsBlockKeyBlocking(i)) offHandActionInput = true; };
            playerControls.PlayerActions.OffHandAction.canceled += i => { if (player != null) player.playerNetworkManager.isBlocking.Value = false; };

            // QUED Inputs
            playerControls.PlayerActions.QueMainHandAttack.performed += i => { if (!Utility_Keybinds.IsHeld(Keybind.HeavyAttackModifier)) QueInput(ref que_RB_Input); };
            playerControls.PlayerActions.QueMainHandHeavyAttack.performed += i => { if (!IsHeavyAttackKeyBlocking(i)) QueInput(ref que_RT_Input); };

            // UI
            playerControls.UI.EscapeMenu.performed += i => escapeMenuInput = true;

            // EVERY INPUT TELLS US WHETHER WE PLAY WITH A CONTROLLER OR NOT (THE CAMERA DOES THIS IN "ReadCameraInput")
            playerControls.PlayerMovement.Get().actionTriggered += RememberWhichDeviceIsUsed;
            playerControls.PlayerActions.Get().actionTriggered += RememberWhichDeviceIsUsed;
            playerControls.UI.Get().actionTriggered += RememberWhichDeviceIsUsed;

            // Spell casting
            playerControls.PlayerSpellcasting.SpellDraw.performed += OnClickPerformed;
            playerControls.PlayerSpellcasting.SpellDraw.canceled += OnClickCanceled;
        }

        playerControls.Enable();
    }

    private void ReadCameraInput(InputAction.CallbackContext context)
    {
        Vector2 input = context.ReadValue<Vector2>();

        if (context.control.device is Gamepad)
        {
            stickInput = input;

            // A STICK THAT IS NOT TOUCHED ALSO SENDS INPUT, BUT THAT IS ALWAYS ZERO
            if (input != Vector2.zero) Utility_Keybinds.SetIsUsingController(true);
        }
        else
        {
            cameraInput = input;
        }
    }

    private void RememberWhichDeviceIsUsed(InputAction.CallbackContext context)
    {
        if (context.performed) Utility_Keybinds.SetIsUsingController(context.control.device is Gamepad);
    }

    // A STICK THAT IS HELD WHILE WE STOP LISTENING NEVER TELLS US IT WAS RELEASED, SO FORGET IT OR THE CAMERA KEEPS TURNING
    private void DisableControls()
    {
        playerControls.Disable();
        cameraInput = Vector2.zero;
        stickInput = Vector2.zero;
    }

    private void ApplyChosenKeys()
    {
        Utility_Keybinds.ApplyTo(playerControls);
    }

    // A CONTROLLER KEEPS RUMBLING UNTIL IT IS TOLD TO STOP, EVEN AFTER THE GAME CLOSES
    private void OnDisable()
    {
        StopRumble();
    }

    private void OnDestroy()
    {
        // IF WE DESTROY THIS OBJECT, UNSUBSCRIBE FROM THIS EVENT
        SceneManager.activeSceneChanged -= SceneManager_activeSceneChanged;
        Utility_Keybinds.OnKeybindsChanged -= ApplyChosenKeys;
    }

    private void OnApplicationFocus(bool focus)
    {
        if (enabled)
        {
            if (focus)
            {
                playerControls.Enable();

                // ENABLE() TURNS ON EVERY ACTION MAP, SO KEEP ACTIONS OFF IF THE ESCAPE MENU IS STILL OPEN
                if (EscapeMenuManager.instance != null && EscapeMenuManager.instance.escapeMenu.activeSelf)
                {
                    SetPlayerActionsEnabled(false);
                }
            }
            else
            {
                DisableControls();
                StopRumble();
            }
        }
    }

    // RUMBLES THE CONTROLLER, IF THAT IS WHAT WE ARE PLAYING WITH. THE STRENGTH GOES FROM 0 (NOTHING) TO 1 (THE HARDEST HIT)
    public void Rumble(float strength)
    {
        if (!Utility_Settings.IsControllerRumbleOn) return;
        if (!Utility_Keybinds.IsUsingController || Gamepad.current == null || !Application.isFocused) return;

        strength = Mathf.Clamp01(strength * rumbleMultiplier);

        // A WEAK HIT DOES NOT CUT OFF THE RUMBLE OF A STRONGER ONE
        if (strength <= 0 || (rumblingGamepad != null && strength < rumbleStrength)) return;

        // WE MIGHT HAVE PICKED UP ANOTHER CONTROLLER IN THE MEANTIME
        if (rumblingGamepad != Gamepad.current) StopRumble();

        rumblingGamepad = Gamepad.current;
        rumbleStrength = strength;
        rumbleTimer = Mathf.Lerp(minimumRumbleTime, maximumRumbleTime, strength);

        // THE FIRST MOTOR GIVES A DEEP, HEAVY RUMBLE AND THE SECOND ONE A LIGHT BUZZ. MOST CONTROLLERS BARELY MOVE BELOW 0.25
        float motorSpeed = Mathf.Lerp(0.25f, 1, strength);
        rumblingGamepad.SetMotorSpeeds(motorSpeed, motorSpeed * 0.5f);
    }

    private void HandleRumble()
    {
        if (rumblingGamepad == null) return;

        rumbleTimer -= Time.deltaTime;

        if (rumbleTimer <= 0)
        {
            StopRumble();
        }
    }

    private void StopRumble()
    {
        if (rumblingGamepad == null) return;

        // IT COULD HAVE BEEN UNPLUGGED WHILE IT RUMBLED
        if (rumblingGamepad.added)
        {
            rumblingGamepad.SetMotorSpeeds(0, 0);
        }

        rumblingGamepad = null;
    }

    private void Update()
    {
        HandleRumble();
        HandleAllInputs();

    }


    private void HandleAllInputs()
    {
        HandleEscapeMenu();
        HandleLockOnInput();
        HandleLockOnSwitchTargetInput();
        HandlePlayerMovementInput();
        HandleCameraMovementInput();
        HandleDodgeInput();
        HandleSprintInput();
        HandleJumpInput();
        // Actions
        HandleDanceInput();
        HandleRevivalInput();
        HandleActionInputs();
        HandleInteractionInput();

        if(player.characterSpellManager.inDrawingMode)
        {
            mainHandChargeAttackInput = false;
            mainHandHeavyAttackInput = false;
            mainHandAttackInput = false;
        } 
        else
        {
            // Attack Inputs
            HandleMouseAttackInput();
            HandleOffHandActionInput();
            
            if (player.playerInventoryManager.currentMainHandWeapon.weaponType == WeaponType.Staff || player.playerInventoryManager.currentMainHandWeapon.weaponType == WeaponType.Wand)
            {
                // A STAFF OR WAND HAS NO HEAVY ATTACK. FORGET THE INPUT, OR IT WOULD HAPPEN AS SOON AS WE SWITCH TO ANOTHER WEAPON
                mainHandHeavyAttackInput = false;
            }
            else
            {
                HandleMouseHeavyAttackInput();
                HandleMouseChargeAttackInput();
            }
            
            HandleQuedInputs();
        }

    }

    // LOCK ON
    private void HandleLockOnInput()
    {
        // CHECK FOR DEAD TARGET
        if (player.playerNetworkManager.isLockedOn.Value)
        {
            TutorialManager.instance.TurnTutorialOn(TutorialType.LockOn);

            // IF OUR TARGET WAS DESPAWNED (E.G. ENEMIES WERE RESET), UNLOCK BEFORE WE TRY TO READ ANYTHING FROM IT
            if (player.playerCombatManager.currentTarget == null)
            {
                player.playerNetworkManager.isLockedOn.Value = false;
            }
            else if (player.playerCombatManager.currentTarget.isDead.Value)
            {
                // THIS ASSURES US THAT THE COROUTINE NEVER RUNS MULTIPLE TIMES OVERLAPPING ITSELF
                if (lockOnCoroutine != null)
                {
                    StopCoroutine(lockOnCoroutine);
                }

                // ATTEMPT TO FIND NEW TARGET
                lockOnCoroutine = StartCoroutine(PlayerCamera.instance.WaitThenFindNewTarget());
            }
        }


        if (lockOnInput && player.playerNetworkManager.isLockedOn.Value)
        {
            // DISABLE LOCK ON   
            lockOnInput = false;
            player.playerCombatManager.SetTarget(null);
            PlayerCamera.instance.ClearLockOnTargets();
            player.playerNetworkManager.isLockedOn.Value = false;
            TutorialManager.instance.TurnTutorialOn(TutorialType.Melee);
            return;
        }

        if (lockOnInput && !player.playerNetworkManager.isLockedOn.Value)
        {
            // ENABLE LOCK ON   
            lockOnInput = false;
            // TODO IF WE ARE AIMING USING RANGED WEAPONS RETURN (DO NOT ALLOW LOCK ON WHILST AIMING)

            PlayerCamera.instance.HandleLocatingLockOnTarget();

            if (PlayerCamera.instance.nearestLockOnTarget != null)
            {
                // SET THE TARGET AS OUR CURRENT TARGET
                player.playerCombatManager.SetTarget(PlayerCamera.instance.nearestLockOnTarget);
                player.playerNetworkManager.isLockedOn.Value = true;
            }
        }
    }

    private void HandleLockOnSwitchTargetInput()
    {
        // KNOWN BUG!!!
        // If you keep switching left and right target the list of available targets grow without limit. It has no functional error but should be fixed.
        if (lockOnLeftInput)
        {
            lockOnLeftInput = false;

            if (player.playerNetworkManager.isLockedOn.Value)
            {
                PlayerCamera.instance.HandleLocatingLockOnTarget();
                
                if (PlayerCamera.instance.leftLockOnTarget != null)
                {
                    player.playerCombatManager.SetTarget(PlayerCamera.instance.leftLockOnTarget);
                }
            }
        }

        if (lockOnRightInput)
        {
            lockOnRightInput = false;

            if (player.playerNetworkManager.isLockedOn.Value)
            {
                PlayerCamera.instance.HandleLocatingLockOnTarget();

                if (PlayerCamera.instance.rightLockOnTarget != null)
                {
                    player.playerCombatManager.SetTarget(PlayerCamera.instance.rightLockOnTarget);
                }
            }
        }
    }

    // MOVEMENT SECTION
    private void HandlePlayerMovementInput()
    {
        verticalInput = movementInput.y;
        horizontalInput = movementInput.x;

        // THE STICK THAT MOVES US ALSO MOVES THROUGH THE MENUS, SO DO NOT WALK AROUND (OR OFF A CLIFF) WHILE CHOOSING SOMETHING THERE
        if (Utility_Keybinds.IsUsingController && IsMenuOpen())
        {
            verticalInput = 0;
            horizontalInput = 0;
        }

        moveAmount = Mathf.Clamp01(Mathf.Abs(verticalInput) + Mathf.Abs(horizontalInput));

        // WE CLAMP THE VALUES, SO THEY ARE 0, 0.5 or 1 (OPTIONAL)
        if (moveAmount <= 0.5 && moveAmount > 0)
        {
            moveAmount = 0.5f;
        }
        else if (moveAmount > 0.5 && moveAmount <= 1)
        {
            moveAmount = 1;
        }

        if (player == null) return;

        if(moveAmount != 0)
        {
            player.playerNetworkManager.isMoving.Value = true;
        } 
        else
        {
            player.playerNetworkManager.isMoving.Value = false;
        }

        // IF WE ARE NOT LOCKED ON OR BLOCKING, WE ALWAYS FACE THE WAY WE MOVE, SO ONLY USE THE MOVE AMOUNT

        if ((!player.playerNetworkManager.isLockedOn.Value && !player.playerNetworkManager.isBlocking.Value) || player.playerLocomotionManager.isRolling || player.playerNetworkManager.isSprinting.Value)
        {
            player.playerAnimatorManager.UpdateAnimatorMovementParameters(0, moveAmount, player.playerNetworkManager.isSprinting.Value);
        }
        else
        {
            player.playerAnimatorManager.UpdateAnimatorMovementParameters(horizontalInput, verticalInput, player.playerNetworkManager.isSprinting.Value);
        }
        //player.playerAnimatorManager.UpdateAnimatorMovementParameters(0, moveAmount, player.playerNetworkManager.isSprinting.Value);
    }

    private void HandleCameraMovementInput()
    {
        if (player.characterSpellManager.inDrawingMode)
        {
            cameraVerticalInput = 0;
            cameraHorizontalInput = 0;
            cameraStickInput = Vector2.zero;
        }
        else
        {
            cameraVerticalInput = cameraInput.y;
            cameraHorizontalInput = cameraInput.x;
            // A CONTROLLER THAT IS UNPLUGGED WHILE ITS STICK IS HELD NEVER TELLS US THE STICK WAS RELEASED
            cameraStickInput = Gamepad.current != null ? stickInput : Vector2.zero;
        }

    }

    private bool IsMenuOpen()
    {
        return (EscapeMenuManager.instance != null && EscapeMenuManager.instance.escapeMenu.activeSelf)
            || (SettingsMenuManager.instance != null && SettingsMenuManager.instance.settingsMenu.activeSelf);
    }

    // ACTIONS SECTION
    private void HandleDodgeInput()
    {
        if (dodgeInput)
        {
            dodgeInput = false;
            player.playerLocomotionManager.AttemptToPerformDodge();
        }
    }

    private void HandleSprintInput()
    {
        if (sprint_Input)
        {
            player.playerLocomotionManager.HandleSprinting();
        }
        else
        {
            player.playerNetworkManager.isSprinting.Value = false;
        }
    }

    private void HandleJumpInput()
    {
        if (jumpInput)
        {
            jumpInput = false;

            // IF WE HAVE A UI WINDOW OPEN, SIMPLY RETURN WITHOUT DOING ANYTHING

            // ATTEMP TO PERFORM JUMP
            player.playerLocomotionManager.AttemptToPerformJump();

        }
    }

    private void HandleDanceInput()
    {
        if (danceInput)
        {
            danceInput = false;
            player.playerLocomotionManager.AttemptToPerformDance();
        }
    }

    private void HandleRevivalInput()
    {
        if (revivalInput)
        {
            revivalInput = false;

            // DEBUG ONLY: AN INSTANT REVIVE SKIPS THE RESPAWN AT THE SITE OF GRACE, SO IT ONLY WORKS IN THE EDITOR AND IN DEVELOPMENT BUILDS
            if (!Debug.isDebugBuild) return;

            player.playerLocomotionManager.AttemptToRevive();

        }
    }

    private void HandleActionInputs()
    {
        // 1
        if (actionNumber1Input)
        {
            actionNumber1Input = false;
            player.playerEquipmentManager.SwitchOffHandWeapon();
        }
        // 2
        if (actionNumber2Input)
        {
            actionNumber2Input = false;
            player.playerEquipmentManager.SwitchMainHandWeapon();
        }
        // 3
        if (actionNumber3Input)
        {
            actionNumber3Input = false;
        }
        // 4
        if (actionNumber4Input)
        {
            actionNumber4Input = false;
        }
        // 5
        if (actionNumber5Input)
        {
            actionNumber5Input = false;
        }
        // 6
        if (actionNumber6Input)
        {
            actionNumber6Input = false;
        }
        // 7
        if (actionNumber7Input)
        {
            actionNumber7Input = false;
        }
        // 8
        if (actionNumber8Input)
        {
            actionNumber8Input = false;
        }
        // 9
        if (actionNumber9Input)
        {
            actionNumber9Input = false;
        }
    }

    //// UI Button Inputs ////
    private void HandleEscapeMenu()
    {
        // TODO NOT IMPLEMENTED CORRECTLY WITH MULTIPLAYER 
        //return;
        if (escapeMenuInput && WorldSaveGameManager.instance.GetWorldSceneIndex() != 0) // Index 0 is Main Menu
        {
            escapeMenuInput = false;

            // THE SETTINGS MENU LIES ON TOP OF THE ESCAPE MENU, SO ESCAPE IS FOR THE SETTINGS MENU FIRST
            if (SettingsMenuManager.instance != null && SettingsMenuManager.instance.IsUsingEscape()) return;

            EscapeMenuManager.instance.DecideOpenOrCloseEscapeMenu();
        }
    }

    public void HandleDanceInputButton()
    {
        danceInput = true;
        HandleDanceInput();
    }

    public void HandleReviveInputButton()
    {
        revivalInput = true;
        HandleRevivalInput();
    }

    // Action Buttons
    public void HandleAction1InputButton()
    {
        actionNumber1Input = true;
        HandleActionInputs();
    }

    public void HandleAction2InputButton()
    {
        actionNumber2Input = true;
        HandleActionInputs();
    }

    public void HandleAction3InputButton()
    {
        actionNumber3Input = true;
        HandleActionInputs();
    }

    public void HandleAction4InputButton()
    {
        actionNumber4Input = true;
        HandleActionInputs();
    }

    public void HandleAction5InputButton()
    {
        actionNumber5Input = true;
        HandleActionInputs();
    }

    public void HandleAction6InputButton()
    {
        actionNumber6Input = true;
        HandleActionInputs();
    }

    public void HandleAction7InputButton()
    {
        actionNumber7Input = true;
        HandleActionInputs();
    }

    public void HandleAction8InputButton()
    {
        actionNumber8Input = true;
        HandleActionInputs();
    }

    public void HandleAction9InputButton()
    {
        actionNumber9Input = true;
        HandleActionInputs();
    }

    public void HandleInteractionInput()
    {
        if (interactionInput)
        {
            interactionInput = false;

            player.playerInteractionManager.Interact();
        }
    }

    //// Attack Inputs ////
    private void HandleMouseAttackInput()
    {
        // LEFT MOUSE CLICK BY DEFAULT
        if (mainHandAttackInput)
        {
            mainHandAttackInput = false;
            // TODO: IF WE HAVE A UI WINDOW OPEN, RETURN AND DO NOTHING

            player.playerNetworkManager.SetCharacterActionHand(true);
            // TODO: IF WE ARE TWO HANDING THE WEAPON, USE THE TWO HANDED ACTION

            player.playerCombatManager.PerformWeaponBasedAction(player.playerInventoryManager.currentMainHandWeapon.oneHandMainHandMouseAttack, player.playerInventoryManager.currentMainHandWeapon);
        }
    }

    private void HandleOffHandActionInput()
    {
        // BY DEFAULT RIGHT MOUSE CLICK (WITH SOMETHING IN OUR OFF HAND) OR B
        if (offHandActionInput)
        {
            offHandActionInput = false;
            // TODO: IF WE HAVE A UI WINDOW OPEN, RETURN AND DO NOTHING

            player.playerNetworkManager.SetCharacterActionHand(false);
            // TODO: IF WE ARE TWO HANDING THE WEAPON, USE THE TWO HANDED ACTION

            player.playerCombatManager.PerformWeaponBasedAction(player.playerInventoryManager.currentOffHandWeapon.oneHandOffHandMouseAction, player.playerInventoryManager.currentOffHandWeapon);
        }
    }

    private void HandleMouseHeavyAttackInput()
    {
        // BY DEFAULT CTRL + LEFT MOUSE CLICK, OR RIGHT MOUSE CLICK WITH AN EMPTY OFF HAND
        if (mainHandHeavyAttackInput)
        {
            mainHandHeavyAttackInput = false;
            // TODO: IF WE HAVE A UI WINDOW OPEN, RETURN AND DO NOTHING
            player.playerNetworkManager.SetCharacterActionHand(true);
            // TODO: IF WE ARE TWO HANDING THE WEAPON, USE THE TWO HANDED ACTION

            player.playerCombatManager.PerformWeaponBasedAction(player.playerInventoryManager.currentMainHandWeapon.oneHandHeavyMainHandMouseAttack, player.playerInventoryManager.currentMainHandWeapon);
        }
    }

    private void HandleMouseChargeAttackInput()
    {
        if (player.isPerformingAction)
        {
            if (player.playerNetworkManager.isUsingMainHand.Value)
            {
                player.playerNetworkManager.isChargingMainHandAttack.Value = mainHandChargeAttackInput;
            }
        }
    }

    // BLOCK, HEAVY ATTACK AND DRAWING RUNES CAN SHARE A KEY (THE RIGHT MOUSE BUTTON BY DEFAULT). THEN OUR WEAPONS DECIDE WHAT IT DOES:
    // IT BLOCKS WHEN OUR OFF HAND HOLDS SOMETHING, LIKE A SHIELD OR A SECOND SWORD, AND IS OUR HEAVY ATTACK WHEN THE OFF HAND IS EMPTY.
    // WITH A STAFF OR WAND IN OUR MAIN HAND IT DRAWS RUNES (SEE "OnClickPerformed")
    private bool DoesSharedKeyBlock()
    {
        if (player == null || IsHoldingStaffOrWand()) return false;

        WeaponItems offHandWeapon = player.playerInventoryManager.currentOffHandWeapon;

        return offHandWeapon != null && offHandWeapon.weaponType != WeaponType.Unarmed;
    }

    private bool IsHoldingStaffOrWand()
    {
        if (player == null) return false;

        WeaponItems mainHandWeapon = player.playerInventoryManager.currentMainHandWeapon;

        return mainHandWeapon != null && (mainHandWeapon.weaponType == WeaponType.Staff || mainHandWeapon.weaponType == WeaponType.Wand);
    }

    // A KEY THAT IS ONLY FOR BLOCKING ALWAYS BLOCKS
    private bool IsBlockKeyBlocking(InputAction.CallbackContext context)
    {
        if (Utility_Keybinds.IsKeyOf(Keybind.HeavyAttack, context.control)) return DoesSharedKeyBlock();

        if (Utility_Keybinds.IsKeyOf(Keybind.DrawRune, context.control)) return !IsHoldingStaffOrWand();

        return true;
    }

    // A KEY PRESS THAT BLOCKS SHOULD NOT ALSO START OR CHARGE A HEAVY ATTACK
    private bool IsHeavyAttackKeyBlocking(InputAction.CallbackContext context)
    {
        return Utility_Keybinds.IsKeyOf(Keybind.Block, context.control) && DoesSharedKeyBlock();
    }

    private void QueInput(ref bool quedInput)   //  PASSING A REFERENCE MEANS WE PASS A SPECIFIC BOOL, AND NOT THE VALUE OF THAT BOOL (TRUE OR FALSE)
    {
        //  RESET ALL QUED INPUTS SO ONLY ONE CAN QUE AT A TIME
        que_RB_Input = false;
        que_RT_Input = false;
        que_Dodge_Input = false;
        //que_LB_Input = false;
        //que_LT_Input = false;

        //  CHECK FOR UI WINDOW BEING OPEN, IF ITS OPEN RETURN

        // DODGE IS QUED FROM ITS INPUT CALLBACK, WHICH CAN FIRE BEFORE OUR PLAYER HAS SPAWNED
        if (player == null) return;

        if (player.isPerformingAction || player.playerNetworkManager.isJumping.Value)
        {
            quedInput = true;
            que_Input_Timer = default_Que_Input_Time;
            input_Que_Is_Active = true;
        }
    }

    private void ProcessQuedInput()
    {
        if (player.isDead.Value)
            return;

        // ONLY TRY A QUED ATTACK ONCE, AT THE FIRST MOMENT IT CAN START. WE USED TO TRY IT EVERY FRAME, AND EVERY TRY IS SENT OVER THE NETWORK
        if (que_RB_Input && CanQuedAttackStart(true))
        {
            que_RB_Input = false;
            mainHandAttackInput = true;
        }

        if (que_RT_Input && CanQuedAttackStart(false))
        {
            que_RT_Input = false;
            mainHandHeavyAttackInput = true;
        }

        // UNLIKE ATTACKS (WHICH CAN COMBO DURING AN ACTION), A DODGE CAN ONLY START ONCE THE CURRENT ACTION IS OVER, SO WE TRY IT ONCE AT THAT MOMENT
        if (que_Dodge_Input && !player.isPerformingAction && !player.playerNetworkManager.isJumping.Value)
        {
            que_Dodge_Input = false;
            dodgeInput = true;
        }
    }

    private bool CanQuedAttackStart(bool isLightAttack)
    {
        if (!player.isPerformingAction)
        {
            return player.characterLocomotionManager.isGrounded && !player.playerNetworkManager.isJumping.Value;
        }

        // WE ARE STILL BUSY, BUT THIS IS THE PART OF AN ATTACK THAT WE CAN COMBO FROM
        if (player.playerCombatManager.canComboWithWeapon) return true;

        // ONLY THE LIGHT ATTACK OF MELEE WEAPONS CAN INTERRUPT THE END OF A ROLL OR BACKSTEP
        return isLightAttack
            && player.playerInventoryManager.currentMainHandWeapon.oneHandMainHandMouseAttack is LightAttackWeaponItemAction
            && (player.playerCombatManager.canPerformRollingAttack || player.playerCombatManager.canPerformBackstepAttack);
    }

    private void HandleQuedInputs()
    {
        if (input_Que_Is_Active)
        {
            //  WHILE THE TIMER IS ABOVE 0, KEEP ATTEMPTING TO PRESS THE INPUT
            if (que_Input_Timer > 0)
            {
                // OUR ATTACK IS PAUSED DURING A HIT STOP, SO PAUSE THIS TOO. OTHERWISE A COMBO PRESSED JUST AS WE HIT COULD RUN OUT OF TIME
                if (!player.characterAnimatorManager.isInHitStop)
                {
                    que_Input_Timer -= Time.deltaTime;
                }

                ProcessQuedInput();
            }
            else
            {
                //  RESET ALL QUED INPUTS
                que_RB_Input = false;
                que_RT_Input = false;
                que_Dodge_Input = false;

                input_Que_Is_Active = false;
                que_Input_Timer = 0;
            }
        }
    }


    

    private void OnClickPerformed(InputAction.CallbackContext context)
    {
        if (player.playerInventoryManager.currentMainHandWeapon.weaponType != WeaponType.Staff && player.playerInventoryManager.currentMainHandWeapon.weaponType != WeaponType.Wand)
        {
            return;
        }
        StartDrawing();
        
    }

    private void OnClickCanceled(InputAction.CallbackContext context)
    {
        if (isDrawing)
        {
            StopDrawing();
        }
    }

    private void StartDrawing()
    {
        Cursor.lockState = CursorLockMode.Confined;
        uiDrawingObject.shouldDraw = true;
        player.characterSpellManager.inDrawingMode = true;
        isDrawing = true;
        doneDrawing = false;
    }

    private void StopDrawing()
    {

        uiDrawingObject.shouldDraw = false;
        uiDrawingObject.ClearDrawing();
        player.characterSpellManager.inDrawingMode = false;
        isDrawing = false;
        doneDrawing = true;
        Cursor.lockState = CursorLockMode.Locked;
    }

    



}
