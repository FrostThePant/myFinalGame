using UnityEngine;

public class OrangeCat : CatBase
{
    public override int ControlResist { get; protected set; }
    public override int GrassRequire { get; protected set; }
    public override int Reward { get; protected set; }
    public override GameObject disappearVFX { get; protected set; }
    public override Sprite catSprite { get; protected set; }
    public OrangeCat(int ControlResist, int GrassRequire, int Reward, GameObject disappearVFX, Sprite catSprite)
    {
        this.ControlResist = ControlResist;
        this.GrassRequire = GrassRequire;
        this.Reward =  Reward;
        this.disappearVFX = disappearVFX;
        this.catSprite = catSprite;
    }

}
