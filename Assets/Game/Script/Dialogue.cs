using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.Rendering.Universal;

public class Dialog : MonoBehaviour
{
    public enum FocusTargetType
    {
        None = 0,         // Giữ nguyên tiêu điểm hiện tại
        Player = 1,       // Camera ngắm vào Player, tắt các vòng sáng
        ShopCounter = 2,  // Camera ngắm vào Quầy Thu Ngân & bật hiệu ứng phát sáng Quầy
        ShopDoor = 3      // Camera ngắm vào Cửa Màn Chơi & bật hiệu ứng phát sáng Cửa
    }

    [System.Serializable]
    public class DialogLine
    {
        [TextArea(2, 4)]
        public string text;
        public int speaker; 
        [Tooltip("Tiêu điểm camera và hiệu ứng phát sáng chiếu vào ở câu thoại này")]
        public FocusTargetType focusTarget = FocusTargetType.None;
    }

    [Header("--- THÔNG TIN NHÂN VẬT & UI GỐC ---")]
    public string[] Name;
    public GameObject char1;
    public GameObject char2;
    public TextMeshProUGUI nameBox;

    public TextMeshProUGUI textComponent;
    public DialogLine[] lines;
    public float textSpeed = 0.03f;
    public float delaySpeed = 1.5f;
    public bool autoAdvance = false;

    [Header("--- THIẾT LẬP MỤC TIÊU FOCUS (Tự động tìm nếu để trống) ---")]
    [Tooltip("Vị trí nhân vật chính (Player)")]
    [SerializeField] private Transform playerTarget;
    [Tooltip("Vị trí quầy mua bán đồ (ReceiptTable)")]
    [SerializeField] private Transform shopTarget;
    [Tooltip("Vị trí cửa ra vào chọn màn chơi (ShopDoor)")]
    [SerializeField] private Transform doorTarget;

    [Header("--- HIỆU ỨNG PHÁT SÁNG HIGHLIGHT (CÁCH 2) ---")]
    [Tooltip("Object phát sáng quanh quầy bán đồ")]
    [SerializeField] private GameObject shopGlowObject;
    [Tooltip("Object phát sáng quanh cửa ra vào")]
    [SerializeField] private GameObject doorGlowObject;
    [SerializeField] private Color shopGlowColor = new Color(1f, 0.85f, 0.2f, 0.85f); // Vàng ấm rực rỡ
    [SerializeField] private Color doorGlowColor = new Color(0.2f, 0.85f, 1f, 0.85f); // Xanh neon / ngọc rực rỡ

    [Header("--- THIẾT LẬP CAMERA ---")]
    [Tooltip("Camera chính (Tự động tìm nếu để trống)")]
    [SerializeField] private Camera targetCamera;
    [Tooltip("Thời gian camera lướt sang vị trí mới (giây)")]
    [SerializeField] private float cameraPanDuration = 0.8f;

    [Header("--- QUẢN LÝ LẦN ĐẦU CHƠI ---")]
    [Tooltip("Tên khóa PlayerPrefs kiểm tra đã xem thoại hay chưa")]
    [SerializeField] private string introDialogPrefKey = "HasSeenIntroDialog";

    [Header("--- NÚT RESET THOẠI (DÙNG ĐỂ TEST) ---")]
    [Tooltip("Nút bấm trên UI để reset thoại. Tự động tạo nút ở góc trên màn hình nếu để trống")]
    [SerializeField] private Button resetDialogButton;

    private int index;
    private bool isTyping;
    private Coroutine typingRoutine;
    private Coroutine cameraPanRoutine;
    private Coroutine glowPulseRoutine;

    private Vector3 originalCameraLocalPos = new Vector3(0.02f, 1.03f, -10f);
    private float cameraZ = -10f;
    private FocusTargetType currentFocus = FocusTargetType.None;

    private void Awake()
    {
        AutoFindReferences();
        EnsureGlowObjects();
    }

