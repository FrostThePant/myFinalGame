using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public static class ShopUpgradeData
{
    public const string PREFS_HAT_LEVEL = "GrassHatLevel";
    public const string PREFS_GLOVE_LEVEL = "GloveLevel";
    public const string PREFS_COFFEE_COUNT = "OwnedCoffeeCount";

    public const int MAX_UPGRADE_LEVEL = 5;
    public const int COFFEE_PRICE = 25;

    public static int HatLevel => PlayerPrefs.GetInt(PREFS_HAT_LEVEL, 1);
    public static int GloveLevel => PlayerPrefs.GetInt(PREFS_GLOVE_LEVEL, 1);
    public static int CoffeeCount => PlayerPrefs.GetInt(PREFS_COFFEE_COUNT, 2);

    public static int GetUpgradeCost(int currentLevel)
    {
        switch (currentLevel)
        {
            case 1: return 40;
            case 2: return 80;
            case 3: return 140;
            case 4: return 220;
            default: return 99999;
        }
    }
}

public class ShopUIManager : MonoBehaviour
{
    [Header("Màn hình chính Quầy Bán Hàng (Screen 1)")]
    public GameObject shopPanel;
    public GameObject shopHUDCanvas;
    public Button backButton;
    public Button specialShopButton;

    [Header("Popup Cửa Hàng Đặc Biệt (Screen 2 - Mua bằng tiền thật)")]
    public GameObject specialShopPopup;
    public Button closeSpecialButton;
    public Button overlayDismissButton;

    [Header("Các sản phẩm thường & đặc biệt (Placeholder)")]
    public Button[] regularProductButtons;
    public Button[] specialProductButtons;

    [Header("--- HIỂN THỊ TIỀN TỆ (LÔNG MÈO) ---")]
    [Tooltip("Text hiển thị số Lông Mèo hiện có trong ví")]
    public TextMeshProUGUI furBalanceText;
    [Tooltip("Icon Lông Mèo / Búi Lông (tùy chọn)")]
    public Image furIconImage;
    [Tooltip("Khung chứa badge hiển thị ví tiền (tùy chọn)")]
    public GameObject walletContainer;

    [Header("--- THÔNG BÁO NỔI TRONG SHOP ---")]
    [SerializeField] private TextMeshProUGUI shopNoticeText;

    [Header("--- ÂM THANH (FMOD) ---")]
    [Tooltip("Âm thanh phát ra khi nâng cấp thành công (Catnip Hat / Magic Gloves)")]
    public FMODUnity.EventReference upgradeSFX;

    private Coroutine punchRoutine;
    private Coroutine noticeRoutine;

    private Transform cardCoffee;
    private Transform cardHat;
    private Transform cardGlove;

    private void Awake()
    {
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

        EnsureWalletUI();

        BindSpecialShopButtons();

        InitShopCards();
    }

    private void Start()
    {
        RefreshShopCards();
    }

    private void OnEnable()
    {
        SetPlayerMovement(false);

        CurrencyManager.OnFurChanged += HandleFurChanged;

        EnsureWalletUI();
        UpdateCurrencyDisplay(CurrencyManager.CurrentFur, false);

        RefreshShopCards();
    }

    private void OnDisable()
    {
        SetPlayerMovement(true);

        CurrencyManager.OnFurChanged -= HandleFurChanged;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            HandleEscapePress();
        }

        if (Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame)
        {
            CurrencyManager.AddDebugFur(500);
            ShowShopNotice("+500 Cat Fur! (F5 Test)", Color.white);
        }

