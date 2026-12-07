using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance { get; private set; }

    [Header("--- THAM CHIẾU UI ---")]
    [Tooltip("Nút bấm tạm dừng ở góc trên cùng bên phải")]
    [SerializeField] private Button pauseButton;

    [Tooltip("Bảng Popup Menu hiển thị khi tạm dừng")]
    [SerializeField] private GameObject pausePanel;

    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button quitShopButton;

    public bool IsPaused { get; private set; } = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        AutoFindReferences();
        BindEvents();
    }

    private void Start()
    {
        AutoFindReferences();
        BindEvents();
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            TogglePause();
        }
    }

    public void AutoFindReferences()
    {
        if (pauseButton == null)
        {
            Transform t = transform.Find("Button_Pause");
            if (t == null && transform.parent != null) t = transform.parent.Find("Button_Pause");
            if (t != null) pauseButton = t.GetComponent<Button>();
        }

        if (pausePanel == null)
        {
            Transform t = transform.Find("PauseMenuPanel");
            if (t == null && transform.parent != null) t = transform.parent.Find("PauseMenuPanel");
            if (t != null) pausePanel = t.gameObject;
        }

        if (pausePanel != null)
        {
            if (resumeButton == null)
                resumeButton = pausePanel.transform.Find("Button_Resume")?.GetComponent<Button>();
            if (restartButton == null)
                restartButton = pausePanel.transform.Find("Button_Restart")?.GetComponent<Button>();
            if (quitShopButton == null)
                quitShopButton = pausePanel.transform.Find("Button_QuitShop")?.GetComponent<Button>();
        }
    }

    public void BindEvents()
    {
        if (pauseButton != null)
        {
            pauseButton.onClick.RemoveAllListeners();
            pauseButton.onClick.AddListener(TogglePause);
        }

        if (resumeButton != null)
        {
            resumeButton.onClick.RemoveAllListeners();
            resumeButton.onClick.AddListener(Resume);
        }

        if (restartButton != null)
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(Restart);
        }

        if (quitShopButton != null)
        {
            quitShopButton.onClick.RemoveAllListeners();
            quitShopButton.onClick.AddListener(QuitToShop);
        }
    }

    public void TogglePause()
    {
        if (IsPaused) Resume();
        else Pause();
    }

    public void Pause()
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentMatchState != GameManager.MatchState.Playing)
            return;

        IsPaused = true;
        Time.timeScale = 0f;
        if (pausePanel != null) pausePanel.SetActive(true);
    }

    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartMatch();
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    public void QuitToShop()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ReturnToShop();
        }
        else
        {
            MainMenuManager.ReturnDirectlyToShop = true;
            PlayerPrefs.SetInt("ReturnDirectlyToShop", 1);
            PlayerPrefs.Save();
            SceneManager.LoadScene("ShopScene");
        }
    }
}