    private void Start()
    {
        EnsureResetButton();

        // Kiểm tra xem đã từng xem đoạn hội thoại giới thiệu chưa
        if (PlayerPrefs.GetInt(introDialogPrefKey, 0) == 1)
        {
            // Đã xem rồi -> Không phát lại, mở tự do di chuyển cho người chơi
            SetPlayerControl(true);
            TurnOffAllGlows();
            gameObject.SetActive(false);
            return;
        }

        // Lần đầu chơi -> Khóa di chuyển và phát hội thoại
        SetPlayerControl(false);
        textComponent.text = string.Empty;
        StartDialog();
    }

    private void Update()
    {
        bool clicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool press = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        if (!clicked && !press) return;

        if (isTyping)
        {
            StopTyping();                          
            textComponent.text = lines[index].text;
            isTyping = false;

            if (autoAdvance) typingRoutine = StartCoroutine(AutoNext());
        }
        else
        {
            NextLine();
        }
    }

    public void StartDialog()
    {
        if (lines == null || lines.Length == 0 || lines[0].speaker == -1)
        {
            EndDialog();
            return;
        }
        index = 0;
        ShowLine();
    }

    private void ShowLine()
    {
        StopTyping();                              
        UpdateAvatar(lines[index].speaker);
        textComponent.text = string.Empty;

        // Xử lý góc quay camera và vòng sáng highlight theo kịch bản câu thoại
        ApplyFocusAction(lines[index]);

        typingRoutine = StartCoroutine(TypeLine());
    }

    private void NextLine()
    {
        StopTyping();                             
        if (index < lines.Length - 1)
        {
            index++;
            if (lines[index].speaker == -1)
            {
                EndDialog();
                return;
            }
            ShowLine();
        }
        else
        {
            EndDialog();
        }
    }

    private void EndDialog()
    {
        StopTyping();

        // Đánh dấu đã xem xong đoạn thoại giới thiệu lần đầu
        PlayerPrefs.SetInt(introDialogPrefKey, 1);
        PlayerPrefs.Save();

        // Tắt hết hiệu ứng phát sáng và đưa camera quay lại người chơi
        TurnOffAllGlows();
        FocusOnPlayer();

        // Trả lại quyền di chuyển cho người chơi
        SetPlayerControl(true);

        gameObject.SetActive(false);
        Debug.Log("<color=green>[Dialog] Hoàn thành đoạn thoại hướng dẫn ban đầu.</color>");
    }

    public void ResetIntroDialog()
    {
        // Xóa cờ đã xem để phát lại từ đầu
        PlayerPrefs.SetInt(introDialogPrefKey, 0);
        PlayerPrefs.Save();

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        AutoFindReferences();
        EnsureGlowObjects();
        SetPlayerControl(false);

        textComponent.text = string.Empty;
        StartDialog();
        Debug.Log("<color=cyan>[Dialog] Đã reset đoạn thoại lần đầu! Bắt đầu phát lại...</color>");
    }

    private void ApplyFocusAction(DialogLine line)
    {
        FocusTargetType target = line.focusTarget;

        // Tự động nhận diện từ khóa nếu chưa chọn trong Inspector
        if (target == FocusTargetType.None)
        {
            string lower = line.text != null ? line.text.ToLower() : string.Empty;
            if (lower.Contains("quầy") || lower.Contains("counter") || lower.Contains("shop") || lower.Contains("mua"))
            {
                target = FocusTargetType.ShopCounter;
            }
            else if (lower.Contains("cửa") || lower.Contains("door") || lower.Contains("màn") || lower.Contains("chọn"))
            {
                target = FocusTargetType.ShopDoor;
            }
            else
            {
                target = FocusTargetType.Player;
            }
        }

        if (currentFocus == target) return;
        currentFocus = target;

        switch (target)
        {
            case FocusTargetType.ShopCounter:
                FocusOnShop();
                break;
            case FocusTargetType.ShopDoor:
                FocusOnDoor();
                break;
            case FocusTargetType.Player:
            default:
                FocusOnPlayer();
                break;
        }
    }

    private void FocusOnShop()
    {
        if (shopTarget == null) AutoFindReferences();
        EnsureGlowObjects();

        if (shopTarget != null)
        {
            MoveCamera(shopTarget.position, false);
            UpdateGlowWorldPosition(shopGlowObject, shopTarget.position);
        }

        SetGlowActive(ref shopGlowObject, true, shopGlowColor, new Vector3(7.0f, 4.0f, 1f));
        SetGlowActive(ref doorGlowObject, false, doorGlowColor, new Vector3(5.0f, 6.0f, 1f));
    }

