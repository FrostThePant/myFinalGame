using UnityEngine;

[CreateAssetMenu(fileName = "GloveData", menuName = "Scriptable Objects/GloveData")]
public class GloveData : ScriptableObject
{
    [Header("Thong tin co ban")]
    [SerializeField] private string gloveName;
    [SerializeField] private Sprite gloveSprite;
    [SerializeField] private GameObject touchVFX;

    [Header("Chi so khong che")]
    [Range(1,10)]
    [SerializeField] private int controlAbility;

    [Header("Do tieu hao stamina")]
    [Tooltip("Thể lực mất đi mỗi lần bấm đổi hướng găng tay")]
    [Range(1f,30f)]
    [SerializeField] private int staminaCostPerMove;
    [Range(1f,10f)]
    [SerializeField] private float staminaCostPerSecHolding;

    public string GloveName => gloveName;
    public Sprite GloveSprite => gloveSprite;
    public GameObject TouchVFX => touchVFX;
    public int ControlAbility => controlAbility;
    public float StaminaCostPerMove => staminaCostPerMove;
    public float StaminaCostPerSecHolding => staminaCostPerSecHolding;
}
