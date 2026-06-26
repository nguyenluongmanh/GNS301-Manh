using UnityEngine;

public class DestructibleCrate : MonoBehaviour
{
    [Header("Drop Settings")]
    [Range(0f, 1f)]
    [Tooltip("Tỷ lệ rơi ra vật phẩm (0.35 = 35%).")]
    public float dropChance = 0.35f;

    [Tooltip("Danh sách các Prefab vật phẩm có thể rơi ra (Lọ vàng, Lọ xanh, Lọ đỏ).")]
    public GameObject[] itemsToDrop;

    // Hàm gọi khi thùng gỗ bị nổ trúng
    public void DestroyCrate()
    {
        // 1. Tính toán ngẫu nhiên xem có rơi vật phẩm không
        if (itemsToDrop != null && itemsToDrop.Length > 0 && Random.value < dropChance)
        {
            // Chọn ngẫu nhiên 1 trong các vật phẩm có trong mảng
            int randomIndex = Random.Range(0, itemsToDrop.Length);
            GameObject itemPrefab = itemsToDrop[randomIndex];

            if (itemPrefab != null)
            {
                // Sinh vật phẩm tại đúng vị trí của thùng gỗ
                Instantiate(itemPrefab, transform.position, Quaternion.identity);
            }
        }

        // 2. Phá hủy thùng gỗ
        Destroy(gameObject);
    }
}
