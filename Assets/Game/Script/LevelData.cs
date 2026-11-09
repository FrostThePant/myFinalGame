using UnityEngine;

[CreateAssetMenu(fileName = "NewLevelData", menuName = "Game/Level Data")]
public class LevelData : ScriptableObject
{
    public int levelNumber;        // Ví dụ: 1, 2, 3 (ứng với Day 1, Day 2)
    public string levelName;       // Tên hiển thị (ví dụ: "DAY 1")
    public int totalCatsInMatch;   // Tổng số mèo của màn này
    public float spawnInterval;    // Thời gian giữa các lần mèo xuất hiện
    // (Sau này có thể thêm: Danh sách các loại mèo CatData sẽ xuất hiện)
}