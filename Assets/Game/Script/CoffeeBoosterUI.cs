using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class CoffeeBoosterUI : MonoBehaviour
{
    public const string COFFEE_PREFS_KEY = "OwnedCoffeeCount";

    public static event Action<int> OnCoffeeCountChanged;

    public static int CurrentCoffeeCount => PlayerPrefs.GetInt(COFFEE_PREFS_KEY, 2);

    public static void AddCoffee(int amount)
    {
        int newCount = Mathf.Max(0, CurrentCoffeeCount + amount);
        PlayerPrefs.SetInt(COFFEE_PREFS_KEY, newCount);
        PlayerPrefs.Save();
        OnCoffeeCountChanged?.Invoke(newCount);
        Debug.Log($"<color=white><b>[CoffeeBooster] Số Cốc Cà Phê hiện có: {newCount}</b></color>");
    }

    [Header("--- THIẾT LẬP CHỈ SỐ ---")]
    [Tooltip("Lượng thể lực hồi phục mỗi khi uống cà phê")]
    [SerializeField] private float staminaRestoreAmount = 20f;
    [Tooltip("Thời gian hồi chiêu (giây) giữa các lần uống")]
    [SerializeField] private float cooldownDuration = 2.0f;

    [Header("--- THAM CHIẾU HỆ THỐNG ---")]
    [SerializeField] private StaminaManager staminaManager;

    [Header("--- THAM CHIẾU UI ---")]
    [SerializeField] private RectTransform boosterPanel;
    [SerializeField] private Button coffeeButton;
    [SerializeField] private Image coffeeIconImage;
    [SerializeField] private TextMeshProUGUI countText;
    [SerializeField] private TextMeshProUGUI keyHintText;
    [SerializeField] private Image cooldownOverlay;
    [SerializeField] private TextMeshProUGUI floatingNoticeText;

    private float cooldownTimer = 0f;
    private Coroutine punchRoutine;
    private Coroutine noticeRoutine;

    private void Awake()
    {
        AutoFindReferences();
    }

    private void OnEnable()
    {
        OnCoffeeCountChanged += HandleCoffeeCountChanged;
        UpdateCountDisplay(CurrentCoffeeCount);
    }

    private void OnDisable()
    {
        OnCoffeeCountChanged -= HandleCoffeeCountChanged;
    }

    private void Start()
    {
        AutoFindReferences();
        UpdateCountDisplay(CurrentCoffeeCount);
    }

    private void Update()
    {
        if (Time.timeScale == 0f || (PauseManager.Instance != null && PauseManager.Instance.IsPaused))
            return;

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            TryUseCoffeeBooster();
        }

        bool testKeyPressed = Keyboard.current != null &&
            (Keyboard.current.f6Key.wasPressedThisFrame || Keyboard.current.cKey.wasPressedThisFrame);

        if (testKeyPressed)
        {
            TriggerAddDebugCoffee();
        }

        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
            if (cooldownOverlay != null)
            {
                cooldownOverlay.fillAmount = Mathf.Clamp01(cooldownTimer / cooldownDuration);
            }
        }
        else if (cooldownOverlay != null && cooldownOverlay.fillAmount > 0f)
        {
            cooldownOverlay.fillAmount = 0f;
        }
    }

    public void TryUseCoffeeBooster()
    {
        if (staminaManager == null)
        {
            staminaManager = FindFirstObjectByType<StaminaManager>();
        }

        if (Time.timeScale == 0f || (PauseManager.Instance != null && PauseManager.Instance.IsPaused))
            return;

        if (GameManager.Instance != null && GameManager.Instance.CurrentMatchState != GameManager.MatchState.Playing)
            return;

        if (cooldownTimer > 0f)
        {
            ShowNotice("On Cooldown!", Color.white);
            return;
        }

        if (CurrentCoffeeCount <= 0)
        {
            ShowNotice("Out of Coffee! (F6 / C)", Color.white);
            PlayPunchAnimation();
            return;
        }

        if (staminaManager != null && staminaManager.IsStaminaFull)
        {
            ShowNotice("Stamina Full (100%)!", Color.white);
            PlayPunchAnimation();
            return;
        }

        AddCoffee(-1);

        if (staminaManager != null)
        {
            staminaManager.RestoreStamina(staminaRestoreAmount);
        }

        cooldownTimer = cooldownDuration;
        if (cooldownOverlay != null)
        {
            cooldownOverlay.fillAmount = 1f;
        }

        PlayPunchAnimation();
        ShowNotice($"+{staminaRestoreAmount:F0} Stamina!", Color.white);
    }

    public void TriggerAddDebugCoffee()
    {
        AddCoffee(3);
        PlayPunchAnimation();
        ShowNotice($"+3 Coffee! ({CurrentCoffeeCount})", Color.white);
        Debug.Log($"<color=white><b>[CoffeeBooster] Nạp +3 Cốc! Hiện có: {CurrentCoffeeCount}</b></color>");
    }

    private void HandleCoffeeCountChanged(int newCount)
    {
        UpdateCountDisplay(newCount);
    }

    private void UpdateCountDisplay(int count)
    {
        if (countText == null && boosterPanel != null)
        {
            countText = boosterPanel.Find("Badge_Count/Text_Count")?.GetComponent<TextMeshProUGUI>();
        }

        if (countText != null)
        {
            countText.text = $"x{count}";
            countText.color = Color.white;
            countText.faceColor = new Color32(255, 255, 255, 255);
        }

        if (coffeeIconImage != null)
        {
            coffeeIconImage.color = count > 0 ? Color.white : new Color(0.6f, 0.6f, 0.6f, 0.6f);
        }
    }

    private void PlayPunchAnimation()
    {
        if (boosterPanel == null) return;
        if (punchRoutine != null) StopCoroutine(punchRoutine);
        punchRoutine = StartCoroutine(PunchScaleCoroutine(boosterPanel));
    }

    private IEnumerator PunchScaleCoroutine(RectTransform target)
    {
        Vector3 baseScale = Vector3.one;
        float elapsed = 0f;
        float duration = 0.2f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float factor = Mathf.Sin((elapsed / duration) * Mathf.PI);
            target.localScale = baseScale * (1f + factor * 0.18f);
            yield return null;
        }
        target.localScale = baseScale;
        punchRoutine = null;
    }

    private void ShowNotice(string message, Color color)
    {
        if (floatingNoticeText == null && boosterPanel != null)
        {
            floatingNoticeText = boosterPanel.Find("FloatingNotice")?.GetComponent<TextMeshProUGUI>();
        }
        if (floatingNoticeText == null) return;

        if (noticeRoutine != null) StopCoroutine(noticeRoutine);
        noticeRoutine = StartCoroutine(FloatingNoticeCoroutine(message, color));
    }

    private IEnumerator FloatingNoticeCoroutine(string message, Color color)
    {
        floatingNoticeText.gameObject.SetActive(true);
        floatingNoticeText.text = message;
        floatingNoticeText.color = color;
        floatingNoticeText.faceColor = new Color32(255, 255, 255, 255);

        RectTransform rt = floatingNoticeText.rectTransform;
        Vector2 startPos = new Vector2(0, 85f);
        Vector2 endPos = new Vector2(0, 150f);
        rt.anchoredPosition = startPos;

        float elapsed = 0f;
        float duration = 1.0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;
            rt.anchoredPosition = Vector2.Lerp(startPos, endPos, Mathf.SmoothStep(0f, 1f, t));

            Color c = color;
            c.a = Mathf.Clamp01(1f - Mathf.Pow(t, 2f));
            floatingNoticeText.color = c;

            yield return null;
        }

        floatingNoticeText.gameObject.SetActive(false);
        noticeRoutine = null;
    }

    public void AutoFindReferences()
    {
        if (staminaManager == null)
            staminaManager = FindFirstObjectByType<StaminaManager>();

        if (boosterPanel == null)
            boosterPanel = GetComponent<RectTransform>();

        if (coffeeButton == null)
            coffeeButton = GetComponent<Button>();

        if (coffeeButton != null)
        {
            coffeeButton.onClick.RemoveAllListeners();
            coffeeButton.onClick.AddListener(TryUseCoffeeBooster);
        }

        if (coffeeIconImage == null)
        {
            Transform t = transform.Find("Icon_Coffee");
            if (t != null) coffeeIconImage = t.GetComponent<Image>();
        }

        if (cooldownOverlay == null)
        {
            Transform t = transform.Find("Cooldown_Overlay");
            if (t != null) cooldownOverlay = t.GetComponent<Image>();
        }

        if (countText == null)
        {
            Transform t = transform.Find("Badge_Count/Text_Count");
            if (t != null) countText = t.GetComponent<TextMeshProUGUI>();
        }

        if (keyHintText == null)
        {
            Transform t = transform.Find("Badge_KeyHint/Text_Key");
            if (t != null) keyHintText = t.GetComponent<TextMeshProUGUI>();
        }

        if (floatingNoticeText == null)
        {
            Transform t = transform.Find("FloatingNotice");
            if (t != null) floatingNoticeText = t.GetComponent<TextMeshProUGUI>();
        }

        Transform badgeT = transform.Find("Badge_Count");
        if (badgeT != null)
        {
            Button badgeBtn = badgeT.GetComponent<Button>();
            if (badgeBtn != null)
            {
                badgeBtn.onClick.RemoveAllListeners();
                badgeBtn.onClick.AddListener(TriggerAddDebugCoffee);
            }
        }
    }

    public void EnsureUI()
    {
        AutoFindReferences();
    }

    private void ApplySceneFont(TextMeshProUGUI targetTMP)
    {
        if (targetTMP == null) return;

        TMP_FontAsset fontAsset = TMP_Settings.defaultFontAsset;

        if (fontAsset != null)
        {
            targetTMP.font = fontAsset;
            if (fontAsset.material != null)
            {
                targetTMP.fontSharedMaterial = fontAsset.material;
            }
        }
        else
        {
            TextMeshProUGUI[] tmps = FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None);
            foreach (var existing in tmps)
            {
                if (existing != null && existing != targetTMP && existing.font != null)
                {
                    targetTMP.font = existing.font;
                    if (existing.fontSharedMaterial != null)
                    {
                        targetTMP.fontSharedMaterial = existing.fontSharedMaterial;
                    }
                    break;
                }
            }
        }

        targetTMP.color = Color.white;
        targetTMP.faceColor = new Color32(255, 255, 255, 255);
        targetTMP.outlineColor = new Color32(0, 0, 0, 255);
        targetTMP.outlineWidth = 0.25f;
        targetTMP.enableVertexGradient = false;
        targetTMP.overrideColorTags = false;
    }

    private static Sprite cachedCircleSprite;

    public static Sprite GetOrCreateCircleSprite()
    {
        if (cachedCircleSprite != null) return cachedCircleSprite;

        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float center = size / 2f;
        float radius = size / 2f - 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float alpha = Mathf.Clamp01((radius - dist) + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return cachedCircleSprite;
    }

    private Sprite GetOrCreateCoffeeIcon()
    {
        Sprite[] sprites = Resources.FindObjectsOfTypeAll<Sprite>();
        if (sprites != null)
        {
            foreach (var s in sprites)
            {
                if (s != null && s.name.IndexOf("coffee", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return s;
                }
            }
        }

        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color clear = Color.clear;
        Color cupColor = new Color(0.96f, 0.96f, 0.96f, 1f);
        Color coffeeColor = new Color(0.48f, 0.28f, 0.14f, 1f);
        Color steamColor = new Color(1f, 1f, 1f, 0.9f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                tex.SetPixel(x, y, clear);
            }
        }

        for (int y = 14; y <= 40; y++)
        {
            for (int x = 16; x <= 44; x++)
            {
                if (y >= 35 && x >= 18 && x <= 42)
                    tex.SetPixel(x, y, coffeeColor);
                else
                    tex.SetPixel(x, y, cupColor);
            }
        }
        for (int y = 20; y <= 34; y++)
        {
            for (int x = 45; x <= 52; x++)
            {
                if (x >= 47 && x <= 49 && y >= 24 && y <= 30)
                    tex.SetPixel(x, y, clear);
                else
                    tex.SetPixel(x, y, cupColor);
            }
        }
        for (int y = 10; y <= 13; y++)
        {
            for (int x = 12; x <= 48; x++)
            {
                tex.SetPixel(x, y, cupColor);
            }
        }
        int[] steam1 = { 43, 44, 45, 46, 47, 48, 49, 50, 51, 52 };
        int[] sx1 = { 24, 25, 26, 26, 25, 24, 24, 25, 26, 27 };
        for (int i = 0; i < steam1.Length; i++)
        {
            tex.SetPixel(sx1[i], steam1[i], steamColor);
            tex.SetPixel(sx1[i] + 1, steam1[i], steamColor);
        }
        int[] steam2 = { 43, 44, 45, 46, 47, 48, 49, 50, 51, 52 };
        int[] sx2 = { 34, 35, 36, 36, 35, 34, 34, 35, 36, 37 };
        for (int i = 0; i < steam2.Length; i++)
        {
            tex.SetPixel(sx2[i], steam2[i], steamColor);
            tex.SetPixel(sx2[i] + 1, steam2[i], steamColor);
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
