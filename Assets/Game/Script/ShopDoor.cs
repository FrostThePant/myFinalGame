using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class ShopDoor : MonoBehaviour
{
    public GameObject levelSelectUI;
    public GameObject hintPromptD;
    public TutorialManager tutorialManager;
    private bool isPlayerNearby = false;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isPlayerNearby = true;
            if (hintPromptD != null) hintPromptD.SetActive(true);
        }
    }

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
        if (isPlayerNearby && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (PlayerPrefs.GetInt("HasSeenTutorial", 0) == 0)
            {
                if (tutorialManager == null)
                {
                    tutorialManager = FindFirstObjectByType<TutorialManager>(FindObjectsInactive.Include);
                }

                if (tutorialManager != null)
                {
                    tutorialManager.OpenTutorial(onComplete: () =>
                    {
                        if (levelSelectUI != null) levelSelectUI.SetActive(true);
                    });
                    return;
                }
            }

            if (levelSelectUI != null)
            {
                levelSelectUI.SetActive(true);
            }
        }
    }
}
