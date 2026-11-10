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
        Moving, Interacting, Breached, Captured, Escaped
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

    // Biến điều khiển gia tốc lao lại vào của Mèo Cam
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
    private const float MIN_TAP_INTERVAL = 0.05f; // Debounce 50ms (lên tới 20 taps/giây) chống đúp phím phần cứng
    private Coroutine pushbackCoroutine;
    private CatHeadHitbox headHitbox;

    public bool IsInHitbox => isInHitbox;
    public bool IsHitboxHitSuccess => isHitboxHitSuccess;
    public bool HasMissedHitbox => hasMissedHitbox;
    public bool HasTriggeredFirstHitboxTap => hasTriggeredFirstHitboxTap;
    public bool HasHeadPassedGlove => hasHeadPassedGlove;
    public bool IsBeingPushedBack => isBeingPushedBack;

    /// <summary>
    /// Tính góc đón chuẩn của găng tay ứng với hướng con mèo đang lao tới
    /// </summary>
    public float GetLaneTargetAngle(Vector3 playerPos)
    {
        Vector2 toCat = (transform.position - playerPos);
        return Mathf.Atan2(-toCat.x, toCat.y) * Mathf.Rad2Deg;
    }

    /// <summary>
    /// Kiểm tra xem góc xoay hiện tại của găng tay có đang che chắn hướng của con mèo này không (Guard Stance)
    /// </summary>
    public bool IsGloveCoveringLane(float currentGloveAngle, Vector3 playerPos)
    {
        float catAngle = GetLaneTargetAngle(playerPos);
        float diff = Mathf.Abs(Mathf.DeltaAngle(currentGloveAngle, catAngle));
        return diff <= 20f; // Dung sai góc 20 độ (phù hợp với các góc mở quạt 35 - 45 độ)
    }

    /// <summary>
    /// Điều kiện để găng tay có thể tương tác với mèo:
    /// 1. Nếu quái đã bị lỡ hoặc đầu đã vượt qua găng -> KHÔNG THỂ BẮT ĐƯỢC NỮA!
    /// 2. MultiTap: Bắt buộc phải Timing Hit khi ở ô Hitbox.
    /// 3. Hold: Bắt buộc người chơi phải đang chủ động ấn giữ phím theo hướng quái.
    /// 4. Instant: Có thể đỡ bằng Timing Hit hoặc Guard Stance.
    /// </summary>
    public bool CanInteractWithGlove(float gloveAngle, Vector3 playerPos)
    {
        if (currentState == State.Interacting) return true;
        if (hasMissedHitbox || hasHeadPassedGlove || isBeingPushedBack) return false;

        // Quái MultiTap bắt buộc phải được người chơi bấm đấm khi ở ô Hitbox:
        if (catData != null && catData.InteractionType == InteractionType.MultiTap)
        {
            return isHitboxHitSuccess;
        }

        // Quái Hold bắt buộc người chơi phải đang chủ động giữ phím theo hướng quái:
        if (catData != null && catData.InteractionType == InteractionType.Hold)
        {
            if (GloveController.Instance == null) return false;
            return GloveController.Instance.IsHoldingTowardsCat(this);
        }

        // Quái Instant: Timing Hit hoặc Guard Stance
        if (isHitboxHitSuccess) return true;
        if (IsGloveCoveringLane(gloveAngle, playerPos)) return true;

        return false;
    }

    public bool CanInteractWithGloveSimple => (isHitboxHitSuccess && !hasMissedHitbox && !hasHeadPassedGlove) || currentState == State.Interacting;

    /// <summary>
    /// Lấy tọa độ thế giới của đỉnh đầu con mèo
    /// </summary>
    public Vector3 GetHeadPosition()
    {
        float halfLength = transform.localScale.x * 0.5f;
        return transform.position + (Vector3)(moveDir * halfLength);
    }

    /// <summary>
    /// Kiểm tra xem đầu mèo có đang nằm trong hoặc chạm vào hitbox của găng tay hay không
    /// </summary>
    public bool IsHeadInGloveHitbox(Vector3 gloveTipPos, float threshold = 1.0f)
    {
        if (headHitbox != null && headHitbox.IsInsideGloveHitbox) return true;
        return Vector2.Distance(GetHeadPosition(), gloveTipPos) <= threshold;
    }

    /// <summary>
    /// Gọi khi đầu của mèo Hold đã vượt qua khỏi hitbox của găng tay mà chưa bị bắt
    /// </summary>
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

        float headWorldSize = data.BaseSize * 0.8f;
        float localScaleX = 0.8f / data.StretchLength;
        float localScaleY = 0.8f;

        headGo.transform.localScale = new Vector3(localScaleX, localScaleY, 1f);
        headGo.transform.localPosition = new Vector3(0.5f - (localScaleX * 0.5f), 0f, 0f);
        headGo.transform.localRotation = Quaternion.identity;

        headHitbox = headGo.GetComponent<CatHeadHitbox>();
        if (headHitbox == null) headHitbox = headGo.AddComponent<CatHeadHitbox>();
        headHitbox.Initialize(this, headWorldSize);
    }

    /// <summary>
    /// Kích hoạt cú đấm nảy lùi cho quái MultiTap ngay khi người chơi bấm nút lúc quái ở trong ô Hitbox.
    /// </summary>
    public void TriggerFirstHitboxTap()
    {
        OnMultiTapHit();
    }

    public event Action<CatController, CatData> OnCaptured;
    public event Action<CatController, CatData> OnReachedPlayer;
    public event Action<CatController> OnDefenseBreached;

    private void Awake()
    {
        rb2d = GetComponent<Rigidbody2D>();
        rb2d.gravityScale = 0f;
        rb2d.freezeRotation = true;

        // Tự động tìm SpriteRenderer trên chính nó nếu chưa gán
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

        // Áp dụng BaseSize linh hoạt cho mọi loại mèo:
        if (data.InteractionType == InteractionType.Hold)
        {
            initialScale = new Vector3(data.StretchLength * data.BaseSize, data.BaseSize, 1f);
            SetupHeadHitbox(data);
        }
        else
        {
            initialScale = new Vector3(data.BaseSize, data.BaseSize, 1f);
        }

        transform.localScale = initialScale;
    }

    private void FixedUpdate()
    {
        if (catData == null) return;

        if (currentState == State.Moving || currentState == State.Breached)
        {
            float currentSpeed = catData.MoveSpeed;

            // Nếu đang trong trạng thái lao lại vào sau cú đấm:
            if (isRebounding)
            {
                reboundTimer += Time.fixedDeltaTime;
                // Tăng tốc dần từ tốc độ gốc lên tốc độ cao (Dash) trong 0.25s:
                float accelProgress = Mathf.Clamp01(reboundTimer / 0.25f);
                float maxDashSpeed = catData.MoveSpeed * 1.5f; // Tốc độ lao nhanh hơn 50%
                currentSpeed = Mathf.Lerp(catData.MoveSpeed, maxDashSpeed, accelProgress);
            }

            rb2d.linearVelocity = moveDir * currentSpeed;

            // Kiểm tra an toàn: Nếu mèo đã bay sâu qua cự ly Hitbox mà chưa được bấm trúng
            if (!isHitboxHitSuccess && !hasMissedHitbox && !isBeingPushedBack)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    float dist = Vector2.Distance(transform.position, player.transform.position);
                    // Cạnh trong ô Hitbox khoảng 7.3f. Nếu cự ly < 6.8f:
                    if (dist < 6.8f)
                    {
                        // Quái MultiTap hoặc Hold bắt buộc phải được tương tác kịp thời khi ở ô Hitbox. Nếu trôi qua -> Missed!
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

                            // Nếu găng tay không che chắn hướng này -> Mèo bị tính là Missed (xuyên qua)
                            if (!isCovered)
                            {
                                SetMissed();
                            }
                        }
                    }
                }
            }

            // Kiểm tra an toàn cho quái Hold: nếu đầu mèo đã vượt qua cự ly găng tay về phía Player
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

        // Nếu mèo đang bị đẩy lùi bay ngược ra sau, tuyệt đối không tính là Missed!
        if (isBeingPushedBack) return;

        // Nếu mèo ra khỏi ô Hitbox mà chưa từng được người chơi bấm đúng:
        if (!isHitboxHitSuccess && currentState == State.Moving)
        {
            // Quái MultiTap hoặc Hold nếu đi qua ô Hitbox mà không bấm/giữ -> Lao thẳng đến người chơi!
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

            // Chỉ tính là Missed nếu găng tay không che chắn hướng này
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

        // Hiệu ứng thị giác: Đổi màu sang đỏ mờ/trong suốt để thể hiện mèo sẽ xuyên qua găng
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
        if (hasMissedHitbox || hasHeadPassedGlove) return false; // Không thể bắt nếu đã lỡ hoặc đầu đã qua găng!

        // Quái Hold bắt buộc người chơi phải đang chủ động giữ phím theo hướng quái:
        if (catData.InteractionType == InteractionType.Hold)
        {
            if (GloveController.Instance == null || !GloveController.Instance.IsHoldingTowardsCat(this))
            {
                return false;
            }
        }

        // Đã chạm găng tay thành công -> Phục hồi hiển thị nếu từng bị mờ
        hasMissedHitbox = false;
        if (spriteRenderer != null && catData.CatSprite != null)
        {
            spriteRenderer.color = Color.white;
        }

        isRebounding = false;
        reboundTimer = 0f;

        if (gloveCA >= catData.ControlResist)
        {
            if (catData.InteractionType == InteractionType.Instant)
            {
                Capture();
            }
            else
            {
                currentState = State.Interacting;
                if (catData.InteractionType == InteractionType.Hold)
                {
                    // Ghim đầu mèo cố định CHUẨN XÁC trên đường đi (lane) của nó:
                    // Tuyệt đối không lấy trực tiếp vị trí Tip của găng tay vì găng tay xoay có độ lệch ngang,
                    // khiến cả thân mèo bị nhảy giật lệch khỏi quỹ đạo đường bay!
                    headPinnedPoint = transform.position + (Vector3)(moveDir * (transform.localScale.x * 0.5f));
                    isHeadPinned = true;
                }
            }
            return true;
        }
        else
        {
            currentState = State.Breached;
            OnDefenseBreached?.Invoke(this);
            return false;
        }
    }

    public void SetMoveDirection(Vector2 direction)
    {
        moveDir = direction.normalized;
        
        float angle = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    public void OnDirectionTap()
    {
        OnMultiTapHit();
    }

    /// <summary>
    /// Xử lý đấm trúng quái MultiTap tại ô Hitbox:
    /// - Khi đang bị bật lùi: Không nhận đòn.
    /// - Trừ remainingTaps.
    /// - Nếu hết: Bắt thành công.
    /// - Nếu còn: Bật ngược lại xa hơn khỏi ô Hitbox (tối thiểu 5.5 units) và yêu cầu lần lao tới tiếp theo phải ấn lại ở Hitbox.
    /// </summary>
    public void OnMultiTapHit()
    {
        if (catData == null || catData.InteractionType != InteractionType.MultiTap) return;
        if (currentState == State.Captured || currentState == State.Escaped) return;
        if (isBeingPushedBack) return; // Đang bị bật ngược lùi ra xa thì tuyệt đối không nhận thêm đòn đánh!

        // Debounce chống đúp phím phần cứng / spam trong cùng 1 frame:
        if (Time.time - lastTapTime < MIN_TAP_INTERVAL) return;
        lastTapTime = Time.time;

        remainingTaps--;
        Debug.Log($"<color=orange>[MultiTap]</color> {gameObject.name} bị đấm trúng tại ô Hitbox! Còn lại: {remainingTaps}/{catData.RequiredTapCount}");

        isHitboxHitSuccess = true;
        hasMissedHitbox = false;
        // LaneHitbox đã xóa mèo khỏi danh sách của nó khi đấm trúng, nên sẽ không gọi OnExitHitbox nữa
        // -> tự reset cờ để không bị kẹt "đang ở trong Hitbox" khi mèo đã bị đẩy lùi ra xa
        isInHitbox = false;

        // Hủy coroutine đẩy lùi cũ nếu đang chạy để không bị đè:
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
            // Chạy hiệu ứng giật lùi mượt mà xa hơn khỏi ô Hitbox (0.28s với Ease-Out Cubic):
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
        // Đẩy lùi về sau xa hơn hẳn khỏi ô Hitbox (tối thiểu 5.5f):
        float pushDist = catData.PushbackDistance > 0f ? catData.PushbackDistance : 5.5f;
        Vector3 targetPos = startPos - (Vector3)(moveDir * pushDist);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            // Công thức Ease-Out Cubic: Ban đầu bay cực nhanh, sau đó hãm tốc độ giảm dần:
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);
            transform.position = Vector3.Lerp(startPos, targetPos, easeOut);

            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.position = targetPos;
        pushbackCoroutine = null;
        isBeingPushedBack = false;

        // Đã hoàn tất cú bật lùi ra xa. Reset cờ hit để lần lao tới tiếp theo bắt buộc phải ấn đúng trong ô Hitbox:
        isHitboxHitSuccess = false;

        // Nếu còn số lần tap thì kích hoạt tăng tốc lao vụt trở lại về phía người chơi!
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

        // 1. Thân co ngắn dần từ (StretchLength * BaseSize) về BaseSize:
        float startX = catData.StretchLength * catData.BaseSize;
        float targetX = catData.BaseSize;
        float currentScaleX = Mathf.Lerp(startX, targetX, progress);
        transform.localScale = new Vector3(currentScaleX, catData.BaseSize, 1f);

        // 2. Tịnh tiến tâm mèo để ĐẦU LUÔN CỐ ĐỊNH tại điểm chạm găng:
        if (isHeadPinned)
        {
            transform.position = headPinnedPoint - (Vector3)(moveDir * (currentScaleX * 0.5f));
        }

        // 3. Đã giữ đủ thời gian (thân đã co về BaseSize): Bắt thành công!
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
                // Khi nhả giữ, tâm mèo lùi lại theo đúng chiều dài ban đầu dọc đúng theo lane:
                transform.position = headPinnedPoint - (Vector3)(moveDir * (initialScale.x * 0.5f));
            }
            isHeadPinned = false;
            currentHoldTimer = 0f;

            // Mèo bung dãn dài lại như cũ và tiếp tục lao về phía người chơi:
            transform.localScale = initialScale;
        }
    }

    private void Capture()
    {
        if (currentState == State.Captured || currentState == State.Escaped) return;
        currentState = State.Captured;

        // Dừng hẳn và tắt va chạm: mèo đang co nhỏ (0.15s) không được trôi tiếp vào Player
        // (nếu không sẽ bị tính thêm 1 lần "lọt" -> trừ Cỏ và trừ số mèo còn lại 2 lần)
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

        // Co nhỏ nhanh trong 0.15s rồi mới hủy:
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
            // Mèo đã bị bắt (đang co nhỏ) hoặc đã tính lọt rồi thì bỏ qua
            if (currentState == State.Captured || currentState == State.Escaped) return;
            currentState = State.Escaped;
            OnReachedPlayer?.Invoke(this, catData);

            // 1. Trừ 1 Cỏ mèo:
            GrassManager grass = FindFirstObjectByType<GrassManager>();
            if (grass != null) grass.DeductGrass(1);

            // 2. Báo cho GameManager biết: 1 con mèo đã trốn thoát:
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterCatEscaped();
            }

            Destroy(gameObject);
        }
    }
}
