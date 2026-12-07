using UnityEngine;
using UnityEngine.InputSystem;

public class ReceiptTableTrigger : MonoBehaviour
{
    [Header("Tham chiếu UI")]
    public ShopUIManager shopUIManager;

    [Header("Gợi ý bấm phím (Floating Prompt)")]
    public GameObject hintPrompt;

    [Header("Khoảng cách tương tác")]
    [Tooltip("Khoảng cách tối đa giữa Player và bàn để có thể bấm E")]
    public float interactionDistance = 5.0f;
    public Transform customCenter;

    private bool isPlayerTriggered = false;
    private Transform playerTransform;

    private void Start()
    {
        if (shopUIManager == null)
        {
            shopUIManager = Object.FindFirstObjectByType<ShopUIManager>(FindObjectsInactive.Include);
        }

        FindPlayer();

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

        bool isShopOpen = shopUIManager != null && shopUIManager.IsShopOpen();
        if (hintPrompt != null)
        {
            hintPrompt.SetActive(isNearby && !isShopOpen);
        }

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
