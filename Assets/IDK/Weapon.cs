using UnityEngine;

public abstract class Weapon : MonoBehaviour
{


    public abstract int ControlAbility { get; protected set; }
    public abstract int StaminaLost { get; protected set; }
    public abstract GameObject touchVFX { get; protected set; }
    public abstract Sprite gloveSprite { get; protected set; }



}
