using UnityEngine;

public class Glove1 : Weapon
{
    public override int ControlAbility { get; protected set; }
    public override int StaminaLost { get; protected set; }
    public override GameObject touchVFX { get; protected set; }
    public override Sprite gloveSprite { get; protected set; }
    private Glove1(int ControlAbility, int StaminaLost, GameObject touchVFX, Sprite gloveSprite)
    {
        this.ControlAbility = ControlAbility;
        this.StaminaLost = StaminaLost;
        this.touchVFX = touchVFX;
        this.gloveSprite = gloveSprite;
    }

}
