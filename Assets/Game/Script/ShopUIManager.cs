using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Quản lý toàn bộ UI Quầy Bán Hàng (Shop Counter UI) và Popup Cửa Hàng Đặc Biệt (Mua bằng tiền thật).
/// Xử lý khóa di chuyển nhân vật khi mở UI, các nút thoát (Back / X) và phím ESC.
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

        // Gắn sự kiện placeholder cho các sản phẩm
        BindPlaceholderButtons();
    }

    private void OnEnable()
    {
        // Khóa di chuyển của Player khi UI Quầy được bật
        SetPlayerMovement(false);
    }

    private void OnDisable()
    {
        // Mở lại di chuyển cho Player khi UI Quầy bị tắt
        SetPlayerMovement(true);
    }

    private void Update()
    {
        // Xử lý phím ESC mượt mà theo từng tầng UI
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            HandleEscapePress();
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

        SetPlayerMovement(false);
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

    /// <summary>
    /// Kiểm tra xem bất kỳ phần nào của UI Quầy đang hiển thị không
    /// </summary>
    public bool IsShopOpen()
    {
        return gameObject.activeSelf && 
               ((shopPanel != null && shopPanel.activeSelf) || 
                (specialShopPopup != null && specialShopPopup.activeSelf));
    }

    /// <summary>
    /// Xử lý phím Escape: nếu popup đặc biệt đang mở thì đóng nó trước, nếu không thì đóng toàn bộ shop
    /// </summary>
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

    /// <summary>
    /// Khóa hoặc mở khóa di chuyển của người chơi trong Scene
    /// </summary>
    private void SetPlayerMovement(bool enable)
    {
        PlayerControl player = Object.FindFirstObjectByType<PlayerControl>();
        if (player != null)
        {
            player.SetCanMove(enable);
            player.enabled = enable;
        }
    }

    /// <summary>
    /// Gắn phản hồi bấm thử cho các ô sản phẩm chưa có logic thực tế
    /// </summary>
    private void BindPlaceholderButtons()
    {
        if (regularProductButtons != null)
        {
            for (int i = 0; i < regularProductButtons.Length; i++)
            {
                int index = i + 1;
                Button btn = regularProductButtons[i];
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() =>
                    {
                        Debug.Log($"<color=cyan>[Quầy Bán Hàng] Nhấp vào vật phẩm thường #{index}</color>");
                    });
                }
            }
        }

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
                        Debug.Log($"<color=yellow>[Cửa Hàng Đặc Biệt] Nhấp mua gói tiền thật #{index} (Chức năng mua sẽ cập nhật sau)</color>");
                    });
                }
            }
        }
    }
}