    private void FocusOnDoor()
    {
        if (doorTarget == null) AutoFindReferences();
        EnsureGlowObjects();

        if (doorTarget != null)
        {
            MoveCamera(doorTarget.position, false);
            UpdateGlowWorldPosition(doorGlowObject, doorTarget.position);
        }

        SetGlowActive(ref shopGlowObject, false, shopGlowColor, new Vector3(7.0f, 4.0f, 1f));
        SetGlowActive(ref doorGlowObject, true, doorGlowColor, new Vector3(5.0f, 6.0f, 1f));
    }

    private void FocusOnPlayer()
    {
        MoveCamera(Vector3.zero, true);
        TurnOffAllGlows();
    }

    private void MoveCamera(Vector3 worldTargetPos, bool isReturningToPlayer)
    {
        if (targetCamera == null) return;

        if (cameraPanRoutine != null)
        {
            StopCoroutine(cameraPanRoutine);
            cameraPanRoutine = null;
        }

        cameraPanRoutine = StartCoroutine(CameraPanCoroutine(worldTargetPos, isReturningToPlayer));
    }

    private IEnumerator CameraPanCoroutine(Vector3 worldTargetPos, bool isReturningToPlayer)
    {
        Vector3 startWorldPos = targetCamera.transform.position;
        Vector3 endWorldPos;

        if (isReturningToPlayer)
        {
            if (playerTarget != null)
            {
                endWorldPos = playerTarget.TransformPoint(originalCameraLocalPos);
            }
            else
            {
                endWorldPos = startWorldPos;
            }
        }
        else
        {
            endWorldPos = new Vector3(worldTargetPos.x, worldTargetPos.y + 0.5f, cameraZ);
        }
        endWorldPos.z = cameraZ;

        float elapsed = 0f;
        float duration = Mathf.Max(0.1f, cameraPanDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            targetCamera.transform.position = Vector3.Lerp(startWorldPos, endWorldPos, t);
            yield return null;
        }

        if (isReturningToPlayer)
        {
            targetCamera.transform.localPosition = originalCameraLocalPos;
        }
        else
        {
            targetCamera.transform.position = endWorldPos;
        }

        cameraPanRoutine = null;
    }

    private void UpdateGlowWorldPosition(GameObject glowObj, Vector3 worldPos)
    {
        if (glowObj != null)
        {
            glowObj.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
        }
    }

    private void SetGlowActive(ref GameObject glowObj, bool active, Color color, Vector3 baseScale)
    {
        if (glowObj != null)
        {
            glowObj.SetActive(active);
            if (active)
            {
                StartGlowPulse(glowObj, color, baseScale);
            }
        }
    }

    private void StartGlowPulse(GameObject glowObj, Color color, Vector3 baseScale)
    {
        if (glowPulseRoutine != null)
        {
            StopCoroutine(glowPulseRoutine);
            glowPulseRoutine = null;
        }
        glowPulseRoutine = StartCoroutine(GlowPulseCoroutine(glowObj, color, baseScale));
    }

    private IEnumerator GlowPulseCoroutine(GameObject glowObj, Color color, Vector3 baseScale)
    {
        SpriteRenderer sr = glowObj.GetComponent<SpriteRenderer>();
        Light2D light = glowObj.GetComponent<Light2D>();
        float t = 0f;

        while (glowObj != null && glowObj.activeSelf)
        {
            t += Time.deltaTime * 3.5f;
            float factor = (Mathf.Sin(t) + 1f) * 0.5f; // Chu kỳ nhịp thở từ 0 -> 1
            float alpha = Mathf.Lerp(0.55f, 0.95f, factor);

            if (sr != null)
            {
                sr.color = new Color(color.r, color.g, color.b, alpha);
            }

            if (light != null)
            {
                light.intensity = Mathf.Lerp(1.8f, 3.2f, factor);
            }

            glowObj.transform.localScale = baseScale * Mathf.Lerp(0.95f, 1.15f, factor);
            yield return null;
        }
    }

