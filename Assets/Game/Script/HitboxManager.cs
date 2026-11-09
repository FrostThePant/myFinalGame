using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class HitboxManager : MonoBehaviour
{
    public static HitboxManager Instance { get; private set; }

    public enum FanPreset
    {
        [Tooltip("Cung quạt 140 độ gọn gàng, cách mặt đất 20 độ, các góc cách đều 35 độ. (Khuyên dùng - sạch đẹp nhất)")]
        NeatFan_140,
        [Tooltip("Cung quạt 160 độ rộng hơn, cách mặt đất 10 độ, các góc cách đều 40 độ.")]
        WideFan_160,
        [Tooltip("Cung quạt 180 độ phẳng sát đất (90, 45, 0, -45, -90).")]
        FlatSemiCircle_180,
        [Tooltip("Tự do tùy chỉnh từng góc angleA, Q, W, E, D thủ công.")]
        Custom
    }

    [Header("--- THAM CHIẾU ---")]
    [Tooltip("Vị trí Player để làm tâm tính khoảng cách")]
    [SerializeField] private Transform playerTransform;
    [Tooltip("Nhóm SpawnerGroup chứa 5 điểm spawn quái")]
    [SerializeField] private Transform spawnerGroupTransform;

    [Header("--- CẤU HÌNH GÓC QUẠT 5 HƯỚNG ---")]
    [Tooltip("Chọn cấu hình góc có sẵn để các hướng đối xứng và sạch đẹp nhất")]
    [SerializeField] private FanPreset fanPreset = FanPreset.NeatFan_140;

    [Header("--- CẤU HÌNH KHOẢNG CÁCH ---")]
    [Tooltip("Khoảng cách từ Player đến tâm các ô Hitbox")]
    [SerializeField] private float hitboxDistance = 8.5f;

    [Tooltip("Khoảng cách sinh quái từ Player ra các điểm spawn")]
    [SerializeField] private float spawnDistance = 20f;

    [Tooltip("Kích thước của ô Hitbox (X = bề rộng lane, Y = chiều dài dọc theo đường mèo bay)")]
    [SerializeField] private Vector2 hitboxSize = new Vector2(2.5f, 2.0f);

    [Header("--- MÀU SẮC TRỰC QUAN ---")]
    [Tooltip("Màu viền ô khi bình thường")]
    [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.35f);

    [Tooltip("Màu ô khi có mèo bay vào (báo hiệu người chơi bấm ngay)")]
    [SerializeField] private Color activeColor = new Color(0.2f, 1f, 0.45f, 0.8f);

    [Tooltip("Màu ô khi bấm thành công")]
    [SerializeField] private Color hitColor = new Color(1f, 0.85f, 0.2f, 0.95f);

    [Header("--- GÓC 5 HƯỚNG ---")]
    [SerializeField] private float angleA = 70f;   // Left
    [SerializeField] private float angleQ = 35f;   // UpLeft
    [SerializeField] private float angleW = 0f;    // Up
    [SerializeField] private float angleE = -35f;  // UpRight
    [SerializeField] private float angleD = -70f;  // Right

    [Header("--- TỰ ĐỘNG ĐỒNG BỘ ---")]
    [Tooltip("Tự động đồng bộ vị trí 5 điểm Spawn của SpawnerGroup theo các góc này")]
    [SerializeField] private bool autoSyncSpawnPoints = true;
    [Tooltip("Tự động đồng bộ góc xoay của GloveController theo các góc này")]
    [SerializeField] private bool autoSyncGloveAngles = true;

    private readonly Dictionary<LaneHitbox.LaneDirection, LaneHitbox> hitboxes = new Dictionary<LaneHitbox.LaneDirection, LaneHitbox>();
    private Sprite runtimeHitboxSprite;

    public float HitboxDistance => hitboxDistance;
    public float SpawnDistance => spawnDistance;
    public Vector2 HitboxSize => hitboxSize;

    public float AngleA => angleA;
    public float AngleQ => angleQ;
    public float AngleW => angleW;
    public float AngleE => angleE;
    public float AngleD => angleD;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            if (Application.isPlaying)
            {
                Destroy(gameObject);
                return;
            }
        }

        FindReferences();
        EnsureHitboxSprite();
        SetupHitboxes();
        SyncSpawnPoints();
        SyncGloveAngles();
    }

    private void Start()
    {
        FindReferences();
        UpdateHitboxPositions();
        SyncSpawnPoints();
        SyncGloveAngles();
    }

    private void OnValidate()
    {
        ApplyPresetAngles();
        FindReferences();
        UpdateHitboxPositions();
        SyncSpawnPoints();
        SyncGloveAngles();

        foreach (var kvp in hitboxes)
        {
            if (kvp.Value != null)
            {
                kvp.Value.UpdateColors(normalColor, activeColor, hitColor);
            }
        }
    }

    private void FindReferences()
    {
        if (playerTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerTransform = player.transform;
        }

        if (spawnerGroupTransform == null)
        {
            GameObject sg = GameObject.Find("SpawnerGroup");
            if (sg != null) spawnerGroupTransform = sg.transform;
        }
    }

    public void ApplyPresetAngles()
    {
        switch (fanPreset)
        {
            case FanPreset.NeatFan_140:
                angleA = 70f;
                angleQ = 35f;
                angleW = 0f;
                angleE = -35f;
                angleD = -70f;
                break;
            case FanPreset.WideFan_160:
                angleA = 80f;
                angleQ = 40f;
                angleW = 0f;
                angleE = -40f;
                angleD = -80f;
                break;
            case FanPreset.FlatSemiCircle_180:
                angleA = 90f;
                angleQ = 45f;
                angleW = 0f;
                angleE = -45f;
                angleD = -90f;
                break;
            case FanPreset.Custom:
                // Người dùng tự điều chỉnh trong Inspector
                break;
        }
    }

    /// <summary>
    /// Tạo Sprite viền hình chữ nhật đẹp mắt trong suốt nếu không có Sprite sẵn.
    /// Kích thước 100x100 pixels với PPU=100 tương đương đúng 1.0 unit x 1.0 unit.
    /// </summary>
    private void EnsureHitboxSprite()
    {
        if (runtimeHitboxSprite != null) return;

        int size = 100;
        int border = 6;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color borderCol = Color.white;
        Color fillCol = new Color(1f, 1f, 1f, 0.12f);

        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                bool isBorder = (x < border || x >= size - border || y < border || y >= size - border);
                texture.SetPixel(x, y, isBorder ? borderCol : fillCol);
            }
        }
        texture.Apply();
        runtimeHitboxSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>
    /// Tự động khởi tạo 5 ô Hitbox tương ứng 5 hướng.
    /// </summary>
    public void SetupHitboxes()
    {
        hitboxes.Clear();

        CreateOrSetupHitbox(LaneHitbox.LaneDirection.Left, "Hitbox_Left", angleA);
        CreateOrSetupHitbox(LaneHitbox.LaneDirection.UpLeft, "Hitbox_UpLeft", angleQ);
        CreateOrSetupHitbox(LaneHitbox.LaneDirection.Up, "Hitbox_Up", angleW);
        CreateOrSetupHitbox(LaneHitbox.LaneDirection.UpRight, "Hitbox_UpRight", angleE);
        CreateOrSetupHitbox(LaneHitbox.LaneDirection.Right, "Hitbox_Right", angleD);

        UpdateHitboxPositions();
    }

    private void CreateOrSetupHitbox(LaneHitbox.LaneDirection lane, string goName, float targetAngle)
    {
        Transform child = transform.Find(goName);
        GameObject go;
        LaneHitbox hitbox;

        if (child == null)
        {
            go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            hitbox = go.AddComponent<LaneHitbox>();
        }
        else
        {
            go = child.gameObject;
            hitbox = go.GetComponent<LaneHitbox>();
            if (hitbox == null) hitbox = go.AddComponent<LaneHitbox>();
        }

        hitbox.Initialize(lane, targetAngle, normalColor, activeColor, hitColor, runtimeHitboxSprite);
        hitboxes[lane] = hitbox;
    }

    private void FindExistingChildHitboxes()
    {
        hitboxes.Clear();
        MapChildHitbox(LaneHitbox.LaneDirection.Left, "Hitbox_Left", angleA);
        MapChildHitbox(LaneHitbox.LaneDirection.UpLeft, "Hitbox_UpLeft", angleQ);
        MapChildHitbox(LaneHitbox.LaneDirection.Up, "Hitbox_Up", angleW);
        MapChildHitbox(LaneHitbox.LaneDirection.UpRight, "Hitbox_UpRight", angleE);
        MapChildHitbox(LaneHitbox.LaneDirection.Right, "Hitbox_Right", angleD);
    }

    private void MapChildHitbox(LaneHitbox.LaneDirection lane, string goName, float targetAngle)
    {
        Transform child = transform.Find(goName);
        if (child != null)
        {
            LaneHitbox hb = child.GetComponent<LaneHitbox>();
            if (hb != null)
            {
                hb.SetAngle(targetAngle);
                hitboxes[lane] = hb;
            }
        }
    }

    /// <summary>
    /// Cập nhật vị trí và góc xoay của 5 ô Hitbox quanh Player.
    /// </summary>
    public void UpdateHitboxPositions()
    {
        Vector3 centerPos = playerTransform != null ? playerTransform.position : transform.position;

        if (hitboxes.Count == 0)
        {
            FindExistingChildHitboxes();
        }

        float[] angles = new float[] { angleA, angleQ, angleW, angleE, angleD };
        LaneHitbox.LaneDirection[] lanes = new LaneHitbox.LaneDirection[] {
            LaneHitbox.LaneDirection.Left,
            LaneHitbox.LaneDirection.UpLeft,
            LaneHitbox.LaneDirection.Up,
            LaneHitbox.LaneDirection.UpRight,
            LaneHitbox.LaneDirection.Right
        };

        for (int i = 0; i < lanes.Length; i++)
        {
            if (hitboxes.TryGetValue(lanes[i], out LaneHitbox hitbox) && hitbox != null)
            {
                float targetAngle = angles[i];
                hitbox.SetAngle(targetAngle);

                float rad = (targetAngle + 90f) * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * hitboxDistance;

                hitbox.transform.position = centerPos + offset;
                hitbox.transform.rotation = Quaternion.Euler(0, 0, targetAngle);
                hitbox.transform.localScale = new Vector3(hitboxSize.x, hitboxSize.y, 1f);
            }
        }
    }

    /// <summary>
    /// Tự động đồng bộ vị trí của 5 điểm Spawn (Point_Left, Point_UpLeft, ...) trong SpawnerGroup
    /// thẳng hàng tuyệt đối với Player và tâm các ô Hitbox.
    /// </summary>
    public void SyncSpawnPoints()
    {
        if (!autoSyncSpawnPoints) return;

        if (spawnerGroupTransform == null)
        {
            GameObject sg = GameObject.Find("SpawnerGroup");
            if (sg != null) spawnerGroupTransform = sg.transform;
        }

        if (spawnerGroupTransform == null) return;

        Vector3 centerPos = playerTransform != null ? playerTransform.position : transform.position;
        float[] angles = new float[] { angleA, angleQ, angleW, angleE, angleD };
        string[] spawnNames = new string[] { "Point_Left", "Point_UpLeft", "Point_Up", "Point_UpRight", "Point_Right" };

        for (int i = 0; i < angles.Length; i++)
        {
            Transform point = spawnerGroupTransform.Find(spawnNames[i]);
            if (point != null)
            {
                float targetAngle = angles[i];
                float rad = (targetAngle + 90f) * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * spawnDistance;
                point.position = centerPos + offset;
            }
        }
    }

    /// <summary>
    /// Tự động đồng bộ 5 góc của GloveController theo các góc này.
    /// </summary>
    public void SyncGloveAngles(GloveController glove = null)
    {
        if (!autoSyncGloveAngles) return;

        if (glove == null)
        {
            glove = GloveController.Instance != null ? GloveController.Instance : FindFirstObjectByType<GloveController>();
        }

        if (glove != null)
        {
            glove.SetAngles(angleA, angleQ, angleW, angleE, angleD);
        }
    }

    /// <summary>
    /// Xử lý khi người chơi ấn nút đổi hướng găng tay (A, Q, W, E, D).
    /// </summary>
    public bool HandleLaneInput(LaneHitbox.LaneDirection laneDir)
    {
        if (hitboxes.TryGetValue(laneDir, out LaneHitbox hitbox))
        {
            return hitbox.ProcessHitInput();
        }
        return false;
    }

    public LaneHitbox GetHitbox(LaneHitbox.LaneDirection laneDir)
    {
        hitboxes.TryGetValue(laneDir, out LaneHitbox hitbox);
        return hitbox;
    }

    private void OnDrawGizmos()
    {
        Vector3 center = playerTransform != null ? playerTransform.position : transform.position;
        float[] angles = new float[] { angleA, angleQ, angleW, angleE, angleD };
        string[] names = new string[] { "[A] Left", "[Q] UpLeft", "[W] Up", "[E] UpRight", "[D] Right" };

        for (int i = 0; i < angles.Length; i++)
        {
            float targetAngle = angles[i];
            float rad = (targetAngle + 90f) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
            Vector3 pos = center + dir * hitboxDistance;
            Vector3 spawnPos = center + dir * spawnDistance;

            // 1. Luôn reset Gizmos.matrix về identity trước khi vẽ đường thẳng để không bị biến dạng tọa độ:
            Gizmos.matrix = Matrix4x4.identity;

            // Đường tia từ Player ra tâm ô Hitbox:
            Gizmos.color = new Color(0f, 0.9f, 1f, 0.85f);
            Gizmos.DrawLine(center, pos);

            // Đường nối tiếp từ Hitbox ra điểm Spawn:
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.45f);
            Gizmos.DrawLine(pos, spawnPos);

            // Điểm Spawn (vòng tròn):
            Gizmos.color = new Color(1f, 0.3f, 0.8f, 0.85f);
            Gizmos.DrawWireSphere(spawnPos, 0.45f);

            // 2. Vẽ ô Hitbox theo góc nghiêng của lane:
            Gizmos.color = Color.yellow;
            Gizmos.matrix = Matrix4x4.TRS(pos, Quaternion.Euler(0, 0, targetAngle), Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(hitboxSize.x, hitboxSize.y, 0.1f));

#if UNITY_EDITOR
            // Hiển thị nhãn trực quan tên phím và góc độ trong Scene view:
            Gizmos.matrix = Matrix4x4.identity;
            GUIStyle labelStyle = new GUIStyle();
            labelStyle.normal.textColor = Color.white;
            labelStyle.fontSize = 11;
            labelStyle.fontStyle = FontStyle.Bold;
            labelStyle.alignment = TextAnchor.MiddleCenter;

            Vector3 labelPos = pos + new Vector3(0, hitboxSize.y * 0.7f, 0);
            Handles.Label(labelPos, $"{names[i]}\n{targetAngle}°", labelStyle);
#endif
        }

        Gizmos.matrix = Matrix4x4.identity;
    }
}
