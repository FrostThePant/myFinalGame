using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LaneHitbox : MonoBehaviour
{
    public enum LaneDirection
    {
        Left,
        UpLeft,
        Up,
        UpRight,
        Right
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
            boxCollider.size = Vector2.one;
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
            if (cat.IsBeingPushedBack)
            {
                return;
            }

            if (cat.HasMissedHitbox || cat.HasHeadPassedGlove)
            {
                return;
            }

            catsInHitbox.Add(cat);
            cat.OnEnterHitbox(this);

            bool isHoldActive = cat.Data != null && cat.Data.InteractionType == InteractionType.Hold 
                && GloveController.Instance != null && GloveController.Instance.IsHoldingTowardsCat(cat);

            if ((GloveController.Instance != null && GloveController.Instance.ConsumeBufferForLane(this.lane)) || isHoldActive)
            {
                cat.OnHitboxHitSuccess();
                PlayFeedback(true);

                if (cat.Data != null && cat.Data.InteractionType == InteractionType.MultiTap)
                {
                    GloveController.Instance?.PlayHitSFX();
                    GloveController.Instance?.RefundStamina();
                    cat.OnMultiTapHit();
                    catsInHitbox.Remove(cat);
                }
            }
            else if (feedbackCoroutine == null && spriteRenderer != null)
            {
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

    public bool ProcessHitInput()
    {
        catsInHitbox.RemoveWhere(c => c == null || c.gameObject == null);

        bool hasHit = false;
        List<CatController> targets = new List<CatController>(catsInHitbox);

        foreach (var cat in targets)
        {
            if (cat != null && cat.CurrentState == CatController.State.Moving && !cat.HasMissedHitbox && !cat.HasHeadPassedGlove && !cat.IsBeingPushedBack)
            {
                cat.OnHitboxHitSuccess();
                hasHit = true;

                if (cat.Data != null && cat.Data.InteractionType == InteractionType.MultiTap)
                {
                    GloveController.Instance?.PlayHitSFX();
                    GloveController.Instance?.RefundStamina();
                    cat.OnMultiTapHit();
                    catsInHitbox.Remove(cat);
                }
            }
        }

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
        Color flashCol = isHitSuccess ? hitColor : new Color(1f, 1f, 1f, 0.65f);
        if (spriteRenderer != null) spriteRenderer.color = flashCol;

        yield return new WaitForSeconds(0.12f);

        if (spriteRenderer != null)
        {
            spriteRenderer.color = catsInHitbox.Count > 0 ? activeColor : normalColor;
        }

        feedbackCoroutine = null;
    }
}