    private void TurnOffAllGlows()
    {
        if (glowPulseRoutine != null)
        {
            StopCoroutine(glowPulseRoutine);
            glowPulseRoutine = null;
        }
        if (shopGlowObject != null) shopGlowObject.SetActive(false);
        if (doorGlowObject != null) doorGlowObject.SetActive(false);
    }

    private void EnsureGlowObjects()
    {
        if (shopGlowObject == null && shopTarget != null)
        {
            shopGlowObject = CreateStandAloneGlowObject("Shop_GlowHighlight", shopTarget.position, shopGlowColor, new Vector3(7.0f, 4.0f, 1f));
        }
        else if (shopGlowObject != null && shopTarget != null)
        {
            shopGlowObject.transform.position = new Vector3(shopTarget.position.x, shopTarget.position.y, 0f);
        }

        if (doorGlowObject == null && doorTarget != null)
        {
            doorGlowObject = CreateStandAloneGlowObject("Door_GlowHighlight", doorTarget.position, doorGlowColor, new Vector3(5.0f, 6.0f, 1f));
        }
        else if (doorGlowObject != null && doorTarget != null)
        {
            doorGlowObject.transform.position = new Vector3(doorTarget.position.x, doorTarget.position.y, 0f);
        }
    }

    /// <summary>
    /// Tạo một GameObject phát sáng độc lập trong không gian World (không phụ thuộc scale của đối tượng cha)
    /// Kết hợp cả SpriteRenderer Unlit (vòng hào quang nhìn thấy trực tiếp) và Light2D (URP ánh sáng thật).
    /// </summary>
    private GameObject CreateStandAloneGlowObject(string name, Vector3 worldPosition, Color color, Vector3 scale)
    {
        // 1. Kiểm tra nếu đã có object cùng tên trên Scene
        GameObject existing = GameObject.Find(name);
        if (existing != null)
        {
            existing.transform.position = new Vector3(worldPosition.x, worldPosition.y, 0f);
            existing.SetActive(false);
            return existing;
        }

        // 2. Tạo GameObject độc lập
        GameObject glow = new GameObject(name);
        glow.transform.position = new Vector3(worldPosition.x, worldPosition.y, 0f);
        glow.transform.localScale = scale;

        // 3. Gắn SpriteRenderer với Shader Unlit để luôn sáng rực, không bị ảnh hưởng bởi bóng tối
        SpriteRenderer sr = glow.AddComponent<SpriteRenderer>();
        Shader unlitShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit");
        if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");
        
        if (unlitShader != null)
        {
            sr.material = new Material(unlitShader);
        }

        sr.sprite = GenerateHighQualityGlowSprite();
        sr.color = color;
        sr.sortingOrder = 50; // Đặt lên cao để luôn hiển thị phía trước bàn ghế và sàn nhà

        // 4. Gắn thêm Light2D (URP Point Light) để thực sự chiếu ánh sáng chân thực lên môi trường xung quanh
        Light2D light = glow.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = color;
        light.intensity = 2.5f;
        light.pointLightInnerRadius = 0.5f;
        light.pointLightOuterRadius = Mathf.Max(scale.x, scale.y) * 1.2f;

        glow.SetActive(false);
        return glow;
    }

