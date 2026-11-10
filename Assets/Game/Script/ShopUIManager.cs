using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Quản lý dữ liệu mốc nâng cấp và vật phẩm của Shop
/// </summary>
public static class ShopUpgradeData
{
    public const string PREFS_HAT_LEVEL = "GrassHatLevel";
    public const string PREFS_GLOVE_LEVEL = "GloveLevel";
    public const string PREFS_COFFEE_COUNT = "OwnedCoffeeCount";

    public const int MAX_UPGRADE_LEVEL = 5;
    public const int COFFEE_PRICE = 50;

    public static int HatLevel => PlayerPrefs.GetInt(PREFS_HAT_LEVEL, 1);
    public static int GloveLevel => PlayerPrefs.GetInt(PREFS_GLOVE_LEVEL, 1);
    public static int CoffeeCount => PlayerPrefs.GetInt(PREFS_COFFEE_COUNT, 2);

    /// <summary>
    /// Giá nâng cấp theo cấp độ hiện tại (Cấp 1 -> 2: 100, Cấp 2 -> 3: 200, Cấp 3 -> 4: 350, Cấp 4 -> 5: 500)
    /// </summary>
    public static int GetUpgradeCost(int currentLevel)
    {
        switch (currentLevel)
        {
            case 1: return 100;
            case 2: return 200;
            case 3: return 350;
            case 4: return 500;
            default: return 99999;
        }
    }
}

/// <summary>
/// Quản lý toàn bộ UI Quầy Bán Hàng (Shop Counter UI) và Popup Cửa Hàng Đặc Biệt (Mua bằng tiền thật).
/// Xử lý hiển thị tiền tệ (Lông Mèo), mua Cà phê, nâng cấp Mũ Cỏ Mèo và Găng Tay Ma Thuật.
/// </summary>
public class ShopUIManager : MonoBehaviour
{
    [Header("Màn hình chính Quầy Bán Hàng (Screen 1)")]
    public GameObject shopPanel;
    public Button backButton;               // Nút mũi tên ◀ ở góc dưới bên trái để thoát về Scene
    public Button specialShopButton;        // Khối màu đen ở giữa (có tem SALE) để mở Popup đặc biệt

    [Header("Popup Cửa Hàng Đặc Biệt (Screen 2 - Mua bằng tiền thật)")]
    public GameObject specialShopPopup;     // Toàn bộ Popup (bao gồm cả nền mờ tối)
    public Button closeSpecialButton;       // Nút X ở góc trên bên phải của Popup
    public Button overlayDismissButton;     // Nút nhấn vào vùng mờ bên ngoài để đóng Popup (tùy chọn)

    [Header("Các sản phẩm thường & đặc biệt (Placeholder)")]
    public Button[] regularProductButtons;  // Các thẻ sản phẩm bên phải quầy
    public Button[] specialProductButtons;  // Các hàng sản phẩm đặc biệt (nút giá tiền)

    [Header("--- HIỂN THỊ TIỀN TỆ (LÔNG MÈO) ---")]
    [Tooltip("Text hiển thị số Lông Mèo hiện có trong ví")]
    public TextMeshProUGUI furBalanceText;
    [Tooltip("Icon Lông Mèo / Búi Lông (tùy chọn)")]
    public Image furIconImage;
    [Tooltip("Khung chứa badge hiển thị ví tiền (tùy chọn)")]
    public GameObject walletContainer;

    [Header("--- THÔNG BÁO NỔI TRONG SHOP ---")]
    [SerializeField] private TextMeshProUGUI shopNoticeText;

    private Coroutine punchRoutine;
    private Coroutine noticeRoutine;

    // Tham chiếu 3 thẻ sản phẩm
    private Transform cardCoffee;
    private Transform cardHat;
    private Transform cardGlove;

    private void Awake()
    {
        // Gắn sự kiện cho các nút điều hướng chính
        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(CloseShop);
        }

        if (specialShopButton != null)
        {
            specialShopButton.onClick.RemoveAllListeners();
            specialShopButton.onClick.AddListener(OpenSpecialShop);
        }

