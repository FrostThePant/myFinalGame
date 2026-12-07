using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

public class TutorialManager : MonoBehaviour
{
    public enum TransitionMode
    {
        FadeInOut = 0,
        CrossFade = 1
    }

    [Header("--- CÁC SLIDE HƯỚNG DẪN (5 ẢNH TRẮNG) ---")]
    [Tooltip("Danh sách 5 GameObject Slide (mỗi slide chứa 1 Image để bạn kéo ảnh vào)")]
    public GameObject[] slides = new GameObject[5];

    [Header("--- NÚT ĐIỀU HƯỚNG & NÚT SKIP ---")]
    public Button prevButton;
    public Button nextButton;
    public Button skipButton;
    public TextMeshProUGUI nextButtonText;

    [Header("--- CHẤM CHỈ SỐ TRANG (DOT INDICATORS) ---")]
    public Image[] dotIndicators = new Image[5];
    public Color activeDotColor = new Color(1f, 0.85f, 0.2f, 1f);
    public Color inactiveDotColor = new Color(1f, 1f, 1f, 0.35f);

    [Header("--- NÚT MỞ LẠI HƯỚNG DẪN (CẠNH SÁCH MÈO) ---")]
    public Button openHelpButton;

    [Header("--- HIỆU ỨNG CHUYỂN ĐỔI ẢNH (FADE IN PLACE) ---")]
    [Tooltip("Kiểu hiệu ứng: FadeInOut (biến mất rồi hiện ra tại chỗ) hoặc CrossFade (hòa vào nhau)")]
    public TransitionMode transitionMode = TransitionMode.FadeInOut;

    [Tooltip("Thời gian chuyển đổi ảnh tại chỗ (giây)")]
    public float slideDuration = 0.2f;

    private int currentIndex = 0;
    private bool isAnimating = false;
    private System.Action onCompleteCallback;
    private CanvasGroup[] slideCanvasGroups;

    private void Awake()
    {
        SetupCanvasGroups();
        AutoFindReferences();
        SetupButtons();
    }

    private void Start()
    {
        InitSlides();
    }

