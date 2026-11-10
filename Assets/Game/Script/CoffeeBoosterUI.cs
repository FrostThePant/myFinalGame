using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Quản lý Booster Cốc Cà Phê trong màn chơi (GameScene):
/// - Kích hoạt bằng phím SPACE hoặc click chuột trực tiếp vào nút ở góc dưới bên phải màn hình.
/// - Hồi phục tức thì +50 thể lực, có thời gian hồi chiêu (Cooldown 2s).
/// - Chữ màu TRẮNG tinh có viền đen sắc nét, tương phản tuyệt đối trên mọi nền.
/// - Badge số lượng màu đỏ tươi nổi bật (có thể bấm chuột trực tiếp hoặc bấm F6 / C để nạp +3 cốc).
/// </summary>
public class CoffeeBoosterUI : MonoBehaviour
{
    public const string COFFEE_PREFS_KEY = "OwnedCoffeeCount";

    /// <summary>
    /// Sự kiện khi số lượng cốc cà phê sở hữu thay đổi
    /// </summary>
    public static event Action<int> OnCoffeeCountChanged;

    /// <summary>
    /// Số lượng cốc cà phê hiện có trong kho (mặc định 2 cốc cho người chơi mới)
    /// </summary>
    public static int CurrentCoffeeCount => PlayerPrefs.GetInt(COFFEE_PREFS_KEY, 2);

    /// <summary>
    /// Thêm hoặc bớt số lượng cốc cà phê sở hữu
    /// </summary>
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

