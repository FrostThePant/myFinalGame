using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

public class MeowPediaManager : MonoBehaviour
{
    public static MeowPediaManager Instance { get; private set; }

    [System.Serializable]
    public class CatEntry
    {
        [Tooltip("Mã định danh duy nhất (dùng để lưu Unlock vào PlayerPrefs)")]
        public string catId;

        [Tooltip("Tên hiển thị của mèo")]
        public string displayName;

        [Tooltip("Loại/Phụ đề trên card (ví dụ: Instant, MultiTap, Hold, Boss)")]
        public string subType;

        [Tooltip("File CatData ScriptableObject tương ứng (nếu có)")]
        public CatData catData;

        [Tooltip("Ảnh đại diện riêng (nếu CatData chưa gán sprite)")]
        public Sprite customSprite;

        [Header("Thông số hiển thị")]
        public int controlResist = 1;
        public int grassRequire = 1;
        public int rewardFur = 1;
        public float moveSpeed = 10f;
        public string interactionDesc = "Instant";

        [TextArea(2, 4)]
        public string tip = "Strategy tip.";

        [Tooltip("Mở khóa ngay từ đầu game mà không cần gặp?")]
        public bool isUnlockedByDefault = false;
    }

    [Header("--- DANH SÁCH DỮ LIỆU 8 LOÀI MÈO ---")]
    public List<CatEntry> catEntries = new List<CatEntry>();

    [Header("--- THAM CHIẾU UI (TỰ ĐỘNG TÌM NẾU TRỐNG) ---")]
    [SerializeField] private Button backButton;
    [SerializeField] private Transform cardsContainer;
    [SerializeField] private Image detailPreviewImage;
    [SerializeField] private TextMeshProUGUI catNameText;
    [SerializeField] private TextMeshProUGUI typeText;
    [SerializeField] private TextMeshProUGUI crText;
    [SerializeField] private TextMeshProUGUI rewardText;
    [SerializeField] private TextMeshProUGUI speedText;
    [SerializeField] private TextMeshProUGUI grassText;
    [SerializeField] private TextMeshProUGUI tipText;

    [Header("--- MÀU SẮC & HIGHLIGHT ---")]
    public Color normalCardColor = Color.white;
    public Color selectedCardColor = new Color(1f, 0.95f, 0.78f, 1f);
    public Color lockedCardColor = new Color(0.6f, 0.6f, 0.65f, 1f);

