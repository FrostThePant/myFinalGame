using System;
using UnityEngine;

public class GrassManager : MonoBehaviour
{
    [Header("CẤU HÌNH CỎ MÈO")]
    [Tooltip("Số Cỏ mèo tối đa (lấy từ Mũ Cỏ Mèo trang bị)")]
    [SerializeField] private int maxGrass = 3;
    private int currentGrass;

    private bool isGameOver = false;

   
    public event Action<int, int> OnGrassChanged; 
    public event Action OnGrassLost;              
    public event Action OnGameOver;              

    public int CurrentGrass => currentGrass;
    public int MaxGrass => maxGrass;
    public bool IsGameOver => isGameOver;

    private void Awake()
    {
        // Đọc cấp độ Mũ Cỏ Mèo từ Shop (Cấp 1: 3 cỏ, mỗi cấp tiếp theo +1 cỏ)
        int hatLevel = PlayerPrefs.GetInt("GrassHatLevel", 1);
        maxGrass = 3 + (hatLevel - 1);
        currentGrass = maxGrass;
    }

    private void Start()
    {
        OnGrassChanged?.Invoke(currentGrass, maxGrass);
    }

    
    public void SetMaxGrass(int newMaxGrass)
    {
        maxGrass = newMaxGrass;
        currentGrass = Mathf.Min(currentGrass, maxGrass);
        OnGrassChanged?.Invoke(currentGrass, maxGrass);
    }

    
    public void DeductGrass(int amount = 1)
    {
        if (isGameOver) return;

        currentGrass -= amount;
        currentGrass = Mathf.Max(0, currentGrass);

        OnGrassChanged?.Invoke(currentGrass, maxGrass);
        OnGrassLost?.Invoke(); 

        if (currentGrass <= 0)
        {
            TriggerGameOver();
        }
    }

    private void TriggerGameOver()
    {
        isGameOver = true;
        Debug.Log("<color=red><b>GAME OVER! HẾT CỎ MÈO!</b></color>");
        OnGameOver?.Invoke();
    }
}