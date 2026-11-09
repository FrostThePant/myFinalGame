using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LaneHitbox : MonoBehaviour
{
    public enum LaneDirection
    {
        Left,       // Phím A (90 độ)
        UpLeft,     // Phím Q (45 độ)
        Up,         // Phím W (0 độ)
        UpRight,    // Phím E (-45 độ)
        Right       // Phím D (-90 độ)
    }

    [Header("--- CẤU HÌNH HƯỚNG ---")]
    [SerializeField] private LaneDirection lane;
    [SerializeField] private float angle = 0f;

    [Header("--- HIỂN THỊ TRỰC QUAN ---")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private BoxCollider2D boxCollider;

    private Color normalColor = new Color(1f, 1f, 1f, 0.35f);
    private Color activeColor = new Color(0.2f, 1f, 0.45f, 0.8f);
    private Color hitColor = new Color(1f, 0.85f, 0.2f, 0.95f);

    private readonly HashSet<CatController> catsInHitbox = new HashSet<CatController>();
    private Coroutine feedbackCoroutine;

    public LaneDirection Lane => lane;
    public float Angle => angle;
    public int CatsCount => catsInHitbox.Count;
    public void SetAngle(float newAngle) => angle = newAngle;

    private void Awake()
    {
        if (boxCollider == null) boxCollider = GetComponent<BoxCollider2D>();
        if (boxCollider != null)
        {
            boxCollider.isTrigger = true;
            boxCollider.size = Vector2.one; // Giữ size 1x1 để transform.localScale quyết định kích thước thật
        }

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Initialize(LaneDirection dir, float targetAngle, Color normalCol, Color activeCol, Color hitCol, Sprite visualSprite)
    {
        lane = dir;
        angle = targetAngle;
        normalColor = normalCol;
        activeColor = activeCol;
        hitColor = hitCol;

        if (boxCollider == null) boxCollider = gameObject.AddComponent<BoxCollider2D>();
        boxCollider.isTrigger = true;
        boxCollider.size = Vector2.one;

        if (spriteRenderer == null) spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        if (visualSprite != null) spriteRenderer.sprite = visualSprite;
        spriteRenderer.color = normalColor;
        spriteRenderer.sortingOrder = 5;
    }

    public void UpdateColors(Color normalCol, Color activeCol, Color hitCol)
    {
        normalColor = normalCol;
        activeColor = activeCol;
        hitColor = hitCol;

        if (feedbackCoroutine == null && spriteRenderer != null)
        {
            spriteRenderer.color = catsInHitbox.Count > 0 ? activeColor : normalColor;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        CatController cat = other.GetComponent<CatController>();
        if (cat == null)
        {
            CatHeadHitbox head = other.GetComponent<CatHeadHitbox>();
            if (head != null) cat = head.OwnerCat;
        }

        if (cat != null && cat.CurrentState == CatController.State.Moving)
        {
            // Nếu mèo đang bị đẩy lùi (bay ngược ra sau), bỏ qua hoàn toàn:
            if (cat.IsBeingPushedBack)
            {
                return;
            }

            // Nếu quái đã bị lỡ hoặc đầu đã qua găng thì bỏ qua:
            if (cat.HasMissedHitbox || cat.HasHeadPassedGlove)
            {
                return;
            }

            catsInHitbox.Add(cat);
            cat.OnEnterHitbox(this);

            // Kiểm tra Input Buffer hoặc nếu người chơi đang chủ động giữ phím cho quái Hold:
            bool isHoldActive = cat.Data != null && cat.Data.InteractionType == InteractionType.Hold 
                && GloveController.Instance != null && GloveController.Instance.IsHoldingTowardsCat(cat);

            if ((GloveController.Instance != null && GloveController.Instance.ConsumeBufferForLane(this.lane)) || isHoldActive)
            {
                cat.OnHitboxHitSuccess();
                PlayFeedback(true);

                // Quái MultiTap: Bị đấm trúng tại ô Hitbox!
                if (cat.Data != null && cat.Data.InteractionType == InteractionType.MultiTap)
                {
                    cat.OnMultiTapHit();
                    catsInHitbox.Remove(cat);
                }
            }
            else if (feedbackCoroutine == null && spriteRenderer != null)
            {
                // Khi mèo đi qua ô: Đổi sang màu sáng báo hiệu nhưng GIỮ NGUYÊN 100% TỈ LỆ KÍCH THƯỚC
                spriteRenderer.color = activeColor;
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        CatController cat = other.GetComponent<CatController>();
        if (cat == null)
        {
            CatHeadHitbox head = other.GetComponent<CatHeadHitbox>();
            if (head != null) cat = head.OwnerCat;
        }

        if (cat != null && catsInHitbox.Contains(cat))
        {
            catsInHitbox.Remove(cat);
            cat.OnExitHitbox(this);

            if (feedbackCoroutine == null && spriteRenderer != null)
            {
                spriteRenderer.color = catsInHitbox.Count > 0 ? activeColor : normalColor;
            }
        }
    }

    /// <summary>
    /// Xử lý khi người chơi ấn phím hướng này.
    /// Nếu có mèo đang ở trong ô hitbox -> Kích hoạt chặn kịp thời (Parry Success)!
    /// </summary>
    public bool ProcessHitInput()
    {
        // Dọn dẹp danh sách mèo đã bị hủy hoặc không còn hợp lệ
        catsInHitbox.RemoveWhere(c => c == null || c.gameObject == null);

        bool hasHit = false;
        List<CatController> targets = new List<CatController>(catsInHitbox);

        foreach (var cat in targets)
        {
            if (cat != null && cat.CurrentState == CatController.State.Moving && !cat.HasMissedHitbox && !cat.HasHeadPassedGlove && !cat.IsBeingPushedBack)
            {
                cat.OnHitboxHitSuccess();
                hasHit = true;

                // Quái MultiTap: Bị đấm trúng tại ô Hitbox!
                if (cat.Data != null && cat.Data.InteractionType == InteractionType.MultiTap)
                {
                    cat.OnMultiTapHit();
                    catsInHitbox.Remove(cat);
                }
            }
        }

        // Chạy hiệu ứng phản hồi bằng màu sắc (giữ nguyên kích thước và tỉ lệ của hitbox)
        PlayFeedback(hasHit);

        return hasHit;
    }

    private void PlayFeedback(bool isHitSuccess)
    {
        if (feedbackCoroutine != null)
        {
            StopCoroutine(feedbackCoroutine);
        }
        feedbackCoroutine = StartCoroutine(FeedbackRoutine(isHitSuccess));
    }

    private IEnumerator FeedbackRoutine(bool isHitSuccess)
    {
        // Chỉ đổi màu sắc phản hồi (Flash), TUYỆT ĐỐI KHÔNG can thiệp vào transform.localScale
        Color flashCol = isHitSuccess ? hitColor : new Color(1f, 1f, 1f, 0.65f);
        if (spriteRenderer != null) spriteRenderer.color = flashCol;

        yield return new WaitForSeconds(0.12f);

        // Phục hồi màu sắc: nếu còn mèo thì giữ activeColor, hết mèo thì về normalColor
        if (spriteRenderer != null)
        {
            spriteRenderer.color = catsInHitbox.Count > 0 ? activeColor : normalColor;
        }

        feedbackCoroutine = null;
    }
}
