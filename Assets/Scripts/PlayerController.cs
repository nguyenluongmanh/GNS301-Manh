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

    private Animator animator;
    private bool isMoving = false;
    private Vector2 moveInput;

    void Start()
    {
        animator = GetComponent<Animator>();
        
        // Đảm bảo vị trí ban đầu của Player được căn chỉnh chính xác vào tâm của ô Grid
        SnapToGridCenter();

        if (floorTilemap == null || wallTilemap == null)
        {
            // Tự động tìm kiếm Tilemap trong Scene nếu chưa được kéo vào
            floorTilemap = GameObject.Find("Tilemap_Floor")?.GetComponent<Tilemap>();
            wallTilemap = GameObject.Find("Tilemap_Walls")?.GetComponent<Tilemap>();
        }
    }

    void Update()
    {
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
}
