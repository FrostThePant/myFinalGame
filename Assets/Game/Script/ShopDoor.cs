using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
public class ShopDoor : MonoBehaviour
{
    public GameObject levelSelectUI; // Kéo Panel UI chọn màn vào đây
    public GameObject hintPromptD;
    private bool isPlayerNearby = false;

    // Khi người chơi bước vào vùng cửa
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isPlayerNearby = true;
            if (hintPromptD != null) hintPromptD.SetActive(true);
            // (Tùy chọn) Bật icon gợi ý "Bấm E để vào"
        }
    }

    // Khi người chơi đi ra khỏi vùng cửa
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isPlayerNearby = false;
            if (hintPromptD != null) hintPromptD.SetActive(false);
        }
    }

    void Update()
    {
        // Khi đang đứng cạnh cửa và bấm phím E
        if (isPlayerNearby && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (levelSelectUI != null)
            {
                levelSelectUI.SetActive(true); // Bật bảng chọn Level lên
            }
        }
    }
}