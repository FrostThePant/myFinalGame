using UnityEngine;


[CreateAssetMenu(fileName = "NewCatData", menuName = "Scriptable Objects/Cat Data")]
public class CatData : ScriptableObject

{
    [Header("thong so co ban")]
    [SerializeField] private string catName;
    [SerializeField] private Sprite catSprite;
    [SerializeField] private GameObject disappearVFX;
    [SerializeField] private FMODUnity.EventReference disappearSFX;

    [Header("chi so trong game")]
    [SerializeField] private int controlResist;
    [SerializeField] private int grassRequire;
    [SerializeField] private int rewardFur;
    [SerializeField] private float moveSpeed;

    [Header("co che bat meo")]
    [SerializeField] private InteractionType interactionType;
    [Tooltip("Kích thước cơ bản của mèo")]
    [SerializeField] private float baseSize = 1f;
    [SerializeField] private int requiredTapCount;
    [SerializeField] private float pushBackDis;
    [SerializeField] private float holdingDuration;
    [Tooltip("Độ dài thân ban đầu khi kéo dãn của Mèo cao su")]
    [SerializeField] private float stretchLength = 3f;

    [Header("hieu ung dac biet")]
    [SerializeField] private bool growWhileDashing;
    [SerializeField] private float maxGrowthScale;

    public string CatName => catName;
    public Sprite CatSprite => catSprite;
    public GameObject DisappearVFX => disappearVFX;
    public FMODUnity.EventReference DisappearSFX => disappearSFX;
    public int ControlResist => controlResist;
    public int GrassRequire => grassRequire;
    public int RewardFur => rewardFur;
    public float MoveSpeed => moveSpeed;
    public InteractionType InteractionType => interactionType;
    public float BaseSize => baseSize > 0f ? baseSize : 1f;
    public int RequiredTapCount => requiredTapCount;
    public float PushbackDistance => pushBackDis;
    public float HoldDuration => holdingDuration;
    public float StretchLength => stretchLength > 1f ? stretchLength : 3f;
    public bool GrowsWhileDashing => growWhileDashing;
    public float MaxGrowthScale => maxGrowthScale;
}

public enum InteractionType
{
    Instant,
    MultiTap,
    Hold
}
