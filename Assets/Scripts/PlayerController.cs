using UnityEngine;
using UnityEngine.Tilemaps;

public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Tilemap sàn nhà để tham chiếu hệ ô lưới.")]
    public Tilemap floorTilemap;
    
    [Tooltip("Tilemap tường cứng dùng để kiểm tra va chạm.")]
    public Tilemap wallTilemap;

    [Header("Movement Settings")]
    [Tooltip("Tốc độ di chuyển giữa các ô.")]
    public float moveSpeed = 5f;

    [Header("Bomb Settings")]
    [Tooltip("Prefab quả bom.")]
    public GameObject bombPrefab;

    [Tooltip("Thời gian chờ tối thiểu giữa 2 lần đặt bom liên tiếp (giây).")]
    public float bombPlacementDelay = 0.05f;

    [Tooltip("Số lượng quả bom tối đa có thể đặt đồng thời.")]
    public int maxActiveBombs = 1;

    [Tooltip("Tầm nổ hiện tại của bom.")]
    public int currentExplosionRange = 2;

    private int activeBombCount = 0;
    private float nextBombTime = 0f;

    // Quản lý trạng thái tăng tốc (Speed Buff)
    private float originalMoveSpeed;
    private float speedBuffEndTime = 0f;
    private bool isSpeedBuffActive = false;

    private Animator animator;
    private bool isMoving = false;
    private Vector2 moveInput;

    void Start()
    {
        animator = GetComponent<Animator>();
        
        // Đảm bảo vị trí ban đầu của Player được căn chỉnh chính xác vào tâm của ô Grid
        SnapToGridCenter();

        // Lưu tốc độ di chuyển ban đầu
        originalMoveSpeed = moveSpeed;

        if (floorTilemap == null || wallTilemap == null)
        {
            // Tự động tìm kiếm Tilemap trong Scene nếu chưa được kéo vào
            floorTilemap = GameObject.Find("Tilemap_Floor")?.GetComponent<Tilemap>();
            wallTilemap = GameObject.Find("Tilemap_Walls")?.GetComponent<Tilemap>();
        }
    }

    void Update()
    {
        // Kiểm tra hết hạn thời gian tăng tốc
        if (isSpeedBuffActive && Time.time >= speedBuffEndTime)
        {
            moveSpeed = originalMoveSpeed;
            isSpeedBuffActive = false;
            Debug.Log("[SPEED BUFF] Hết thời gian tăng tốc, trở về tốc độ bình thường.");
        }

        // 0. Đặt bom bằng phím Space
        if (Input.GetKeyDown(KeyCode.Space))
        {
            TryPlaceBomb();
        }

        if (isMoving) return;

        // 1. Nhận đầu vào di chuyển từ người chơi (WASD hoặc Phím mũi tên)
        float xInput = Input.GetAxisRaw("Horizontal");
        float yInput = Input.GetAxisRaw("Vertical");

        // Loại bỏ di chuyển chéo (chỉ cho phép đi thẳng 1 hướng giống game đặt bom)
        if (xInput != 0)
        {
            moveInput = new Vector2(xInput, 0);
        }
        else if (yInput != 0)
        {
            moveInput = new Vector2(0, yInput);
        }
        else
        {
            moveInput = Vector2.zero;
        }

        if (moveInput != Vector2.zero)
        {
            // 2. Cập nhật các tham số hướng nhìn cho Animator
            animator.SetFloat("MoveX", moveInput.x);
            animator.SetFloat("MoveY", moveInput.y);

            // Tính toán vị trí của ô tiếp theo (cách ô hiện tại đúng 1 đơn vị - Unit)
            Vector3 nextPos = transform.position + new Vector3(moveInput.x, moveInput.y, 0);

            // 3. Kiểm tra xem ô tiếp theo có vật cản (tường hoặc hòm gỗ) không
            if (!IsObstacleAt(nextPos))
            {
                // Nếu đường đi trống, thực hiện di chuyển mượt mà sang ô đó
                StartCoroutine(MoveRoutine(nextPos));
            }
        }
    }

    // Coroutine dịch chuyển mượt mà nhân vật sang ô tiếp theo
    System.Collections.IEnumerator MoveRoutine(Vector3 targetPos)
    {
        isMoving = true;
        animator.SetBool("IsMoving", true);

        while (Vector3.Distance(transform.position, targetPos) > 0.001f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);
            yield return null;
        }
        transform.position = targetPos; // Cố định chính xác vị trí đích

        isMoving = false;
        animator.SetBool("IsMoving", false);
    }

    // Kiểm tra xem vị trí đích có Tường cứng hoặc Hòm gỗ hay không
    bool IsObstacleAt(Vector3 targetWorldPos)
    {
        if (floorTilemap == null || wallTilemap == null) return false;

        // Chuyển đổi vị trí World Space sang tọa độ ô lưới (Cell Grid)
        Vector3Int cellPos = floorTilemap.WorldToCell(targetWorldPos);

        // A. Kiểm tra xem ô đó có tường trên Tilemap_Walls hay không
        if (wallTilemap.HasTile(cellPos))
        {
            return true;
        }

        // B. Kiểm tra xem có Hòm gỗ (Crates) có gắn BoxCollider2D và tag là "Crate" ở đó không
        // (Sử dụng OverlapCircle để dò tìm vật thể tại điểm đích)
        Collider2D hit = Physics2D.OverlapCircle(targetWorldPos, 0.2f);
        if (hit != null && hit.gameObject != gameObject)
        {
            // Nếu va chạm với vật thể có tag là "Crate"
            if (hit.gameObject.CompareTag("Crate"))
            {
                return true;
            }
        }

        return false;
    }

    // Hàm tự động căn vị trí Player về chính giữa ô lưới
    void SnapToGridCenter()
    {
        if (floorTilemap == null) return;
        Vector3Int cellPos = floorTilemap.WorldToCell(transform.position);
        transform.position = floorTilemap.CellToWorld(cellPos) + floorTilemap.tileAnchor;
    }

    // Thực hiện đặt bom tại ô Grid hiện tại của Player
    void TryPlaceBomb()
    {
        // 1. Kiểm tra giới hạn số bom đặt đồng thời
        if (activeBombCount >= maxActiveBombs)
        {
            return; // Đã đặt hết số bom cho phép, đợi bom nổ bớt
        }

        // 2. Kiểm tra thời gian giãn cách tối thiểu giữa 2 lần đặt bom
        if (Time.time < nextBombTime)
        {
            return; // Tránh đặt bom quá nhanh trong cùng một thời điểm
        }

        if (bombPrefab == null || floorTilemap == null) return;

        // Xác định ô Grid hiện tại của Player
        Vector3Int cellPos = floorTilemap.WorldToCell(transform.position);
        Vector3 bombSpawnPos = floorTilemap.CellToWorld(cellPos) + floorTilemap.tileAnchor;

        // Kiểm tra xem đã có quả bom nào ở ô này chưa (dùng OverlapCircle tìm vật thể mang Tag "Bomb")
        Collider2D hit = Physics2D.OverlapCircle(bombSpawnPos, 0.2f);
        if (hit != null && hit.gameObject.CompareTag("Bomb"))
        {
            // Đã có bom, không cho đặt chồng lên
            return;
        }

        // Tạo quả bom tại tâm ô lưới
        GameObject bombObj = Instantiate(bombPrefab, bombSpawnPos, Quaternion.identity);
        Bomb bombScript = bombObj.GetComponent<Bomb>();
        if (bombScript != null)
        {
            bombScript.SetOwner(this);
            bombScript.explosionRange = currentExplosionRange;
        }

        // Cập nhật số lượng bom hoạt động và thời gian giãn cách tiếp theo
        activeBombCount++;
        nextBombTime = Time.time + bombPlacementDelay;
    }

    // Giảm số lượng bom đang hoạt động khi một quả bom phát nổ
    public void OnBombExploded()
    {
        activeBombCount = Mathf.Max(0, activeBombCount - 1);
    }

    // Kích hoạt buff tăng tốc
    public void ActivateSpeedBuff(float duration, float multiplier)
    {
        if (!isSpeedBuffActive)
        {
            originalMoveSpeed = moveSpeed;
            moveSpeed = originalMoveSpeed * multiplier;
            isSpeedBuffActive = true;
        }
        
        // Làm mới thời gian hết hạn buff
        speedBuffEndTime = Time.time + duration;
    }

    // Tăng giới hạn số bom đặt đồng thời (+1)
    public void IncreaseMaxBombs(int amount)
    {
        maxActiveBombs += amount;
    }

    // Tăng tầm nổ của bom (+1)
    public void IncreaseExplosionRange(int amount)
    {
        currentExplosionRange += amount;
    }
}
