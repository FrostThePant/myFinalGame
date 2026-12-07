using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class MainMenuManager : MonoBehaviour
{
    public static MainMenuManager Instance { get; private set; }

    [Header("--- CANVASES & HỆ THỐNG LIÊN QUAN ---")]
    [Tooltip("Canvas của Main Menu (chứa background cafe và các nút Start, Setting, Quit)")]
    public GameObject mainMenuCanvas;

    [Tooltip("Canvas của bảng Cài đặt Settings (chứa nút Back, Music, Sounds và Sliders)")]
    public GameObject settingsCanvas;

    [Tooltip("Canvas HUD trong Shop chứa nút Setting góc trên bên phải")]
    public GameObject shopHUDCanvas;

    [Tooltip("GameObject DialogSystem (chứa đoạn thoại giới thiệu shop lần đầu)")]
    public GameObject dialogSystem;

    [Header("--- MAIN MENU BUTTONS ---")]
    public Button continueButton;
    public Button startButton;
    public Button settingButton;
    public Button quitButton;

    [Header("--- POPUP XÁC NHẬN CHƠI LẠI (RESET GAME) ---")]
    public GameObject resetConfirmCanvas;
    public Button confirmResetButton;
    public Button cancelResetButton;

    [Header("--- SETTINGS BUTTONS & SLIDERS ---")]
    public Button backButton;
    public Button musicButton;
    public Button soundButton;
    [Tooltip("Nút QUIT nằm bên trong SettingCanvas")]
    public Button settingsQuitButton;
    public Slider musicSlider;
    public Slider soundSlider;

    [Header("--- SHOP IN-GAME UI ---")]
    [Tooltip("Nút Setting ở góc trên bên phải khi người chơi đang đi lại trong Shop")]
    public Button shopSettingButton;

    [Header("--- NHẠC NỀN (FMOD) ---")]
    public FMODUnity.StudioEventEmitter mainMenuMusic;
    public FMODUnity.EventReference shopMusicEvent;
    public FMODUnity.EventReference uiClickSFX;
    private FMOD.Studio.EventInstance shopMusicInstance;

    private bool isOpenedFromShop = false;

    public static float MusicVolume { get; private set; } = 1f;
    public static float SoundVolume { get; private set; } = 1f;

    public static bool ReturnDirectlyToShop = false;
    private const string PREF_KEY_RETURN_TO_SHOP = "ReturnDirectlyToShop";

    private const string PREF_KEY_MUSIC = "MusicVolume";
    private const string PREF_KEY_SOUND = "SoundVolume";
    private const string PREF_KEY_INTRO_DIALOG = "HasSeenIntroDialog";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        AutoFindReferences();

        MusicVolume = PlayerPrefs.GetFloat(PREF_KEY_MUSIC, 1f);
        SoundVolume = PlayerPrefs.GetFloat(PREF_KEY_SOUND, 1f);

        if (musicSlider != null)
        {
            musicSlider.minValue = 0f;
            musicSlider.maxValue = 1f;
            musicSlider.value = MusicVolume;
        }

        if (soundSlider != null)
        {
            soundSlider.minValue = 0f;
            soundSlider.maxValue = 1f;
            soundSlider.value = SoundVolume;
        }

        BindEvents();
        BindAllButtonClickSFX();

        FMODUnity.RuntimeManager.GetBus("bus:/background").setVolume(MusicVolume);
        FMODUnity.RuntimeManager.GetBus("bus:/SFX").setVolume(SoundVolume);
    }

    private void BindAllButtonClickSFX()
    {
        foreach (Button btn in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            btn.onClick.AddListener(PlayUIClickSFX);
        }
    }

    public void PlayUIClickSFX()
    {
        if (!uiClickSFX.IsNull) FMODUnity.RuntimeManager.PlayOneShot(uiClickSFX);
    }

    private void Start()
    {
        if (mainMenuMusic == null)
        {
            mainMenuMusic = GetComponent<FMODUnity.StudioEventEmitter>();
        }

        bool skipMainMenu = ReturnDirectlyToShop || PlayerPrefs.GetInt(PREF_KEY_RETURN_TO_SHOP, 0) == 1;
        ReturnDirectlyToShop = false;
        PlayerPrefs.SetInt(PREF_KEY_RETURN_TO_SHOP, 0);
        PlayerPrefs.Save();

        if (skipMainMenu)
        {
            ShowMainMenu(false);
            SetShopHUDVisible(true);
            SetPlayerCanMove(true);
        }
        else
        {
            ShowMainMenu(true);
            SetShopHUDVisible(false);
            SetPlayerCanMove(false);
        }

        if (settingsCanvas != null)
        {
            settingsCanvas.SetActive(false);
        }

        if (musicSlider != null)
        {
            musicSlider.gameObject.SetActive(false);
        }

        if (soundSlider != null)
        {
            soundSlider.gameObject.SetActive(false);
        }

        if (PlayerPrefs.GetInt(PREF_KEY_INTRO_DIALOG, 0) == 0)
        {
            Dialog d = FindFirstObjectByType<Dialog>(FindObjectsInactive.Include);
            if (d != null)
            {
                Canvas dc = d.GetComponentInParent<Canvas>(true);
                if (dc != null) dc.gameObject.SetActive(false);
                d.gameObject.SetActive(false);
            }
        }

        MeowPediaManager pedia = FindFirstObjectByType<MeowPediaManager>(FindObjectsInactive.Include);
        if (pedia != null)
        {
            pedia.gameObject.SetActive(false);
        }
        else
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (root.name == "CatInformCanvas")
                {
                    root.SetActive(false);
                    if (root.GetComponent<MeowPediaManager>() == null)
                        root.AddComponent<MeowPediaManager>();
                    break;
                }
            }
        }
    }

    private void Update()
    {
        if (Keyboard.current != null)
        {
            bool f8Pressed = Keyboard.current.f8Key.wasPressedThisFrame;
            bool rPressed = Keyboard.current.rKey.wasPressedThisFrame;

            if (f8Pressed || rPressed)
            {
                ReplayIntroDialog();
            }
        }
    }

    public void ReplayIntroDialog()
    {
        ShowMainMenu(false);

        if (settingsCanvas != null)
        {
            settingsCanvas.SetActive(false);
        }

        Dialog dialogScript = FindFirstObjectByType<Dialog>(FindObjectsInactive.Include);

        if (dialogScript != null)
        {
            Canvas dialogCanvas = dialogScript.GetComponentInParent<Canvas>(true);
            if (dialogCanvas != null)
            {
                dialogCanvas.gameObject.SetActive(true);
                dialogCanvas.overrideSorting = true;
                dialogCanvas.sortingOrder = 80;
                if (dialogCanvas.transform.localScale == Vector3.zero)
                {
                    dialogCanvas.transform.localScale = Vector3.one;
                }
            }

            dialogScript.gameObject.SetActive(true);

            dialogScript.ResetIntroDialog();
            Debug.Log("<color=cyan>[Test Shortcut] Bấm F8 / R -> Đã phát lại đoạn thoại giới thiệu!</color>");
        }
        else
        {
            Debug.LogWarning("[MainMenuManager] Không tìm thấy script Dialog trong Scene!");
        }
    }

    public void ShowMainMenu(bool show)
    {
        if (mainMenuCanvas == null) return;

        Canvas c = mainMenuCanvas.GetComponent<Canvas>();
        if (c != null)
        {
            c.enabled = show;
        }

        GraphicRaycaster gr = mainMenuCanvas.GetComponent<GraphicRaycaster>();
        if (gr != null)
        {
            gr.enabled = show;
        }

        if (c == null)
        {
            foreach (Transform child in mainMenuCanvas.transform)
            {
                child.gameObject.SetActive(show);
            }
        }

        if (show)
        {
            UpdateMainMenuButtons();
        }

        UpdateMenuShopMusic(show);
    }

    private void UpdateMenuShopMusic(bool isMainMenu)
    {
        if (isMainMenu)
        {
            if (shopMusicInstance.isValid())
            {
                shopMusicInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                shopMusicInstance.release();
                shopMusicInstance.clearHandle();
            }

            if (mainMenuMusic != null && !mainMenuMusic.IsPlaying())
            {
                mainMenuMusic.Play();
            }
        }
        else
        {
            if (mainMenuMusic != null)
            {
                mainMenuMusic.Stop();
            }

            if (!shopMusicEvent.IsNull && !shopMusicInstance.isValid())
            {
                shopMusicInstance = FMODUnity.RuntimeManager.CreateInstance(shopMusicEvent);
                shopMusicInstance.start();
            }
        }
    }

    private void OnDestroy()
    {
        if (shopMusicInstance.isValid())
        {
            shopMusicInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            shopMusicInstance.release();
            shopMusicInstance.clearHandle();
        }
    }

    private void BindEvents()
    {
        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(OnContinueClicked);
        }

        if (confirmResetButton != null)
        {
            confirmResetButton.onClick.RemoveAllListeners();
            confirmResetButton.onClick.AddListener(OnConfirmResetClicked);
        }

        if (cancelResetButton != null)
        {
            cancelResetButton.onClick.RemoveAllListeners();
            cancelResetButton.onClick.AddListener(OnCancelResetClicked);
        }

        if (startButton != null)
        {
            startButton.onClick.RemoveAllListeners();
            startButton.onClick.AddListener(OnStartClicked);
        }

        if (settingButton != null)
        {
            settingButton.onClick.RemoveAllListeners();
            settingButton.onClick.AddListener(() => OpenSettings(false));
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(OnQuitClicked);
        }

        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(OnBackClicked);
        }

        if (musicButton != null)
        {
            musicButton.onClick.RemoveAllListeners();
            musicButton.onClick.AddListener(OnMusicButtonClicked);
        }

        if (soundButton != null)
        {
            soundButton.onClick.RemoveAllListeners();
            soundButton.onClick.AddListener(OnSoundButtonClicked);
        }

        if (settingsQuitButton != null)
        {
            settingsQuitButton.onClick.RemoveAllListeners();
            settingsQuitButton.onClick.AddListener(OnQuitClicked);
        }

        if (shopSettingButton != null)
        {
            shopSettingButton.onClick.RemoveAllListeners();
            shopSettingButton.onClick.AddListener(() => OpenSettings(true));
        }

        if (musicSlider != null)
        {
            musicSlider.onValueChanged.RemoveAllListeners();
            musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
        }

        if (soundSlider != null)
        {
            soundSlider.onValueChanged.RemoveAllListeners();
            soundSlider.onValueChanged.AddListener(OnSoundSliderChanged);
        }
    }


    public static bool HasSaveData()
    {
        return PlayerPrefs.GetInt(PREF_KEY_INTRO_DIALOG, 0) == 1
            || PlayerPrefs.GetInt("HasGameSave", 0) == 1
            || PlayerPrefs.GetInt(ShopUpgradeData.PREFS_HAT_LEVEL, 1) > 1
            || PlayerPrefs.GetInt(ShopUpgradeData.PREFS_GLOVE_LEVEL, 1) > 1
            || CurrencyManager.CurrentFur > 0
            || PlayerPrefs.GetInt("Level_1_Stars", 0) > 0;
    }

    public void UpdateMainMenuButtons()
    {
        bool hasSave = HasSaveData();

        if (continueButton != null)
        {
            continueButton.gameObject.SetActive(hasSave);
        }

        if (startButton != null)
        {
            TextMeshProUGUI tmp = startButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
            {
                tmp.text = hasSave ? "NEW GAME" : "START";
            }
        }

        if (resetConfirmCanvas != null)
        {
            resetConfirmCanvas.SetActive(false);
        }
    }

    public void OnContinueClicked()
    {
        ShowMainMenu(false);
        if (resetConfirmCanvas != null) resetConfirmCanvas.SetActive(false);
        SetShopHUDVisible(true);
        SetPlayerCanMove(true);
    }

    public void OnStartClicked()
    {
        bool hasSave = HasSaveData();
        if (hasSave)
        {
            if (resetConfirmCanvas != null)
            {
                resetConfirmCanvas.SetActive(true);
            }
        }
        else
        {
            StartNewGame();
        }
    }

    public void OnCancelResetClicked()
    {
        if (resetConfirmCanvas != null)
        {
            resetConfirmCanvas.SetActive(false);
        }
    }

    public void OnConfirmResetClicked()
    {
        if (resetConfirmCanvas != null)
        {
            resetConfirmCanvas.SetActive(false);
        }

        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        StartNewGame();
    }

    private void StartNewGame()
    {
        PlayerPrefs.SetInt("HasGameSave", 1);
        PlayerPrefs.Save();

        ShowMainMenu(false);
        SetShopHUDVisible(true);

        ReplayIntroDialog();
    }

    private void SetShopHUDVisible(bool visible)
    {
        if (shopHUDCanvas != null)
        {
            shopHUDCanvas.SetActive(visible);

            Canvas c = shopHUDCanvas.GetComponent<Canvas>();
            if (c != null)
            {
                c.overrideSorting = true;
                c.sortingOrder = 100;
            }
            if (shopHUDCanvas.transform.localScale == Vector3.zero)
            {
                shopHUDCanvas.transform.localScale = Vector3.one;
            }
        }

        if (shopSettingButton != null)
        {
            shopSettingButton.gameObject.SetActive(visible);

            Canvas parentCanvas = shopSettingButton.GetComponentInParent<Canvas>(true);
            if (parentCanvas != null)
            {
                parentCanvas.gameObject.SetActive(visible);
                parentCanvas.overrideSorting = true;
                parentCanvas.sortingOrder = 100;
                if (parentCanvas.transform.localScale == Vector3.zero)
                {
                    parentCanvas.transform.localScale = Vector3.one;
                }
            }
        }
    }

    public void OpenSettings(bool fromShop)
    {
        isOpenedFromShop = fromShop;

        if (settingsCanvas != null)
        {
            settingsCanvas.SetActive(true);

            Canvas c = settingsCanvas.GetComponent<Canvas>();
            if (c != null)
            {
                c.overrideSorting = true;
                c.sortingOrder = 120;
            }
        }

        if (isOpenedFromShop)
        {
            SetPlayerCanMove(false);
        }

        if (musicSlider != null) musicSlider.gameObject.SetActive(false);
        if (soundSlider != null) soundSlider.gameObject.SetActive(false);
    }

    public void OnBackClicked()
    {
        if (settingsCanvas != null)
        {
            settingsCanvas.SetActive(false);
        }

        if (isOpenedFromShop)
        {
            SetPlayerCanMove(true);
        }

        PlayerPrefs.Save();
    }

    public void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void OnMusicButtonClicked()
    {
        if (musicSlider != null)
        {
            bool isActive = !musicSlider.gameObject.activeSelf;
            musicSlider.gameObject.SetActive(isActive);
        }
    }

    public void OnSoundButtonClicked()
    {
        if (soundSlider != null)
        {
            bool isActive = !soundSlider.gameObject.activeSelf;
            soundSlider.gameObject.SetActive(isActive);
        }
    }

    public void OnMusicSliderChanged(float value)
    {
        MusicVolume = value;
        PlayerPrefs.SetFloat(PREF_KEY_MUSIC, value);
        FMODUnity.RuntimeManager.GetBus("bus:/background").setVolume(value);
    }

    public void OnSoundSliderChanged(float value)
    {
        SoundVolume = value;
        PlayerPrefs.SetFloat(PREF_KEY_SOUND, value);
        FMODUnity.RuntimeManager.GetBus("bus:/SFX").setVolume(value);
    }

    private void SetPlayerCanMove(bool canMove)
    {
        PlayerControl player = FindFirstObjectByType<PlayerControl>();
        if (player != null)
        {
            player.SetCanMove(canMove);
        }
    }

    private void AutoFindReferences()
    {
        if (mainMenuCanvas == null) mainMenuCanvas = FindGameObjectEvenInactive("mainSceneCanvas");
        if (settingsCanvas == null) settingsCanvas = FindGameObjectEvenInactive("SettingCanvas");
        if (shopHUDCanvas == null) shopHUDCanvas = FindGameObjectEvenInactive("ShopHUDCanvas");
        if (dialogSystem == null) dialogSystem = FindGameObjectEvenInactive("DialogSystem");

        if (mainMenuCanvas != null)
        {
            if (continueButton == null) continueButton = FindButtonInChild(mainMenuCanvas, "Continue");
            if (startButton == null) startButton = FindButtonInChild(mainMenuCanvas, "Start");
            if (settingButton == null) settingButton = FindButtonInChild(mainMenuCanvas, "Setting");
            if (quitButton == null) quitButton = FindButtonInChild(mainMenuCanvas, "Quit");
        }

        if (resetConfirmCanvas == null)
        {
            resetConfirmCanvas = FindGameObjectEvenInactive("ResetConfirmCanvas");
        }
        if (resetConfirmCanvas != null)
        {
            if (confirmResetButton == null) confirmResetButton = FindButtonInChild(resetConfirmCanvas, "Confirm");
            if (cancelResetButton == null) cancelResetButton = FindButtonInChild(resetConfirmCanvas, "Cancel");
        }

        if (settingsCanvas != null)
        {
            Slider[] sliders = settingsCanvas.GetComponentsInChildren<Slider>(true);
            foreach (var s in sliders)
            {
                if (s.name.ToLower().Contains("music")) musicSlider = s;
                else if (s.name.ToLower().Contains("sound")) soundSlider = s;
            }

            Button[] buttons = settingsCanvas.GetComponentsInChildren<Button>(true);
            foreach (var btn in buttons)
            {
                string bName = btn.name.ToLower();
                TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
                string bText = tmp != null ? tmp.text.Trim().ToLower() : "";

                if (bName.Contains("music") || bText.Contains("music"))
                {
                    if (musicButton == null) musicButton = btn;
                }
                else if (bName.Contains("sound") || bText.Contains("sound"))
                {
                    if (soundButton == null) soundButton = btn;
                }
                else if (bName.Contains("quit") || bText.Contains("thoát"))
                {
                    if (settingsQuitButton == null) settingsQuitButton = btn;
                }
                else
                {
                    if (backButton == null) backButton = btn;
                }
            }
        }

        if (shopSettingButton == null)
        {
            if (shopHUDCanvas != null)
            {
                shopSettingButton = shopHUDCanvas.GetComponentInChildren<Button>(true);
            }

            if (shopSettingButton == null)
            {
                Button[] allButtons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var btn in allButtons)
                {
                    if (mainMenuCanvas != null && btn.transform.IsChildOf(mainMenuCanvas.transform)) continue;
                    if (settingsCanvas != null && btn.transform.IsChildOf(settingsCanvas.transform)) continue;

                    string n = btn.name.ToLower();
                    if (n.Contains("setting") || n.Contains("shopsetting"))
                    {
                        shopSettingButton = btn;
                        break;
                    }
                }
            }
        }
    }

    private GameObject FindGameObjectEvenInactive(string goName)
    {
        foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name.Equals(goName, System.StringComparison.OrdinalIgnoreCase)) return root;
            Transform t = root.transform.Find(goName);
            if (t != null) return t.gameObject;
        }
        return GameObject.Find(goName);
    }

    private Button FindButtonInChild(GameObject parent, string keyword)
    {
        Button[] buttons = parent.GetComponentsInChildren<Button>(true);
        foreach (var b in buttons)
        {
            if (b.name.ToLower().Contains(keyword.ToLower())) return b;
            TextMeshProUGUI tmp = b.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null && tmp.text.ToLower().Contains(keyword.ToLower())) return b;
        }
        return null;
    }
}
