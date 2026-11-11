using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class LevelSelectManager : MonoBehaviour
{
    [Header("Dữ liệu các màn chơi")]
    public LevelData[] allLevels; // Kéo các file Day_1, Day_2, Day_3 vào đây
    private int currentIndex = 0;  // Màn đang xem

    [Header("Danh sách Card theo đúng thứ tự (Level 1, Level 2, Level 3)")]
    public GameObject[] levelCards; // Kéo Level1, Level2, Level3 vào đây

    [Header("Nút Mũi Tên")]
    public GameObject prevButton;   // SelectL (mũi tên trái)
    public GameObject nextButton;   // SelectR (mũi tên phải)

    [Header("UI Sao ở giữa")]
    public Image[] starImages;     // 3 ngôi sao ở dưới Card giữa
    public Color starActiveColor = Color.yellow;
    [Tooltip("Khoảng cách giữa các ngôi sao (Pixel)")]
    public float starSpacing = 125f;
    [Tooltip("Kích thước chiều ngang & cao của mỗi ngôi sao")]
    public float starSize = 75f;

    [Header("Cài đặt Khoảng cách & Vị trí (Spacing)")]
    [Tooltip("Khoảng cách từ tâm Card Giữa đến Card Bên Cạnh (Pixel)")]
    public float cardSpacing = 480f;

    [Tooltip("Độ cao Y của các Card so với tâm màn hình")]
    public float cardsCenterY = 60f;

    [Tooltip("Khoảng cách từ tâm màn hình đến 2 nút mũi tên")]
    public float arrowDistance = 750f;

    [Header("Cài đặt Animation")]
    [Tooltip("Thời gian trượt mượt mà (giây)")]
    public float animationDuration = 0.26f;

    [Header("Test Thử Nghiệm Sao (Bật nếu muốn xem trước sao trong Editor)")]
    public bool debugSampleStars = false;
    [Range(0, 3)] public int sampleStarsCount = 2;

    private Vector3 centerScale = Vector3.one;
    private Vector3 sideScale = new Vector3(0.692f, 0.692f, 1f);

    private bool isAnimating = false;

    void Awake()
    {
        // Khóa khung hình 60 FPS để loại bỏ hoàn toàn hiện tượng tụt FPS / giật lag trong Unity
        Application.targetFrameRate = 60;

        // 1. Tự động tìm tham chiếu các card nếu chưa kéo
        AutoFindReferences();

        // 2. Chuyển sao về làm con trực tiếp của Base để luôn cố định ở giữa
        ReparentStarsToBase();

        // 3. Chuẩn hóa vị trí, kích thước và Anchor của các Card
        NormalizeLayouts();

        // 4. Cài đặt sự kiện Click cố định theo Index của từng Card
        BindCardClickEvents();

        // 5. Khởi tạo dữ liệu mẫu nếu chưa có file LevelData
        if (allLevels == null || allLevels.Length == 0)
        {
            allLevels = new LevelData[3];
            for (int i = 0; i < 3; i++)
            {
                allLevels[i] = ScriptableObject.CreateInstance<LevelData>();
                allLevels[i].levelNumber = i + 1;
                allLevels[i].levelName = "DAY " + (i + 1);
                allLevels[i].totalCatsInMatch = 10 + i * 5;
            }
        }
    }

    void OnEnable()
    {
        // Khóa di chuyển của người chơi khi mở UI chọn level
        SetPlayerMovement(false);

        // Đọc màn chơi gần nhất mà người chơi từng chọn
        currentIndex = PlayerPrefs.GetInt("SelectedLevelIndex", 0);
        if (allLevels != null && allLevels.Length > 0)
        {
            currentIndex = Mathf.Clamp(currentIndex, 0, allLevels.Length - 1);
        }

        isAnimating = false;

        // Cập nhật vị trí ngay lập tức khi mở UI
        NormalizeLayouts();
        ApplyInstantLayout(currentIndex);
        UpdateCardTexts();
        UpdateStarsAndArrows();
        UpdateCardTexts();
    }

    void OnDisable()
    {
        // Mở lại di chuyển cho người chơi khi đóng bảng chọn level
        SetPlayerMovement(true);
    }

    void Update()
    {
        // Phím ESC để đóng bảng UI
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ClosePanel();
        }
    }

    private void AutoFindReferences()
    {
        if (levelCards == null || levelCards.Length == 0)
        {
            List<GameObject> foundCards = new List<GameObject>();
            Transform t1 = transform.Find("Base/Level1");
            Transform t2 = transform.Find("Base/Level2");
            Transform t3 = transform.Find("Base/Level3");

            if (t1 != null) foundCards.Add(t1.gameObject);
            if (t2 != null) foundCards.Add(t2.gameObject);
            if (t3 != null) foundCards.Add(t3.gameObject);

            if (foundCards.Count > 0) levelCards = foundCards.ToArray();
        }

        if (prevButton == null)
        {
            Transform t = transform.Find("Base/SelectL");
            if (t != null) prevButton = t.gameObject;
        }

        if (nextButton == null)
        {
            Transform t = transform.Find("Base/SelectR");
            if (t != null) nextButton = t.gameObject;
        }

        if (starImages == null || starImages.Length == 0)
        {
            Transform baseT = transform.Find("Base");
            if (baseT != null)
            {
                Image[] allImages = baseT.GetComponentsInChildren<Image>(true);
                List<Image> starsList = new List<Image>();
                foreach (var img in allImages)
                {
                    string n = img.name.ToLower();
                    if (n == "s1" || n == "s2" || n == "s3" || n.Contains("star"))
                        starsList.Add(img);
                }
                if (starsList.Count > 0) starImages = starsList.ToArray();
            }
        }
    }

    private void ReparentStarsToBase()
    {
        Transform baseT = transform.Find("Base");
        if (baseT != null && starImages != null)
        {
            foreach (var star in starImages)
            {
                if (star != null && star.transform.parent != baseT)
                {
                    star.transform.SetParent(baseT, true);
                }
            }
        }
    }

    private void NormalizeLayouts()
    {
        if (levelCards != null)
        {
            foreach (var card in levelCards)
            {
                if (card == null) continue;
                RectTransform rt = card.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(520f, 520f);
                }
            }
        }

        NormalizeArrowRect(prevButton, -arrowDistance);
        NormalizeArrowRect(nextButton, arrowDistance);
        AlignStarsUnderCenter();
    }

    private void NormalizeArrowRect(GameObject arrow, float posX)
    {
        if (arrow == null) return;
        RectTransform rt = arrow.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(posX, cardsCenterY);
        }
    }

    private void AlignStarsUnderCenter()
    {
        if (starImages == null || starImages.Length == 0) return;

        float startX = -(starImages.Length - 1) * 0.5f * starSpacing;
        float starY = cardsCenterY - 320f;

        for (int i = 0; i < starImages.Length; i++)
        {
            if (starImages[i] != null)
            {
                RectTransform srt = starImages[i].GetComponent<RectTransform>();
                if (srt != null)
                {
                    srt.anchorMin = new Vector2(0.5f, 0.5f);
                    srt.anchorMax = new Vector2(0.5f, 0.5f);
                    srt.pivot = new Vector2(0.5f, 0.5f);
                    srt.sizeDelta = new Vector2(starSize, starSize);
                    srt.anchoredPosition = new Vector2(startX + i * starSpacing, starY);
                }
            }
        }
    }

    // Cài đặt sự kiện Click chính xác tuyệt đối theo Index của Card:
    // - Click Card ở Giữa (index == currentIndex): VÀO GAME
    // - Click Card ở Bên Cạnh (index != currentIndex): CHUYỂN MÀN ĐÓ VỀ GIỮA
    private void BindCardClickEvents()
    {
        if (levelCards == null) return;

        for (int i = 0; i < levelCards.Length; i++)
        {
            if (levelCards[i] == null) continue;

            int cardIndex = i; // Biến cục bộ cho lambda
            Button btn = levelCards[i].GetComponent<Button>();
            if (btn == null) btn = levelCards[i].AddComponent<Button>();

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => OnCardClicked(cardIndex));
        }

        if (prevButton != null)
        {
            Button btn = prevButton.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(PrevLevel);
            }
        }

        if (nextButton != null)
        {
            Button btn = nextButton.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(NextLevel);
            }
        }
    }

    // XỬ LÝ CLICK:
    public void OnCardClicked(int clickedIndex)
    {
        if (isAnimating) return;

        if (clickedIndex == currentIndex)
        {
            // Đã nằm ở giữa -> Bấm lần nữa để vào chơi!
            PlaySelectedLevel();
        }
        else
        {
            // Đang nằm ở bên cạnh -> Trượt màn này về giữa!
            SelectLevel(clickedIndex);
        }
    }

    public void NextLevel()
    {
        if (isAnimating) return;
        if (currentIndex < levelCards.Length - 1)
        {
            SelectLevel(currentIndex + 1);
        }
    }

    public void PrevLevel()
    {
        if (isAnimating) return;
        if (currentIndex > 0)
        {
            SelectLevel(currentIndex - 1);
        }
    }

    public void SelectLevel(int targetIndex)
    {
        if (isAnimating || targetIndex == currentIndex) return;
        if (targetIndex < 0 || targetIndex >= levelCards.Length) return;

        StartCoroutine(TransitionToLevel(targetIndex));
    }

    public static int GetRequiredHatLevel(int levelIndex) => levelIndex + 1;
    public static int GetRequiredGloveLevel(int levelIndex) => levelIndex + 1;

    public static bool IsLevelUnlocked(int levelIndex, out int reqHat, out int reqGlove, out int curHat, out int curGlove)
    {
        reqHat = GetRequiredHatLevel(levelIndex);
        reqGlove = GetRequiredGloveLevel(levelIndex);
        curHat = PlayerPrefs.GetInt("GrassHatLevel", 1);
        curGlove = PlayerPrefs.GetInt("GloveLevel", 1);

        return (curHat >= reqHat && curGlove >= reqGlove);
    }

    private void UpdateCardTexts()
    {
        if (levelCards == null) return;
        for (int i = 0; i < levelCards.Length; i++)
        {
            if (levelCards[i] == null) continue;
            TextMeshProUGUI tmp = levelCards[i].GetComponentInChildren<TextMeshProUGUI>();

            string rawName = (allLevels != null && i < allLevels.Length && allLevels[i] != null)
                ? allLevels[i].levelName
                : ("DAY " + (i + 1));

            bool isUnlocked = IsLevelUnlocked(i, out int reqHat, out int reqGlove, out int curHat, out int curGlove);

            if (tmp != null)
            {
                if (i == 0)
                {
                    tmp.text = $"{rawName}\n<size=52%><color=#A8E6CF>Mở khóa (Tân Thủ)</color></size>";
                }
                else if (isUnlocked)
                {
                    tmp.text = $"{rawName}\n<size=46%><color=#A8E6CF>Mũ Lv.{reqHat} - Găng Lv.{reqGlove}</color></size>";
                }
                else
                {
                    tmp.text = $"{rawName}\n<size=46%><color=#FF8B94>Cần Mũ Lv.{reqHat} & Găng Lv.{reqGlove}</color></size>";
                }
            }

            Image cardImg = levelCards[i].GetComponent<Image>();
            if (cardImg != null)
            {
                cardImg.color = isUnlocked ? Color.white : new Color(0.72f, 0.72f, 0.78f, 1f);
            }
        }
    }

    private void ApplyInstantLayout(int centerIdx)
    {
        if (levelCards == null) return;

        for (int i = 0; i < levelCards.Length; i++)
        {
            if (levelCards[i] == null) continue;

            if (i == centerIdx)
            {
                levelCards[i].SetActive(true);
                levelCards[i].transform.localPosition = new Vector3(0f, cardsCenterY, 0f);
                levelCards[i].transform.localScale = centerScale;
            }
            else if (i == centerIdx - 1)
            {
                levelCards[i].SetActive(true);
                levelCards[i].transform.localPosition = new Vector3(-cardSpacing, cardsCenterY, 0f);
                levelCards[i].transform.localScale = sideScale;
            }
            else if (i == centerIdx + 1)
            {
                levelCards[i].SetActive(true);
                levelCards[i].transform.localPosition = new Vector3(cardSpacing, cardsCenterY, 0f);
                levelCards[i].transform.localScale = sideScale;
            }
            else
            {
                levelCards[i].SetActive(false);
            }
        }
    }

    private float EaseInOutCubic(float t)
    {
        return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
    }

    // ANIMATION TRƯỢT MƯỢT MÀ KHÔNG BAO GIỜ BỊ NHẢY LÙI HAY SNAP:
    // Màn được chọn (targetIndex) từ từ tiến về giữa và phóng to ra
    // Màn ở giữa cũ (currentIndex) từ từ trôi sang bên và nhỏ lại
    private IEnumerator TransitionToLevel(int targetIndex)
    {
        isAnimating = true;

        // Ẩn sao ngay khi bắt đầu chuyển động
        HideAllStars();

        int fromIndex = currentIndex;
        int toIndex = targetIndex;
        int direction = (toIndex > fromIndex) ? 1 : -1; // 1: Next, -1: Prev

        GameObject oldCenter = levelCards[fromIndex];
        GameObject newCenter = levelCards[toIndex];
        GameObject farCard = null;

        // Card mới vào lề bên kia
        int incomingSideIdx = toIndex + direction;
        if (incomingSideIdx >= 0 && incomingSideIdx < levelCards.Length)
        {
            farCard = levelCards[incomingSideIdx];
        }

        // Đảm bảo card mới được bật lên
        newCenter.SetActive(true);

        Vector3 oldCenterStartPos = new Vector3(0f, cardsCenterY, 0f);
        Vector3 oldCenterEndPos = new Vector3(-direction * cardSpacing, cardsCenterY, 0f);

        Vector3 newCenterStartPos = new Vector3(direction * cardSpacing, cardsCenterY, 0f);
        Vector3 newCenterEndPos = new Vector3(0f, cardsCenterY, 0f);

        Vector3 farCardStartPos = new Vector3(direction * (cardSpacing + 300f), cardsCenterY, 0f);
        Vector3 farCardEndPos = new Vector3(direction * cardSpacing, cardsCenterY, 0f);

        if (farCard != null)
        {
            farCard.SetActive(true);
            farCard.transform.localPosition = farCardStartPos;
            farCard.transform.localScale = sideScale;
        }

        // Tắt card cũ đã ra khỏi tầm nhìn (ngoài lề đối diện)
        int oldFarIdx = fromIndex - direction;
        if (oldFarIdx >= 0 && oldFarIdx < levelCards.Length && levelCards[oldFarIdx] != null)
        {
            StartCoroutine(SlideOutAndHide(levelCards[oldFarIdx], -direction));
        }

        float elapsed = 0f;
        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / animationDuration);
            float ease = EaseInOutCubic(t);

            // Màn cũ: Ra biên + Thu nhỏ
            if (oldCenter != null)
            {
                oldCenter.transform.localPosition = Vector3.Lerp(oldCenterStartPos, oldCenterEndPos, ease);
                oldCenter.transform.localScale = Vector3.Lerp(centerScale, sideScale, ease);
            }

            // Màn mới: Vào giữa + Phóng to
            if (newCenter != null)
            {
                newCenter.transform.localPosition = Vector3.Lerp(newCenterStartPos, newCenterEndPos, ease);
                newCenter.transform.localScale = Vector3.Lerp(sideScale, centerScale, ease);
            }

            // Card mới ở xa lướt vào slot biên
            if (farCard != null)
            {
                farCard.transform.localPosition = Vector3.Lerp(farCardStartPos, farCardEndPos, ease);
                farCard.transform.localScale = sideScale;
            }

            yield return null;
        }

        // Cập nhật index chính xác
        currentIndex = toIndex;
        ApplyInstantLayout(currentIndex);
        UpdateStarsAndArrows();
        UpdateCardTexts();

        isAnimating = false;
    }

    private IEnumerator SlideOutAndHide(GameObject card, int dir)
    {
        Vector3 start = card.transform.localPosition;
        Vector3 end = start + new Vector3(dir * 300f, 0f, 0f);
        float elapsed = 0f;
        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / animationDuration);
            if (card != null)
                card.transform.localPosition = Vector3.Lerp(start, end, EaseInOutCubic(t));
            yield return null;
        }
        if (card != null) card.SetActive(false);
    }

    private void UpdateStarsAndArrows()
    {
        // Ẩn/Hiện nút mũi tên
        if (prevButton != null) prevButton.SetActive(currentIndex > 0);
        if (nextButton != null) nextButton.SetActive(currentIndex < levelCards.Length - 1);

        // Hiển thị sao cho màn ở giữa
        int stars = 0;
        if (allLevels != null && currentIndex < allLevels.Length && allLevels[currentIndex] != null)
        {
            stars = PlayerPrefs.GetInt("Level_" + allLevels[currentIndex].levelNumber + "_Stars", 0);
        }
        else
        {
            stars = PlayerPrefs.GetInt("Level_" + (currentIndex + 1) + "_Stars", 0);
        }

        if (debugSampleStars && stars == 0) stars = sampleStarsCount;

        StopCoroutine("AnimateStarsPop");
        StartCoroutine(AnimateStarsPop(stars));
    }

    private void HideAllStars()
    {
        if (starImages != null)
        {
            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] != null)
                    starImages[i].gameObject.SetActive(false);
            }
        }
    }

    private IEnumerator AnimateStarsPop(int starCount)
    {
        if (starImages == null) yield break;

        for (int i = 0; i < starImages.Length; i++)
        {
            if (starImages[i] != null)
                starImages[i].gameObject.SetActive(false);
        }

        if (starCount <= 0) yield break;

        for (int i = 0; i < starImages.Length; i++)
        {
            if (starImages[i] == null) continue;

            if (i < starCount)
            {
                starImages[i].gameObject.SetActive(true);
                starImages[i].color = starActiveColor;
                StartCoroutine(PopSingleStar(starImages[i].transform));
                yield return new WaitForSeconds(0.08f);
            }
        }
    }

    private IEnumerator PopSingleStar(Transform starTransform)
    {
        Vector3 originalScale = Vector3.one;
        float time = 0f;
        float popDuration = 0.16f;

        while (time < popDuration)
        {
            time += Time.deltaTime;
            float progress = time / popDuration;
            float scaleMultiplier = Mathf.Sin(progress * Mathf.PI) * 0.35f + 1f;
            starTransform.localScale = originalScale * scaleMultiplier;
            yield return null;
        }
        starTransform.localScale = originalScale;
    }

    public void PlaySelectedLevel()
    {
        if (isAnimating) return;

        string lvlName = (allLevels != null && currentIndex < allLevels.Length && allLevels[currentIndex] != null) 
            ? allLevels[currentIndex].levelName 
            : ("DAY " + (currentIndex + 1));

        // Kiểm tra yêu cầu cấp độ của Mũ Cỏ Mèo và Găng Tay Ma Thuật
        if (!IsLevelUnlocked(currentIndex, out int reqHat, out int reqGlove, out int curHat, out int curGlove))
        {
            Debug.LogWarning($"[LevelSelectManager] Chưa đủ điều kiện vào {lvlName}! Cần Mũ Lv.{reqHat} (hiện có Lv.{curHat}) và Găng Lv.{reqGlove} (hiện có Lv.{curGlove})");

            // Rung lắc thẻ để cảnh báo
            if (currentIndex >= 0 && currentIndex < levelCards.Length && levelCards[currentIndex] != null)
            {
                StartCoroutine(ShakeCardCoroutine(levelCards[currentIndex].transform));
            }

            // Hiện thông báo nổi trên màn hình
            ShowNotice($"<color=#FF6666><b>CHƯA ĐỦ ĐIỀU KIỆN!</b></color>\nCần Mũ Cỏ Mèo Lv.{reqHat} & Găng Tay Lv.{reqGlove} để vào {lvlName}!\n<i>(Hãy tới Quầy Shop để nâng cấp)</i>");
            return;
        }

        Debug.Log($"<color=cyan>[LevelSelectManager] Bắt đầu chơi: {lvlName} (Index: {currentIndex})</color>");

        PlayerPrefs.SetInt("SelectedLevelIndex", currentIndex);
        PlayerPrefs.Save();

        SceneManager.LoadScene("GameScene");
    }

    private IEnumerator ShakeCardCoroutine(Transform target)
    {
        Vector3 origPos = target.localPosition;
        float elapsed = 0f;
        float duration = 0.3f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float offset = Mathf.Sin(elapsed * 45f) * 14f * (1f - elapsed / duration);
            target.localPosition = origPos + new Vector3(offset, 0f, 0f);
            yield return null;
        }
        target.localPosition = origPos;
    }

    private TextMeshProUGUI noticeTMP;
    private Coroutine noticeRoutine;

    private void EnsureNoticeUI()
    {
        if (noticeTMP != null) return;

        Transform baseT = transform.Find("Base");
        if (baseT == null) baseT = transform;

        Transform existing = baseT.Find("Level_Notice_Banner");
        if (existing != null)
        {
            noticeTMP = existing.GetComponentInChildren<TextMeshProUGUI>();
            return;
        }

        GameObject bannerGO = new GameObject("Level_Notice_Banner", typeof(RectTransform), typeof(Image));
        bannerGO.transform.SetParent(baseT, false);

        RectTransform rt = bannerGO.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, cardsCenterY);
        rt.sizeDelta = new Vector2(620f, 120f);

        Image img = bannerGO.GetComponent<Image>();
        img.color = new Color(0.08f, 0.09f, 0.14f, 0.96f);

        // Tạo TMP trong constructor để Awake của TMP chạy ngay (tránh NullReferenceException khi set outlineWidth)
        GameObject textGO = new GameObject("Notice_Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGO.transform.SetParent(bannerGO.transform, false);
        RectTransform rtText = textGO.GetComponent<RectTransform>();
        rtText.anchorMin = Vector2.zero;
        rtText.anchorMax = Vector2.one;
        rtText.sizeDelta = Vector2.zero;

        noticeTMP = textGO.GetComponent<TextMeshProUGUI>();
        ApplyFont(noticeTMP);
        noticeTMP.fontSize = 20;
        noticeTMP.fontStyle = FontStyles.Bold;
        noticeTMP.alignment = TextAlignmentOptions.Center;
        noticeTMP.color = Color.white;

        bannerGO.SetActive(false);
    }

    private void ShowNotice(string message)
    {
        EnsureNoticeUI();
        if (noticeTMP == null) return;

        if (noticeRoutine != null) StopCoroutine(noticeRoutine);
        noticeRoutine = StartCoroutine(NoticeBannerCoroutine(message));
    }

    private IEnumerator NoticeBannerCoroutine(string message)
    {
        GameObject bannerGO = noticeTMP.transform.parent.gameObject;
        bannerGO.SetActive(true);
        noticeTMP.text = message;

        RectTransform rt = bannerGO.GetComponent<RectTransform>();
        rt.localScale = Vector3.one * 0.9f;

        float elapsed = 0f;
        float duration = 2.0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;

            if (t < 0.15f)
            {
                rt.localScale = Vector3.Lerp(Vector3.one * 0.9f, Vector3.one, t / 0.15f);
            }

            yield return null;
        }

        bannerGO.SetActive(false);
        noticeRoutine = null;
    }

    private void ApplyFont(TextMeshProUGUI tmp)
    {
        if (tmp == null) return;
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font == null) font = TMP_Settings.defaultFontAsset;
        if (font != null)
        {
            tmp.font = font;
            if (font.material != null) tmp.fontSharedMaterial = font.material;
        }
        tmp.color = Color.white;
        tmp.enableVertexGradient = false;
        tmp.overrideColorTags = false;

        // outline cần material instance, chỉ có sau khi TMP đã Awake/OnEnable
        if (!tmp.isActiveAndEnabled) return;
        tmp.faceColor = new Color32(255, 255, 255, 255);
        tmp.outlineColor = new Color32(0, 0, 0, 255);
        tmp.outlineWidth = 0.2f;
    }

    public void ClosePanel()
    {
        SetPlayerMovement(true);
        gameObject.SetActive(false);
    }

    private void SetPlayerMovement(bool enable)
    {
        PlayerControl player = FindFirstObjectByType<PlayerControl>();
        if (player != null)
        {
            player.SetCanMove(enable);
            player.enabled = enable;
        }
    }
}