using System;
using UnityEngine;

public abstract class CatBase : MonoBehaviour
{
    public abstract int ControlResist { get; protected set; }
    public abstract int GrassRequire { get; protected set; }
    public abstract int Reward { get; protected set; }
    public abstract GameObject disappearVFX { get; protected set; }
    public abstract Sprite catSprite { get; protected set; }

    public event Action<CatBase> OnCatDisappear;
    protected void OnCollisionEnter2D(Collision2D other)
    {
        if (other.gameObject.CompareTag("Glove"))
        {
            Debug.Log("Cat has been teleported, got 3 furballs");
            Disappear();
        }
        else if(other.gameObject.CompareTag("Player"))
        {
            Debug.Log("Cat has reached the grass, player has been taken 1 grass");
            Disappear();
        }
    }

    private void Disappear()
    {
        OnCatDisappear?.Invoke(this);
        Destroy(gameObject);
    }


}
