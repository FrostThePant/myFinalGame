using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Gắn vào bàn thu ngân (ReceiptTable) để kích hoạt mở UI Quầy Bán Hàng khi người chơi lại gần và bấm phím E.
/// Hỗ trợ cả Trigger Collider 2D và kiểm tra khoảng cách (Distance fallback) để đảm bảo độ tin cậy tuyệt đối.
/// </summary>
public class ReceiptTableTrigger : MonoBehaviour
{
    [Header("Tham chiếu UI")]
    public ShopUIManager shopUIManager;

    [Header("Gợi ý bấm phím (Floating Prompt)")]
    public GameObject hintPrompt; // GameObject chữ "[E] Quầy Thu Ngân" hiển thị khi lại gần

    [Header("Khoảng cách tương tác")]
    [Tooltip("Khoảng cách tối đa giữa Player và bàn để có thể bấm E")]
    public float interactionDistance = 5.0f;
    public Transform customCenter; // Điểm tâm tương tác (nếu bàn có sprite nằm lệch tâm)

    private bool isPlayerTriggered = false;
    private Transform playerTransform;

    private void Start()
    {
        // Tự động tìm ShopUIManager nếu chưa kéo
        if (shopUIManager == null)
        {
            shopUIManager = Object.FindFirstObjectByType<ShopUIManager>(FindObjectsInactive.Include);
        }

        // Tự động tìm Player
        FindPlayer();

        // Tự động tìm điểm tâm tương tác (nếu có child Square)
        if (customCenter == null)
        {
            Transform square = transform.Find("Square");
            if (square != null)
            {
                customCenter = square;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isPlayerTriggered = true;
            playerTransform = collision.transform;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isPlayerTriggered = false;
        }
    }

    private void Update()
    {
        // 1. Kiểm tra sự gần kề của người chơi (kết hợp cả Trigger và Distance)
        bool isNearby = isPlayerTriggered;

        if (!isNearby)
        {
            if (playerTransform == null)
            {
                FindPlayer();
            }

            if (playerTransform != null)
            {
                Vector3 center = customCenter != null ? customCenter.position : transform.position;
                float dist = Vector2.Distance(playerTransform.position, center);
                if (dist <= interactionDistance)
                {
                    isNearby = true;
                }
            }
        }

        // Nếu Shop đang mở thì ẩn gợi ý E
        bool isShopOpen = shopUIManager != null && shopUIManager.IsShopOpen();
        if (hintPrompt != null)
        {
            hintPrompt.SetActive(isNearby && !isShopOpen);
        }

        // 2. Nhận phím E để mở Quầy Bán Hàng
        if (isNearby && !isShopOpen)
        {
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                OpenShop();
            }
        }
    }

    public void OpenShop()
    {
        if (shopUIManager == null)
        {
            shopUIManager = Object.FindFirstObjectByType<ShopUIManager>(FindObjectsInactive.Include);
        }

        if (shopUIManager != null)
        {
            shopUIManager.OpenShop();
        }
        else
        {
            Debug.LogWarning("[ReceiptTableTrigger] Chưa tìm thấy ShopUIManager trong Scene!");
        }
    }

    private void FindPlayer()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            playerTransform = p.transform;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = customCenter != null ? customCenter.position : transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(center, interactionDistance);
    }
}