        if (Keyboard.current != null && Keyboard.current.f7Key.wasPressedThisFrame)
        {
            ResetUpgradesForDebug();
        }
    }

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
        SetShopHUDVisible(false);
        SetPlayerMovement(false);
    }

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
        SetShopHUDVisible(true);
        gameObject.SetActive(false);
    }

    private void SetShopHUDVisible(bool visible)
    {
        if (shopHUDCanvas == null)
        {
            shopHUDCanvas = GameObject.Find("ShopHUDCanvas");
        }

        if (shopHUDCanvas != null)
        {
            shopHUDCanvas.SetActive(visible);
        }
    }

    public void OpenSpecialShop()
    {
        if (specialShopPopup != null)
        {
            specialShopPopup.SetActive(true);
        }
    }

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
        if (furBalanceText != null && walletContainer != null && furIconImage != null) return;

        Transform parent = shopPanel != null ? shopPanel.transform : transform;

        Transform existing = walletContainer != null ? walletContainer.transform : null;
        if (existing == null) existing = parent.Find("Wallet_Badge");
        if (existing == null) existing = transform.Find("Wallet_Badge");

        if (existing != null)
        {
            walletContainer = existing.gameObject;
            if (furBalanceText == null)
            {
                furBalanceText = existing.GetComponentInChildren<TextMeshProUGUI>(true);
            }
            if (furIconImage == null)
            {
                furIconImage = existing.Find("Icon_Fur")?.GetComponent<Image>();
            }
            return;
        }

        Debug.LogWarning("[ShopUIManager] Không tìm thấy Wallet_Badge trong ShopPanel! Hãy kiểm tra tham chiếu UI ví tiền trong Inspector.");
    }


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

        BindCardActions();

        if (cardCoffee != null)
        {
            Transform coffeeCountBox = cardCoffee.Find("Price_Tag (1)");
            if (coffeeCountBox != null)
            {
                Button oldBtn = coffeeCountBox.GetComponent<Button>();
                if (oldBtn != null) Destroy(oldBtn);

                if (coffeeCountBox.GetComponent<UnityEngine.EventSystems.EventTrigger>() == null)
                {
                    coffeeCountBox.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
                }
            }
        }

        EnsureShopNotice();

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
        Transform priceTag = card.Find("Price_Tag");
        if (priceTag != null)
        {
            Button btn = priceTag.GetComponent<Button>();
            if (btn == null) btn = priceTag.gameObject.AddComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }

        Button cardBtn = card.GetComponent<Button>();
        if (cardBtn == null) cardBtn = card.gameObject.AddComponent<Button>();
        cardBtn.onClick.RemoveAllListeners();
        cardBtn.onClick.AddListener(action);
    }

    public void RefreshShopCards()
    {
        if (cardCoffee != null)
        {
            TextMeshProUGUI nameTMP = cardCoffee.Find("desBox/Text_Name")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI descTMP = cardCoffee.Find("desBox/Text_Desc")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI priceTMP = cardCoffee.Find("Price_Tag/Price_Text")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI countTMP = cardCoffee.Find("Price_Tag (1)/Price_Text")?.GetComponent<TextMeshProUGUI>();

            if (nameTMP != null)
            {
                ApplyFont(nameTMP);
                nameTMP.text = "Coffee";
            }
            if (descTMP != null)
            {
                ApplyFont(descTMP);
                descTMP.text = "Instantly restores 20 stamina";
            }
            if (countTMP != null)
            {
                ApplyFont(countTMP);
                countTMP.text = $"Owned: {CoffeeBoosterUI.CurrentCoffeeCount}";
            }
            if (priceTMP != null)
            {
                ApplyFont(priceTMP);
                priceTMP.text = $"{ShopUpgradeData.COFFEE_PRICE} Fur";
            }
        }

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
                    nameTMP.text = $"Catnip Hat Lv: {hatLevel}";
                }
                if (descTMP != null)
                {
                    ApplyFont(descTMP);
                    descTMP.text = $"Increases Catnip to {3 + hatLevel} lives (more cat slips)";
                }
                if (priceTMP != null)
                {
                    ApplyFont(priceTMP);
                    priceTMP.text = $"Lv.{hatLevel + 1}: {cost} Fur";
                }
            }
            else
            {
                if (nameTMP != null)
                {
                    ApplyFont(nameTMP);
                    nameTMP.text = "Catnip Hat Lv: 5 (MAX)";
                }
                if (descTMP != null)
                {
                    ApplyFont(descTMP);
                    descTMP.text = "Max Catnip lives reached (7 lives)";
                }
                if (priceTMP != null)
                {
                    ApplyFont(priceTMP);
                    priceTMP.text = "MAX";
                }
            }
        }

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
                    nameTMP.text = $"Magic Gloves Lv: {gloveLevel}";
                }
                if (descTMP != null)
                {
                    ApplyFont(descTMP);
                    descTMP.text = $"Increases Max Stamina to {100 + gloveLevel * 10} pts";
                }
                if (priceTMP != null)
                {
                    ApplyFont(priceTMP);
                    priceTMP.text = $"Lv.{gloveLevel + 1}: {cost} Fur";
                }
            }
            else
            {
                if (nameTMP != null)
                {
                    ApplyFont(nameTMP);
                    nameTMP.text = "Magic Gloves Lv: 5 (MAX)";
                }
                if (descTMP != null)
                {
                    ApplyFont(descTMP);
                    descTMP.text = "Max Stamina reached (150 pts)";
                }
                if (priceTMP != null)
                {
                    ApplyFont(priceTMP);
                    priceTMP.text = "MAX";
                }
            }
        }
    }

    public void BuyCoffee()
    {
        int price = ShopUpgradeData.COFFEE_PRICE;
        if (!CurrencyManager.HasEnoughFur(price))
        {
            ShowShopNotice($"<color=#FF5555>Not enough Cat Fur! (Need {price} Fur)</color>", Color.white);
            if (cardCoffee != null) StartCoroutine(PunchScaleCoroutine(cardCoffee));
            return;
        }

        if (CurrencyManager.TrySpendFur(price))
        {
            CoffeeBoosterUI.AddCoffee(1);
            ShowShopNotice($"<color=#55FF55>Bought +1 Coffee!</color> (Owned: {CoffeeBoosterUI.CurrentCoffeeCount})", Color.white);
            if (cardCoffee != null) StartCoroutine(PunchScaleCoroutine(cardCoffee));
            RefreshShopCards();
        }
    }

    public void UpgradeGrassHat()
    {
        int currentLevel = ShopUpgradeData.HatLevel;
        if (currentLevel >= ShopUpgradeData.MAX_UPGRADE_LEVEL)
        {
            ShowShopNotice("<color=#FFD700>Catnip Hat is already at MAX level!</color>", Color.white);
            return;
        }

        int cost = ShopUpgradeData.GetUpgradeCost(currentLevel);
        if (!CurrencyManager.HasEnoughFur(cost))
        {
            ShowShopNotice($"<color=#FF5555>Not enough Cat Fur! (Need {cost} Fur)</color>", Color.white);
            if (cardHat != null) StartCoroutine(PunchScaleCoroutine(cardHat));
            return;
        }

        if (CurrencyManager.TrySpendFur(cost))
        {
            int nextLevel = currentLevel + 1;
            PlayerPrefs.SetInt(ShopUpgradeData.PREFS_HAT_LEVEL, nextLevel);
            PlayerPrefs.Save();

            PlayUpgradeSFX();
            ShowShopNotice($"<color=#55FF55>Upgraded Catnip Hat to Lv.{nextLevel}!</color>", Color.white);
            if (cardHat != null) StartCoroutine(PunchScaleCoroutine(cardHat));
            RefreshShopCards();
        }
    }

    public void UpgradeMagicGlove()
    {
        int currentLevel = ShopUpgradeData.GloveLevel;
        if (currentLevel >= ShopUpgradeData.MAX_UPGRADE_LEVEL)
        {
            ShowShopNotice("<color=#FFD700>Magic Gloves are already at MAX level!</color>", Color.white);
            return;
        }

        int cost = ShopUpgradeData.GetUpgradeCost(currentLevel);
        if (!CurrencyManager.HasEnoughFur(cost))
        {
            ShowShopNotice($"<color=#FF5555>Not enough Cat Fur! (Need {cost} Fur)</color>", Color.white);
            if (cardGlove != null) StartCoroutine(PunchScaleCoroutine(cardGlove));
            return;
        }

        if (CurrencyManager.TrySpendFur(cost))
        {
            int nextLevel = currentLevel + 1;
            PlayerPrefs.SetInt(ShopUpgradeData.PREFS_GLOVE_LEVEL, nextLevel);
            PlayerPrefs.Save();

            PlayUpgradeSFX();
            ShowShopNotice($"<color=#55FF55>Upgraded Magic Gloves to Lv.{nextLevel}!</color>", Color.white);
            if (cardGlove != null) StartCoroutine(PunchScaleCoroutine(cardGlove));
            RefreshShopCards();
        }
    }

    private void PlayUpgradeSFX()
    {
        if (!upgradeSFX.IsNull)
        {
            FMODUnity.RuntimeManager.PlayOneShot(upgradeSFX);
        }
    }

    public void ResetUpgradesForDebug()
    {
        PlayerPrefs.SetInt(ShopUpgradeData.PREFS_HAT_LEVEL, 1);
        PlayerPrefs.SetInt(ShopUpgradeData.PREFS_GLOVE_LEVEL, 1);
        PlayerPrefs.SetInt(ShopUpgradeData.PREFS_COFFEE_COUNT, 2);
        PlayerPrefs.Save();

        ShowShopNotice("<color=#00FFFF>Reset Hat Lv.1, Gloves Lv.1, Coffee x2! (F7)</color>", Color.white);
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

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        if (font != null)
        {
            tmp.font = font;
            if (font.material != null) tmp.fontSharedMaterial = font.material;
        }

        tmp.color = Color.white;
        tmp.enableVertexGradient = false;
        tmp.overrideColorTags = false;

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
                        ShowShopNotice($"<color=#FFD700>[Pack #{index}] Real-money purchases coming soon!</color>", Color.white);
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
