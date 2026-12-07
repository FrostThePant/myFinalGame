using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class StaminaBarUI : MonoBehaviour
{
    [Header("--- THAM CHIẾU UI ---")]
    [Tooltip("Thanh ruột cam đại diện cho thể lực")]
    [SerializeField] private RectTransform fillBar;

    [Tooltip("Vạch dọc màu nâu đậm đại diện cho mốc kiệt sức (15%)")]
    [SerializeField] private RectTransform thresholdMarker;

    [Tooltip("Khung viền / Nền")]
    [SerializeField] private Image backgroundImage;

    [Tooltip("Màu khi thể lực bình thường (Cam)")]
    [SerializeField] private Color normalColor = new Color(1f, 0.6f, 0f, 1f);

    [Tooltip("Màu khi kiệt sức dưới 15% (Đỏ cam nhấp nháy cảnh báo)")]
    [SerializeField] private Color exhaustedColor = new Color(0.9f, 0.22f, 0.15f, 1f);

    [Header("--- THAM CHIẾU HỆ THỐNG ---")]
    [SerializeField] private StaminaManager staminaManager;

    private Image fillImage;
    private Coroutine blinkRoutine;

    private void Awake()
    {
        AutoFindReferences();
    }

    public void AutoFindReferences()
    {
        if (staminaManager == null)
            staminaManager = FindFirstObjectByType<StaminaManager>();

        if (fillBar == null)
        {
            Transform t = transform.Find("FillBar");
            if (t != null) fillBar = t.GetComponent<RectTransform>();
        }

        if (thresholdMarker == null)
        {
            Transform t = transform.Find("ThresholdMarker");
            if (t != null) thresholdMarker = t.GetComponent<RectTransform>();
        }

        if (backgroundImage == null)
        {
            Transform t = transform.Find("Background");
            if (t != null) backgroundImage = t.GetComponent<Image>();
        }

        if (fillBar != null)
        {
            fillImage = fillBar.GetComponent<Image>();
            fillBar.pivot = new Vector2(0f, 0.5f);
            if (fillImage != null)
            {
                fillImage.sprite = null;
                fillImage.color = normalColor;
            }
        }

        if (thresholdMarker != null)
        {
            Image markerImg = thresholdMarker.GetComponent<Image>();
            if (markerImg != null)
            {
                markerImg.sprite = null;
                markerImg.color = new Color(0.28f, 0.12f, 0.04f, 1f);
            }
        }

        if (backgroundImage != null)
        {
            backgroundImage.sprite = null;
            backgroundImage.color = new Color(0.1f, 0.1f, 0.12f, 1f);
        }
    }

    private void OnEnable()
    {
        if (staminaManager == null)
            staminaManager = FindFirstObjectByType<StaminaManager>();

        if (staminaManager != null)
        {
            staminaManager.OnStaminaChanged += UpdateStaminaDisplay;
            UpdateStaminaDisplay(staminaManager.CurrentStamina, staminaManager.MaxStamina);
        }
    }

    private void OnDisable()
    {
        if (staminaManager != null)
        {
            staminaManager.OnStaminaChanged -= UpdateStaminaDisplay;
        }

        if (blinkRoutine != null)
        {
            StopCoroutine(blinkRoutine);
            blinkRoutine = null;
        }
    }

    private void Start()
    {
        AutoFindReferences();
        if (staminaManager != null)
        {
            UpdateStaminaDisplay(staminaManager.CurrentStamina, staminaManager.MaxStamina);
        }
    }

    public void UpdateStaminaDisplay(float current, float max)
    {
        if (max <= 0f) return;
        float percent = Mathf.Clamp01(current / max);

        if (fillBar != null)
        {
            fillBar.localScale = new Vector3(percent, 1f, 1f);
        }

        if (thresholdMarker != null)
        {
            thresholdMarker.anchorMin = new Vector2(0.15f, 0.5f);
            thresholdMarker.anchorMax = new Vector2(0.15f, 0.5f);
            thresholdMarker.pivot = new Vector2(0.5f, 0.5f);
            thresholdMarker.anchoredPosition = Vector2.zero;
            thresholdMarker.sizeDelta = new Vector2(8f, 44f);
        }

        bool isBelowThreshold = percent < 0.15f;
        if (fillImage != null)
        {
            if (isBelowThreshold)
            {
                if (blinkRoutine == null) blinkRoutine = StartCoroutine(BlinkExhaustedColor());
            }
            else
            {
                if (blinkRoutine != null)
                {
                    StopCoroutine(blinkRoutine);
                    blinkRoutine = null;
                }
                fillImage.color = normalColor;
            }
        }
    }

    private IEnumerator BlinkExhaustedColor()
    {
        while (true)
        {
            if (fillImage != null) fillImage.color = exhaustedColor;
            yield return new WaitForSeconds(0.15f);
            if (fillImage != null) fillImage.color = new Color(0.5f, 0.1f, 0.1f, 1f);
            yield return new WaitForSeconds(0.15f);
        }
    }
}