        if (closeSpecialButton != null)
        {
            closeSpecialButton.onClick.RemoveAllListeners();
            closeSpecialButton.onClick.AddListener(CloseSpecialShop);
        }

        if (overlayDismissButton != null)
        {
            overlayDismissButton.onClick.RemoveAllListeners();
            overlayDismissButton.onClick.AddListener(CloseSpecialShop);
        }

        // Chuẩn bị ví tiền
        EnsureWalletUI();

        // Gắn sự kiện cho các gói tiền thật (SALE)
        BindSpecialShopButtons();

        // Khởi tạo và liên kết logic mua bán cho 3 thẻ sản phẩm
        InitShopCards();
    }

    private void Start()
    {
        // Lúc này mọi Text con đã Awake -> áp dụng lại font/viền chữ cho 3 thẻ
        RefreshShopCards();
    }

    private void OnEnable()
    {
        // Khóa di chuyển của Player khi UI Quầy được bật
        SetPlayerMovement(false);

        // Lắng nghe sự kiện tiền tệ thay đổi
        CurrencyManager.OnFurChanged += HandleFurChanged;

        EnsureWalletUI();
        UpdateCurrencyDisplay(CurrencyManager.CurrentFur, false);

        // Cập nhật lại thông tin 3 thẻ
        RefreshShopCards();
    }

    private void OnDisable()
    {
        // Mở lại di chuyển cho Player khi UI Quầy bị tắt
        SetPlayerMovement(true);

        // Hủy đăng ký sự kiện
        CurrencyManager.OnFurChanged -= HandleFurChanged;
    }

    private void Update()
    {
        // Xử lý phím ESC mượt mà theo từng tầng UI
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            HandleEscapePress();
        }

        // Phím tắt Test nhanh: Bấm F5 cộng 500 Lông
        if (Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame)
        {
            CurrencyManager.AddDebugFur(500);
            ShowShopNotice("+500 Lông Mèo! (Phím F5 Test)", Color.white);
        }

        // Phím tắt Test: Bấm F7 reset tất cả nâng cấp về Cấp 1 & Cà phê về 2 cốc
        if (Keyboard.current != null && Keyboard.current.f7Key.wasPressedThisFrame)
        {
            ResetUpgradesForDebug();
        }
    }

    /// <summary>
    /// Mở giao diện Quầy Bán Hàng
    /// </summary>
    public void OpenShop()
    {
        gameObject.SetActive(true);

        if (shopPanel != null)
        {
            shopPanel.SetActive(true);
        }

        if (specialShopPopup != null)
        {
            specialShopPopup.SetActive(false);
        }

        EnsureWalletUI();
        UpdateCurrencyDisplay(CurrencyManager.CurrentFur, false);
        RefreshShopCards();
        HideShopNotice();
        SetPlayerMovement(false);
    }

    // Ẩn thông báo còn sót (nếu lần trước đóng Shop khi thông báo đang hiện, coroutine bị dừng giữa chừng)
    private void HideShopNotice()
    {
        if (noticeRoutine != null)
        {
            StopCoroutine(noticeRoutine);
            noticeRoutine = null;
        }

        if (shopNoticeText != null)
        {
            shopNoticeText.transform.parent.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Đóng hoàn toàn Quầy Bán Hàng, trả lại quyền điều khiển di chuyển cho nhân vật
    /// </summary>
    public void CloseShop()
    {
        if (specialShopPopup != null)
        {
            specialShopPopup.SetActive(false);
        }

        if (shopPanel != null)
        {
            shopPanel.SetActive(false);
        }

        SetPlayerMovement(true);
        gameObject.SetActive(false);
    }

    /// <summary>
    /// Mở Popup Cửa Hàng Đặc Biệt (khi ấn vào khối màu đen SALE ở giữa)
    /// </summary>
    public void OpenSpecialShop()
    {
        if (specialShopPopup != null)
        {
            specialShopPopup.SetActive(true);
        }
    }

    /// <summary>
    /// Đóng Popup Cửa Hàng Đặc Biệt, quay lại giao diện Quầy Bán Hàng
    /// </summary>
    public void CloseSpecialShop()
    {
        if (specialShopPopup != null)
        {
            specialShopPopup.SetActive(false);
        }
    }

    public bool IsShopOpen()
    {
        return gameObject.activeSelf && 
               ((shopPanel != null && shopPanel.activeSelf) || 
                (specialShopPopup != null && specialShopPopup.activeSelf));
    }

    private void HandleFurChanged(int newBalance)
    {
        UpdateCurrencyDisplay(newBalance, true);
    }

    public void UpdateCurrencyDisplay(int amount, bool playAnimation = false)
    {
        if (furBalanceText != null)
        {
            furBalanceText.text = $"{amount:N0}";
        }

        if (playAnimation && walletContainer != null && gameObject.activeInHierarchy)
        {
            PlayCurrencyPunch();
        }
    }

    private void PlayCurrencyPunch()
    {
        if (punchRoutine != null) StopCoroutine(punchRoutine);
        punchRoutine = StartCoroutine(PunchScaleCoroutine(walletContainer.transform));
    }

    private IEnumerator PunchScaleCoroutine(Transform target)
    {
        Vector3 baseScale = Vector3.one;
        float elapsed = 0f;
        float duration = 0.22f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float factor = Mathf.Sin((elapsed / duration) * Mathf.PI);
            target.localScale = baseScale * (1f + factor * 0.16f);
            yield return null;
        }
        target.localScale = baseScale;
        punchRoutine = null;
    }

    public void EnsureWalletUI()
    {
        if (furBalanceText != null && walletContainer != null) return;

        Transform parent = shopPanel != null ? shopPanel.transform : transform;

        Transform existing = parent.Find("Wallet_Badge");
        if (existing == null) existing = transform.Find("Wallet_Badge");

        if (existing != null)
        {
            walletContainer = existing.gameObject;
            furBalanceText = existing.GetComponentInChildren<TextMeshProUGUI>();
            furIconImage = existing.Find("Icon_Fur")?.GetComponent<Image>();
            return;
        }

        // Tạo cụm UI Badge hiển thị ví tiền
        GameObject badgeGO = new GameObject("Wallet_Badge", typeof(RectTransform), typeof(Image));
        badgeGO.transform.SetParent(parent, false);
        walletContainer = badgeGO;

        RectTransform rtBadge = badgeGO.GetComponent<RectTransform>();
        // Góc trái trên (góc phải trên bị đè lên tiêu đề thẻ "Cà phê")
        rtBadge.anchorMin = new Vector2(0f, 1f);
        rtBadge.anchorMax = new Vector2(0f, 1f);
        rtBadge.pivot = new Vector2(0f, 1f);
        rtBadge.anchoredPosition = new Vector2(50f, -40f);
        rtBadge.sizeDelta = new Vector2(230f, 60f);

        Image bg = badgeGO.GetComponent<Image>();
        bg.color = new Color(0.11f, 0.12f, 0.17f, 0.95f);

        GameObject iconGO = new GameObject("Icon_Fur", typeof(RectTransform), typeof(Image));
        iconGO.transform.SetParent(badgeGO.transform, false);
        RectTransform rtIcon = iconGO.GetComponent<RectTransform>();
        rtIcon.anchorMin = new Vector2(0f, 0.5f);
        rtIcon.anchorMax = new Vector2(0f, 0.5f);
        rtIcon.pivot = new Vector2(0.5f, 0.5f);
        rtIcon.anchoredPosition = new Vector2(34f, 0f);
        rtIcon.sizeDelta = new Vector2(38f, 38f);

        furIconImage = iconGO.GetComponent<Image>();
        furIconImage.color = new Color(1f, 0.85f, 0.25f, 1f);
        furIconImage.sprite = CoffeeBoosterUI.GetOrCreateCircleSprite();

        GameObject textGO = new GameObject("Text_FurAmount", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGO.transform.SetParent(badgeGO.transform, false);
        RectTransform rtText = textGO.GetComponent<RectTransform>();
        rtText.anchorMin = new Vector2(0f, 0f);
        rtText.anchorMax = new Vector2(1f, 1f);
        rtText.offsetMin = new Vector2(62f, 0f);
        rtText.offsetMax = new Vector2(-12f, 0f);

        furBalanceText = textGO.GetComponent<TextMeshProUGUI>();
        ApplyFont(furBalanceText);
        furBalanceText.text = "0";
        furBalanceText.fontSize = 28;
        furBalanceText.fontStyle = FontStyles.Bold;
        furBalanceText.alignment = TextAlignmentOptions.MidlineLeft;
        furBalanceText.color = new Color(1f, 0.94f, 0.65f, 1f);
    }

    // =========================================================================
    // HỆ THỐNG MUA BÁN & NÂNG CẤP (BƯỚC 4)
    // =========================================================================

    private void InitShopCards()
    {
        Transform shelves = null;
        if (shopPanel != null)
        {
            shelves = shopPanel.transform.Find("Right_Shelves_Panel");
        }

        if (shelves == null)
        {
            shelves = transform.Find("ShopPanel/Right_Shelves_Panel");
        }

        if (shelves != null)
        {
            cardCoffee = shelves.Find("Product_Card_1");
            cardHat = shelves.Find("Product_Card_1 (1)");
            cardGlove = shelves.Find("Product_Card_1 (2)");
        }

        // Đảm bảo gắn Button và Listener
        BindCardActions();

        // Đảm bảo có UI Notice
        EnsureShopNotice();

        // Cập nhật nội dung hiển thị
        RefreshShopCards();
    }

    private void BindCardActions()
    {
        if (cardCoffee != null)
        {
            BindCardClick(cardCoffee, BuyCoffee);
        }

        if (cardHat != null)
        {
            BindCardClick(cardHat, UpgradeGrassHat);
        }

        if (cardGlove != null)
        {
            BindCardClick(cardGlove, UpgradeMagicGlove);
        }
    }

    private void BindCardClick(Transform card, UnityEngine.Events.UnityAction action)
    {
        // 1. Gắn vào Price_Tag
        Transform priceTag = card.Find("Price_Tag");
        if (priceTag != null)
        {
            Button btn = priceTag.GetComponent<Button>();
            if (btn == null) btn = priceTag.gameObject.AddComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }

        // 2. Gắn vào chính Card để bấm đâu cũng mua được
        Button cardBtn = card.GetComponent<Button>();
        if (cardBtn == null) cardBtn = card.gameObject.AddComponent<Button>();
        cardBtn.onClick.RemoveAllListeners();
        cardBtn.onClick.AddListener(action);
    }

    /// <summary>
    /// Làm mới thông tin hiển thị trên 3 thẻ sản phẩm
    /// </summary>
    public void RefreshShopCards()
    {
        // 1. Thẻ Cà Phê
        if (cardCoffee != null)
        {
            TextMeshProUGUI nameTMP = cardCoffee.Find("desBox/Text_Name")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI descTMP = cardCoffee.Find("desBox/Text_Desc")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI priceTMP = cardCoffee.Find("Price_Tag/Price_Text")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI countTMP = cardCoffee.Find("Price_Tag (1)/Price_Text")?.GetComponent<TextMeshProUGUI>();

            if (nameTMP != null)
            {
                ApplyFont(nameTMP);
                nameTMP.text = "Cà phê";
            }
            if (descTMP != null)
            {
                ApplyFont(descTMP);
                descTMP.text = "Hồi phục 20 thể lực ngay lập tức";
            }
            if (countTMP != null)
            {
                ApplyFont(countTMP);
                countTMP.text = $"Đang có: {CoffeeBoosterUI.CurrentCoffeeCount}";
            }
            if (priceTMP != null)
            {
                ApplyFont(priceTMP);
                priceTMP.text = $"{ShopUpgradeData.COFFEE_PRICE} Lông";
            }
        }

        // 2. Thẻ Mũ Cỏ Mèo
        if (cardHat != null)
        {
            int hatLevel = ShopUpgradeData.HatLevel;
            TextMeshProUGUI nameTMP = cardHat.Find("desBox/Text_Name")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI descTMP = cardHat.Find("desBox/Text_Desc")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI priceTMP = cardHat.Find("Price_Tag/Price_Text")?.GetComponent<TextMeshProUGUI>();

            if (hatLevel < ShopUpgradeData.MAX_UPGRADE_LEVEL)
            {
                int cost = ShopUpgradeData.GetUpgradeCost(hatLevel);
                if (nameTMP != null)
                {
                    ApplyFont(nameTMP);
                    nameTMP.text = $"Mũ cỏ mèo Cấp: {hatLevel}";
                }
                if (descTMP != null)
                {
                    ApplyFont(descTMP);
                    descTMP.text = $"Tăng Cỏ Mèo lên {3 + hatLevel} mạng (chịu thêm mèo xổng)";
                }
                if (priceTMP != null)
                {
                    ApplyFont(priceTMP);
                    priceTMP.text = $"Lv.{hatLevel + 1}: {cost} Lông";
                }
            }
            else
            {
                if (nameTMP != null)
                {
                    ApplyFont(nameTMP);
                    nameTMP.text = $"Mũ cỏ mèo Cấp: 5 (TỐI ĐA)";
                }
                if (descTMP != null)
                {
                    ApplyFont(descTMP);
                    descTMP.text = $"Đã đạt lượng Cỏ Mèo tối đa (7 mạng)";
                }
                if (priceTMP != null)
                {
                    ApplyFont(priceTMP);
                    priceTMP.text = "TỐI ĐA";
                }
            }
        }

        // 3. Thẻ Găng Tay Ma Thuật
        if (cardGlove != null)
        {
            int gloveLevel = ShopUpgradeData.GloveLevel;
            TextMeshProUGUI nameTMP = cardGlove.Find("desBox/Text_Name")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI descTMP = cardGlove.Find("desBox/Text_Desc")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI priceTMP = cardGlove.Find("Price_Tag/Price_Text")?.GetComponent<TextMeshProUGUI>();

            if (gloveLevel < ShopUpgradeData.MAX_UPGRADE_LEVEL)
            {
                int cost = ShopUpgradeData.GetUpgradeCost(gloveLevel);
                if (nameTMP != null)
                {
                    ApplyFont(nameTMP);
                    nameTMP.text = $"Găng tay ma thuật Cấp: {gloveLevel}";
                }
                if (descTMP != null)
                {
                    ApplyFont(descTMP);
                    descTMP.text = $"Tăng Thể Lực Tối Đa lên {100 + gloveLevel * 10} điểm";
                }
                if (priceTMP != null)
                {
                    ApplyFont(priceTMP);
                    priceTMP.text = $"Lv.{gloveLevel + 1}: {cost} Lông";
                }
            }
            else
            {
                if (nameTMP != null)
                {
                    ApplyFont(nameTMP);
                    nameTMP.text = $"Găng tay ma thuật Cấp: 5 (TỐI ĐA)";
                }
                if (descTMP != null)
                {
                    ApplyFont(descTMP);
                    descTMP.text = $"Đã đạt Thể Lực tối đa (150 điểm)";
                }
                if (priceTMP != null)
                {
                    ApplyFont(priceTMP);
                    priceTMP.text = "TỐI ĐA";
                }
            }
        }
    }

    /// <summary>
    /// Mua Cà phê (+1 cốc, trừ 50 Lông)
    /// </summary>
    public void BuyCoffee()
    {
        int price = ShopUpgradeData.COFFEE_PRICE;
        if (!CurrencyManager.HasEnoughFur(price))
        {
            ShowShopNotice($"<color=#FF5555>Không đủ Lông Mèo! (Cần {price} Lông)</color>", Color.white);
            if (cardCoffee != null) StartCoroutine(PunchScaleCoroutine(cardCoffee));
            return;
        }

        if (CurrencyManager.TrySpendFur(price))
        {
            CoffeeBoosterUI.AddCoffee(1);
            ShowShopNotice($"<color=#55FF55>Mua thành công +1 Cà Phê!</color> (Đang có: {CoffeeBoosterUI.CurrentCoffeeCount})", Color.white);
            if (cardCoffee != null) StartCoroutine(PunchScaleCoroutine(cardCoffee));
            RefreshShopCards();
        }
    }

    /// <summary>
    /// Nâng cấp Mũ Cỏ Mèo
    /// </summary>
    public void UpgradeGrassHat()
    {
        int currentLevel = ShopUpgradeData.HatLevel;
        if (currentLevel >= ShopUpgradeData.MAX_UPGRADE_LEVEL)
        {
            ShowShopNotice("<color=#FFD700>Mũ Cỏ Mèo đã đạt cấp TỐI ĐA!</color>", Color.white);
            return;
        }

        int cost = ShopUpgradeData.GetUpgradeCost(currentLevel);
        if (!CurrencyManager.HasEnoughFur(cost))
        {
            ShowShopNotice($"<color=#FF5555>Không đủ Lông Mèo! (Cần {cost} Lông)</color>", Color.white);
            if (cardHat != null) StartCoroutine(PunchScaleCoroutine(cardHat));
            return;
        }

        if (CurrencyManager.TrySpendFur(cost))
        {
            int nextLevel = currentLevel + 1;
            PlayerPrefs.SetInt(ShopUpgradeData.PREFS_HAT_LEVEL, nextLevel);
            PlayerPrefs.Save();

            ShowShopNotice($"<color=#55FF55>Nâng cấp Mũ Cỏ Mèo thành công lên Cấp {nextLevel}!</color>", Color.white);
            if (cardHat != null) StartCoroutine(PunchScaleCoroutine(cardHat));
            RefreshShopCards();
        }
    }

    /// <summary>
    /// Nâng cấp Găng Tay Ma Thuật
    /// </summary>
    public void UpgradeMagicGlove()
    {
        int currentLevel = ShopUpgradeData.GloveLevel;
        if (currentLevel >= ShopUpgradeData.MAX_UPGRADE_LEVEL)
        {
            ShowShopNotice("<color=#FFD700>Găng Tay Ma Thuật đã đạt cấp TỐI ĐA!</color>", Color.white);
            return;
        }

        int cost = ShopUpgradeData.GetUpgradeCost(currentLevel);
        if (!CurrencyManager.HasEnoughFur(cost))
        {
            ShowShopNotice($"<color=#FF5555>Không đủ Lông Mèo! (Cần {cost} Lông)</color>", Color.white);
            if (cardGlove != null) StartCoroutine(PunchScaleCoroutine(cardGlove));
            return;
        }

        if (CurrencyManager.TrySpendFur(cost))
        {
            int nextLevel = currentLevel + 1;
            PlayerPrefs.SetInt(ShopUpgradeData.PREFS_GLOVE_LEVEL, nextLevel);
            PlayerPrefs.Save();

            ShowShopNotice($"<color=#55FF55>Nâng cấp Găng Tay thành công lên Cấp {nextLevel}!</color>", Color.white);
            if (cardGlove != null) StartCoroutine(PunchScaleCoroutine(cardGlove));
            RefreshShopCards();
        }
    }

    /// <summary>
    /// Reset toàn bộ nâng cấp về Cấp 1 và Cà phê về 2 cốc (Phím F7 Test)
    /// </summary>
    public void ResetUpgradesForDebug()
    {
        PlayerPrefs.SetInt(ShopUpgradeData.PREFS_HAT_LEVEL, 1);
        PlayerPrefs.SetInt(ShopUpgradeData.PREFS_GLOVE_LEVEL, 1);
        PlayerPrefs.SetInt(ShopUpgradeData.PREFS_COFFEE_COUNT, 2);
        PlayerPrefs.Save();

        ShowShopNotice("<color=#00FFFF>Đã Reset Mũ Lv.1, Găng Lv.1, Cà phê 2 cốc! (F7)</color>", Color.white);
        RefreshShopCards();
    }

    private void EnsureShopNotice()
    {
        if (shopNoticeText != null) return;

        Transform parent = shopPanel != null ? shopPanel.transform : transform;
        Transform existing = parent.Find("Shop_Notice");
        if (existing != null)
        {
            shopNoticeText = existing.GetComponentInChildren<TextMeshProUGUI>();
            return;
        }

        GameObject noticeGO = new GameObject("Shop_Notice", typeof(RectTransform), typeof(Image));
        noticeGO.transform.SetParent(parent, false);

        RectTransform rt = noticeGO.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 0f);
        rt.sizeDelta = new Vector2(560f, 70f);

        Image img = noticeGO.GetComponent<Image>();
        img.color = new Color(0.08f, 0.09f, 0.14f, 0.95f);

        // Tạo TMP ngay trong constructor (trước khi gắn cha) để Awake của TMP chạy ngay.
        // Nếu AddComponent sau khi gắn vào Shop đang được bật, Awake bị hoãn -> outlineWidth ném NullReferenceException.
        GameObject textGO = new GameObject("Text_Notice", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGO.transform.SetParent(noticeGO.transform, false);
        RectTransform rtText = textGO.GetComponent<RectTransform>();
        rtText.anchorMin = Vector2.zero;
        rtText.anchorMax = Vector2.one;
        rtText.sizeDelta = Vector2.zero;

        shopNoticeText = textGO.GetComponent<TextMeshProUGUI>();
        ApplyFont(shopNoticeText);
        shopNoticeText.fontSize = 20;
        shopNoticeText.fontStyle = FontStyles.Bold;
        shopNoticeText.alignment = TextAlignmentOptions.Center;
        shopNoticeText.color = Color.white;

        noticeGO.SetActive(false);
    }

    private void ShowShopNotice(string message, Color color)
    {
        EnsureShopNotice();
        if (shopNoticeText == null) return;

        if (noticeRoutine != null) StopCoroutine(noticeRoutine);
        noticeRoutine = StartCoroutine(NoticeCoroutine(message, color));
    }

    private IEnumerator NoticeCoroutine(string message, Color color)
    {
        GameObject noticeGO = shopNoticeText.transform.parent.gameObject;
        noticeGO.SetActive(true);
        shopNoticeText.text = message;

        RectTransform rt = noticeGO.GetComponent<RectTransform>();
        rt.localScale = Vector3.one * 0.9f;

        float elapsed = 0f;
        float duration = 1.6f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;

            if (t < 0.15f)
            {
                rt.localScale = Vector3.Lerp(Vector3.one * 0.9f, Vector3.one, t / 0.15f);
            }

            yield return null;
        }

        noticeGO.SetActive(false);
        noticeRoutine = null;
    }

    private void ApplyFont(TextMeshProUGUI tmp)
    {
        if (tmp == null) return;

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font == null) font = TMP_Settings.defaultFontAsset;

        if (font != null)
        {
            tmp.font = font;
            if (font.material != null) tmp.fontSharedMaterial = font.material;
        }

        tmp.color = Color.white;
        tmp.enableVertexGradient = false;
        tmp.overrideColorTags = false;

        // faceColor/outline cần material instance của TMP, chỉ có sau khi TMP đã Awake/OnEnable.
        // Khi Shop vừa được bật lần đầu, Awake của ShopUIManager chạy trước Awake của các Text con
        // -> set outline lúc đó ném NullReferenceException và làm hỏng cả Awake/OnEnable của Shop.
        if (!tmp.isActiveAndEnabled) return;
        tmp.faceColor = new Color32(255, 255, 255, 255);
        tmp.outlineColor = new Color32(0, 0, 0, 255);
        tmp.outlineWidth = 0.2f;
    }

    private void BindSpecialShopButtons()
    {
        if (specialProductButtons != null)
        {
            for (int i = 0; i < specialProductButtons.Length; i++)
            {
                int index = i + 1;
                Button btn = specialProductButtons[i];
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() =>
                    {
                        ShowShopNotice($"<color=#FFD700>[Gói #{index}] Tính năng mua bằng tiền thật sẽ cập nhật sau!</color>", Color.white);
                        Debug.Log($"<color=yellow>[Cửa Hàng Đặc Biệt] Nhấp mua gói tiền thật #{index} (Chức năng mua sẽ cập nhật sau)</color>");
                    });
                }
            }
        }
    }

    private void SetPlayerMovement(bool enable)
    {
        PlayerControl player = UnityEngine.Object.FindFirstObjectByType<PlayerControl>();
        if (player != null)
        {
            player.SetCanMove(enable);
            player.enabled = enable;
        }
    }

    private void HandleEscapePress()
    {
        if (specialShopPopup != null && specialShopPopup.activeSelf)
        {
            CloseSpecialShop();
        }
        else if (shopPanel != null && shopPanel.activeSelf)
        {
            CloseShop();
        }
    }
}
