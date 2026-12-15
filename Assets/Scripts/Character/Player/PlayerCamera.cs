using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// RUNS BEFORE OTHER SCRIPTS, SO THEY NEVER SEE THE CAMERA WHILE IT IS SHAKEN (SEE "Update")
[DefaultExecutionOrder(-100)]
public class PlayerCamera : MonoBehaviour
{
    public static PlayerCamera instance;
    public PlayerManager player;
    public Camera cameraObject;
    [SerializeField] Transform cameraPivotTransform;

    [Header("Camera Settings")]
    [SerializeField] float cameraSmoothSpeed = 1; // THE BIGGER THIS NUMBER, THE LONGER FOR THE CAMERA TO REACH ITS POSITION DURING MOVEMENT
    [SerializeField] float leftAndRightRotationSpeed = 100;
    [SerializeField] float upAndDownRotationSpeed = 100;
    [Tooltip("Degrees per second while the camera stick of a controller is pushed all the way")]
    [SerializeField] float stickLeftAndRightRotationSpeed = 180;
    [SerializeField] float stickUpAndDownRotationSpeed = 120;
    [SerializeField] float minimumPivot = -40;
    [SerializeField] float maximumPivot = 60;
    [SerializeField] float cameraCollisionRadius = 0.2f;
    [SerializeField] LayerMask collideWithLayers;

    [Header("Camera Values")]
    private Vector3 cameraVelocity;
    private Vector3 cameraObjectPosition; // USED FOR CAMERA COLLISIONS (MOVES THE CAMERA OBJECT TO THIS POSITION UPON COLLIDING)
    [SerializeField] float leftAndRightLookAngle;
    [SerializeField] float upAndDownLookAngle;
    private float cameraZPosition; // VALUE USED FOR CAMERA COLLISIONS
    private float targetCameraZPosition; // VALUE USED FOR CAMERA COLLISIONS

    [Header("LOCK ON")]
    [SerializeField] float lockOnRadius = 20;
    [SerializeField] float minimumViewableAngle = -50;
    [SerializeField] float maximumViewableAngle = 50;
    [SerializeField] float lockOnTargetFollowSpeed = 0.2f;
    [SerializeField] float setCameraHeightSpeed = 1;
    [SerializeField] float unlockedCameraHeight = 1.65f;
    [SerializeField] float lockedCameraHeight = 2.0f;
    private Coroutine cameraLockOnHeightCoroutine;
    [SerializeField] List<CharacterManager> availableTargets = new List<CharacterManager>();
    public CharacterManager nearestLockOnTarget;
    public CharacterManager leftLockOnTarget;
    public CharacterManager rightLockOnTarget;


    [Header("Zoom Values")]
    public float zoomSpeed = 5f;
    public float minZoom = 20f;
    public float maxZoom = 60f;
    private float targetZoom;

    [Header("Camera Shake")]
    [Tooltip("How far the camera turns when the hardest hit lands, in degrees. Weaker hits shake it less. Set to 0 to turn camera shake off")]
    [SerializeField] float maximumShakeAngle = 1.5f;
    [Tooltip("How long the camera shakes after the weakest hit, in seconds")]
    [SerializeField] float minimumShakeTime = 0.2f;
    [Tooltip("How long the camera shakes after the hardest hit, in seconds")]
    [SerializeField] float maximumShakeTime = 0.4f;
    [Tooltip("How many times the camera moves back and forth each second while it shakes")]
    [SerializeField] float shakesPerSecond = 12;
    private Quaternion unshakenCameraRotation;
    private Vector3 shakeDirection;
    private float shakeStrength = 0;
    private float shakeDuration = 0;
    private float shakeTimer = 0; // HOW LONG WE HAVE BEEN SHAKING

