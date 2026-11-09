using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class CatHeadHitbox : MonoBehaviour
{
    [SerializeField] private CatController ownerCat;
    [SerializeField] private SpriteRenderer visualRenderer;
    private BoxCollider2D boxCollider;
    private bool isInsideGloveHitbox = false;

    public CatController OwnerCat => ownerCat;
    public bool IsInsideGloveHitbox => isInsideGloveHitbox;

    public void Initialize(CatController cat, float size)
    {
        ownerCat = cat;
        boxCollider = GetComponent<BoxCollider2D>();
        if (boxCollider == null) boxCollider = gameObject.AddComponent<BoxCollider2D>();
        boxCollider.isTrigger = true;
        boxCollider.size = Vector2.one; // LocalScale của GameObject này quyết định kích thước thật (hình vuông)

        EnsureVisual();
    }

    private void EnsureVisual()
    {
        if (visualRenderer == null)
        {
            visualRenderer = GetComponent<SpriteRenderer>();
            if (visualRenderer == null) visualRenderer = gameObject.AddComponent<SpriteRenderer>();
        }

        visualRenderer.sprite = CreateBoxSprite();
        visualRenderer.color = new Color(0.2f, 0.95f, 1f, 0.8f); // Viền vuông màu xanh cyan sáng
        visualRenderer.sortingOrder = 15; // Hiển thị phía trên thân mèo
    }

    private Sprite CreateBoxSprite()
    {
        int texSize = 64;
        int border = 5;
        Texture2D texture = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false);
        Color borderCol = Color.white;
        Color fillCol = new Color(1f, 1f, 1f, 0.2f);

        for (int x = 0; x < texSize; x++)
        {
            for (int y = 0; y < texSize; y++)
            {
                bool isBorder = (x < border || x >= texSize - border || y < border || y >= texSize - border);
                texture.SetPixel(x, y, isBorder ? borderCol : fillCol);
            }
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), 64f);
    }

    public void UpdateVisualColor(Color col)
    {
        if (visualRenderer != null)
        {
            visualRenderer.color = col;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Kiểm tra va chạm với Tip của găng tay (tag "Glove" hoặc có GloveController)
        if (other.CompareTag("Glove") || other.GetComponentInParent<GloveController>() != null)
        {
            isInsideGloveHitbox = true;

            // Nếu người chơi đang chủ động giữ phím theo hướng này thì bắt ngay:
            if (ownerCat != null && GloveController.Instance != null && GloveController.Instance.IsHoldingTowardsCat(ownerCat))
            {
                if (ownerCat.TryInteractWithGlove(GloveController.Instance.GloveCA))
                {
                    GloveController.Instance.SetCurrentTargetCat(ownerCat);
                }
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Glove") || other.GetComponentInParent<GloveController>() != null)
        {
            isInsideGloveHitbox = false;

            // Khi đầu mèo thoát ra khỏi hitbox của găng tay:
            // Nếu mèo chưa bị bắt / chưa đang Interacting -> ĐẦU ĐÃ VƯỢT QUA GĂNG!
            if (ownerCat != null && ownerCat.CurrentState != CatController.State.Interacting)
            {
                ownerCat.OnHeadPassedGlove();
                UpdateVisualColor(new Color(1f, 0.2f, 0.2f, 0.6f)); // Đổi viền sang đỏ báo hiệu đã hụt
            }
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = isInsideGloveHitbox ? Color.green : Color.yellow;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
        Gizmos.matrix = Matrix4x4.identity;
    }
}