    private List<GameObject> cardObjects = new List<GameObject>();
    private int currentSelectedIndex = 0;
    private bool isInitialized = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        InitializeIfNeeded();
    }

    private void Start()
    {
        InitializeIfNeeded();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (gameObject.activeInHierarchy)
            {
                CloseBook();
            }
        }
    }

    public void InitializeIfNeeded()
    {
        if (isInitialized) return;

        AutoFindReferences();

        if (catEntries == null || catEntries.Count == 0)
        {
            InitializeDefaultEntries();
        }
        else
        {
            SyncEntriesWithCatData();
        }

        SetupBackButton();

        BindCardEvents();

        isInitialized = true;
    }

    private void AutoFindReferences()
    {
        if (backButton == null)
        {
            Transform b = transform.Find("Overall/Button");
            if (b != null) backButton = b.GetComponent<Button>();
        }

        if (cardsContainer == null)
        {
            cardsContainer = transform.Find("Overall/Panel");
        }

        if (detailPreviewImage == null)
        {
            Transform imgT = transform.Find("Detail/Image");
            if (imgT != null) detailPreviewImage = imgT.GetComponent<Image>();
        }

        Transform detailPanel = transform.Find("Detail/Panel");
        if (detailPanel != null)
        {
            if (catNameText == null)
            {
                Transform t = detailPanel.Find("catName");
                if (t != null) catNameText = t.GetComponent<TextMeshProUGUI>();
            }

            if (tipText == null)
            {
                Transform t = detailPanel.Find("Tip");
                if (t != null) tipText = t.GetComponent<TextMeshProUGUI>();
            }

            TextMeshProUGUI[] tmps = detailPanel.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var tmp in tmps)
            {
                string n = tmp.gameObject.name.ToLower();
                if (n.Contains("kiểu") || n.Contains("kieu") || n == "\"kiểu\"") typeText = tmp;
                else if (n.Contains("kháng") || n.Contains("khang") || n == "\"kháng\"") crText = tmp;
                else if (n.Contains("thưởng") || n.Contains("thuong") || n == "\"thưởng\"") rewardText = tmp;
                else if (n.Contains("tốc") || n.Contains("toc") || n == "\"tốc độ\"") speedText = tmp;
                else if (n.Contains("cướp") || n.Contains("cuop") || n == "\"cướp\"") grassText = tmp;
            }
        }
    }

    private void SetupBackButton()
    {
        if (backButton == null) return;

        backButton.onClick.RemoveAllListeners();
        backButton.onClick.AddListener(CloseBook);
    }

    private void InitializeDefaultEntries()
    {
        catEntries = new List<CatEntry>();

        catEntries.Add(new CatEntry
        {
            catId = "TabbyCat",
            displayName = "Tabby Cat",
            subType = "Instant",
            controlResist = 1,
            grassRequire = 1,
            rewardFur = 1,
            moveSpeed = 10f,
            interactionDesc = "Instant (1 Tap)",
            tip = "Tip: Tap accurately inside the Hitbox when the cat approaches to catch it in 1 hit.",
            isUnlockedByDefault = true
        });

        catEntries.Add(new CatEntry
        {
            catId = "OrangeCat",
            displayName = "Chubby Orange",
            subType = "MultiTap",
            controlResist = 3,
            grassRequire = 1,
            rewardFur = 3,
            moveSpeed = 15f,
            interactionDesc = "MultiTap (2 Taps)",
            tip = "Tip: After the first hit, it dashes back 50% faster. Keep your hand on the same key.",
            isUnlockedByDefault = false
        });

        catEntries.Add(new CatEntry
        {
            catId = "RubberCat",
            displayName = "Rubber Cat",
            subType = "Hold",
            controlResist = 4,
            grassRequire = 2,
            rewardFur = 4,
            moveSpeed = 12f,
            interactionDesc = "Hold (0.25s)",
            tip = "Tip: Hold the key toward the approaching cat to stretch its body until captured.",
            isUnlockedByDefault = false
        });

        catEntries.Add(new CatEntry
        {
            catId = "Cat4",
            displayName = "Lazy Chonk",
            subType = "Heavy",
            controlResist = 5,
            grassRequire = 2,
            rewardFur = 5,
            moveSpeed = 8f,
            interactionDesc = "Heavy (High resistance)",
            tip = "Tip: Huge and slow-moving, but requires stronger glove power to push back.",
            isUnlockedByDefault = false
        });

        catEntries.Add(new CatEntry
        {
            catId = "Cat5",
            displayName = "Bolt Cat",
            subType = "Speedy",
            controlResist = 2,
            grassRequire = 1,
            rewardFur = 4,
            moveSpeed = 22f,
            interactionDesc = "Speedy (Super fast)",
            tip = "Tip: Dashes in like an arrow. Stay sharp and focus on your reaction timing.",
            isUnlockedByDefault = false
        });

        catEntries.Add(new CatEntry
        {
            catId = "Cat6",
            displayName = "Magic Cat",
            subType = "Magic",
            controlResist = 4,
            grassRequire = 3,
            rewardFur = 6,
            moveSpeed = 14f,
            interactionDesc = "Magic (Tricky path)",
            tip = "Tip: Can slightly shift its path before impact. Watch its trajectory closely.",
            isUnlockedByDefault = false
        });

        catEntries.Add(new CatEntry
        {
            catId = "Cat7",
            displayName = "Shadow Cat",
            subType = "Stealth",
            controlResist = 5,
            grassRequire = 2,
            rewardFur = 7,
            moveSpeed = 16f,
            interactionDesc = "Stealth (Ambush)",
            tip = "Tip: Often appears suddenly from narrow corners of the cafe.",
            isUnlockedByDefault = false
        });

        catEntries.Add(new CatEntry
        {
            catId = "BossCat",
            displayName = "Grand Cat Boss",
            subType = "Boss",
            controlResist = 10,
            grassRequire = 5,
            rewardFur = 20,
            moveSpeed = 18f,
            interactionDesc = "Boss (All Skills)",
            tip = "Tip: The final boss of the cafe. Combines MultiTap and Hold combos. Max out your Hat & Gloves!",
            isUnlockedByDefault = false
        });

        FindAndAssignLoadedCatData();
        SyncEntriesWithCatData();
    }

    private void FindAndAssignLoadedCatData()
    {
        CatData[] loaded = Resources.FindObjectsOfTypeAll<CatData>();
        foreach (var d in loaded)
        {
            AssignCatDataIfMatching(d);
        }
    }

    public void AssignCatDataIfMatching(CatData data)
    {
        if (data == null) return;
        string lower = (data.name + " " + data.CatName).ToLower();
        if (catEntries.Count > 1 && (lower.Contains("orange") || lower.Contains("cam") || data.InteractionType == InteractionType.MultiTap))
        {
            catEntries[1].catData = data;
        }
        else if (catEntries.Count > 2 && (lower.Contains("rubber") || lower.Contains("cao su") || data.InteractionType == InteractionType.Hold))
        {
            catEntries[2].catData = data;
        }
    }

    private void SyncEntriesWithCatData()
    {
        foreach (var entry in catEntries)
        {
            if (entry.catData != null)
            {
                if (string.IsNullOrEmpty(entry.displayName)) entry.displayName = entry.catData.CatName;
                entry.controlResist = entry.catData.ControlResist;
                entry.rewardFur = entry.catData.RewardFur;
                entry.moveSpeed = entry.catData.MoveSpeed;
                entry.grassRequire = entry.catData.GrassRequire;

                if (entry.catData.InteractionType == InteractionType.Instant)
                    entry.interactionDesc = "Instant (1 Tap)";
                else if (entry.catData.InteractionType == InteractionType.MultiTap)
                    entry.interactionDesc = $"MultiTap ({entry.catData.RequiredTapCount} Taps)";
                else if (entry.catData.InteractionType == InteractionType.Hold)
                    entry.interactionDesc = $"Hold ({entry.catData.HoldDuration:F2}s)";
            }
        }
    }

    private void BindCardEvents()
    {
        cardObjects.Clear();
        if (cardsContainer == null) return;

        for (int i = 0; i < cardsContainer.childCount; i++)
        {
            Transform cardT = cardsContainer.GetChild(i);
            cardObjects.Add(cardT.gameObject);

            int cardIndex = i;
            Button btn = cardT.GetComponent<Button>();
            if (btn == null) btn = cardT.gameObject.AddComponent<Button>();

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => SelectCat(cardIndex));

            FixCardChildLayout(cardT);
        }
    }

    private void FixCardChildLayout(Transform cardT)
    {
        TextMeshProUGUI[] tmps = cardT.GetComponentsInChildren<TextMeshProUGUI>(true);
        if (tmps.Length >= 1)
        {
            tmps[0].margin = Vector4.zero;
            RectTransform nameRT = tmps[0].GetComponent<RectTransform>();
            if (nameRT != null)
            {
                nameRT.anchorMin = new Vector2(0.5f, 0.5f);
                nameRT.anchorMax = new Vector2(0.5f, 0.5f);
                nameRT.pivot = new Vector2(0.5f, 0.5f);
                nameRT.anchoredPosition = new Vector2(0f, -44f);
                nameRT.sizeDelta = new Vector2(200f, 34f);
            }
            tmps[0].alignment = TextAlignmentOptions.Center;
            tmps[0].textWrappingMode = TextWrappingModes.NoWrap;
            tmps[0].enableAutoSizing = true;
            tmps[0].fontSizeMin = 12f;
            tmps[0].fontSizeMax = 18f;
            tmps[0].fontSize = 18f;
            tmps[0].characterSpacing = 0f;
            tmps[0].fontStyle = FontStyles.Bold;
            tmps[0].color = new Color(0.12f, 0.12f, 0.12f, 1f);
        }

        if (tmps.Length >= 2)
        {
            tmps[1].margin = Vector4.zero;
            RectTransform subRT = tmps[1].GetComponent<RectTransform>();
            if (subRT != null)
            {
                subRT.anchorMin = new Vector2(0.5f, 0.5f);
                subRT.anchorMax = new Vector2(0.5f, 0.5f);
                subRT.pivot = new Vector2(0.5f, 0.5f);
                subRT.anchoredPosition = new Vector2(0f, -88f);
                subRT.sizeDelta = new Vector2(200f, 30f);
            }
            tmps[1].alignment = TextAlignmentOptions.Center;
            tmps[1].textWrappingMode = TextWrappingModes.NoWrap;
            tmps[1].enableAutoSizing = true;
            tmps[1].fontSizeMin = 11f;
            tmps[1].fontSizeMax = 15f;
            tmps[1].fontSize = 15f;
            tmps[1].characterSpacing = 0f;
            tmps[1].fontStyle = FontStyles.Normal;
            tmps[1].color = new Color(0.32f, 0.32f, 0.35f, 1f);
        }
    }

    private static string NormalizeKey(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        return text.Replace(" ", "").Replace("_", "").Replace("-", "").Replace("Data", "").ToLowerInvariant();
    }

    private bool CheckUnlocked(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        if (PlayerPrefs.GetInt("CatUnlocked_" + key, 0) == 1) return true;
        string norm = NormalizeKey(key);
        if (!string.IsNullOrEmpty(norm) && PlayerPrefs.GetInt("CatUnlocked_" + norm, 0) == 1) return true;
        return false;
    }

    public bool IsCatUnlocked(int index)
    {
        if (index < 0 || index >= catEntries.Count) return false;

        CatEntry e = catEntries[index];
        if (e.isUnlockedByDefault) return true;

        if (CheckUnlocked(e.catId)) return true;
        if (CheckUnlocked(e.displayName)) return true;
        if (CheckUnlocked("Cat" + (index + 1))) return true;

        if (index == 0)
        {
            return true;
        }
        else if (index == 1)
        {
            if (PlayerPrefs.GetInt("CatUnlocked_Type_MultiTap", 0) == 1 || PlayerPrefs.GetInt("CatUnlocked_Type_1", 0) == 1) return true;
            if (CheckUnlocked("orange") || CheckUnlocked("orangecat") || CheckUnlocked("OrangeCatData") || CheckUnlocked("Orange Cat") || CheckUnlocked("meocam")) return true;
            if (PlayerPrefs.GetInt("SelectedLevelIndex", 0) >= 1) return true;
        }
        else if (index == 2)
        {
            if (PlayerPrefs.GetInt("CatUnlocked_Type_Hold", 0) == 1 || PlayerPrefs.GetInt("CatUnlocked_Type_2", 0) == 1) return true;
            if (CheckUnlocked("rubber") || CheckUnlocked("rubbercat") || CheckUnlocked("RubberCatData") || CheckUnlocked("Rubber Cat") || CheckUnlocked("meocaosu")) return true;
        }

        if (e.catData != null)
        {
            if (CheckUnlocked(e.catData.name)) return true;
            if (CheckUnlocked(e.catData.CatName)) return true;
            if (PlayerPrefs.GetInt("CatUnlocked_Type_" + (int)e.catData.InteractionType, 0) == 1) return true;
            if (PlayerPrefs.GetInt("CatUnlocked_Type_" + e.catData.InteractionType.ToString(), 0) == 1) return true;
        }

        return false;
    }

    public static void UnlockCat(string catIdentifier)
    {
        if (string.IsNullOrEmpty(catIdentifier)) return;
        PlayerPrefs.SetInt("CatUnlocked_" + catIdentifier, 1);
        string norm = NormalizeKey(catIdentifier);
        if (!string.IsNullOrEmpty(norm))
        {
            PlayerPrefs.SetInt("CatUnlocked_" + norm, 1);
        }
        PlayerPrefs.Save();

        if (Instance != null)
        {
            Instance.RefreshAllCards();
        }
    }

    public static void UnlockCat(CatData data)
    {
        if (data == null) return;

        UnlockCat(data.name);
        UnlockCat(data.CatName);

        PlayerPrefs.SetInt("CatUnlocked_Type_" + (int)data.InteractionType, 1);
        PlayerPrefs.SetInt("CatUnlocked_Type_" + data.InteractionType.ToString(), 1);

        string lower = (data.name + " " + data.CatName).ToLower();
        if (lower.Contains("rubber") || lower.Contains("cao su") || data.InteractionType == InteractionType.Hold)
        {
            UnlockCat("RubberCat");
            UnlockCat("rubber");
            UnlockCat("rubbercat");
            UnlockCat("Rubber Cat");
            UnlockCat("RubberCatData");
            UnlockCat("Mèo Cao Su");
            UnlockCat("Cat3");
        }
        if (lower.Contains("orange") || lower.Contains("cam") || data.InteractionType == InteractionType.MultiTap)
        {
            UnlockCat("OrangeCat");
            UnlockCat("orange");
            UnlockCat("orangecat");
            UnlockCat("Orange Cat");
            UnlockCat("OrangeCatData");
            UnlockCat("Mèo Cam Ú Nu");
            UnlockCat("Cat2");
        }
        if (lower.Contains("tabby") || lower.Contains("mướp") || data.InteractionType == InteractionType.Instant)
        {
            UnlockCat("TabbyCat");
            UnlockCat("Mèo Mướp");
            UnlockCat("Cat1");
        }

        PlayerPrefs.Save();

        if (Instance != null)
        {
            Instance.AssignCatDataIfMatching(data);
            Instance.SyncEntriesWithCatData();
            Instance.RefreshAllCards();
        }
    }

    public void RefreshAllCards()
    {
        for (int i = 0; i < cardObjects.Count; i++)
        {
            UpdateCardVisual(i);
        }
    }

    private void UpdateCardVisual(int index)
    {
        if (index < 0 || index >= cardObjects.Count) return;
        GameObject cardGO = cardObjects[index];
        if (cardGO == null) return;

        bool unlocked = IsCatUnlocked(index);
        CatEntry entry = (index < catEntries.Count) ? catEntries[index] : null;

        Image cardBg = cardGO.GetComponent<Image>();
        Image avatarImg = null;
        TextMeshProUGUI nameTMP = null;
        TextMeshProUGUI subTMP = null;

        Image[] imgs = cardGO.GetComponentsInChildren<Image>(true);
        if (imgs.Length > 1) avatarImg = imgs[1];

        TextMeshProUGUI[] tmps = cardGO.GetComponentsInChildren<TextMeshProUGUI>(true);
        if (tmps.Length > 0) nameTMP = tmps[0];
        if (tmps.Length > 1) subTMP = tmps[1];

        if (unlocked && entry != null)
        {
            if (nameTMP != null) nameTMP.text = entry.displayName;
            if (subTMP != null) subTMP.text = entry.subType;

            if (avatarImg != null)
            {
                if (entry.customSprite != null)
                {
                    avatarImg.sprite = entry.customSprite;
                }
                else if (avatarImg.sprite == null && entry.catData != null && entry.catData.CatSprite != null)
                {
                    avatarImg.sprite = entry.catData.CatSprite;
                }
                avatarImg.color = Color.white;
            }

            if (cardBg != null)
            {
                cardBg.color = (index == currentSelectedIndex) ? selectedCardColor : normalCardColor;
            }
        }
        else
        {
            if (nameTMP != null) nameTMP.text = "???";
            if (subTMP != null)
            {
                subTMP.text = (index == 7) ? "Boss" : "Locked";
            }

            if (avatarImg != null)
            {
                avatarImg.color = new Color(0.12f, 0.12f, 0.15f, 0.45f);
            }

            if (cardBg != null)
            {
                cardBg.color = (index == currentSelectedIndex) ? selectedCardColor : lockedCardColor;
            }
        }
    }

    private Sprite GetCatPreviewSprite(int index, CatEntry entry)
    {
        if (entry != null && entry.customSprite != null)
        {
            return entry.customSprite;
        }

        if (index >= 0 && index < cardObjects.Count && cardObjects[index] != null)
        {
            Image[] imgs = cardObjects[index].GetComponentsInChildren<Image>(true);
            if (imgs.Length > 1 && imgs[1] != null && imgs[1].sprite != null)
            {
                return imgs[1].sprite;
            }
        }

        if (entry != null && entry.catData != null && entry.catData.CatSprite != null)
        {
            return entry.catData.CatSprite;
        }

        return null;
    }

    public void SelectCat(int index)
    {
        if (index < 0 || index >= cardObjects.Count) return;

        currentSelectedIndex = index;
        RefreshAllCards();

        bool unlocked = IsCatUnlocked(index);
        CatEntry entry = (index < catEntries.Count) ? catEntries[index] : null;

        if (unlocked && entry != null)
        {
            if (catNameText != null) catNameText.text = entry.displayName;

            if (detailPreviewImage != null)
            {
                Sprite sp = GetCatPreviewSprite(index, entry);
                detailPreviewImage.sprite = sp;
                detailPreviewImage.preserveAspect = (sp != null);
                detailPreviewImage.color = Color.white;
            }

            if (typeText != null) typeText.text = entry.interactionDesc;
            if (crText != null) crText.text = entry.controlResist.ToString();
            if (rewardText != null) rewardText.text = $"{entry.rewardFur} Fur";
            if (speedText != null) speedText.text = entry.moveSpeed.ToString("0.#");
            if (grassText != null) grassText.text = $"{entry.grassRequire} Grass";
            if (tipText != null) tipText.text = entry.tip;
        }
        else
        {
            if (catNameText != null) catNameText.text = "???";

            if (detailPreviewImage != null)
            {
                Sprite sp = GetCatPreviewSprite(index, entry);
                detailPreviewImage.sprite = sp;
                detailPreviewImage.preserveAspect = (sp != null);
                detailPreviewImage.color = new Color(0.15f, 0.15f, 0.18f, 0.5f);
            }

            if (typeText != null) typeText.text = "Unknown";
            if (crText != null) crText.text = "?";
            if (rewardText != null) rewardText.text = "?";
            if (speedText != null) speedText.text = "?";
            if (grassText != null) grassText.text = "?";

            if (tipText != null)
            {
                tipText.text = (index == 7)
                    ? "Tip: The mysterious Grand Cat Boss of the cafe. Clear earlier days to uncover it!"
                    : "Tip: You haven't met this cat yet. Keep playing upcoming days to unlock its info!";
            }
        }
    }

    public void OpenBook()
    {
        gameObject.SetActive(true);
        InitializeIfNeeded();
        RefreshAllCards();
        SelectCat(0);
    }

    public void CloseBook()
    {
        gameObject.SetActive(false);
    }
}
