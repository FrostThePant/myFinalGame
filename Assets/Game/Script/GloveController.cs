using System;
using System.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

public class GloveController : MonoBehaviour
{
    public static GloveController Instance { get; private set; }

    [Header("--- THAM CHIẾU VỊ TRÍ ---")]
    [SerializeField] private Transform tipTransform;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("--- TỐC ĐỘ XOAY GĂNG TAY ---")]
    [Tooltip("Thời gian chuyển giữa 2 hướng liền kề (45 độ) tính bằng giây. Mặc định khoảng 0.05 giây")]
    [SerializeField] private float stepTransitionTime = 0.05f;
    [Tooltip("Tốc độ xoay (độ/giây). Tự động tính = 45 / stepTransitionTime")]
    [SerializeField] private float rotateSpeed = 900f; 

    [Header("--- KÍCH THƯỚC HITBOX GĂNG TAY ---")]
    [Tooltip("Kích thước vùng hitbox va chạm của găng tay (World Units: X = bề rộng, Y = độ dày). Mặc định cũ là (2.5, 1.24), thu nhỏ xuống còn (1.5, 0.6)")]
    [SerializeField] private Vector2 gloveHitboxSize = new Vector2(1.5f, 0.6f);
    [Tooltip("Tự động đồng bộ kích thước hiển thị của thanh găng tay theo kích thước Hitbox")]
    [SerializeField] private bool syncVisualScale = true;

    [Header("--- DỮ LIỆU GĂNG & THỂ LỰC ---")]
    [SerializeField] private GloveData gloveData;
    [SerializeField] private StaminaManager staminaManager;

    [Header("--- ÂM THANH (FMOD) ---")]
    public FMODUnity.EventReference catHitSFX;
    public FMODUnity.EventReference catMissSFX;
    

    [Header("--- INPUT BUFFER (GAME TỐC ĐỘ CAO) ---")]
    [Tooltip("Khoảng thời gian (giây) nhận diện phím bấm sớm trước khi quái chạm ô Hitbox")]
    [SerializeField] private float inputBufferWindow = 0.15f;
    private float lastBufferTime = -1f;
    private LaneHitbox.LaneDirection lastBufferLane;

    [Header("--- GÓC 5 HƯỚNG ---")]
    [SerializeField] private float angleA = 70f;
    [SerializeField] private float angleQ = 35f;
    [SerializeField] private float angleW = 0f;
    [SerializeField] private float angleE = -35f;
    [SerializeField] private float angleD = -70f;

    public void SetAngles(float a, float q, float w, float e, float d)
    {
        angleA = a;
        angleQ = q;
        angleW = w;
        angleE = e;
        angleD = d;
    }

    private float currentTargetAngle = 0f;

    public enum GloveState { Ready, Holding }
    private GloveState currentState = GloveState.Ready;

    private Key currentHoldingKey = Key.None;
    private CatController currentTargetCat = null;

    public float CurrentTargetAngle => currentTargetAngle;
    public int GloveCA => gloveData != null ? gloveData.ControlAbility : 0;
    public Transform TipTransform => tipTransform;

    public void RefundStamina()
    {
        if (staminaManager != null)
        {
            float refund = gloveData != null ? gloveData.StaminaCostPerMove : 15f;
            staminaManager.RestoreStamina(refund);
        }
    }

    public void PlayHitSFX()
    {
        if (!catHitSFX.IsNull) FMODUnity.RuntimeManager.PlayOneShot(catHitSFX);
    }

    public void PlayMissSFX()
    {
        if (!catMissSFX.IsNull) FMODUnity.RuntimeManager.PlayOneShot(catMissSFX);
    }

    public bool IsHoldingTowardsCat(CatController cat)
    {
        if (cat == null) return false;
        if (currentState != GloveState.Holding || currentHoldingKey == Key.None) return false;
        Vector3 centerPos = playerTransform != null ? playerTransform.position : transform.position;
        return cat.IsGloveCoveringLane(currentTargetAngle, centerPos);
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(this);
            return;
        }

        UpdateRotateSpeed();

        if (tipTransform == null)
        {
            tipTransform = transform.Find("Tip");
        }

        if (playerTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerTransform = player.transform;
        }

        if (staminaManager == null)
        {
            staminaManager = FindFirstObjectByType<StaminaManager>();
        }

        EnsureHitboxManager();
    }

    private void OnValidate()
    {
        UpdateRotateSpeed();
        ApplyGloveHitboxSize();
    }

    private void UpdateRotateSpeed()
    {
        if (stepTransitionTime > 0.001f)
        {
            rotateSpeed = 45f / stepTransitionTime;
        }
    }

    private void EnsureHitboxManager()
    {
        if (HitboxManager.Instance == null && FindFirstObjectByType<HitboxManager>() == null)
        {
            GameObject hmGo = new GameObject("HitboxManager");
            hmGo.AddComponent<HitboxManager>();
        }
    }

    private void Start()
    {
        if (gloveData != null && spriteRenderer != null && gloveData.GloveSprite != null)
        {
            spriteRenderer.sprite = gloveData.GloveSprite;
        }
        ApplyGloveHitboxSize();
    }

    private void Update()
    {
        HandleInput();
        SmoothRotate();
    }

    private void LateUpdate()
    {
        if (playerTransform != null)
        {
            transform.position = playerTransform.position;
        }
    }

    public bool ConsumeBufferForLane(LaneHitbox.LaneDirection lane)
    {
        if (lastBufferLane == lane && (Time.time - lastBufferTime) <= inputBufferWindow)
        {
            lastBufferTime = -1f;
            return true;
        }
        return false;
    }

    private void HandleInput()
    {
        if (Keyboard.current == null) return;

        bool isPaused = Time.timeScale == 0f || (PauseManager.Instance != null && PauseManager.Instance.IsPaused);
        bool isMatchEnded = GameManager.Instance != null && GameManager.Instance.CurrentMatchState != GameManager.MatchState.Playing;
        if (isPaused || isMatchEnded)
        {
            if (currentHoldingKey != Key.None || currentState == GloveState.Holding)
            {
                ReleaseCurrentHold();
            }
            return;
        }

        if (staminaManager != null && staminaManager.IsExhausted)
        {
            if (currentHoldingKey != Key.None || currentState == GloveState.Holding)
            {
                ReleaseCurrentHold();
            }
            return;
        }

        var keyboard = Keyboard.current;
        CheckKeyPress(keyboard.aKey, Key.A, angleA, LaneHitbox.LaneDirection.Left);
        CheckKeyPress(keyboard.qKey, Key.Q, angleQ, LaneHitbox.LaneDirection.UpLeft);
        CheckKeyPress(keyboard.wKey, Key.W, angleW, LaneHitbox.LaneDirection.Up);
        CheckKeyPress(keyboard.eKey, Key.E, angleE, LaneHitbox.LaneDirection.UpRight);
        CheckKeyPress(keyboard.dKey, Key.D, angleD, LaneHitbox.LaneDirection.Right);

        UpdateHoldState(keyboard);
    }

    private void CheckKeyPress(UnityEngine.InputSystem.Controls.KeyControl keyControl, Key keyEnum, float targetAngle, LaneHitbox.LaneDirection laneDir)
    {
        if (keyControl.wasPressedThisFrame)
        {
            if (staminaManager.TryConsumeStamina(gloveData.StaminaCostPerMove))
            {
                if (currentHoldingKey != Key.None && currentHoldingKey != keyEnum)
                {
                    ReleaseCurrentHold();
                }

                currentTargetAngle = targetAngle;
                currentHoldingKey = keyEnum;

                lastBufferTime = Time.time;
                lastBufferLane = laneDir;

                if (HitboxManager.Instance != null)
                {
                    if (!HitboxManager.Instance.HandleLaneInput(laneDir))
                    {
                        PlayMissSFX();
                    }
                }
            }
        }
    }

    public void SetCurrentTargetCat(CatController cat)
    {
        if (currentTargetCat != null && currentTargetCat != cat)
        {
            currentTargetCat.OnCaptured -= HandleCatCaptured;
            currentTargetCat.OnReachedPlayer -= HandleCatReachedPlayer;
        }

        currentTargetCat = cat;

        if (currentTargetCat != null)
        {
            currentTargetCat.OnCaptured -= HandleCatCaptured;
            currentTargetCat.OnCaptured += HandleCatCaptured;
            currentTargetCat.OnReachedPlayer -= HandleCatReachedPlayer;
            currentTargetCat.OnReachedPlayer += HandleCatReachedPlayer;
        }
    }

    private void HandleCatReachedPlayer(CatController cat, CatData data)
    {
        if (currentTargetCat == cat)
        {
            currentTargetCat = null;
        }
        cat.OnReachedPlayer -= HandleCatReachedPlayer;
        if (staminaManager != null)
        {
            staminaManager.ResetSpentStamina();
        }
    }

    private void UpdateHoldState(Keyboard keyboard)
    {
        if (!IsAnyLaneKeyPressed(keyboard))
        {
            if (currentState == GloveState.Holding || currentHoldingKey != Key.None || (staminaManager != null && staminaManager.IsHolding))
            {
                ReleaseCurrentHold();
            }
            return;
        }

        if (currentHoldingKey == Key.None) return;

        var keyControl = keyboard[currentHoldingKey];
        if (keyControl == null || !keyControl.isPressed)
        {
            ReleaseCurrentHold();
            return;
        }

        if (staminaManager.ConsumeHoldingStamina(gloveData.StaminaCostPerSecHolding))
        {
            currentState = GloveState.Holding;

            if (currentTargetCat == null)
            {
                Vector3 centerPos = playerTransform != null ? playerTransform.position : transform.position;
                CatController[] allCats = FindObjectsByType<CatController>(FindObjectsSortMode.None);
                foreach (var c in allCats)
                {
                    if (c != null && c.Data != null && c.Data.InteractionType == InteractionType.Hold
                        && c.CurrentState == CatController.State.Moving
                        && !c.HasMissedHitbox && !c.HasHeadPassedGlove)
                    {
                        if (c.IsGloveCoveringLane(currentTargetAngle, centerPos))
                        {
                            if (c.IsHeadInGloveHitbox(tipTransform != null ? tipTransform.position : transform.position, 1.0f))
                            {
                                if (c.TryInteractWithGlove(gloveData.ControlAbility))
                                {
                                    SetCurrentTargetCat(c);
                                    break;
                                }
                            }
                        }
                    }
                }
            }

            if (currentTargetCat != null)
            {
                currentTargetCat.OnDirectionHold(Time.deltaTime);
            }
        }
        else
        {
            ReleaseCurrentHold();
        }
    }

    private bool IsAnyLaneKeyPressed(Keyboard keyboard)
    {
        if (keyboard == null) return false;
        return keyboard.aKey.isPressed || keyboard.qKey.isPressed ||
               keyboard.wKey.isPressed || keyboard.eKey.isPressed ||
               keyboard.dKey.isPressed;
    }

    public void ReleaseCurrentHold()
    {
        if (staminaManager != null)
        {
            staminaManager.StopHolding();
        }

        if (currentState == GloveState.Holding)
        {
            currentState = GloveState.Ready;
        }

        currentHoldingKey = Key.None;

        if (currentTargetCat != null && currentTargetCat.Data != null && currentTargetCat.Data.InteractionType == InteractionType.Hold)
        {
            currentTargetCat.OnHoldReleased();
            currentTargetCat = null;
        }
    }

    private void SmoothRotate()
    {
        Quaternion targetRotation = Quaternion.Euler(0, 0, currentTargetAngle);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotateSpeed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        CatController cat = other.GetComponent<CatController>();
        if (cat == null)
        {
            CatHeadHitbox head = other.GetComponent<CatHeadHitbox>();
            if (head != null) cat = head.OwnerCat;
        }

        if (cat != null)
        {
            Vector3 centerPos = playerTransform != null ? playerTransform.position : transform.position;

            if (!cat.CanInteractWithGlove(currentTargetAngle, centerPos))
            {
                return;
            }

            currentTargetCat = cat;
            bool isTimingHit = cat.IsHitboxHitSuccess;

            bool success = cat.TryInteractWithGlove(gloveData.ControlAbility, isTimingHit);
            if (success)
            {
                cat.OnCaptured -= HandleCatCaptured;
                cat.OnCaptured += HandleCatCaptured;

                PlayHitSFX();

                if (staminaManager != null && cat.Data != null &&
                    (cat.Data.InteractionType == InteractionType.Instant ||
                     (isTimingHit && cat.Data.InteractionType != InteractionType.Hold)))
                {
                    RefundStamina();
                }

                if (gloveData.TouchVFX != null)
                {
                    Instantiate(gloveData.TouchVFX, transform.position, Quaternion.identity);
                }
            }
        }
    }

    private void HandleCatCaptured(CatController cat, CatData data)
    {
        if (currentTargetCat == cat)
        {
            currentTargetCat = null;
        }
        cat.OnCaptured -= HandleCatCaptured;
        if (staminaManager != null)
        {
            staminaManager.ResetSpentStamina();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        CatController cat = other.GetComponent<CatController>();
        if (cat != null && cat == currentTargetCat)
        {
            if (cat.Data != null && cat.Data.InteractionType == InteractionType.Hold)
            {
                cat.OnHoldReleased();
                currentTargetCat = null;
            }
        }
    }

    public void ApplyGloveHitboxSize()
    {
        if (tipTransform == null)
        {
            tipTransform = transform.Find("Tip");
        }

        if (tipTransform != null)
        {
            if (syncVisualScale)
            {
                tipTransform.localScale = new Vector3(gloveHitboxSize.x, gloveHitboxSize.y, 1f);
                BoxCollider2D col = tipTransform.GetComponent<BoxCollider2D>();
                if (col != null)
                {
                    col.size = Vector2.one;
                }
            }
            else
            {
                BoxCollider2D col = tipTransform.GetComponent<BoxCollider2D>();
                if (col != null)
                {
                    Vector3 scale = tipTransform.localScale;
                    float sx = Mathf.Abs(scale.x) > 0.001f ? Mathf.Abs(scale.x) : 1f;
                    float sy = Mathf.Abs(scale.y) > 0.001f ? Mathf.Abs(scale.y) : 1f;
                    col.size = new Vector2(gloveHitboxSize.x / sx, gloveHitboxSize.y / sy);
                }
            }
        }
    }

    private void OnDrawGizmos()
    {
        if (tipTransform != null)
        {
            Gizmos.color = Color.green;
            Gizmos.matrix = Matrix4x4.TRS(tipTransform.position, tipTransform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(gloveHitboxSize.x, gloveHitboxSize.y, 0.1f));
            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}