    private void Update()
    {
        if (!gameObject.activeInHierarchy || isAnimating) return;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame)
            {
                NextSlide();
            }
            else if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame)
            {
                PrevSlide();
            }
            else if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseTutorial();
            }
        }
    }

    public void OpenTutorial(System.Action onComplete = null)
    {
        StopAllCoroutines();
        isAnimating = false;

        onCompleteCallback = onComplete;
        gameObject.SetActive(true);

        Transform overlay = transform.Find("DarkOverlay");
        if (overlay != null) overlay.gameObject.SetActive(true);

        Transform popup = transform.Find("PopupPanel");
        if (popup != null) popup.gameObject.SetActive(true);

        AutoFindReferences();
        SetupCanvasGroups();
        SetupButtons();

        currentIndex = 0;
        InitSlides();
        UpdateUIState();
    }

    public void CloseTutorial()
    {
        StopAllCoroutines();
        isAnimating = false;

        PlayerPrefs.SetInt("HasSeenTutorial", 1);
        PlayerPrefs.Save();

        gameObject.SetActive(false);

        var cb = onCompleteCallback;
        onCompleteCallback = null;
        cb?.Invoke();
    }

    public void NextSlide()
    {
        if (isAnimating) return;

        if (currentIndex < slides.Length - 1)
        {
            StartCoroutine(AnimateTransition(currentIndex, currentIndex + 1));
        }
        else
        {
            CloseTutorial();
        }
    }

    public void PrevSlide()
    {
        if (isAnimating) return;

        if (currentIndex > 0)
        {
            StartCoroutine(AnimateTransition(currentIndex, currentIndex - 1));
        }
    }

    public void GoToSlide(int targetIndex)
    {
        if (isAnimating || targetIndex == currentIndex || targetIndex < 0 || targetIndex >= slides.Length) return;
        StartCoroutine(AnimateTransition(currentIndex, targetIndex));
    }

    private IEnumerator AnimateTransition(int fromIndex, int toIndex)
    {
        isAnimating = true;

        GameObject currentObj = (slides != null && fromIndex < slides.Length) ? slides[fromIndex] : null;
        GameObject targetObj = (slides != null && toIndex < slides.Length) ? slides[toIndex] : null;

        CanvasGroup currentCg = GetOrAddCanvasGroup(currentObj);
        CanvasGroup targetCg = GetOrAddCanvasGroup(targetObj);

        ResetRectPosition(currentObj);
        ResetRectPosition(targetObj);

        float duration = Mathf.Max(0.04f, slideDuration);

        if (transitionMode == TransitionMode.FadeInOut)
        {
            float halfDuration = duration * 0.5f;

            if (currentCg != null)
            {
                float elapsed = 0f;
                while (elapsed < halfDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / halfDuration);
                    currentCg.alpha = Mathf.SmoothStep(1f, 0f, t);
                    yield return null;
                }
                currentCg.alpha = 0f;
            }

            if (currentObj != null) currentObj.SetActive(false);

            currentIndex = toIndex;
            UpdateUIState();

            if (targetObj != null)
            {
                targetObj.SetActive(true);
                if (targetCg != null)
                {
                    targetCg.alpha = 0f;
                    float elapsed = 0f;
                    while (elapsed < halfDuration)
                    {
                        elapsed += Time.deltaTime;
                        float t = Mathf.Clamp01(elapsed / halfDuration);
                        targetCg.alpha = Mathf.SmoothStep(0f, 1f, t);
                        yield return null;
                    }
                    targetCg.alpha = 1f;
                }
            }
        }
        else
        {
            if (targetObj != null)
            {
                targetObj.SetActive(true);
                if (targetCg != null) targetCg.alpha = 0f;
            }

            currentIndex = toIndex;
            UpdateUIState();

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                if (currentCg != null) currentCg.alpha = 1f - smoothT;
                if (targetCg != null) targetCg.alpha = smoothT;

                yield return null;
            }

            if (currentCg != null) currentCg.alpha = 0f;
            if (targetCg != null) targetCg.alpha = 1f;

            if (currentObj != null) currentObj.SetActive(false);
        }

        isAnimating = false;
    }

    private void ResetRectPosition(GameObject obj)
    {
        if (obj == null) return;
        RectTransform rt = obj.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchoredPosition = Vector2.zero;
        }
    }

    private void SetupCanvasGroups()
    {
        if (slides == null) return;
        slideCanvasGroups = new CanvasGroup[slides.Length];
        for (int i = 0; i < slides.Length; i++)
        {
            if (slides[i] != null)
            {
                slideCanvasGroups[i] = GetOrAddCanvasGroup(slides[i]);
            }
        }
    }

    private CanvasGroup GetOrAddCanvasGroup(GameObject obj)
    {
        if (obj == null) return null;
        CanvasGroup cg = obj.GetComponent<CanvasGroup>();
        if (cg == null)
        {
            cg = obj.AddComponent<CanvasGroup>();
        }
        return cg;
    }

    private void InitSlides()
    {
        for (int i = 0; i < slides.Length; i++)
        {
            if (slides[i] != null)
            {
                ResetRectPosition(slides[i]);

                bool isActive = (i == currentIndex);
                slides[i].SetActive(isActive);

                CanvasGroup cg = GetOrAddCanvasGroup(slides[i]);
                if (cg != null)
                {
                    cg.alpha = isActive ? 1f : 0f;
                }
            }
        }
        UpdateUIState();
    }

    private void UpdateUIState()
    {
        if (prevButton != null)
        {
            prevButton.gameObject.SetActive(currentIndex > 0);
        }

        if (nextButtonText != null)
        {
            if (currentIndex >= slides.Length - 1)
            {
                nextButtonText.text = "START";
            }
            else
            {
                nextButtonText.text = "NEXT >";
            }
        }

        if (dotIndicators != null)
        {
            for (int i = 0; i < dotIndicators.Length; i++)
            {
                if (dotIndicators[i] != null)
                {
                    dotIndicators[i].color = (i == currentIndex) ? activeDotColor : inactiveDotColor;
                    dotIndicators[i].transform.localScale = (i == currentIndex) ? new Vector3(1.25f, 1.25f, 1f) : Vector3.one;
                }
            }
        }
    }

    private void SetupButtons()
    {
        if (prevButton != null)
        {
            prevButton.onClick.RemoveAllListeners();
            prevButton.onClick.AddListener(PrevSlide);
        }

        if (nextButton != null)
        {
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(NextSlide);
        }

        if (skipButton != null)
        {
            skipButton.onClick.RemoveAllListeners();
            skipButton.onClick.AddListener(CloseTutorial);
        }

        if (openHelpButton != null)
        {
            openHelpButton.onClick.RemoveAllListeners();
            openHelpButton.onClick.AddListener(() => OpenTutorial(null));
        }

        if (dotIndicators != null)
        {
            for (int i = 0; i < dotIndicators.Length; i++)
            {
                if (dotIndicators[i] != null)
                {
                    Button dotBtn = dotIndicators[i].GetComponent<Button>();
                    if (dotBtn != null)
                    {
                        int pageIdx = i;
                        dotBtn.onClick.RemoveAllListeners();
                        dotBtn.onClick.AddListener(() => GoToSlide(pageIdx));
                    }
                }
            }
        }
    }

    private void AutoFindReferences()
    {
        if (openHelpButton == null)
        {
            GameObject helpBtnObj = GameObject.Find("TutorialHelpButton");
            if (helpBtnObj != null)
            {
                openHelpButton = helpBtnObj.GetComponent<Button>();
            }
        }
    }
}
