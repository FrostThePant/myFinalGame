using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro; // Dùng TextMeshPro hiển thị UI

public class GameManager : MonoBehaviour
{
    // Singleton Pattern: Để bất kỳ script nào cũng có thể gọi GameManager.Instance dễ dàng
    public static GameManager Instance { get; private set; }

    [Header("--- THAM CHIẾU HỆ THỐNG ---")]
    [SerializeField] private GrassManager grassManager;
    [SerializeField] private StaminaManager staminaManager;

    [Header("--- TIẾN ĐỘ MÀN CHƠI ---")]
    [Tooltip("Tổng số mèo cần bắt để chiến thắng màn này")]
    [SerializeField] private int totalCatsInMatch;
    private int remainingCats;
    private int collectedFurBalls = 0; // Số búi lông nhặt được trong trận

    [Header("--- GIAO DIỆN UI (TEXT) ---")]
    [Tooltip("Kéo thả Text hiển thị số mèo còn lại (Ví dụ: 'Mèo còn lại: 5')")]
    [SerializeField] private TextMeshProUGUI remainAmountText;
    [Tooltip("Kéo thả Text hiển thị số Cỏ mèo (Ví dụ: 'Cỏ: 3/3')")]
    [SerializeField] private TextMeshProUGUI grassText;
    [Tooltip("Kéo thả Text hiển thị Thể lực (Ví dụ: 'Thể lực: 100/100')")]
    [SerializeField] private TextMeshProUGUI staminaText;
    [Tooltip("Kéo thả Text hiển thị số Búi lông nhặt được")]
    [SerializeField] private TextMeshProUGUI furCollectedText;

    // Trạng thái trận đấu
    public enum MatchState { Playing, Victory, Defeat }
    private MatchState currentMatchState = MatchState.Playing;

    // Events để UI bật/tắt Popup Thắng hoặc Thua
    public event Action<int> OnMatchVictory; // Truyền vào tổng số lông nhận được (100%)
    public event Action<int> OnMatchDefeat;  // Truyền vào số lông giữ lại (25%)

    public MatchState CurrentMatchState => currentMatchState;
    public int RemainingCats => remainingCats;
    public int CollectedFurBalls => collectedFurBalls;

