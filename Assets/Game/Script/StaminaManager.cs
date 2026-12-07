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

    [Header("--- NGƯỠNG KHÓA ĐIỀU KHIỂN (15%) ---")]
    [Tooltip("Ngưỡng phần trăm thể lực tối thiểu để có thể điều khiển găng tay (15%)")]
    [SerializeField] private float exhaustionPercent = 0.15f;

    public float CurrentStamina => currentStamina;
    public float MaxStamina => maxStamina;
    public bool IsHolding => isHolding;
    public float ExhaustionThreshold => maxStamina * exhaustionPercent;
    public bool IsExhausted => currentStamina < ExhaustionThreshold;

    private void Awake()
    {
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
        if (isHolding && (Time.time - lastHoldConsumeTime > 0.08f))
        {
            isHolding = false;
        }

        if (currentStamina < maxStamina && !isHolding)
        {
            currentStamina += staminaRegenRate * Time.deltaTime;
            currentStamina = Mathf.Min(currentStamina, maxStamina);
            OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        }
    }

    public bool TryConsumeStamina(float cost)
    {
        if (currentStamina < ExhaustionThreshold || currentStamina < cost)
        {
            OnExhausted?.Invoke();
            return false;
        }

        currentStamina -= cost;
        staminaSpentOnCurrentCat += cost; 
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        return true;
    }

    public bool ConsumeHoldingStamina(float drainPerSecond)
    {
        if (currentStamina < ExhaustionThreshold)
        {
            isHolding = false;
            lastHoldConsumeTime = -1f;
            OnExhausted?.Invoke();
            return false;
        }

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

    public void RestoreStamina(float amount)
    {
        if (amount <= 0f) return;
        currentStamina = Mathf.Min(currentStamina + amount, maxStamina);
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        Debug.Log($"<color=#00FF7F><b>[StaminaManager] Hồi phục +{amount} thể lực!</b> Hiện có: {currentStamina:F1}/{maxStamina}</color>");
    }

    public bool IsStaminaFull => currentStamina >= maxStamina;
}
