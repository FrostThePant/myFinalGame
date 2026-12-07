using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("--- THAM CHIẾU HỆ THỐNG ---")]
    [SerializeField] private GrassManager grassManager;
    [SerializeField] private StaminaManager staminaManager;

    [Header("--- TIẾN ĐỘ MÀN CHƠI ---")]
    [Tooltip("Tổng số mèo cần bắt để chiến thắng màn này")]
    [SerializeField] private int totalCatsInMatch;
    private int remainingCats;
    private int capturedCats = 0;
    private int collectedFurBalls = 0;

    [Header("--- GIAO DIỆN UI (TEXT) ---")]
    [Tooltip("Kéo thả Text hiển thị số mèo còn lại (Ví dụ: 'Mèo còn lại: 5')")]
    [SerializeField] private TextMeshProUGUI remainAmountText;
    [Tooltip("Kéo thả Text hiển thị số Cỏ mèo (Ví dụ: 'Cỏ: 3/3')")]
    [SerializeField] private TextMeshProUGUI grassText;
    [Tooltip("Kéo thả Text hiển thị Thể lực (Ví dụ: 'Thể lực: 100/100')")]
    [SerializeField] private TextMeshProUGUI staminaText;
    [Tooltip("Kéo thả Text hiển thị số Búi lông nhặt được")]
    [SerializeField] private TextMeshProUGUI furCollectedText;

    [Header("--- ÂM THANH (FMOD) ---")]
    public FMODUnity.EventReference uiClickSFX;

    public enum MatchState { Playing, Victory, Defeat }
    private MatchState currentMatchState = MatchState.Playing;

    public event Action<int> OnMatchVictory;
    public event Action<int> OnMatchDefeat;

    public MatchState CurrentMatchState => currentMatchState;
    public int RemainingCats => remainingCats;
    public int CapturedCats => capturedCats;
    public int CollectedFurBalls => collectedFurBalls;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        remainingCats = totalCatsInMatch;
        EnsureRuntimeHUD();
        EnsureCoffeeBooster();
    }


    private void EnsureRuntimeHUD()
    {
        if (remainAmountText == null) remainAmountText = GameObject.Find("Text_RemainingCats")?.GetComponent<TextMeshProUGUI>();
        if (grassText == null) grassText = GameObject.Find("Text_Grass")?.GetComponent<TextMeshProUGUI>();
        if (staminaText == null) staminaText = GameObject.Find("Text_Stamina")?.GetComponent<TextMeshProUGUI>();
        if (furCollectedText == null) furCollectedText = GameObject.Find("Text_Fur")?.GetComponent<TextMeshProUGUI>();

        if (furCollectedText != null && furCollectedText.gameObject.activeSelf)
        {
            furCollectedText.gameObject.SetActive(false);
        }

        if (staminaText != null && staminaText.gameObject.activeSelf)
        {
            staminaText.gameObject.SetActive(false);
        }
    }

    private void EnsureCoffeeBooster()
    {
        CoffeeBoosterUI booster = FindFirstObjectByType<CoffeeBoosterUI>(FindObjectsInactive.Include);
        if (booster != null)
        {
            booster.AutoFindReferences();
        }
    }

    private TextMeshProUGUI CreateOrGetRuntimeTMP(
        Transform parent, string name, string defaultText,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPosition, Vector2 sizeDelta,
        float fontSize, Color color, TextAlignmentOptions alignment)
    {
        Transform child = parent.Find(name);
        GameObject go;
        if (child == null)
        {
            go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
        }
        else
        {
            go = child.gameObject;
        }

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = sizeDelta;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (tmp == null) tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = defaultText;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.fontStyle = FontStyles.Bold;

        return tmp;
    }

    private void Start()
    {
        if (grassManager == null)
        {
            grassManager = FindFirstObjectByType<GrassManager>();
        }

        if (staminaManager == null)
        {
            staminaManager = FindFirstObjectByType<StaminaManager>();
        }

        EnsureRuntimeHUD();
        EnsureCoffeeBooster();

        if (grassManager != null)
        {
            grassManager.OnGameOver += HandleGameOver;
            grassManager.OnGrassChanged += HandleGrassChanged;
        }

        if (staminaManager != null)
        {
            staminaManager.OnStaminaChanged += HandleStaminaChanged;
        }

        UpdateUI();
        BindAllButtonClickSFX();
    }

    private void BindAllButtonClickSFX()
    {
        foreach (UnityEngine.UI.Button btn in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            btn.onClick.AddListener(PlayUIClickSFX);
        }
    }

    public void PlayUIClickSFX()
    {
        if (!uiClickSFX.IsNull) FMODUnity.RuntimeManager.PlayOneShot(uiClickSFX);
    }

    private void OnDestroy()
    {
        if (grassManager != null)
        {
            grassManager.OnGameOver -= HandleGameOver;
            grassManager.OnGrassChanged -= HandleGrassChanged;
        }

        if (staminaManager != null)
        {
            staminaManager.OnStaminaChanged -= HandleStaminaChanged;
        }
    }

    public void SetTotalCats(int total)
    {
        totalCatsInMatch = total;
        remainingCats = total;
        capturedCats = 0;
        UpdateUI();
    }

    public void RegisterCatCaptured(CatData catData)
    {
        if (currentMatchState != MatchState.Playing) return;

        capturedCats++;
        collectedFurBalls += catData.RewardFur;

        remainingCats--;
        UpdateUI();

        if (remainingCats <= 0)
        {
            TriggerVictory();
        }
    }

    public void RegisterCatEscaped()
    {
        if (currentMatchState != MatchState.Playing) return;

        remainingCats--;
        UpdateUI();

        if (remainingCats <= 0 && (grassManager == null || !grassManager.IsGameOver))
        {
            TriggerVictory();
        }
    }

    private void TriggerVictory()
    {
        currentMatchState = MatchState.Victory;
        Debug.Log($"<color=green><b>CHIẾN THẮNG! Nhận 100% thưởng: {collectedFurBalls} Búi lông!</b></color>");

        AddFurToWallet(collectedFurBalls);

        OnMatchVictory?.Invoke(collectedFurBalls);
        ShowEndGamePopup(true, collectedFurBalls);
    }

    private void HandleGameOver()
    {
        if (currentMatchState != MatchState.Playing) return;

        currentMatchState = MatchState.Defeat;

        int keptFur = Mathf.FloorToInt(collectedFurBalls * 0.25f);
        Debug.Log($"<color=red><b>THẤT BẠI! Phạt giữ lại 25%: {keptFur}/{collectedFurBalls} Búi lông!</b></color>");

        AddFurToWallet(keptFur);

        OnMatchDefeat?.Invoke(keptFur);
        ShowEndGamePopup(false, keptFur);
    }

    private void ShowEndGamePopup(bool victory, int fur)
    {
        EndGamePopup popup = null;
        GameObject canvasGO = GameObject.Find("HUD_Canvas");
        if (canvasGO != null)
        {
            Transform t = canvasGO.transform.Find("EndGamePopup");
            if (t != null) popup = t.GetComponent<EndGamePopup>();
        }

        if (popup == null)
        {
            popup = FindFirstObjectByType<EndGamePopup>(FindObjectsInactive.Include);
        }

        if (popup != null)
        {
            popup.gameObject.SetActive(true);
            if (victory)
                popup.ShowVictory(fur);
            else
                popup.ShowDefeat(fur);
        }
        else
        {
            Debug.LogWarning("[GameManager] Không tìm thấy EndGamePopup trong Scene!");
        }
    }

    private void AddFurToWallet(int amount)
    {
        CurrencyManager.AddFur(amount);
    }

    private void HandleGrassChanged(int current, int max)
    {
        UpdateGrassUI(current, max);
    }

    private void HandleStaminaChanged(float current, float max)
    {
        UpdateStaminaUI(current, max);
    }

    private void UpdateGrassUI(int current, int max)
    {
        if (grassText != null)
        {
            grassText.text = $"{current}/{max}";
        }
    }

    private void UpdateStaminaUI(float current, float max)
    {
        if (staminaText != null)
        {
            staminaText.text = $"Stamina: {Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }
    }

    private void UpdateUI()
    {
        if (remainAmountText != null)
        {
            remainAmountText.text = $"{remainingCats}";
        }

        if (furCollectedText != null)
        {
            furCollectedText.text = $"Fur: {collectedFurBalls}";
        }

        if (grassManager != null)
        {
            UpdateGrassUI(grassManager.CurrentGrass, grassManager.MaxGrass);
        }

        if (staminaManager != null)
        {
            UpdateStaminaUI(staminaManager.CurrentStamina, staminaManager.MaxStamina);
        }
    }

    public void RestartMatch()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToShop()
    {
        MainMenuManager.ReturnDirectlyToShop = true;
        PlayerPrefs.SetInt("ReturnDirectlyToShop", 1);
        PlayerPrefs.Save();

        SceneManager.LoadScene("ShopScene");
    }
}