    private void Awake()
    {
        // Khởi tạo Singleton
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


    /// <summary>
    /// Đảm bảo Canvas và 4 TextMeshPro luôn luôn tồn tại và hiển thị khi bấm Play
    /// Kể cả khi chưa kịp kéo thả trong Unity Editor.
    /// </summary>
    private void EnsureRuntimeHUD()
    {
        // 1. Thử tìm các Text có sẵn trong Scene trước
        if (remainAmountText == null) remainAmountText = GameObject.Find("Text_RemainingCats")?.GetComponent<TextMeshProUGUI>();
        if (grassText == null) grassText = GameObject.Find("Text_Grass")?.GetComponent<TextMeshProUGUI>();
        if (staminaText == null) staminaText = GameObject.Find("Text_Stamina")?.GetComponent<TextMeshProUGUI>();
        if (furCollectedText == null) furCollectedText = GameObject.Find("Text_Fur")?.GetComponent<TextMeshProUGUI>();

        // Nếu đã đủ 4 Text thì không cần tạo mới
        if (remainAmountText != null && grassText != null && staminaText != null && furCollectedText != null)
            return;

        // 2. Tìm hoặc tự động tạo HUD_Canvas nếu chưa có
        GameObject canvasGO = GameObject.Find("HUD_Canvas");
        if (canvasGO == null)
        {
            Canvas existingCanvas = FindFirstObjectByType<Canvas>();
            if (existingCanvas != null)
            {
                canvasGO = existingCanvas.gameObject;
            }
            else
            {
                canvasGO = new GameObject("HUD_Canvas");
                Canvas canvas = canvasGO.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 100;

                UnityEngine.UI.CanvasScaler scaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;

                canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }
        }

        // 3. Đảm bảo có EventSystem cho tương tác UI
        if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        // 4. Tự động sinh Text còn thiếu
        if (grassText == null)
        {
            grassText = CreateOrGetRuntimeTMP(canvasGO.transform, "Text_Grass", "Cỏ mèo: 3/3",
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(50, -50), new Vector2(450, 55), 36,
                new Color(0.25f, 0.95f, 0.35f, 1f), TextAlignmentOptions.Left);
        }

        if (staminaText == null)
        {
            staminaText = CreateOrGetRuntimeTMP(canvasGO.transform, "Text_Stamina", "Thể lực: 100/100",
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(50, -115), new Vector2(450, 55), 32,
                new Color(0.2f, 0.85f, 1f, 1f), TextAlignmentOptions.Left);
        }

        if (remainAmountText == null)
        {
            remainAmountText = CreateOrGetRuntimeTMP(canvasGO.transform, "Text_RemainingCats", "Mèo còn lại: 10",
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-50, -50), new Vector2(450, 55), 36,
                new Color(1f, 0.65f, 0.2f, 1f), TextAlignmentOptions.Right);
        }

        if (furCollectedText == null)
        {
            furCollectedText = CreateOrGetRuntimeTMP(canvasGO.transform, "Text_Fur", "Lông: 0",
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-50, -115), new Vector2(450, 55), 32,
                new Color(1f, 0.9f, 0.25f, 1f), TextAlignmentOptions.Right);
        }
    }

    /// <summary>
    /// Đảm bảo luôn có nút Booster Cà phê ở góc dưới bên phải màn hình
    /// </summary>
    private void EnsureCoffeeBooster()
    {
        CoffeeBoosterUI existing = FindFirstObjectByType<CoffeeBoosterUI>();
        if (existing != null)
        {
            existing.EnsureUI();
            return;
        }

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
            CoffeeBoosterUI booster = boosterGO.AddComponent<CoffeeBoosterUI>();
            booster.EnsureUI();
            Debug.Log("<color=green>[GameManager] Đã khởi tạo CoffeeBoosterUI trên HUD_Canvas thành công!</color>");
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
        // Tự động tìm GrassManager và StaminaManager nếu chưa kéo tay
        if (grassManager == null)
        {
            grassManager = FindFirstObjectByType<GrassManager>();
        }

        if (staminaManager == null)
        {
            staminaManager = FindFirstObjectByType<StaminaManager>();
        }

        // Đảm bảo cập nhật lại lần nữa nếu cần
        EnsureRuntimeHUD();
        EnsureCoffeeBooster();

        // Đăng ký lắng nghe sự kiện từ GrassManager
        if (grassManager != null)
        {
            grassManager.OnGameOver += HandleGameOver;
            grassManager.OnGrassChanged += HandleGrassChanged;
        }

        // Đăng ký lắng nghe sự kiện từ StaminaManager
        if (staminaManager != null)
        {
            staminaManager.OnStaminaChanged += HandleStaminaChanged;
        }

        UpdateUI();
    }

    private void OnDestroy()
    {
        // Hủy đăng ký event khi Scene bị đóng để dọn dẹp bộ nhớ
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

    // --- CẬP NHẬT TỔNG SỐ MÈO CỦA MÀN TỪ SPAWNER ---
    public void SetTotalCats(int total)
    {
        totalCatsInMatch = total;
        remainingCats = total;
        UpdateUI();
    }

    // --- 1. XỬ LÝ KHI BẮT ĐƯỢC 1 CON MÈO ---
    public void RegisterCatCaptured(CatData catData)
    {
        if (currentMatchState != MatchState.Playing) return;

        // Cộng tiền thưởng Búi Lông
        collectedFurBalls += catData.RewardFur;

        // Giảm số mèo còn lại
        remainingCats--;
        UpdateUI();

        // Kiểm tra điều kiện CHIẾN THẮNG: Đã bắt hết mèo trong màn!
        if (remainingCats <= 0)
        {
            TriggerVictory();
        }
    }

    // --- 2. XỬ LÝ KHI BỊ LỌT MÈO (ĐÂM TRÚNG PLAYER) ---
    public void RegisterCatEscaped()
    {
        if (currentMatchState != MatchState.Playing) return;

        // Trừ số mèo còn lại (nhưng KHÔNG cộng tiền thưởng)
        remainingCats--;
        UpdateUI();

        // Nếu hết mèo mà người chơi vẫn còn Cỏ -> Vẫn tính Thắng!
        if (remainingCats <= 0 && (grassManager == null || !grassManager.IsGameOver))
        {
            TriggerVictory();
        }
    }

    // --- 3. PHÁN QUYẾT CHIẾN THẮNG (THEO GDD) ---
    private void TriggerVictory()
    {
        currentMatchState = MatchState.Victory;
        Debug.Log($"<color=green><b>CHIẾN THẮNG! Nhận 100% thưởng: {collectedFurBalls} Búi lông!</b></color>");

        // Lưu số lông này vào ví tiền vĩnh viễn (Save Game / PlayerPrefs)
        AddFurToWallet(collectedFurBalls);

        OnMatchVictory?.Invoke(collectedFurBalls);
        ShowEndGamePopup(true, collectedFurBalls);
    }

    // --- 4. PHÁN QUYẾT THUA CUỘC (THEO GDD: CHỈ GIỮ LẠI 25% LÔNG) ---
    private void HandleGameOver()
    {
        if (currentMatchState != MatchState.Playing) return;

        currentMatchState = MatchState.Defeat;

        // Luật GDD: Thua cuộc chỉ giữ lại 25% số Búi Lông đã nhặt (làm tròn xuống)
        int keptFur = Mathf.FloorToInt(collectedFurBalls * 0.25f);
        Debug.Log($"<color=red><b>THẤT BẠI! Phạt giữ lại 25%: {keptFur}/{collectedFurBalls} Búi lông!</b></color>");

        // Lưu 25% này vào ví tiền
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
        // Sử dụng CurrencyManager tập trung để lưu và phát sự kiện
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
            grassText.text = $"Cỏ mèo: {current}/{max}";
        }
    }

    private void UpdateStaminaUI(float current, float max)
    {
        if (staminaText != null)
        {
            staminaText.text = $"Thể lực: {Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }
    }

    private void UpdateUI()
    {
        if (remainAmountText != null)
        {
            remainAmountText.text = $"Mèo còn lại: {remainingCats}";
        }

        if (furCollectedText != null)
        {
            furCollectedText.text = $"Lông: {collectedFurBalls}";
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

    // --- 5. CHỨC NĂNG CHUYỂN MÀN CHƠI ---
    public void RestartMatch()
    {
        // Tải lại Scene hiện tại để chơi lại
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToShop()
    {
        // Chuyển về ShopScene để mua đồ nâng cấp
        SceneManager.LoadScene("ShopScene");
    }
}