    /// <summary>
    /// Tạo Sprite gradient tròn mềm chất lượng cao với tâm sáng và viền mờ dần
    /// </summary>
    private Sprite GenerateHighQualityGlowSprite()
    {
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float center = size / 2f;
        float radius = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float normDist = Mathf.Clamp01(dist / radius);
                // Đường cong làm mềm gradient
                float alpha = Mathf.SmoothStep(1f, 0f, normDist);
                alpha = Mathf.Pow(alpha, 1.35f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private void EnsureResetButton()
    {
        if (resetDialogButton != null)
        {
            resetDialogButton.onClick.RemoveListener(ResetIntroDialog);
            resetDialogButton.onClick.AddListener(ResetIntroDialog);
            return;
        }

        // Tự động tạo nút Reset nổi ở góc trên Canvas nếu chưa kéo thả
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        Transform existingBtn = canvas.transform.Find("Btn_ResetIntroDialog");
        if (existingBtn != null)
        {
            resetDialogButton = existingBtn.GetComponent<Button>();
            if (resetDialogButton != null)
            {
                resetDialogButton.onClick.RemoveListener(ResetIntroDialog);
                resetDialogButton.onClick.AddListener(ResetIntroDialog);
                return;
            }
        }

        GameObject btnGO = new GameObject("Btn_ResetIntroDialog");
        btnGO.transform.SetParent(canvas.transform, false);

        RectTransform rt = btnGO.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(25f, -25f);
        rt.sizeDelta = new Vector2(170f, 42f);

        Image img = btnGO.AddComponent<Image>();
        img.color = new Color(0.12f, 0.12f, 0.18f, 0.85f);

        Button btn = btnGO.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.highlightedColor = new Color(0.25f, 0.45f, 0.75f, 1f);
        cb.pressedColor = new Color(0.15f, 0.35f, 0.65f, 1f);
        btn.colors = cb;
        btn.onClick.AddListener(ResetIntroDialog);

        GameObject txtGO = new GameObject("Text");
        txtGO.transform.SetParent(btnGO.transform, false);
        RectTransform txtRT = txtGO.AddComponent<RectTransform>();
        txtRT.anchorMin = Vector2.zero;
        txtRT.anchorMax = Vector2.one;
        txtRT.sizeDelta = Vector2.zero;

        TextMeshProUGUI tmp = txtGO.AddComponent<TextMeshProUGUI>();
        tmp.text = "🔄 Reset Thoại";
        tmp.fontSize = 18;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        resetDialogButton = btn;
    }

    private void SetPlayerControl(bool enable)
    {
        PlayerControl player = FindFirstObjectByType<PlayerControl>();
        if (player != null)
        {
            player.SetCanMove(enable);
            player.enabled = enable;
        }
    }

    private void AutoFindReferences()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
            if (targetCamera == null) targetCamera = FindFirstObjectByType<Camera>();
        }

        if (targetCamera != null)
        {
            originalCameraLocalPos = targetCamera.transform.localPosition;
            cameraZ = targetCamera.transform.position.z;
        }

        if (playerTarget == null)
        {
            PlayerControl player = FindFirstObjectByType<PlayerControl>();
            if (player != null) playerTarget = player.transform;
        }

        if (shopTarget == null)
        {
            ReceiptTableTrigger receipt = FindFirstObjectByType<ReceiptTableTrigger>();
            if (receipt != null)
            {
                shopTarget = receipt.customCenter != null ? receipt.customCenter : receipt.transform;
            }
            else
            {
                GameObject go = GameObject.Find("Counter_Table_Bar");
                if (go != null) shopTarget = go.transform;
            }
        }

        if (doorTarget == null)
        {
            ShopDoor door = FindFirstObjectByType<ShopDoor>();
            if (door != null)
            {
                doorTarget = door.transform;
            }
            else
            {
                GameObject go = GameObject.Find("ShopDoor");
                if (go != null) doorTarget = go.transform;
            }
        }
    }

    private void StopTyping()
    {
        if (typingRoutine != null)
        {
            StopCoroutine(typingRoutine);
            typingRoutine = null;
        }
    }

    private IEnumerator TypeLine()
    {
        isTyping = true;
        foreach (char c in lines[index].text)
        {
            textComponent.text += c;
            yield return new WaitForSeconds(textSpeed);
        }
        isTyping = false;

        if (autoAdvance)
        {
            yield return new WaitForSeconds(delaySpeed);
            NextLine();
        }
    }

    private IEnumerator AutoNext()
    {
        yield return new WaitForSeconds(delaySpeed);
        NextLine();
    }

    private void UpdateAvatar(int speaker)
    {
        if (char1 != null) char1.SetActive(speaker == 0);
        if (char2 != null) char2.SetActive(speaker == 1);
        if (nameBox == null) return;

        bool valid = Name != null && speaker >= 0 && speaker < Name.Length;
        nameBox.text = valid ? Name[speaker] : string.Empty;

        if (speaker == 0) nameBox.color = Color.green;
        else if (speaker == 1) nameBox.color = Color.yellow;
    }
}