    // THE SPEEDS AND SMOOTHING FACTORS ABOVE WERE TUNED AT 60 FPS. WE SCALE BY THIS SO THE CAMERA FEELS THE SAME AT EVERY FRAME RATE
    private const float tunedFrameRate = 60f;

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
        cameraZPosition = cameraObject.transform.localPosition.z;
        unshakenCameraRotation = cameraObject.transform.localRotation;
        targetZoom = 4;
    }

    private void Update()
    {
        // THE SHAKE IS ONLY FOR OUR EYES. WE TAKE IT OFF AGAIN BEFORE ANYTHING USES THE CAMERA TO AIM A SPELL OR TO DECIDE WHICH WAY WE WALK
        cameraObject.transform.localRotation = unshakenCameraRotation;
    }

    public void HandleAllCameraActions()
    {
        if (player != null)
        {
            HandleFollowTarget();
            HandleRotations();
            HandleCollisions();
            HandlePlayerZoom();
            HandleShake();
        }
    }

    // SHAKES THE CAMERA. THE STRENGTH GOES FROM 0 (NOTHING) TO 1 (THE HARDEST HIT)
    public void Shake(float strength)
    {
        if (!Utility_Settings.IsCameraShakeOn) return;

        strength = Mathf.Clamp01(strength);

        // A WEAK HIT DOES NOT CUT OFF THE SHAKE OF A STRONGER ONE. WE ALSO DO NOT ADD THEM UP, SO HITTING A GROUP DOES NOT MAKE THE CAMERA GO WILD
        if (strength <= GetCurrentShakeStrength()) return;

        shakeStrength = strength;
        shakeDuration = Mathf.Lerp(minimumShakeTime, maximumShakeTime, strength);
        shakeTimer = 0;

        // A RANDOM DIRECTION (UP/DOWN AND LEFT/RIGHT), PLUS A BIT OF TILT, SO IT IS NOT THE SAME EVERY TIME
        float angle = Random.Range(0, 2 * Mathf.PI);
        float tilt = Random.value < 0.5f ? -0.5f : 0.5f;
        shakeDirection = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), tilt);
    }

    // FADES OUT TO 0, FAST AT FIRST
    private float GetCurrentShakeStrength()
    {
        if (shakeTimer >= shakeDuration) return 0;

        float timeLeft = 1 - shakeTimer / shakeDuration;

        return shakeStrength * timeLeft * timeLeft;
    }

    private void HandleShake()
    {
        float currentStrength = GetCurrentShakeStrength();

        if (currentStrength <= 0) return;

        // STARTS AT ITS FURTHEST POINT, SO THE CAMERA JOLTS IN THE SAME FRAME THE HIT LANDS. WE ONLY TURN THE CAMERA, SO IT NEVER MOVES INTO A WALL
        float swing = Mathf.Cos(shakeTimer * shakesPerSecond * 2 * Mathf.PI);
        Vector3 shakeAngles = shakeDirection * (maximumShakeAngle * currentStrength * swing);
        cameraObject.transform.localRotation = unshakenCameraRotation * Quaternion.Euler(shakeAngles);

        shakeTimer += Time.deltaTime;
    }

    private void HandleFollowTarget()
    {
        // SMOOTH TIME IS IN SECONDS, SO IT MUST NOT SHRINK WITH DELTA TIME (THAT MADE THE CAMERA CATCH UP FASTER AT HIGH FPS)
        Vector3 targetCameraPosition = Vector3.SmoothDamp(transform.position, player.transform.position, ref cameraVelocity, cameraSmoothSpeed / tunedFrameRate);
        transform.position = targetCameraPosition;
    }

    private void HandlePlayerZoom()
    {
        // THE MOUSE WHEEL SCROLLS THROUGH THE KEYBINDS WHILE THE SETTINGS MENU IS OPEN
        if (SettingsMenuManager.instance != null && SettingsMenuManager.instance.settingsMenu.activeSelf) return;

        // THE INPUT SYSTEM GIVES 120 PER NOTCH OF THE MOUSE WHEEL (ON WINDOWS), THE OLD "Mouse ScrollWheel" AXIS GAVE 0.1, SO WE SCALE IT TO KEEP THE SAME ZOOM SPEED
        float scrollWheelNotches = Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0;
        float scrollWheel = -scrollWheelNotches * 0.1f; // A minus in front since the standard input is reverse of what is expected from a zoom.

        // Adjust the target zoom based on scroll input
        targetZoom += scrollWheel * zoomSpeed;

        // Clamp the target zoom to the specified range
        targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);

        // Smoothly interpolate to the target zoom
        cameraZPosition = -targetZoom;
        
    }

    private void HandleRotations()
    {
        // IF LOCKED ON, FORCE ROTATION TOWARDS TARGET (THE TARGET CAN BE DESPAWNED WHILE WE ARE LOCKED ON, SO WE CHECK IT STILL EXISTS)
        if (player.playerNetworkManager.isLockedOn.Value && player.playerCombatManager.currentTarget != null)
        {
            // TURN THE PER-FRAME FOLLOW FACTOR INTO ONE THAT GIVES THE SAME RESULT PER SECOND AT ANY FRAME RATE
            float lockOnFollowFactor = GetFrameRateIndependentLerpFactor(lockOnTargetFollowSpeed);

            // THIS ROTATES THIS GAMEOBJECT
            Vector3 rotationDirection = player.playerCombatManager.currentTarget.characterCombatManager.lockOnTransform.position - transform.position;
            rotationDirection.Normalize();
            rotationDirection.y = 0;
            Quaternion targetRotation = Quaternion.LookRotation(rotationDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, lockOnFollowFactor);

            // THIS ROTATES THE PIVOT OBJECT
            rotationDirection = player.playerCombatManager.currentTarget.characterCombatManager.lockOnTransform.position - cameraPivotTransform.position;
            rotationDirection.Normalize();

            targetRotation = Quaternion.LookRotation(rotationDirection);
            cameraPivotTransform.transform.rotation = Quaternion.Slerp(cameraPivotTransform.rotation, targetRotation, lockOnFollowFactor);

            // SAVE OUR ROTATIONS TO OUR LOOK ANGLES, SO WHEN WE UNLOCK IT DOESNT SNAP TOO FAR AWAY
            // THE PITCH LIVES ON THE PIVOT, NOT ON THIS GAMEOBJECT (WHICH ONLY YAWS), AND EULER ANGLES ARE 0-360 SO WE CONVERT TO -180..180
            leftAndRightLookAngle = transform.eulerAngles.y;
            float pivotPitch = cameraPivotTransform.localEulerAngles.x;
            if (pivotPitch > 180)
                pivotPitch -= 360;
            upAndDownLookAngle = Mathf.Clamp(pivotPitch, minimumPivot, maximumPivot);
        }
        // ELSE ROTATE REGULARLY IF ESCAPE MENU IS NOT OPEN
        else if (!EscapeMenuManager.instance.escapeMenu.gameObject.activeSelf)
        {
            // MOUSE DELTA IS ALREADY "HOW FAR THE MOUSE MOVED THIS FRAME", SO WE DO NOT MULTIPLY BY DELTA TIME
            // (DOING SO MADE THE CAMERA TURN SLOWER THE HIGHER THE FRAME RATE)
            // ROTATE LEFT AND RIGHT BASED ON HORIZONTAL MOVEMENT OF THE MOUSE
            leftAndRightLookAngle += (PlayerInputManager.instance.cameraHorizontalInput * leftAndRightRotationSpeed) / tunedFrameRate;
            // ROTATE UP AND DOWN BASED ON VERTICAL MOVEMENT OF THE MOUSE
            upAndDownLookAngle -= (PlayerInputManager.instance.cameraVerticalInput * upAndDownRotationSpeed) / tunedFrameRate;

            // THE STICK OF A CONTROLLER IS A SPEED, SO THAT ONE WE DO MULTIPLY BY DELTA TIME. SMALL PUSHES TURN EXTRA SLOWLY, WHICH MAKES AIMING EASIER
            Vector2 cameraStickInput = PlayerInputManager.instance.cameraStickInput * PlayerInputManager.instance.cameraStickInput.magnitude;
            leftAndRightLookAngle += cameraStickInput.x * stickLeftAndRightRotationSpeed * Time.deltaTime;
            upAndDownLookAngle -= cameraStickInput.y * stickUpAndDownRotationSpeed * Time.deltaTime;

            // CLAMP THE UP AND DOWN LOOK ANGLE BETWEEN A MIN AND MAX VALUE
            upAndDownLookAngle = Mathf.Clamp(upAndDownLookAngle, minimumPivot, maximumPivot);

            Vector3 cameraRotation = Vector3.zero;
            Quaternion targetRotation;

            // ROTATE THIS GAMEOBJECT LEFT AND RIGHT
            cameraRotation.y = leftAndRightLookAngle;
            targetRotation = Quaternion.Euler(cameraRotation);
            transform.rotation = targetRotation;

            // ROTATE THE PIVOT GAMEOBJECT UP AND DOWN
            cameraRotation = Vector3.zero;
            cameraRotation.x = upAndDownLookAngle;
            targetRotation = Quaternion.Euler(cameraRotation);
            cameraPivotTransform.localRotation = targetRotation;
        }
    }

    private void HandleCollisions()
    {
        targetCameraZPosition = cameraZPosition;
        RaycastHit hit;
        Vector3 direction = cameraObject.transform.position - cameraPivotTransform.position;
        direction.Normalize();

        // WE CHECK IF THERE IS AN OBJECT IN FRONT OF THE CAMERA, FROM OUR DESIRED DIRECTION ^ (SEE ABOVE)
        if (Physics.SphereCast(cameraPivotTransform.position, cameraCollisionRadius, direction, out hit, Mathf.Abs(targetCameraZPosition), collideWithLayers))
        {
            // IF THERE IS, WE GET OUR DISTANCE FROM IT
            float distanceFromHitObject = Vector3.Distance(cameraPivotTransform.position, hit.point);
            // WE THEN EQUATE OUR TARGET Z POSITION TO THE FOLLOWING
            targetCameraZPosition = -(distanceFromHitObject - cameraCollisionRadius);
        }

        // IF OUR TARGET POSITION IS LESS THAN OUR COLLISION RADIUS, WE SUBTRACT OUR COLLITION RADIUS (MAKING IT SNAP BACK)
        if (Mathf.Abs(targetCameraZPosition) < cameraCollisionRadius)
        {
            targetCameraZPosition = -cameraCollisionRadius;
        }
        // WE APPLY OUR FINAL POSITION USING A LERP OF 0.2F PER FRAME (AT 60 FPS)
        cameraObjectPosition.z = Mathf.Lerp(cameraObject.transform.localPosition.z, targetCameraZPosition, GetFrameRateIndependentLerpFactor(0.2f));
        cameraObject.transform.localPosition = cameraObjectPosition;
    }

    // A LERP FACTOR LIKE 0.2 MEANS "MOVE 20% OF THE WAY EACH FRAME", SO IT MOVES FASTER AT HIGHER FRAME RATES.
    // THIS RETURNS THE FACTOR THAT COVERS THE SAME DISTANCE PER SECOND AS THE ORIGINAL VALUE DID AT 60 FPS.
    private float GetFrameRateIndependentLerpFactor(float factorPerFrameAt60)
    {
        return 1 - Mathf.Pow(1 - Mathf.Clamp01(factorPerFrameAt60), Time.deltaTime * tunedFrameRate);
    }

    public void HandleLocatingLockOnTarget()
    {
        float shortestDistance = Mathf.Infinity;                // WILL BE USED TO DETERMINE THE TARGET CLOSEST TO US
        float shortestDistanceOfRightTarget = Mathf.Infinity;   // WILL BE USED TO DETERMINE SHORTEST DISTANCE ON ONE AXIS TO THE RIGHT OF CURRENT TARGET (+)
        float shortestDistanceOfLeftTarget = -Mathf.Infinity;   // WILL BE USED TO DETERMINE SHORTEST DISTANCE ON ONE AXIS TO THE LEFT OF CURRENT TARGET (-)

        Collider[] colliders = Physics.OverlapSphere(player.transform.position, lockOnRadius, WorldUtilityManager.instance.GetCharacterLayers());
        
        for (int i = 0; i < colliders.Length; i++)
        {
            CharacterManager lockOnTarget = colliders[i].GetComponent<CharacterManager>();
            if (lockOnTarget != null)
            {
                // CHECK IF THEY ARE WITHIN OUR FIELD OF VIEW
                Vector3 lockOnTargetsDirection = lockOnTarget.transform.position - player.transform.position;
                float distanceFromTarget = Vector3.Distance(player.transform.position, lockOnTarget.transform.position);
                float viewableAngle = Vector3.Angle(lockOnTargetsDirection, cameraObject.transform.forward);

                // IF TARGET IS DEAD, CHECK THE NEXT POTENTIAL TARGET
                if (lockOnTarget.isDead.Value) continue;

                // IF TARGET IS US, CHECK THE NEXT POTENTIAL TARGET
                if (lockOnTarget.transform.root == player.transform.root) continue;

                // LASTLY IF THE TARGET IS OUTSIDE FIELD OF VIEW OR IS BLOCKED BY ENVIROMENT, CHECK NEXT POTENTIAL TARGET
                if (viewableAngle > minimumViewableAngle && viewableAngle < maximumViewableAngle)
                {
                    RaycastHit hit;

                    if (Physics.Linecast(player.playerCombatManager.lockOnTransform.position,
                        lockOnTarget.characterCombatManager.lockOnTransform.position, out hit,
                        WorldUtilityManager.instance.GetEnviromentalLayers()))
                    {
                        // WE HIT SOMETHING, WE CANNOT SEE OUR LOCK ON TARGET
                        continue;
                    }
                    else
                    {
                        // OTHERWISE ADD THEM TO POTENTIAL TARGETS LIST
                        availableTargets.Add(lockOnTarget);
                    }
                }
            }
        }

        // WE NOW SORT THROUGH OUR POTENTIAL TARGETS TO SEE WHICH ONE WE LOCK ONTO FIRST
        for (int k = 0; k < availableTargets.Count; k++)
        {
            if (availableTargets[k] != null)
            {
                float distanceFromTarget = Vector3.Distance(player.transform.position, availableTargets[k].transform.position);

                if (distanceFromTarget < shortestDistance)
                {
                    shortestDistance = distanceFromTarget;
                    nearestLockOnTarget = availableTargets[k];
                }
                
                // IF WE ARE ALREADY LOCKED ON WHEN SEARCHING FOR TARGETS, SEARCH OUR NEAREST LEFT/RIGHT TARGETS
                if (player.playerNetworkManager.isLockedOn.Value)
                {
                    Vector3 relativeEnemyPosition = player.transform.InverseTransformPoint(availableTargets[k].transform.position);

                    var distanceFromLeftTarget = relativeEnemyPosition.x;
                    var distanceFromRightTarget = relativeEnemyPosition.x;

                    if (availableTargets[k] == player.playerCombatManager.currentTarget) continue;

                    // CHECK THE LEFT SIDE FOR TARGETS
                    if (relativeEnemyPosition.x <= 0.00 && distanceFromLeftTarget > shortestDistanceOfLeftTarget)
                    {
                        shortestDistanceOfLeftTarget = distanceFromLeftTarget;
                        leftLockOnTarget = availableTargets[k];
                    }
                    // CHECK THE RIGHT SIDE FOR TARGETS
                    else if (relativeEnemyPosition.x >= 0.00 && distanceFromRightTarget < shortestDistanceOfRightTarget)
                    {
                        shortestDistanceOfRightTarget = distanceFromRightTarget;
                        rightLockOnTarget = availableTargets[k];
                    }
                }
            }
            else
            {
                ClearLockOnTargets();
                leftLockOnTarget = null;
                rightLockOnTarget = null;
                player.playerNetworkManager.isLockedOn.Value = false;
            }
        }
    }

    public void SetLockCameraHeight()
    {

        if (cameraLockOnHeightCoroutine != null)
        {
            StopCoroutine(cameraLockOnHeightCoroutine);
        }
        cameraLockOnHeightCoroutine = StartCoroutine(SetCameraHeight());
    }

    public void ClearLockOnTargets()
    {
        nearestLockOnTarget = null;
        availableTargets.Clear();
    }

    public IEnumerator WaitThenFindNewTarget()
    {
        while (player.isPerformingAction)
        {
            yield return null;
        }

        ClearLockOnTargets();
        HandleLocatingLockOnTarget();

        if (nearestLockOnTarget != null)
        {
            player.playerCombatManager.SetTarget(nearestLockOnTarget);
            player.playerNetworkManager.isLockedOn.Value = true;
        }
        else
        {
            player.playerNetworkManager.isLockedOn.Value = false;
        }

        yield return null;
    }

    private IEnumerator SetCameraHeight()
    {
        float duration = 1;
        float timer = 0;

        Vector3 velocity = Vector3.zero;
        Vector3 newLockedCameraHeight = new Vector3(cameraPivotTransform.transform.localPosition.x, lockedCameraHeight);
        Vector3 newUnlockedCameraHeight = new Vector3(cameraPivotTransform.transform.localPosition.x, unlockedCameraHeight);
        while (timer < duration)
        {
            timer += Time.deltaTime;

            if (player != null)
            {
                if (player.playerCombatManager.currentTarget != null)
                {
                    cameraPivotTransform.transform.localPosition = 
                        Vector3.SmoothDamp(cameraPivotTransform.transform.localPosition, newLockedCameraHeight, ref velocity, setCameraHeightSpeed);

                    // todo delete. This is not needed a rotation is handle in handleRotation if locked on...
                    //cameraPivotTransform.transform.localRotation = 
                    //    Quaternion.Slerp(cameraPivotTransform.transform.localRotation, Quaternion.Euler(0, 0, 0), lockOnTargetFollowSpeed);

                }
                else
                {
                    cameraPivotTransform.transform.localPosition = Vector3.SmoothDamp(cameraPivotTransform.transform.localPosition, newUnlockedCameraHeight, ref velocity, setCameraHeightSpeed);
                    cameraPivotTransform.transform.localRotation =
                        Quaternion.Slerp(cameraPivotTransform.transform.localRotation, Quaternion.Euler(0, 0, 0), lockOnTargetFollowSpeed);
                }
            }
            yield return null;
        }

        // FAIL SAVE, IF THE CAMERA DOES NOT GO BACK TO THE INTENDED HEIGHT DURING WHILE LOOP IT WILL BE SET AFTER THE LOOP, IT WILL BE NOTICABLE IF IT HAPPENS AS IT WILL SNAP INTO PLACE.
        if (player != null)
        {
            if (player.playerCombatManager.currentTarget != null)
            {
                cameraPivotTransform.transform.localPosition = newLockedCameraHeight;
                // todo delete. This is not needed a rotation is handle in handleRotation if locked on...
                //cameraPivotTransform.transform.localRotation = Quaternion.Euler(0, 0, 0); 
                
            }
            else
            {
                cameraPivotTransform.transform.localPosition = newUnlockedCameraHeight;
            }
        }

        yield return null;
    }
}
