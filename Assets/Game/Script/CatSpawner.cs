using System.Collections.Generic;
using UnityEngine;

public class CatSpawner : MonoBehaviour
{
    [System.Serializable]
    public class CatSpawnConfig
    {
        [Tooltip("Loại mèo (Kéo file CatData vào đây)")]
        public CatData catData;

        [Tooltip("Số lượng con mèo loại này sẽ xuất hiện trong màn")]
        public int spawnCount = 5;

        [HideInInspector]
        public int currentSpawned = 0;
    }

    [Header("--- THAM CHIẾU MỤC TIÊU ---")]
    [Tooltip("Người chơi ở giữa để mèo nhắm hướng bay tới")]
    [SerializeField] private Transform playerTransform;

    [Header("--- CẤU HÌNH ĐIỂM XUẤT HIỆN (5 HƯỚNG) ---")]
    [Tooltip("Kéo thả 5 GameObject vị trí spawn quanh người chơi vào đây")]
    [SerializeField] private Transform[] spawnPoints;

    [Header("--- PREFAB CHUNG & THỜI GIAN ---")]
    [Tooltip("Prefab chung của Mèo (CatPrefab)")]
    [SerializeField] private GameObject catPrefab;

    [Tooltip("Khoảng thời gian sinh quái (mặc định 4 giây)")]
    [SerializeField] private float spawnInterval = 4f;
    private float spawnTimer = 0f;

    [Header("--- ĐỊNH MỨC SỐ LƯỢNG TỪNG LOẠI MÈO ---")]
    [Tooltip("Cấu hình số lượng cụ thể cho từng con mèo trong màn chơi này")]
    [SerializeField] private List<CatSpawnConfig> catConfigs = new List<CatSpawnConfig>();

    private int totalCatsToSpawn = 0;
    private int totalSpawnedCount = 0;

    private void Start()
    {
        // Tự động tìm Player nếu chưa kéo tay
        if (playerTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerTransform = player.transform;
        }

        // 1. Tính tổng số mèo của toàn bộ màn chơi:
        totalCatsToSpawn = 0;
        foreach (var config in catConfigs)
        {
            if (config.catData != null)
            {
                config.currentSpawned = 0;
                totalCatsToSpawn += config.spawnCount;
            }
        }

        // 2. Báo tổng số mèo sang GameManager để cập nhật UI:
        if (GameManager.Instance != null && totalCatsToSpawn > 0)
        {
            GameManager.Instance.SetTotalCats(totalCatsToSpawn);
        }
    }

    private void Update()
    {
        // Nếu trận đấu đã kết thúc (Thắng hoặc Thua) thì dừng sinh quái
        if (GameManager.Instance != null && GameManager.Instance.CurrentMatchState != GameManager.MatchState.Playing)
            return;

        // Nếu đã sinh đủ số lượng mèo của màn chơi thì dừng lại
        if (totalSpawnedCount >= totalCatsToSpawn)
            return;

        // Đếm giờ mỗi 4 giây
        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            SpawnCatFromPool();
        }
    }

    private void SpawnCatFromPool()
    {
        if (spawnPoints.Length == 0 || catPrefab == null || catConfigs.Count == 0) return;

        // 1. Lọc ra danh sách những loài mèo VẪN CÒN lượt sinh:
        List<CatSpawnConfig> availablePool = new List<CatSpawnConfig>();
        foreach (var config in catConfigs)
        {
            if (config.catData != null && config.currentSpawned < config.spawnCount)
            {
                availablePool.Add(config);
            }
        }

        // Nếu túi đã hết sạch quái thì dừng lại:
        if (availablePool.Count == 0) return;

        // 2. Bốc ngẫu nhiên 1 loại mèo trong số những con CÒN LƯỢT:
        int randomIndex = Random.Range(0, availablePool.Count);
        CatSpawnConfig chosenConfig = availablePool[randomIndex];

        // 3. Chọn 1 trong 5 điểm Spawn ngẫu nhiên:
        Transform chosenSpawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];

        // 4. Sinh mèo và nạp dữ liệu:
        GameObject newCat = Instantiate(catPrefab, chosenSpawnPoint.position, Quaternion.identity);
        chosenConfig.currentSpawned++; // Tăng số lượng đã sinh của loài này
        totalSpawnedCount++;

        CatController catController = newCat.GetComponent<CatController>();
        if (catController != null)
        {
            catController.ApplyData(chosenConfig.catData);

            if (playerTransform != null)
            {
                Vector2 directionToPlayer = (playerTransform.position - chosenSpawnPoint.position).normalized;
                catController.SetMoveDirection(directionToPlayer);
            }
        }
    }
}