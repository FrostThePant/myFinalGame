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

    [Header("--- DỮ LIỆU CÁC MÀN CHƠI (TỰ ĐỘNG THEO SELECTED LEVEL) ---")]
    [Tooltip("Danh sách 10 LevelData (nếu để trống, hệ thống sẽ tự nạp từ Resources/Levels)")]
    [SerializeField] private LevelData[] allLevels;

    [Header("--- ĐỊNH MỨC SỐ LƯỢNG TỪNG LOẠI MÈO ---")]
    [Tooltip("Cấu hình số lượng cụ thể cho từng con mèo trong màn chơi này")]
    [SerializeField] private List<CatSpawnConfig> catConfigs = new List<CatSpawnConfig>();

    private int totalCatsToSpawn = 0;
    private int totalSpawnedCount = 0;

    private void Start()
    {
        if (playerTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerTransform = player.transform;
        }

        LoadCurrentLevelConfig();

        totalCatsToSpawn = 0;
        foreach (var config in catConfigs)
        {
            if (config.catData != null)
            {
                config.currentSpawned = 0;
                totalCatsToSpawn += config.spawnCount;
            }
        }

        if (GameManager.Instance != null && totalCatsToSpawn > 0)
        {
            GameManager.Instance.SetTotalCats(totalCatsToSpawn);
        }
    }

    private void LoadCurrentLevelConfig()
    {
        int selectedIndex = PlayerPrefs.GetInt("SelectedLevelIndex", 0);
        LevelData currentLevel = null;

        if (allLevels != null && selectedIndex >= 0 && selectedIndex < allLevels.Length && allLevels[selectedIndex] != null)
        {
            currentLevel = allLevels[selectedIndex];
        }
        else
        {
            LevelData[] loaded = Resources.LoadAll<LevelData>("Levels");
            if (loaded != null && loaded.Length > 0)
            {
                System.Array.Sort(loaded, (a, b) => a.levelNumber.CompareTo(b.levelNumber));
                if (selectedIndex >= 0 && selectedIndex < loaded.Length)
                {
                    currentLevel = loaded[selectedIndex];
                }
            }
        }

        if (currentLevel != null)
        {
            spawnInterval = currentLevel.spawnInterval;
            if (currentLevel.catConfigs != null && currentLevel.catConfigs.Count > 0)
            {
                catConfigs = new List<CatSpawnConfig>();
                foreach (var cfg in currentLevel.catConfigs)
                {
                    catConfigs.Add(new CatSpawnConfig
                    {
                        catData = cfg.catData,
                        spawnCount = cfg.spawnCount,
                        currentSpawned = 0
                    });
                }
            }
            Debug.Log($"<color=cyan><b>[CatSpawner] Đã tải thành công {currentLevel.levelName} ({currentLevel.totalCatsInMatch} Mèo, Tốc độ {spawnInterval}s)</b></color>");
        }
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentMatchState != GameManager.MatchState.Playing)
            return;

        if (totalSpawnedCount >= totalCatsToSpawn)
            return;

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

        List<CatSpawnConfig> availablePool = new List<CatSpawnConfig>();
        foreach (var config in catConfigs)
        {
            if (config.catData != null && config.currentSpawned < config.spawnCount)
            {
                availablePool.Add(config);
            }
        }

        if (availablePool.Count == 0) return;

        int randomIndex = Random.Range(0, availablePool.Count);
        CatSpawnConfig chosenConfig = availablePool[randomIndex];

        Transform chosenSpawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];

        GameObject newCat = Instantiate(catPrefab, chosenSpawnPoint.position, Quaternion.identity);
        chosenConfig.currentSpawned++;
        totalSpawnedCount++;

        CatController catController = newCat.GetComponent<CatController>();
        if (catController != null)
        {
            catController.ApplyData(chosenConfig.catData);

            if (chosenConfig.catData != null)
            {
                MeowPediaManager.UnlockCat(chosenConfig.catData);
            }

            if (playerTransform != null)
            {
                Vector2 directionToPlayer = (playerTransform.position - chosenSpawnPoint.position).normalized;
                catController.SetMoveDirection(directionToPlayer);
            }
        }
    }
}