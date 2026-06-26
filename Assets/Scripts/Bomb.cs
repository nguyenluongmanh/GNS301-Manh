using UnityEngine;
using UnityEngine.Tilemaps;

public class Bomb : MonoBehaviour
{
    [Header("Explosion Settings")]
    [Tooltip("Thời gian đếm ngược trước khi phát nổ.")]
    public float fuseTime = 2f;
    
    [Tooltip("Bán kính nổ (mặc định là 2 ô theo yêu cầu của bạn).")]
    public int explosionRange = 2;
    
    [Header("Explosion Prefabs")]
    [Tooltip("Prefab tia lửa ở tâm vụ nổ.")]
    public GameObject centerExplosionPrefab;
    
    [Tooltip("Prefab tia lửa trên đường thẳng.")]
    public GameObject streamExplosionPrefab;
    
    [Tooltip("Prefab tia lửa ở điểm cuối.")]
    public GameObject endExplosionPrefab;

    private PlayerController owner;
    private Tilemap floorTilemap;
    private Tilemap wallTilemap;

    public void SetOwner(PlayerController player)
    {
        owner = player;
    }

    void OnDestroy()
    {
        if (owner != null)
        {
            owner.OnBombExploded();
        }
    }

    void Start()
    {
        // Tự động tìm kiếm Tilemap trong Scene
        floorTilemap = GameObject.Find("Tilemap_Floor")?.GetComponent<Tilemap>();
        wallTilemap = GameObject.Find("Tilemap_Walls")?.GetComponent<Tilemap>();
        
        // Kích nổ quả bom sau thời gian đếm ngược
        Invoke("Explode", fuseTime);
    }

    void Explode()
    {
        // 1. Sinh tia lửa nổ tại tâm quả bom (không cần xoay)
        if (centerExplosionPrefab != null)
        {
            Instantiate(centerExplosionPrefab, transform.position, Quaternion.identity);
        }

        // 2. Bắn tia lửa nổ ra 4 hướng (Lên, Xuống, Trái, Phải)
        Vector3Int[] directions = {
            Vector3Int.up,
            Vector3Int.down,
            Vector3Int.left,
            Vector3Int.right
        };

        foreach (Vector3Int dir in directions)
        {
            for (int i = 1; i <= explosionRange; i++)
            {
                // Tính tọa độ vị trí tiếp theo theo hướng nổ
                Vector3 targetWorldPos = transform.position + (Vector3)dir * i;
                
                if (floorTilemap == null || wallTilemap == null) continue;
                Vector3Int cellPos = floorTilemap.WorldToCell(targetWorldPos);

                // A. Kiểm tra va chạm với Tường cứng trên Tilemap_Walls
                if (wallTilemap.HasTile(cellPos))
                {
                    // Tường cứng chặn vụ nổ hoàn toàn -> dừng nổ hướng này ngay lập tức
                    break;
                }

                // Xác định xem đây có phải ô cuối cùng của tầm nổ không
                bool isLastCell = (i == explosionRange);

                // B. Kiểm tra va chạm với Thùng gỗ (Crates) hoặc các vật thể khác bằng OverlapCircle
                Collider2D hit = Physics2D.OverlapCircle(targetWorldPos, 0.2f);
                if (hit != null && hit.gameObject != gameObject)
                {
                    if (hit.gameObject.CompareTag("Crate"))
                    {
                        // Sinh lửa điểm cuối tại ô của hòm gỗ (hướng về phía hòm)
                        InstantiateExplosion(endExplosionPrefab, targetWorldPos, dir, true);
                        
                        // Phá hủy hòm gỗ bằng script DestructibleCrate để xử lý cơ chế rơi vật phẩm
                        DestructibleCrate crate = hit.gameObject.GetComponent<DestructibleCrate>();
                        if (crate != null)
                        {
                            crate.DestroyCrate();
                        }
                        else
                        {
                            Destroy(hit.gameObject);
                        }
                        
                        // Hòm gỗ chặn vụ nổ nổ tiếp ra phía sau -> dừng hướng nổ này
                        break;
                    }
                    else if (hit.gameObject.CompareTag("Player"))
                    {
                        // Sinh lửa tại vị trí người chơi
                        if (isLastCell)
                        {
                            InstantiateExplosion(endExplosionPrefab, targetWorldPos, dir, true);
                        }
                        else
                        {
                            InstantiateExplosion(streamExplosionPrefab, targetWorldPos, dir, false);
                        }
                        // Player không cản tia lửa -> tia lửa tiếp tục xuyên qua người chơi sang ô tiếp theo
                    }
                }
                else
                {
                    // C. Ô trống -> Sinh lửa bình thường và đi tiếp
                    if (isLastCell)
                    {
                        InstantiateExplosion(endExplosionPrefab, targetWorldPos, dir, true);
                    }
                    else
                    {
                        InstantiateExplosion(streamExplosionPrefab, targetWorldPos, dir, false);
                    }
                }
            }
        }

        // 3. Hủy quả bom sau khi kích nổ xong
        Destroy(gameObject);
    }

    void InstantiateExplosion(GameObject prefab, Vector3 position, Vector3Int direction, bool isEnd)
    {
        if (prefab == null) return;
        
        float angle = 0f;
        if (isEnd)
        {
            // Đầu đạn lửa nổ xoay theo hướng di chuyển (mặc định sprite gốc hướng sang phải)
            if (direction == Vector3Int.up) angle = 90f;
            else if (direction == Vector3Int.left) angle = 180f;
            else if (direction == Vector3Int.down) angle = 270f;
        }
        else
        {
            // Tia lửa thẳng xoay dọc nếu hướng nổ là chiều dọc (mặc định sprite gốc nằm ngang)
            if (direction == Vector3Int.up || direction == Vector3Int.down)
            {
                angle = 90f;
            }
        }
        
        Quaternion rotation = Quaternion.Euler(0, 0, angle);
        Instantiate(prefab, position, rotation);
    }
}
