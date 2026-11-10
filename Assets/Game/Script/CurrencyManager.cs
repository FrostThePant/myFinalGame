using System;
using UnityEngine;

/// <summary>
/// Quản lý trung tâm cho hệ thống tiền tệ trong game (Lông mèo - Fur Balls).
/// Đóng vai trò Single Source of Truth cho toàn bộ dự án, hỗ trợ giao dịch an toàn và phát sự kiện cập nhật UI.
/// </summary>
public static class CurrencyManager
{
    public const string FUR_PREFS_KEY = "TotalFurBalls";

    /// <summary>
    /// Sự kiện phát ra khi số lượng Lông Mèo thay đổi (tham số: số lông hiện tại mới nhất)
    /// </summary>
    public static event Action<int> OnFurChanged;

    private static int _cachedFur = -1;

    /// <summary>
    /// Lấy số lượng Lông Mèo hiện có trong ví
    /// </summary>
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

    /// <summary>
    /// Cộng thêm Lông Mèo vào ví (khi bắt mèo, nhận thưởng thắng/thua)
    /// </summary>
    public static void AddFur(int amount)
    {
        if (amount <= 0) return;

        int newTotal = CurrentFur + amount;
        SetFur(newTotal);

        Debug.Log($"<color=#FFD700><b>[CurrencyManager] +{amount} Lông Mèo!</b> Tổng số dư: {newTotal}</color>");
    }

    /// <summary>
    /// Kiểm tra người chơi có đủ số lông để mua vật phẩm hay không
    /// </summary>
    public static bool HasEnoughFur(int cost)
    {
        if (cost <= 0) return true;
        return CurrentFur >= cost;
    }

    /// <summary>
    /// Thao tác giao dịch an toàn: kiểm tra số dư và trừ tiền nếu đủ
    /// </summary>
    /// <param name="cost">Số tiền cần trừ</param>
    /// <returns>True nếu giao dịch thành công; False nếu không đủ tiền</returns>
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

    /// <summary>
    /// Cập nhật trực tiếp số dư ví (ghi vào PlayerPrefs và bắn sự kiện)
    /// </summary>
    public static void SetFur(int value)
    {
        value = Mathf.Max(0, value);
        _cachedFur = value;

        PlayerPrefs.SetInt(FUR_PREFS_KEY, value);
        PlayerPrefs.Save();

        OnFurChanged?.Invoke(value);
    }

    /// <summary>
    /// Reset ví về 0 (dùng khi cần xóa dữ liệu test)
    /// </summary>
    public static void ResetWallet()
    {
        SetFur(0);
        Debug.Log("<color=red>[CurrencyManager] Đã reset ví Lông Mèo về 0.</color>");
    }

    /// <summary>
    /// Nạp nhanh tiền để phục vụ test tính năng mua sắm
    /// </summary>
    public static void AddDebugFur(int amount = 500)
    {
        AddFur(amount);
    }
}
