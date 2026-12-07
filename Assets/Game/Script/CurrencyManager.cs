using System;
using UnityEngine;

public static class CurrencyManager
{
    public const string FUR_PREFS_KEY = "TotalFurBalls";

    public static event Action<int> OnFurChanged;

    private static int _cachedFur = -1;

    public static int CurrentFur
    {
        get
        {
            if (_cachedFur < 0)
            {
                _cachedFur = PlayerPrefs.GetInt(FUR_PREFS_KEY, 0);
            }
            return _cachedFur;
        }
    }

    public static void AddFur(int amount)
    {
        if (amount <= 0) return;

        int newTotal = CurrentFur + amount;
        SetFur(newTotal);

        Debug.Log($"<color=#FFD700><b>[CurrencyManager] +{amount} Lông Mèo!</b> Tổng số dư: {newTotal}</color>");
    }

    public static bool HasEnoughFur(int cost)
    {
        if (cost <= 0) return true;
        return CurrentFur >= cost;
    }

    public static bool TrySpendFur(int cost)
    {
        if (cost < 0) return false;

        if (!HasEnoughFur(cost))
        {
            Debug.LogWarning($"[CurrencyManager] Không đủ Lông Mèo! Cần: {cost}, Hiện có: {CurrentFur}");
            return false;
        }

        int newTotal = CurrentFur - cost;
        SetFur(newTotal);

        Debug.Log($"<color=#FFA500><b>[CurrencyManager] Đã tiêu {cost} Lông Mèo!</b> Số dư còn lại: {newTotal}</color>");
        return true;
    }

    public static void SetFur(int value)
    {
        value = Mathf.Max(0, value);
        _cachedFur = value;

        PlayerPrefs.SetInt(FUR_PREFS_KEY, value);
        PlayerPrefs.Save();

        OnFurChanged?.Invoke(value);
    }

    public static void ResetWallet()
    {
        SetFur(0);
        Debug.Log("<color=red>[CurrencyManager] Đã reset ví Lông Mèo về 0.</color>");
    }

    public static void AddDebugFur(int amount = 500)
    {
        AddFur(amount);
    }
}
