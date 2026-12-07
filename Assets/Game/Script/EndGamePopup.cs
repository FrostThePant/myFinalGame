using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class EndGamePopup : MonoBehaviour
{
    [Header("--- PANEL GỐC ---")]
    [Tooltip("Panel gốc của Popup (sẽ bật khi hết trận và tắt khi đang chơi)")]
    [SerializeField] private GameObject popupPanel;

    [Header("--- TIÊU ĐỀ ---")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private Color victoryTitleColor = new Color(0.2f, 0.95f, 0.35f, 1f);
    [SerializeField] private Color defeatTitleColor = new Color(1f, 0.3f, 0.3f, 1f);

    [Header("--- SỐ SAO (KHI THẮNG) ---")]
    [Tooltip("Vùng chứa các ngôi sao (sẽ ẩn đi khi Thua)")]
    [SerializeField] private GameObject starsContainer;
    [Tooltip("Mảng chứa 3 ngôi sao (Image)")]
    [SerializeField] private Image[] starImages;
    [SerializeField] private Color starActiveColor = new Color(1f, 0.85f, 0.1f, 1f);
    [SerializeField] private Color starInactiveColor = new Color(0.4f, 0.4f, 0.4f, 0.5f);

    [Header("--- BÚI LÔNG THƯỞNG ---")]
    [Tooltip("Text hiển thị số Búi Lông nhận được")]
    [SerializeField] private TextMeshProUGUI furRewardText;

    [Header("--- 2 NÚT ĐIỀU HƯỚNG ---")]
    [Tooltip("Nút bên trái (Luôn là Về Shop)")]
    [SerializeField] private Button leftButton;
    [SerializeField] private TextMeshProUGUI leftButtonText;

    [Tooltip("Nút bên phải (Chơi Tiếp khi Thắng / Chơi Lại khi Thua)")]
    [SerializeField] private Button rightButton;
    [SerializeField] private TextMeshProUGUI rightButtonText;

    [Header("--- CẤU HÌNH MÀN CHƠI ---")]
    [Tooltip("Tổng số màn chơi tối đa (mặc định 10 Day)")]
    [SerializeField] private int maxLevels = 10;

    [Header("--- ÂM THANH (FMOD) ---")]
    public FMODUnity.EventReference victorySFX;
    public FMODUnity.EventReference defeatSFX;

    private bool isVictory = false;
    private int currentFur = 0;

    private int GetTotalLevels()
    {
        LevelData[] all = Resources.LoadAll<LevelData>("Levels");
        if (all != null && all.Length > 0)
        {
            return all.Length;
        }
        return maxLevels > 0 ? maxLevels : 10;
    }

    private void Awake()
    {
        EnsureUI();
        BindButtonEvents();
    }

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnMatchVictory += ShowVictory;
            GameManager.Instance.OnMatchDefeat += ShowDefeat;
        }

        BindButtonEvents();
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnMatchVictory -= ShowVictory;
            GameManager.Instance.OnMatchDefeat -= ShowDefeat;
        }
    }

    private void BindButtonEvents()
    {
        if (leftButton != null)
        {
            leftButton.onClick.RemoveAllListeners();
            leftButton.onClick.AddListener(() => { GameManager.Instance?.PlayUIClickSFX(); OnLeftButtonClicked(); });
        }

        if (rightButton != null)
        {
            rightButton.onClick.RemoveAllListeners();
            rightButton.onClick.AddListener(() => { GameManager.Instance?.PlayUIClickSFX(); OnRightButtonClicked(); });
        }
    }

    public void ShowVictory(int totalFur)
    {
        EnsureUI();

        isVictory = true;
        currentFur = totalFur;

        int stars = CalculateStars();

        int currentLevelIndex = PlayerPrefs.GetInt("SelectedLevelIndex", 0);
        int levelNumber = currentLevelIndex + 1;
        string starKey = "Level_" + levelNumber + "_Stars";
        int oldBestStars = PlayerPrefs.GetInt(starKey, 0);
        if (stars > oldBestStars)
        {
            PlayerPrefs.SetInt(starKey, stars);
            PlayerPrefs.Save();
        }

        int unlocked = PlayerPrefs.GetInt("UnlockedLevelIndex", 0);
        if (currentLevelIndex + 1 > unlocked)
        {
            PlayerPrefs.SetInt("UnlockedLevelIndex", currentLevelIndex + 1);
            PlayerPrefs.Save();
        }

        if (titleText != null)
        {
            titleText.text = "VICTORY!";
            titleText.color = victoryTitleColor;
        }

        if (starsContainer != null)
        {
            starsContainer.SetActive(true);
        }
        UpdateStarDisplay(stars);

        if (furRewardText != null)
        {
            furRewardText.text = $"Fur collected: <color=#FFD700>+{totalFur}</color>";
        }

        if (leftButtonText != null) leftButtonText.text = "Back to Shop";

        if (rightButtonText != null)
        {
            int effectiveMax = GetTotalLevels();
            if (currentLevelIndex + 1 >= effectiveMax)
            {
                rightButtonText.text = "Finish";
            }
            else if (!IsNextLevelUnlocked(currentLevelIndex + 1))
            {
                rightButtonText.text = "Replay";
            }
            else
            {
                rightButtonText.text = "Next Day";
            }
        }

        BindButtonEvents();

        if (!victorySFX.IsNull)
        {
            FMODUnity.RuntimeManager.PlayOneShot(victorySFX);
        }

        OpenPopup();
    }

    public void ShowDefeat(int keptFur)
    {
        EnsureUI();

        isVictory = false;
        currentFur = keptFur;

        if (titleText != null)
        {
            titleText.text = "DEFEAT!";
            titleText.color = defeatTitleColor;
        }

        if (starsContainer != null)
        {
            starsContainer.SetActive(false);
        }

        if (furRewardText != null)
        {
            furRewardText.text = $"Fur kept: <color=#FFD700>+{keptFur}</color>";
        }

        if (leftButtonText != null) leftButtonText.text = "Back to Shop";

        if (rightButtonText != null) rightButtonText.text = "Replay";

        BindButtonEvents();

        if (!defeatSFX.IsNull)
        {
            FMODUnity.RuntimeManager.PlayOneShot(defeatSFX);
        }

        OpenPopup();
    }

    private int CalculateStars()
    {
        GrassManager grassMgr = FindFirstObjectByType<GrassManager>();
        if (grassMgr != null)
        {
            int lostGrass = grassMgr.MaxGrass - grassMgr.CurrentGrass;
            if (lostGrass <= 0) return 3;
            if (lostGrass >= 3) return 1;
            return 2;
        }

        return 3;
    }

    private void UpdateStarDisplay(int stars)
    {
        if (starsContainer == null) return;

        if (starImages != null && starImages.Length > 0)
        {
            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] == null) continue;
                starImages[i].gameObject.SetActive(true);
                starImages[i].color = (i < stars) ? starActiveColor : starInactiveColor;
            }
        }

        TextMeshProUGUI[] starTMPs = starsContainer.GetComponentsInChildren<TextMeshProUGUI>(true);
        if (starTMPs != null && starTMPs.Length > 0)
        {
            for (int i = 0; i < starTMPs.Length; i++)
            {
                if (starTMPs[i] == null) continue;
                starTMPs[i].gameObject.SetActive(true);
                starTMPs[i].color = (i < stars) ? starActiveColor : starInactiveColor;
            }
        }
    }

    private static bool IsNextLevelUnlocked(int levelIndex)
    {
        return LevelSelectManager.IsLevelUnlocked(levelIndex, out _, out _, out _, out _);
    }

    public void OnLeftButtonClicked()
    {
        MainMenuManager.ReturnDirectlyToShop = true;
        PlayerPrefs.SetInt("ReturnDirectlyToShop", 1);
        PlayerPrefs.Save();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ReturnToShop();
        }
        else
        {
            SceneManager.LoadScene("ShopScene");
        }
    }

    public void OnRightButtonClicked()
    {
        if (isVictory)
        {
            int currentLevelIndex = PlayerPrefs.GetInt("SelectedLevelIndex", 0);
            int nextLevelIndex = currentLevelIndex + 1;
            int effectiveMax = GetTotalLevels();

            if (nextLevelIndex < effectiveMax && !IsNextLevelUnlocked(nextLevelIndex))
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            else if (nextLevelIndex < effectiveMax)
            {
                PlayerPrefs.SetInt("SelectedLevelIndex", nextLevelIndex);
                PlayerPrefs.Save();
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            else
            {
                MainMenuManager.ReturnDirectlyToShop = true;
                PlayerPrefs.SetInt("ReturnDirectlyToShop", 1);
                PlayerPrefs.Save();
                SceneManager.LoadScene("ShopScene");
            }
        }
        else
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RestartMatch();
            }
            else
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
    }

    private void OpenPopup()
    {
        gameObject.SetActive(true);
        if (popupPanel != null) popupPanel.SetActive(true);

        transform.SetAsLastSibling();

        StopCoroutine("AnimatePopup");
        StartCoroutine("AnimatePopup");
    }

    private IEnumerator AnimatePopup()
    {
        Transform boxTransform = popupPanel != null ? popupPanel.transform.Find("Popup_Box") : null;
        if (boxTransform == null) boxTransform = transform.Find("Popup_Box");
        if (boxTransform == null) boxTransform = transform;

        boxTransform.localScale = Vector3.one * 0.7f;
        float elapsed = 0f;
        float duration = 0.22f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float s = 1.6f;
            t = t - 1f;
            float ease = (t * t * ((s + 1f) * t + s) + 1f);

            boxTransform.localScale = Vector3.LerpUnclamped(Vector3.one * 0.7f, Vector3.one, ease);
            yield return null;
        }

        boxTransform.localScale = Vector3.one;
    }

    private void EnsureUI()
    {
        if (popupPanel == null)
        {
            Transform t = transform.Find("EndGamePopup");
            if (t == null) t = GameObject.Find("EndGamePopup")?.transform;
            if (t != null)
            {
                popupPanel = t.gameObject;
            }
            else
            {
                popupPanel = gameObject;
            }
        }

        if (popupPanel != null)
        {
            Transform box = popupPanel.transform.Find("Popup_Box");
            if (box == null) box = popupPanel.transform;

            if (titleText == null) titleText = box.Find("Text_Title")?.GetComponent<TextMeshProUGUI>();
            if (starsContainer == null) starsContainer = box.Find("StarsContainer")?.gameObject;
            if (furRewardText == null) furRewardText = box.Find("Text_FurReward")?.GetComponent<TextMeshProUGUI>();

            if (starsContainer != null && (starImages == null || starImages.Length == 0))
            {
                starImages = starsContainer.GetComponentsInChildren<Image>(true);
            }

            if (leftButton == null) leftButton = box.Find("Button_Shop")?.GetComponent<Button>();
            if (leftButton != null && leftButtonText == null) leftButtonText = leftButton.GetComponentInChildren<TextMeshProUGUI>();

            if (rightButton == null) rightButton = box.Find("Button_Action")?.GetComponent<Button>();
            if (rightButton != null && rightButtonText == null) rightButtonText = rightButton.GetComponentInChildren<TextMeshProUGUI>();

            return;
        }

        BuildDefaultUI();
    }

    private void BuildDefaultUI()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        popupPanel = new GameObject("EndGamePopup", typeof(RectTransform), typeof(Image));
        popupPanel.transform.SetParent(canvas.transform, false);
        RectTransform rtOverlay = popupPanel.GetComponent<RectTransform>();
        rtOverlay.anchorMin = Vector2.zero;
        rtOverlay.anchorMax = Vector2.one;
        rtOverlay.offsetMin = Vector2.zero;
        rtOverlay.offsetMax = Vector2.zero;

        Image imgOverlay = popupPanel.GetComponent<Image>();
        imgOverlay.color = new Color(0f, 0f, 0f, 0.78f);
        imgOverlay.raycastTarget = true;

        GameObject boxGO = new GameObject("Popup_Box", typeof(RectTransform), typeof(Image));
        boxGO.transform.SetParent(popupPanel.transform, false);
        RectTransform rtBox = boxGO.GetComponent<RectTransform>();
        rtBox.anchorMin = new Vector2(0.5f, 0.5f);
        rtBox.anchorMax = new Vector2(0.5f, 0.5f);
        rtBox.pivot = new Vector2(0.5f, 0.5f);
        rtBox.anchoredPosition = Vector2.zero;
        rtBox.sizeDelta = new Vector2(650, 480);

        Image imgBox = boxGO.GetComponent<Image>();
        imgBox.color = new Color(0.12f, 0.13f, 0.18f, 0.98f);

        GameObject titleGO = new GameObject("Text_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGO.transform.SetParent(boxGO.transform, false);
        RectTransform rtTitle = titleGO.GetComponent<RectTransform>();
        rtTitle.anchorMin = new Vector2(0.5f, 1f);
        rtTitle.anchorMax = new Vector2(0.5f, 1f);
        rtTitle.pivot = new Vector2(0.5f, 1f);
        rtTitle.anchoredPosition = new Vector2(0, -40);
        rtTitle.sizeDelta = new Vector2(550, 70);

        titleText = titleGO.GetComponent<TextMeshProUGUI>();
        titleText.text = "RESULT";
        titleText.fontSize = 50;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;

        starsContainer = new GameObject("StarsContainer", typeof(RectTransform));
        starsContainer.transform.SetParent(boxGO.transform, false);
        RectTransform rtStars = starsContainer.GetComponent<RectTransform>();
        rtStars.anchorMin = new Vector2(0.5f, 0.5f);
        rtStars.anchorMax = new Vector2(0.5f, 0.5f);
        rtStars.pivot = new Vector2(0.5f, 0.5f);
        rtStars.anchoredPosition = new Vector2(0, 50);
        rtStars.sizeDelta = new Vector2(300, 80);

        starImages = new Image[3];
        float[] starX = { -95f, 0f, 95f };
        for (int i = 0; i < 3; i++)
        {
            GameObject sGO = new GameObject("Star_" + (i + 1), typeof(RectTransform), typeof(Image));
            sGO.transform.SetParent(starsContainer.transform, false);
            RectTransform srt = sGO.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.5f, 0.5f);
            srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(starX[i], 0);
            srt.sizeDelta = new Vector2(60, 60);

            Image sImg = sGO.GetComponent<Image>();
            sImg.color = starActiveColor;
            starImages[i] = sImg;
        }

        GameObject furGO = new GameObject("Text_FurReward", typeof(RectTransform), typeof(TextMeshProUGUI));
        furGO.transform.SetParent(boxGO.transform, false);
        RectTransform rtFur = furGO.GetComponent<RectTransform>();
        rtFur.anchorMin = new Vector2(0.5f, 0.5f);
        rtFur.anchorMax = new Vector2(0.5f, 0.5f);
        rtFur.pivot = new Vector2(0.5f, 0.5f);
        rtFur.anchoredPosition = new Vector2(0, -45);
        rtFur.sizeDelta = new Vector2(500, 55);

        furRewardText = furGO.GetComponent<TextMeshProUGUI>();
        furRewardText.text = "Fur: +0";
        furRewardText.fontSize = 32;
        furRewardText.fontStyle = FontStyles.Bold;
        furRewardText.alignment = TextAlignmentOptions.Center;
        furRewardText.color = Color.white;

        leftButton = CreateStyledButton(boxGO.transform, "Button_Shop", "Back to Shop",
            new Vector2(-140, -165), new Vector2(210, 60), new Color(0.25f, 0.45f, 0.7f, 1f));
        leftButtonText = leftButton.GetComponentInChildren<TextMeshProUGUI>();

        rightButton = CreateStyledButton(boxGO.transform, "Button_Action", "Next Day",
            new Vector2(140, -165), new Vector2(210, 60), new Color(0.18f, 0.75f, 0.35f, 1f));
        rightButtonText = rightButton.GetComponentInChildren<TextMeshProUGUI>();
    }

    private Button CreateStyledButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color btnColor)
    {
        GameObject btnGO = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        btnGO.transform.SetParent(parent, false);

        RectTransform rt = btnGO.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = btnGO.GetComponent<Image>();
        img.color = btnColor;

        Button btn = btnGO.GetComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.highlightedColor = btnColor * 1.15f;
        cb.pressedColor = btnColor * 0.85f;
        btn.colors = cb;

        GameObject textGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGO.transform.SetParent(btnGO.transform, false);
        RectTransform trt = textGO.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textGO.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 26;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        return btn;
    }
}