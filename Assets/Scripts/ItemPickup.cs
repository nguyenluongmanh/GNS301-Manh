using UnityEngine;

public enum ItemType
{
    YellowPotion, // Tăng tốc độ trong 5s
    BluePotion,   // +1 Giới hạn đặt bom đồng thời
    RedPotion     // +1 Tầm nổ của bom
}

public class ItemPickup : MonoBehaviour
{
    [Header("Item Settings")]
    [Tooltip("Loại vật phẩm bổ trợ.")]
    public ItemType itemType;

    [Header("Speed Buff Settings (Chỉ dùng cho Lọ Vàng)")]
    [Tooltip("Thời gian tác dụng của tăng tốc (giây).")]
    public float speedDuration = 5f;
    
    [Tooltip("Hệ số nhân tốc độ di chuyển (ví dụ 1.5 = nhanh hơn 50%).")]
    public float speedMultiplier = 1.5f;

    void OnTriggerEnter2D(Collider2D other)
    {
        // Log debug để bạn thấy xem va chạm có kích hoạt hay không
        Debug.Log($"[ITEM DEBUG] Lọ nước chạm vào: {other.gameObject.name} (Tag: {other.gameObject.tag})");

        // Tìm PlayerController ở đối tượng chạm trực tiếp hoặc ở Component Cha (phòng trường hợp Collider nằm ở Sprite con)
        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null)
        {
            player = other.GetComponentInParent<PlayerController>();
        }

        if (player != null)
        {
            ApplyEffect(player);
            
            // Hủy vật phẩm trên sân sau khi nhặt
            Destroy(gameObject);
        }
    }

    void ApplyEffect(PlayerController player)
    {
        switch (itemType)
        {
            case ItemType.YellowPotion:
                player.ActivateSpeedBuff(speedDuration, speedMultiplier);
                Debug.Log("[ITEM] Nhặt Lọ Vàng: Tăng tốc độ di chuyển!");
                break;
                
            case ItemType.BluePotion:
                player.IncreaseMaxBombs(1);
                Debug.Log("[ITEM] Nhặt Lọ Xanh Dương (Blue): Tăng giới hạn đặt bom!");
                break;
                
            case ItemType.RedPotion:
                player.IncreaseExplosionRange(1);
                Debug.Log("[ITEM] Nhặt Lọ Đỏ: Tăng tầm nổ của bom!");
                break;
        }
    }
}
