using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewLevelData", menuName = "Game/Level Data")]
public class LevelData : ScriptableObject
{
    [Header("--- THÔNG TIN CƠ BẢN ---")]
    [Tooltip("Số thứ tự màn chơi (1 đến 10)")]
    public int levelNumber = 1;

    [Tooltip("Tên hiển thị (ví dụ: DAY 1)")]
    public string levelName = "DAY 1";

    [TextArea(2, 4)]
    [Tooltip("Mô tả / Cơ chế nổi bật của màn")]
    public string description;

    [Header("--- THÔNG SỐ ĐỘ KHÓ ---")]
    [Tooltip("Tổng số mèo xuất hiện trong màn")]
    public int totalCatsInMatch = 10;

    [Tooltip("Khoảng cách thời gian sinh mèo (giây)")]
    public float spawnInterval = 3.5f;

    [Tooltip("Số mèo tối đa xuất hiện cùng lúc (Concurrent Rush)")]
    public int crMax = 1;

    [Tooltip("Hệ số độ khó")]
    public float difficulty = 1.0f;

    [Tooltip("Tổng tiền thưởng Búi Lông khi hoàn thành màn chơi")]
    public int rewardFur = 20;

    [Header("--- ĐỊNH MỨC TỪNG LOẠI MÈO ---")]
    public List<CatSpawner.CatSpawnConfig> catConfigs = new List<CatSpawner.CatSpawnConfig>();
}