    /// <summary>
    /// Tự động đảm bảo CoffeeBoosterUI được tạo sau khi Scene load xong nếu có StaminaManager
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInitAfterSceneLoad()
    {
        StaminaManager sm = FindFirstObjectByType<StaminaManager>();
        if (sm == null) return; // Không phải màn chơi GameScene

        if (FindFirstObjectByType<CoffeeBoosterUI>() != null) return;

        GameObject canvasGO = GameObject.Find("HUD_Canvas");
        if (canvasGO == null)
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null) canvasGO = canvas.gameObject;
        }

        if (canvasGO != null)
        {
            GameObject boosterGO = new GameObject("CoffeeBooster");
            boosterGO.transform.SetParent(canvasGO.transform, false);
            CoffeeBoosterUI ui = boosterGO.AddComponent<CoffeeBoosterUI>();
            ui.EnsureUI();
            Debug.Log("<color=green>[CoffeeBoosterUI] Tự động khởi tạo thành công trên HUD_Canvas!</color>");
        }
    }

    private void Awake()
    {
        if (staminaManager == null)
        {
            staminaManager = FindFirstObjectByType<StaminaManager>();
        }

        EnsureUI();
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
        if (staminaManager == null)
        {
            staminaManager = FindFirstObjectByType<StaminaManager>();
        }

        EnsureUI();
        UpdateCountDisplay(CurrentCoffeeCount);
    }

    private void Update()
    {
        // 1. Nhận diện phím SPACE để kích hoạt
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            TryUseCoffeeBooster();
        }

        // 2. Phím tắt test nạp nhanh: Bấm F6 hoặc C (phòng trường hợp phím Fn chặn F6 trên laptop)
        bool testKeyPressed = Keyboard.current != null &&
            (Keyboard.current.f6Key.wasPressedThisFrame || Keyboard.current.cKey.wasPressedThisFrame);

        if (testKeyPressed)
        {
            TriggerAddDebugCoffee();
        }

        // 3. Đếm ngược thời gian hồi chiêu Cooldown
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

    /// <summary>
    /// Thao tác kích hoạt Booster Cà Phê
    /// </summary>
    public void TryUseCoffeeBooster()
    {
        if (staminaManager == null)
        {
            staminaManager = FindFirstObjectByType<StaminaManager>();
        }

        // Đang hết trận thì không cho dùng
        if (GameManager.Instance != null && GameManager.Instance.CurrentMatchState != GameManager.MatchState.Playing)
            return;

        // Đang trong thời gian hồi chiêu
        if (cooldownTimer > 0f)
        {
            ShowNotice("Đang Hồi Chiêu!", Color.white);
            return;
        }

        // Hết cà phê trong kho
        if (CurrentCoffeeCount <= 0)
        {
            ShowNotice("Hết Cà Phê! (F6 / C nạp)", Color.white);
            PlayPunchAnimation();
            return;
        }

        // Thể lực đã đầy 100% (tránh uống phí)
        if (staminaManager != null && staminaManager.IsStaminaFull)
        {
            ShowNotice("Thể Lực Đầy (100%)!", Color.white);
            PlayPunchAnimation();
            return;
        }

        // Thực hiện uống cà phê
        AddCoffee(-1);

        if (staminaManager != null)
        {
            staminaManager.RestoreStamina(staminaRestoreAmount);
        }

        // Kích hoạt Cooldown
        cooldownTimer = cooldownDuration;
        if (cooldownOverlay != null)
        {
            cooldownOverlay.fillAmount = 1f;
        }

        // Hiệu ứng phản hồi
        PlayPunchAnimation();
        ShowNotice($"+{staminaRestoreAmount:F0} Thể Lực!", Color.white);
    }

    /// <summary>
    /// Nạp nhanh 3 cốc cà phê phục vụ test
    /// </summary>
    public void TriggerAddDebugCoffee()
    {
        AddCoffee(3);
        PlayPunchAnimation();
        ShowNotice($"+3 Cà Phê! ({CurrentCoffeeCount})", Color.white);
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

    /// <summary>
    /// Đảm bảo cụm nút UI Booster Cà phê luôn tồn tại ở GÓC DƯỚI BÊN PHẢI màn hình
    /// Chữ màu TRẮNG tinh có viền đen, Badge màu ĐỎ TƯƠI cực kỳ nổi bật.
    /// </summary>
    public void EnsureUI()
    {
        if (boosterPanel != null && coffeeButton != null && countText != null) return;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            GameObject hudCanvasGO = GameObject.Find("HUD_Canvas");
            if (hudCanvasGO != null) canvas = hudCanvasGO.GetComponent<Canvas>();
        }
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // Xóa bản cũ nếu có để làm mới hoàn toàn giao diện, tránh kẹt thuộc tính cũ
        Transform old = canvas.transform.Find("Coffee_Booster_Button");
        if (old != null)
        {
            Destroy(old.gameObject);
        }

        // 1. Tạo nút gốc ở góc dưới bên phải (Bottom-Right)
        GameObject btnGO = new GameObject("Coffee_Booster_Button", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGO.transform.SetParent(canvas.transform, false);
        boosterPanel = btnGO.GetComponent<RectTransform>();

        // Căn chuẩn góc dưới bên phải (Bottom-Right)
        boosterPanel.anchorMin = new Vector2(1f, 0f);
        boosterPanel.anchorMax = new Vector2(1f, 0f);
        boosterPanel.pivot = new Vector2(0.5f, 0.5f);
        boosterPanel.anchoredPosition = new Vector2(-100f, 100f);
        boosterPanel.sizeDelta = new Vector2(120f, 120f);

        Image bgImg = btnGO.GetComponent<Image>();
        bgImg.sprite = GetOrCreateCircleSprite();
        bgImg.color = new Color(0.14f, 0.16f, 0.22f, 0.98f); // Nền xanh đen hiện đại

        // Viền ngoài phát sáng nhẹ
        GameObject ringGO = new GameObject("Border_Ring", typeof(RectTransform), typeof(Image));
        ringGO.transform.SetParent(btnGO.transform, false);
        RectTransform rtRing = ringGO.GetComponent<RectTransform>();
        rtRing.anchorMin = Vector2.zero;
        rtRing.anchorMax = Vector2.one;
        rtRing.sizeDelta = new Vector2(6f, 6f);
        Image ringImg = ringGO.GetComponent<Image>();
        ringImg.sprite = GetOrCreateCircleSprite();
        ringImg.color = new Color(0.9f, 0.8f, 0.5f, 0.5f);
        ringImg.raycastTarget = false;

        coffeeButton = btnGO.GetComponent<Button>();
        ColorBlock cb = coffeeButton.colors;
        cb.highlightedColor = new Color(0.28f, 0.32f, 0.45f, 1f);
        cb.pressedColor = new Color(0.20f, 0.22f, 0.32f, 1f);
        coffeeButton.colors = cb;
        coffeeButton.onClick.RemoveAllListeners();
        coffeeButton.onClick.AddListener(TryUseCoffeeBooster);

        // 2. Icon Cà Phê
        GameObject iconGO = new GameObject("Icon_Coffee", typeof(RectTransform), typeof(Image));
        iconGO.transform.SetParent(btnGO.transform, false);
        RectTransform rtIcon = iconGO.GetComponent<RectTransform>();
        rtIcon.anchorMin = new Vector2(0.5f, 0.5f);
        rtIcon.anchorMax = new Vector2(0.5f, 0.5f);
        rtIcon.pivot = new Vector2(0.5f, 0.5f);
        rtIcon.anchoredPosition = new Vector2(0f, 8f);
        rtIcon.sizeDelta = new Vector2(68f, 68f);

        coffeeIconImage = iconGO.GetComponent<Image>();
        coffeeIconImage.sprite = GetOrCreateCoffeeIcon();
        coffeeIconImage.color = Color.white;
        coffeeIconImage.raycastTarget = false;

        // 3. Vòng xoay hồi chiêu Cooldown (Radial 360 Fill) - Nằm sau chữ để không che mờ chữ
        GameObject cdGO = new GameObject("Cooldown_Overlay", typeof(RectTransform), typeof(Image));
        cdGO.transform.SetParent(btnGO.transform, false);
        RectTransform rtCD = cdGO.GetComponent<RectTransform>();
        rtCD.anchorMin = Vector2.zero;
        rtCD.anchorMax = Vector2.one;
        rtCD.sizeDelta = Vector2.zero;

        cooldownOverlay = cdGO.GetComponent<Image>();
        cooldownOverlay.sprite = GetOrCreateCircleSprite();
        cooldownOverlay.color = new Color(0f, 0f, 0f, 0.65f);
        cooldownOverlay.type = Image.Type.Filled;
        cooldownOverlay.fillMethod = Image.FillMethod.Radial360;
        cooldownOverlay.fillOrigin = (int)Image.Origin360.Top;
        cooldownOverlay.fillClockwise = false;
        cooldownOverlay.fillAmount = 0f;
        cooldownOverlay.raycastTarget = false; // Tuyệt đối không chặn chuột

        // 4. Tag phím bấm [SPACE] ở dưới đáy nút
        GameObject keyTagGO = new GameObject("Badge_KeyHint", typeof(RectTransform), typeof(Image));
        keyTagGO.transform.SetParent(btnGO.transform, false);
        RectTransform rtKeyTag = keyTagGO.GetComponent<RectTransform>();
        rtKeyTag.anchorMin = new Vector2(0.5f, 0f);
        rtKeyTag.anchorMax = new Vector2(0.5f, 0f);
        rtKeyTag.pivot = new Vector2(0.5f, 0.5f);
        rtKeyTag.anchoredPosition = new Vector2(0f, 16f);
        rtKeyTag.sizeDelta = new Vector2(82f, 24f);

        Image keyTagBg = keyTagGO.GetComponent<Image>();
        keyTagBg.color = new Color(0.08f, 0.10f, 0.15f, 0.96f); // Nền tối làm nổi bật chữ trắng
        keyTagBg.raycastTarget = false;

        GameObject keyTextGO = new GameObject("Text_Key", typeof(RectTransform));
        keyTextGO.transform.SetParent(keyTagGO.transform, false);
        RectTransform rtKeyText = keyTextGO.GetComponent<RectTransform>();
        rtKeyText.anchorMin = Vector2.zero;
        rtKeyText.anchorMax = Vector2.one;
        rtKeyText.sizeDelta = Vector2.zero;

        keyHintText = keyTextGO.AddComponent<TextMeshProUGUI>();
        ApplySceneFont(keyHintText);
        keyHintText.text = "SPACE";
        keyHintText.fontSize = 13;
        keyHintText.fontStyle = FontStyles.Bold;
        keyHintText.alignment = TextAlignmentOptions.Center;
        keyHintText.color = Color.white;
        keyHintText.faceColor = new Color32(255, 255, 255, 255);
        keyHintText.raycastTarget = false;

        // 5. Badge Số lượng (Góc trên bên phải) - Màu ĐỎ TƯƠI, chữ TRẮNG TINH
        // Có thêm Button để người chơi có thể click chuột trực tiếp vào badge để nạp test +3 cốc
        GameObject countBadgeGO = new GameObject("Badge_Count", typeof(RectTransform), typeof(Image), typeof(Button));
        countBadgeGO.transform.SetParent(btnGO.transform, false);
        RectTransform rtCountBadge = countBadgeGO.GetComponent<RectTransform>();
        rtCountBadge.anchorMin = new Vector2(1f, 1f);
        rtCountBadge.anchorMax = new Vector2(1f, 1f);
        rtCountBadge.pivot = new Vector2(0.5f, 0.5f);
        rtCountBadge.anchoredPosition = new Vector2(-12f, -12f);
        rtCountBadge.sizeDelta = new Vector2(50f, 30f);

        Image countBg = countBadgeGO.GetComponent<Image>();
        countBg.color = new Color(0.92f, 0.18f, 0.18f, 1f); // Nền đỏ tươi cực kỳ nổi bật

        Button badgeBtn = countBadgeGO.GetComponent<Button>();
        badgeBtn.onClick.AddListener(TriggerAddDebugCoffee);

        GameObject countTextGO = new GameObject("Text_Count", typeof(RectTransform));
        countTextGO.transform.SetParent(countBadgeGO.transform, false);
        RectTransform rtCountText = countTextGO.GetComponent<RectTransform>();
        rtCountText.anchorMin = Vector2.zero;
        rtCountText.anchorMax = Vector2.one;
        rtCountText.sizeDelta = Vector2.zero;

        countText = countTextGO.AddComponent<TextMeshProUGUI>();
        ApplySceneFont(countText);
        countText.text = $"x{CurrentCoffeeCount}";
        countText.fontSize = 18;
        countText.fontStyle = FontStyles.Bold;
        countText.alignment = TextAlignmentOptions.Center;
        countText.color = Color.white;
        countText.faceColor = new Color32(255, 255, 255, 255);
        countText.raycastTarget = false;

        // 6. Floating Notice Text (Bay lên khi bấm)
        GameObject noticeGO = new GameObject("FloatingNotice", typeof(RectTransform));
        noticeGO.transform.SetParent(btnGO.transform, false);
        RectTransform rtNotice = noticeGO.GetComponent<RectTransform>();
        rtNotice.anchorMin = new Vector2(0.5f, 0.5f);
        rtNotice.anchorMax = new Vector2(0.5f, 0.5f);
        rtNotice.pivot = new Vector2(0.5f, 0.5f);
        rtNotice.anchoredPosition = new Vector2(0f, 90f);
        rtNotice.sizeDelta = new Vector2(320f, 50f);

        floatingNoticeText = noticeGO.AddComponent<TextMeshProUGUI>();
        ApplySceneFont(floatingNoticeText);
        floatingNoticeText.fontSize = 24;
        floatingNoticeText.fontStyle = FontStyles.Bold;
        floatingNoticeText.alignment = TextAlignmentOptions.Center;
        floatingNoticeText.color = Color.white;
        floatingNoticeText.faceColor = new Color32(255, 255, 255, 255);
        floatingNoticeText.raycastTarget = false;
        floatingNoticeText.gameObject.SetActive(false);
    }

    /// <summary>
    /// Đồng bộ Font và Material chuẩn của TextMeshPro, đồng thời thiết lập màu trắng tinh và viền đen tương phản
    /// </summary>
    private void ApplySceneFont(TextMeshProUGUI targetTMP)
    {
        if (targetTMP == null) return;

        // 1. Ưu tiên load Font chuẩn LiberationSans SDF từ Resources
        TMP_FontAsset fontAsset = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (fontAsset == null)
        {
            fontAsset = TMP_Settings.defaultFontAsset;
        }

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
            // Fallback tìm font đang dùng trong Scene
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

        // Thiết lập màu sắc trắng sáng tuyệt đối và viền đen tương phản
        targetTMP.color = Color.white;
        targetTMP.faceColor = new Color32(255, 255, 255, 255);
        targetTMP.outlineColor = new Color32(0, 0, 0, 255);
        targetTMP.outlineWidth = 0.25f;
        targetTMP.enableVertexGradient = false;
        targetTMP.overrideColorTags = false;
    }

    private static Sprite cachedCircleSprite;

    // Sprite tròn tạo bằng code (UI/Skin/Knob.psd không tồn tại trong runtime build)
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

        // Tự động vẽ một icon cốc cà phê pixel-art sắc nét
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

        // Thân cốc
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
        // Quai cốc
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
        // Đĩa lót
        for (int y = 10; y <= 13; y++)
        {
            for (int x = 12; x <= 48; x++)
            {
                tex.SetPixel(x, y, cupColor);
            }
        }
        // Làn khói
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
