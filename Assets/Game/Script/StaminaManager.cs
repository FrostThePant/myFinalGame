using System;
using UnityEngine;

public class StaminaManager : MonoBehaviour
{
    [Header("--- THÔNG SỐ THỂ LỰC ---")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaRegenRate = 15f; 
    private float currentStamina;

    private float staminaSpentOnCurrentCat = 0f;

    private bool isHolding = false;
    private float lastHoldConsumeTime = -1f;

    public event Action<float, float> OnStaminaChanged; 
    public event Action OnExhausted;                

    public float CurrentStamina => currentStamina;
    public float MaxStamina => maxStamina;
    public bool IsHolding => isHolding;

    private void Awake()
    {
        // Đọc cấp độ Găng Tay Ma Thuật từ Shop (Cấp 1: 100, mỗi cấp tiếp theo +10 thể lực tối đa)
        int gloveLevel = PlayerPrefs.GetInt("GloveLevel", 1);
        maxStamina = 100f + (gloveLevel - 1) * 10f;
        currentStamina = maxStamina;
    }

    private void Start()
    {
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
    }

    private void Update()
    {
        RegenStamina();
    }

    private void RegenStamina()
    {
        // Cơ chế Auto-Release an toàn (Watchdog):
        // Nếu cờ isHolding đang bật nhưng quá 0.08 giây không còn hàm nào gọi ConsumeHoldingStamina,
        // tự động hạ cờ isHolding để không bao giờ bị kẹt trạng thái giữ phím.
        if (isHolding && (Time.time - lastHoldConsumeTime > 0.08f))
        {
            isHolding = false;
        }

        // Chỉ hồi phục khi không ở trạng thái giữ phím
        if (currentStamina < maxStamina && !isHolding)
        {
            currentStamina += staminaRegenRate * Time.deltaTime;
            currentStamina = Mathf.Min(currentStamina, maxStamina);
            OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        }
    }

    public bool TryConsumeStamina(float cost)
    {
        if (currentStamina >= cost)
        {
            currentStamina -= cost;
            staminaSpentOnCurrentCat += cost; 
            OnStaminaChanged?.Invoke(currentStamina, maxStamina);
            return true;
        }

        OnExhausted?.Invoke();
        return false;
    }

    public bool ConsumeHoldingStamina(float drainPerSecond)
    {
        isHolding = true;
        lastHoldConsumeTime = Time.time;
        float drainAmount = drainPerSecond * Time.deltaTime;

        if (currentStamina >= drainAmount)
        {
            currentStamina -= drainAmount;
            staminaSpentOnCurrentCat += drainAmount;
            OnStaminaChanged?.Invoke(currentStamina, maxStamina);
            return true;
        }

        isHolding = false;
        lastHoldConsumeTime = -1f;
        OnExhausted?.Invoke();
        return false;
    }

    public void StopHolding()
    {
        isHolding = false;
        lastHoldConsumeTime = -1f;
    }

    public void RefundSpentStamina()
    {
        currentStamina += staminaSpentOnCurrentCat;
        currentStamina = Mathf.Min(currentStamina, maxStamina);
        staminaSpentOnCurrentCat = 0f;
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
    }

    public void ResetSpentStamina()
    {
        staminaSpentOnCurrentCat = 0f;
    }

    public void UpgradeMaxStamina(float bonus)
    {
        maxStamina = Mathf.Min(maxStamina + bonus, 150f);
        currentStamina = maxStamina;
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
    }

    /// <summary>
    /// Hồi phục ngay lập tức một lượng thể lực (dùng cho Booster Cốc Cà Phê)
    /// </summary>
    public void RestoreStamina(float amount)
    {
        if (amount <= 0f) return;
        currentStamina = Mathf.Min(currentStamina + amount, maxStamina);
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        Debug.Log($"<color=#00FF7F><b>[StaminaManager] Hồi phục +{amount} thể lực!</b> Hiện có: {currentStamina:F1}/{maxStamina}</color>");
    }

    /// <summary>
    /// Kiểm tra xem thể lực hiện tại đã đầy hay chưa (để tránh uống phí cà phê)
    /// </summary>
    public bool IsStaminaFull => currentStamina >= maxStamina;
}
