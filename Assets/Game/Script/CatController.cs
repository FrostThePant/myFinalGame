using System;
using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class CatController : MonoBehaviour
{
    [SerializeField] private CatData catData;
    public CatData Data => catData;
    [SerializeField] private SpriteRenderer spriteRenderer;

    public enum State
    {
        Moving, Interacting, Captured, Escaped
    }

    private State currentState = State.Moving;
    public State CurrentState => currentState;
    private Vector2 moveDir;
    private Rigidbody2D rb2d;
    private int remainingTaps;
    private float currentHoldTimer;

    private Vector3 initialScale = Vector3.one;
    private Vector3 headPinnedPoint;
    private bool isHeadPinned = false;

    private bool isRebounding = false;
    private float reboundTimer = 0f;
    [SerializeField] private bool isBeingPushedBack = false;

    [Header("--- TRẠNG THÁI HITBOX & CHẶN ---")]
    [SerializeField] private bool isInHitbox = false;
    [SerializeField] private bool isHitboxHitSuccess = false;
    [SerializeField] private bool hasMissedHitbox = false;
    [SerializeField] private bool hasTriggeredFirstHitboxTap = false;
    [SerializeField] private bool hasHeadPassedGlove = false;

    private float lastTapTime = -1f;
    private const float MIN_TAP_INTERVAL = 0.05f;
    private Coroutine pushbackCoroutine;
    private CatHeadHitbox headHitbox;

    public bool IsInHitbox => isInHitbox;
    public bool IsHitboxHitSuccess => isHitboxHitSuccess;
    public bool HasMissedHitbox => hasMissedHitbox;
    public bool HasTriggeredFirstHitboxTap => hasTriggeredFirstHitboxTap;
    public bool HasHeadPassedGlove => hasHeadPassedGlove;
    public bool IsBeingPushedBack => isBeingPushedBack;

    public float GetLaneTargetAngle(Vector3 playerPos)
    {
        Vector2 toCat = (transform.position - playerPos);
        return Mathf.Atan2(-toCat.x, toCat.y) * Mathf.Rad2Deg;
    }

    public bool IsGloveCoveringLane(float currentGloveAngle, Vector3 playerPos)
    {
        float catAngle = GetLaneTargetAngle(playerPos);
        float diff = Mathf.Abs(Mathf.DeltaAngle(currentGloveAngle, catAngle));
        return diff <= 20f;
    }

    public bool CanInteractWithGlove(float gloveAngle, Vector3 playerPos)
    {
        if (currentState == State.Interacting) return true;
        if (hasMissedHitbox || hasHeadPassedGlove || isBeingPushedBack) return false;

        if (catData != null && catData.InteractionType == InteractionType.MultiTap)
        {
            return isHitboxHitSuccess;
        }

        if (catData != null && catData.InteractionType == InteractionType.Hold)
        {
            if (GloveController.Instance == null) return false;
            return GloveController.Instance.IsHoldingTowardsCat(this);
        }

        if (isHitboxHitSuccess) return true;
        if (IsGloveCoveringLane(gloveAngle, playerPos)) return true;

        return false;
    }

    public bool CanInteractWithGloveSimple => (isHitboxHitSuccess && !hasMissedHitbox && !hasHeadPassedGlove) || currentState == State.Interacting;

    private float GetSpriteHalfWidth()
    {
        if (spriteRenderer != null && spriteRenderer.sprite != null)
        {
            return spriteRenderer.sprite.bounds.extents.x;
        }
        return 0.5f;
    }

    public Vector3 GetHeadPosition()
    {
        float halfLength = transform.localScale.x * GetSpriteHalfWidth();
        return transform.position + (Vector3)(moveDir * halfLength);
    }

    public bool IsHeadInGloveHitbox(Vector3 gloveTipPos, float threshold = 1.0f)
    {
        if (headHitbox != null && headHitbox.IsInsideGloveHitbox) return true;
        return Vector2.Distance(GetHeadPosition(), gloveTipPos) <= threshold;
    }

    public void OnHeadPassedGlove()
    {
        if (hasHeadPassedGlove || currentState != State.Moving) return;
        hasHeadPassedGlove = true;
        SetMissed();
        Debug.Log($"<color=red>[Hold]</color> Đầu của {gameObject.name} đã vượt qua khỏi hitbox găng tay -> Không thể bắt được nữa!");
    }

    private void SetupHeadHitbox(CatData data)
    {
        Transform child = transform.Find("HeadHitbox");
        GameObject headGo;
        if (child == null)
        {
            headGo = new GameObject("HeadHitbox");
            headGo.transform.SetParent(transform, false);
        }
        else
        {
            headGo = child.gameObject;
        }

        float halfSpriteWidth = GetSpriteHalfWidth();
        float stretch = data.StretchLength > 0f ? data.StretchLength : 1f;
        float scaleX = Mathf.Max(0.01f, stretch * data.BaseSize);
        float scaleY = Mathf.Max(0.01f, data.BaseSize);

        float headWorldSize = data.BaseSize * 0.8f;
        float localScaleX = headWorldSize / scaleX;
        float localScaleY = headWorldSize / scaleY;

        headGo.transform.localScale = new Vector3(localScaleX, localScaleY, 1f);
        headGo.transform.localPosition = new Vector3(halfSpriteWidth - (localScaleX * 0.5f), 0f, 0f);
        headGo.transform.localRotation = Quaternion.identity;

        headHitbox = headGo.GetComponent<CatHeadHitbox>();
        if (headHitbox == null) headHitbox = headGo.AddComponent<CatHeadHitbox>();
        headHitbox.Initialize(this, headWorldSize);
    }

    public void TriggerFirstHitboxTap()
    {
        OnMultiTapHit();
    }

    public event Action<CatController, CatData> OnCaptured;
    public event Action<CatController, CatData> OnReachedPlayer;

    private void Awake()
    {
        rb2d = GetComponent<Rigidbody2D>();
        rb2d.gravityScale = 0f;
        rb2d.freezeRotation = true;

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
    }

    private void Start()
    {
        if (catData != null) {
            ApplyData(catData);
        }

    }

    public void ApplyData(CatData data)
    {
        catData = data;

        if (catData != null)
        {
            MeowPediaManager.UnlockCat(catData);
        }

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (spriteRenderer != null && data.CatSprite != null)
        {
            spriteRenderer.sprite = data.CatSprite;
        }
        remainingTaps = data.RequiredTapCount;
        currentHoldTimer = 0f;
        hasTriggeredFirstHitboxTap = false;
        hasHeadPassedGlove = false;
        isBeingPushedBack = false;
        isRebounding = false;
        lastTapTime = -1f;

        if (data.InteractionType == InteractionType.Hold)
        {
            float stretch = data.StretchLength > 0f ? data.StretchLength : 1f;
            initialScale = new Vector3(stretch * data.BaseSize, data.BaseSize, 1f);
            transform.localScale = initialScale;
            SetupHeadHitbox(data);
        }
        else
        {
            initialScale = new Vector3(data.BaseSize, data.BaseSize, 1f);
            transform.localScale = initialScale;
        }
    }

    private void FixedUpdate()
    {
        if (catData == null) return;

        if (currentState == State.Moving)
        {
            float currentSpeed = catData.MoveSpeed;

            if (isRebounding)
            {
                reboundTimer += Time.fixedDeltaTime;
                float accelProgress = Mathf.Clamp01(reboundTimer / 0.25f);
                float maxDashSpeed = catData.MoveSpeed * 1.5f;
                currentSpeed = Mathf.Lerp(catData.MoveSpeed, maxDashSpeed, accelProgress);
            }

            rb2d.linearVelocity = moveDir * currentSpeed;

            if (!isHitboxHitSuccess && !hasMissedHitbox && !isBeingPushedBack)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    float dist = Vector2.Distance(transform.position, player.transform.position);
                    if (dist < 6.8f)
                    {
                        if (catData != null && (catData.InteractionType == InteractionType.MultiTap || catData.InteractionType == InteractionType.Hold))
                        {
                            SetMissed();
                        }
                        else
                        {
                            bool isCovered = false;
                            if (GloveController.Instance != null)
                            {
                                isCovered = IsGloveCoveringLane(GloveController.Instance.CurrentTargetAngle, player.transform.position);
                            }

                            if (!isCovered)
                            {
                                SetMissed();
                            }
                        }
                    }
                }
            }

            if (catData != null && catData.InteractionType == InteractionType.Hold && !hasHeadPassedGlove && !hasMissedHitbox && currentState == State.Moving)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    float gloveDist = 5.37f;
                    if (GloveController.Instance != null && GloveController.Instance.TipTransform != null)
                    {
                        gloveDist = Vector2.Distance(player.transform.position, GloveController.Instance.TipTransform.position);
                    }
                    float headDist = Vector2.Distance(player.transform.position, GetHeadPosition());
                    if (headDist < gloveDist - 0.2f)
                    {
                        OnHeadPassedGlove();
                    }
                }
            }
        }
        else if (currentState == State.Interacting)
        {
            if (catData.InteractionType == InteractionType.Hold || pushbackCoroutine != null)
            {
                rb2d.linearVelocity = Vector2.zero;
            }
            else
            {
                rb2d.linearVelocity = moveDir * catData.MoveSpeed * 0.2f;
            }
        }
    }

    public void OnEnterHitbox(LaneHitbox hitbox)
    {
        if (currentState != State.Moving) return;
        isInHitbox = true;
    }

    public void OnHitboxHitSuccess()
    {
        if (currentState != State.Moving) return;
        isHitboxHitSuccess = true;
    }

    public void OnExitHitbox(LaneHitbox hitbox)
    {
        isInHitbox = false;

        if (isBeingPushedBack) return;

        if (!isHitboxHitSuccess && currentState == State.Moving)
        {
            if (catData != null && (catData.InteractionType == InteractionType.MultiTap || catData.InteractionType == InteractionType.Hold))
            {
                SetMissed();
                return;
            }

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            bool isCovered = false;
            if (player != null && GloveController.Instance != null)
            {
                isCovered = IsGloveCoveringLane(GloveController.Instance.CurrentTargetAngle, player.transform.position);
            }

            if (!isCovered)
            {
                SetMissed();
            }
        }
    }

    public void SetMissed()
    {
        if (currentState != State.Moving || hasMissedHitbox) return;

        hasMissedHitbox = true;

        if (spriteRenderer != null)
        {
            spriteRenderer.color = new Color(1f, 0.4f, 0.4f, 0.65f);
        }

        if (headHitbox != null)
        {
            headHitbox.UpdateVisualColor(new Color(1f, 0.2f, 0.2f, 0.6f));
        }
    }

    public bool TryInteractWithGlove(int gloveCA, bool isTimingHit = false)
    {
        if (catData == null) return false;
        if (currentState == State.Interacting) return true;
        if (currentState != State.Moving) { return false; }
        if (hasMissedHitbox || hasHeadPassedGlove) return false;

        if (catData.InteractionType == InteractionType.Hold)
        {
            if (GloveController.Instance == null || !GloveController.Instance.IsHoldingTowardsCat(this))
            {
                return false;
            }
        }

        hasMissedHitbox = false;
        if (spriteRenderer != null && catData.CatSprite != null)
        {
            spriteRenderer.color = Color.white;
        }

        isRebounding = false;
        reboundTimer = 0f;

        if (catData.InteractionType == InteractionType.Instant)
        {
            Capture();
        }
        else
        {
            currentState = State.Interacting;
            if (catData.InteractionType == InteractionType.Hold)
            {
                headPinnedPoint = GetHeadPosition();
                isHeadPinned = true;
            }
        }
        return true;
    }

    public void SetMoveDirection(Vector2 direction)
    {
        moveDir = direction.normalized;
        
        float angle = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);

        if (spriteRenderer != null)
        {
            spriteRenderer.flipY = moveDir.x < -0.01f;
        }
    }

    public void OnDirectionTap()
    {
        OnMultiTapHit();
    }

    public void OnMultiTapHit()
    {
        if (catData == null || catData.InteractionType != InteractionType.MultiTap) return;
        if (currentState == State.Captured || currentState == State.Escaped) return;
        if (isBeingPushedBack) return;

        if (Time.time - lastTapTime < MIN_TAP_INTERVAL) return;
        lastTapTime = Time.time;

        remainingTaps--;
        Debug.Log($"<color=orange>[MultiTap]</color> {gameObject.name} bị đấm trúng tại ô Hitbox! Còn lại: {remainingTaps}/{catData.RequiredTapCount}");

        isHitboxHitSuccess = true;
        hasMissedHitbox = false;
        isInHitbox = false;

        if (pushbackCoroutine != null)
        {
            StopCoroutine(pushbackCoroutine);
            pushbackCoroutine = null;
        }

        if (remainingTaps <= 0)
        {
            Capture();
        }
        else
        {
            isRebounding = false;
            currentState = State.Interacting;
            rb2d.linearVelocity = Vector2.zero;
            pushbackCoroutine = StartCoroutine(SmoothPushbackRoutine(0.28f));
        }
    }

    private IEnumerator SmoothPushbackRoutine(float duration)
    {
        isBeingPushedBack = true;
        isRebounding = false;
        currentState = State.Interacting;
        rb2d.linearVelocity = Vector2.zero;

        Vector3 startPos = transform.position;
        float pushDist = catData.PushbackDistance > 0f ? catData.PushbackDistance : 5.5f;
        Vector3 targetPos = startPos - (Vector3)(moveDir * pushDist);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);
            transform.position = Vector3.Lerp(startPos, targetPos, easeOut);

            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.position = targetPos;
        pushbackCoroutine = null;
        isBeingPushedBack = false;

        isHitboxHitSuccess = false;

        if (remainingTaps > 0)
        {
            isRebounding = true;
            reboundTimer = 0f;
            currentState = State.Moving;
        }
    }

    public void OnDirectionHold(float deltaTime)
    {
        if (currentState != State.Interacting || catData.InteractionType != InteractionType.Hold) return;

        currentHoldTimer += deltaTime;
        float progress = Mathf.Clamp01(currentHoldTimer / catData.HoldDuration);

        float stretch = catData.StretchLength > 0f ? catData.StretchLength : 1f;
        float startX = stretch * catData.BaseSize;
        float targetX = stretch > 1f ? catData.BaseSize : startX * 0.55f;
        float currentScaleX = Mathf.Lerp(startX, targetX, progress);
        transform.localScale = new Vector3(currentScaleX, catData.BaseSize, 1f);

        if (isHeadPinned)
        {
            transform.position = headPinnedPoint - (Vector3)(moveDir * (currentScaleX * GetSpriteHalfWidth()));
        }

        if (currentHoldTimer >= catData.HoldDuration)
        {
            isHeadPinned = false;
            Capture();
        }
    }

    public void OnHoldReleased()
    {
        if (currentState == State.Interacting && catData.InteractionType == InteractionType.Hold)
        {
            currentState = State.Moving;
            if (isHeadPinned)
            {
                transform.position = headPinnedPoint - (Vector3)(moveDir * (initialScale.x * GetSpriteHalfWidth()));
            }
            isHeadPinned = false;
            currentHoldTimer = 0f;

            transform.localScale = initialScale;
        }
    }

    private void Capture()
    {
        if (currentState == State.Captured || currentState == State.Escaped) return;
        currentState = State.Captured;

        rb2d.linearVelocity = Vector2.zero;
        foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
        {
            col.enabled = false;
        }

        OnCaptured?.Invoke(this, catData);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RegisterCatCaptured(catData);
        }

        if (catData.DisappearVFX != null)
        {
            Instantiate(catData.DisappearVFX, transform.position, Quaternion.identity);
        }

        if (!catData.DisappearSFX.IsNull)
        {
            FMODUnity.RuntimeManager.PlayOneShot(catData.DisappearSFX, transform.position);
        }

        StartCoroutine(ShrinkAndDestroyRoutine());
    }

    private IEnumerator ShrinkAndDestroyRoutine()
    {
        Vector3 originalScale = transform.localScale;
        float elapsed = 0f;
        float duration = 0.15f;

        while (elapsed < duration)
        {
            transform.localScale = Vector3.Lerp(originalScale, Vector3.zero, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if (currentState == State.Captured || currentState == State.Escaped) return;
            currentState = State.Escaped;
            OnReachedPlayer?.Invoke(this, catData);

            GrassManager grass = FindFirstObjectByType<GrassManager>();
            if (grass != null) grass.DeductGrass(1);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterCatEscaped();
            }

            Destroy(gameObject);
        }
    }
}
