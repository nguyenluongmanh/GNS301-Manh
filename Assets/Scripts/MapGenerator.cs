using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

public class MapGenerator : MonoBehaviour
{
    [Header("Tilemaps")]
    [Tooltip("Tilemap chứa gạch nền (sàn nhà) để dò giới hạn bản đồ.")]
    public Tilemap floorTilemap;
    
    [Tooltip("Tilemap chứa tường để vẽ thêm các cột tường cứng không thể phá hủy.")]
    public Tilemap wallTilemap;

    [Header("Tiles & Prefabs")]
    [Tooltip("Tile tường cứng không thể phá hủy (sử dụng gạch vẽ lên Tilemap_Walls).")]
    public TileBase indestructibleWallTile;
    
    [Tooltip("Prefab của thùng gỗ có thể phá hủy (Crate GameObject).")]
    public GameObject destructibleCratePrefab;

    [Header("Procedural Spawning Settings")]
    [Tooltip("Sử dụng hệ thống đường đi (Streets) để tạo các hành lang thông suốt không bị kẹt.")]
    public bool useStreetGrid = true;
    
    [Tooltip("Khoảng cách giữa các đường đi (ví dụ: cứ 4 ô có 1 đường đi trống).")]
    public int streetSpacing = 4;

    [Range(0f, 1f)]
    [Tooltip("Tỷ lệ xuất hiện của tường cứng tại các ô trống (0.15 = 15% - Sinh đối xứng).")]
    public float indestructibleWallChance = 0.15f;

    [Range(0f, 1f)]
    [Tooltip("Tỷ lệ xuất hiện của thùng gỗ tại các ô trống (0.35 = 35% - Sinh ngẫu nhiên hoàn toàn).")]
    public float destructibleCrateChance = 0.35f;

    [Header("Center Obstacle Settings")]
    [Tooltip("Tự động tạo một khối tường cứng lớn ở chính giữa bản đồ.")]
    public bool spawnCenterBlock = true;

    [Tooltip("Kích thước của khối tường trung tâm (ví dụ: 3 = khối 3x3, 2 = khối 2x2).")]
    public int centerBlockSize = 3;

    // Tọa độ giới hạn của vùng di chuyển (lòng bản đồ)
    private int minWalkX, maxWalkX;
    private int minWalkY, maxWalkY;

    // Tập hợp để tránh sinh trùng lặp các đối tượng trên các trục đối xứng
    private HashSet<Vector3Int> occupiedPositions = new HashSet<Vector3Int>();

    void Start()
    {
        if (floorTilemap == null || wallTilemap == null)
        {
            Debug.LogError("Vui lòng kéo đầy đủ Floor Tilemap và Wall Tilemap vào GameManager!");
            return;
        }

        // Tự động thiết lập Sorting Order cho các Tilemap để tránh lỗi đè hình (Z-fighting)
        var floorRenderer = floorTilemap.GetComponent<TilemapRenderer>();
        var wallRenderer = wallTilemap.GetComponent<TilemapRenderer>();
        if (floorRenderer != null && wallRenderer != null)
        {
            floorRenderer.sortingOrder = 0; // Sàn nhà luôn ở dưới cùng
            wallRenderer.sortingOrder = 1;  // Tường luôn hiện lên trên sàn nhà
            Debug.Log("[DEBUG] Đã cấu hình thứ tự hiển thị (Sorting Order): Floor = 0, Wall = 1");
        }

        GenerateMap();
    }

    void GenerateMap()
    {
        // 1. Dò tìm giới hạn của vùng sàn nhà trống (lòng bản đồ)
        CalculatePlayableBounds();

        Debug.Log($"Đã nhận diện lòng bản đồ: X từ {minWalkX} đến {maxWalkX}, Y từ {minWalkY} đến {maxWalkY}");

        // Reset danh sách các ô đã sinh vật cản
        occupiedPositions.Clear();

        // --- BƯỚC 0: SINH KHỐI TƯỜNG LỚN Ở TRUNG TÂM ---
        if (spawnCenterBlock)
        {
            SpawnCenterObstacle();
        }

        // Tính tọa độ trung tâm để chia bản đồ làm 4 phần đối xứng cho TƯỜNG CỨNG còn lại
        int middleX = minWalkX + (maxWalkX - minWalkX) / 2;
        int middleY = minWalkY + (maxWalkY - minWalkY) / 2;

        int spawnedCratesCount = 0;
        int spawnedWallsCount = 0;

        // --- BƯỚC 1: SINH TƯỜNG CỨNG ĐỐI XỨNG 4 GÓC ---
        // Chỉ quét góc 1/4 dưới-trái và nhân bản đối xứng ra 3 góc còn lại
        for (int x = minWalkX; x <= middleX; x++)
        {
            for (int y = minWalkY; y <= middleY; y++)
            {
                Vector3Int currentPos = new Vector3Int(x, y, 0);

                // Chỉ xử lý các ô chưa bị chiếm bởi khối trung tâm
                if (occupiedPositions.Contains(currentPos)) continue;

                bool hasFloor = floorTilemap.HasTile(currentPos);
                bool hasWall = wallTilemap.HasTile(currentPos);

                if (hasFloor && !hasWall)
                {
                    // Tránh sinh tường cứng ở vùng an toàn của góc dưới-trái (Player 1)
                    if (IsNearBottomLeftCorner(x, y))
                    {
                        continue;
                    }

                    // Tránh sinh tường cứng trên đường đi chính (Street)
                    if (useStreetGrid && IsStreet(x, y))
                    {
                        continue;
                    }

                    // Quyết định sinh tường cứng đối xứng
                    if (Random.value < indestructibleWallChance)
                    {
                        SpawnSymmetricalWall(x, y);
                        spawnedWallsCount++;
                    }
                }
            }
        }

        // --- BƯỚC 2: SINH HÒM GỖ NGẪU NHIÊN HOÀN TOÀN ---
        // Quét toàn bộ bản đồ để rải hòm gỗ ngẫu nhiên không đối xứng trên các ô trống còn lại
        for (int x = minWalkX; x <= maxWalkX; x++)
        {
            for (int y = minWalkY; y <= maxWalkY; y++)
            {
                Vector3Int currentPos = new Vector3Int(x, y, 0);

                bool hasFloor = floorTilemap.HasTile(currentPos);
                // Một ô được xem là trống nếu có nền sàn nhà và chưa bị đè bởi tường cứng hoặc hòm khác
                bool isOccupied = occupiedPositions.Contains(currentPos) || wallTilemap.HasTile(currentPos);

                if (hasFloor && !isOccupied)
                {
                    // Đảm bảo không sinh hòm gỗ ở Safe Zone của cả 4 góc (4 người chơi)
                    if (IsInSafeZone(x, y))
                    {
                        continue;
                    }

                    // Đảm bảo không sinh hòm gỗ trên các đại lộ chính (Street)
                    if (useStreetGrid && IsStreet(x, y))
                    {
                        continue;
                    }

                    // Quyết định sinh hòm gỗ hoàn toàn ngẫu nhiên
                    if (Random.value < destructibleCrateChance)
                    {
                        SpawnDestructibleCrate(currentPos);
                        occupiedPositions.Add(currentPos);
                        spawnedCratesCount++;
                    }
                }
            }
        }

        Debug.Log($"Hoàn thành quét bản đồ! Tường cứng đối xứng: {spawnedWallsCount * 4}, Hòm gỗ ngẫu nhiên hoàn toàn: {spawnedCratesCount}");
    }

    // Sinh khối tường lớn ở chính giữa bản đồ
    void SpawnCenterObstacle()
    {
        int centerX = minWalkX + (maxWalkX - minWalkX) / 2;
        int centerY = minWalkY + (maxWalkY - minWalkY) / 2;

        int halfSize = centerBlockSize / 2;
        int startOffset = -halfSize;
        // Nếu kích thước chẵn (ví dụ 2x2), căn chỉnh để giữ đối xứng
        int endOffset = (centerBlockSize % 2 == 0) ? halfSize - 1 : halfSize;

        for (int dx = startOffset; dx <= endOffset; dx++)
        {
            for (int dy = startOffset; dy <= endOffset; dy++)
            {
                Vector3Int pos = new Vector3Int(centerX + dx, centerY + dy, 0);
                
                // Đảm bảo vị trí nằm trong giới hạn lòng bản đồ
                if (pos.x >= minWalkX && pos.x <= maxWalkX && pos.y >= minWalkY && pos.y <= maxWalkY)
                {
                    if (floorTilemap.HasTile(pos))
                    {
                        wallTilemap.SetTile(pos, indestructibleWallTile);
                        occupiedPositions.Add(pos);
                    }
                }
            }
        }
        Debug.Log($"[DEBUG] Đã tạo khối tường trung tâm kích thước {centerBlockSize}x{centerBlockSize} tại tọa độ ({centerX}, {centerY})");
    }

    // Kiểm tra xem ô có phải là đường đi chính (Street) không
    bool IsStreet(int x, int y)
    {
        int relativeX = x - minWalkX;
        int relativeY = y - minWalkY;

        // Đường đi chính sẽ nằm trên các hàng/cột chia hết cho streetSpacing
        if (relativeX % streetSpacing == 0 || relativeY % streetSpacing == 0)
        {
            return true;
        }
        return false;
    }

    // Sinh tường cứng đối xứng 4 góc
    void SpawnSymmetricalWall(int x, int y)
    {
        int rx = x - minWalkX;
        int ry = y - minWalkY;

        Vector3Int pos1 = new Vector3Int(x, y, 0);                                       // Dưới - Trái
        Vector3Int pos2 = new Vector3Int(maxWalkX - rx, y, 0);                            // Dưới - Phải
        Vector3Int pos3 = new Vector3Int(x, maxWalkY - ry, 0);                            // Trên - Trái
        Vector3Int pos4 = new Vector3Int(maxWalkX - rx, maxWalkY - ry, 0);                // Trên - Phải

        SetWallTile(pos1);
        SetWallTile(pos2);
        SetWallTile(pos3);
        SetWallTile(pos4);
    }

    void SetWallTile(Vector3Int pos)
    {
        if (occupiedPositions.Contains(pos)) return;

        if (floorTilemap.HasTile(pos) && !wallTilemap.HasTile(pos))
        {
            wallTilemap.SetTile(pos, indestructibleWallTile);
            occupiedPositions.Add(pos);
        }
    }

    // Sinh hòm gỗ đối xứng 4 góc
    void SpawnSymmetricalCrate(int x, int y)
    {
        int rx = x - minWalkX;
        int ry = y - minWalkY;

        Vector3Int pos1 = new Vector3Int(x, y, 0);                                       // Dưới - Trái
        Vector3Int pos2 = new Vector3Int(maxWalkX - rx, y, 0);                            // Dưới - Phải
        Vector3Int pos3 = new Vector3Int(x, maxWalkY - ry, 0);                            // Trên - Trái
        Vector3Int pos4 = new Vector3Int(maxWalkX - rx, maxWalkY - ry, 0);                // Trên - Phải

        TrySpawnCrate(pos1);
        TrySpawnCrate(pos2);
        TrySpawnCrate(pos3);
        TrySpawnCrate(pos4);
    }

    void TrySpawnCrate(Vector3Int pos)
    {
        if (occupiedPositions.Contains(pos)) return;

        if (floorTilemap.HasTile(pos) && !wallTilemap.HasTile(pos))
        {
            // Đảm bảo tuyệt đối không đè lên Safe Zone của bất kỳ người chơi nào ở 4 góc
            if (IsInSafeZone(pos.x, pos.y)) return;

            SpawnDestructibleCrate(pos);
            occupiedPositions.Add(pos);
        }
    }

    // Tính toán góc giới hạn thực tế của sàn nhà trống (walkable)
    void CalculatePlayableBounds()
    {
        BoundsInt bounds = floorTilemap.cellBounds;
        minWalkX = int.MaxValue;
        maxWalkX = int.MinValue;
        minWalkY = int.MaxValue;
        maxWalkY = int.MinValue;

        // Quét toàn bộ Grid để tìm ô sàn trống nhỏ nhất và lớn nhất
        for (int x = bounds.xMin; x < bounds.xMax; x++)
        {
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                Vector3Int pos = new Vector3Int(x, y, 0);
                if (floorTilemap.HasTile(pos) && !wallTilemap.HasTile(pos))
                {
                    if (x < minWalkX) minWalkX = x;
                    if (x > maxWalkX) maxWalkX = x;
                    if (y < minWalkY) minWalkY = y;
                    if (y > maxWalkY) maxWalkY = y;
                }
            }
        }
    }

    // Chỉ kiểm tra góc dưới-trái (dùng để tối ưu hóa vòng lặp quét 1/4 tường cứng)
    bool IsNearBottomLeftCorner(int x, int y)
    {
        // Bảo vệ vùng 6 ô ở góc dưới-trái (khoảng cách Manhattan <= 2) để người chơi không bao giờ bị kẹt bởi tường cứng
        if (Mathf.Abs(x - minWalkX) + Mathf.Abs(y - minWalkY) <= 2) return true;
        return false;
    }

    // Kiểm tra Safe Zone đầy đủ cho cả 4 góc ở mọi vị trí
    bool IsInSafeZone(int x, int y)
    {
        // 1. Góc dưới - trái (Player 1)
        if (x == minWalkX && y == minWalkY) return true;
        if (x == minWalkX + 1 && y == minWalkY) return true;
        if (x == minWalkX && y == minWalkY + 1) return true;

        // 2. Góc dưới - phải (Player 2)
        if (x == maxWalkX && y == minWalkY) return true;
        if (x == maxWalkX - 1 && y == minWalkY) return true;
        if (x == maxWalkX && y == minWalkY + 1) return true;

        // 3. Góc trên - trái (Player 3)
        if (x == minWalkX && y == maxWalkY) return true;
        if (x == minWalkX + 1 && y == maxWalkY) return true;
        if (x == minWalkX && y == maxWalkY - 1) return true;

        // 4. Góc trên - phải (Player 4)
        if (x == maxWalkX && y == maxWalkY) return true;
        if (x == maxWalkX - 1 && y == maxWalkY) return true;
        if (x == maxWalkX && y == maxWalkY - 1) return true;

        return false;
    }

    // Sinh thùng gỗ phá hủy được tại trung tâm ô lưới
    void SpawnDestructibleCrate(Vector3Int cellPos)
    {
        if (destructibleCratePrefab == null) return;

        // Tính vị trí World Space tương ứng với ô Grid, căn giữa bằng tileAnchor
        Vector3 spawnWorldPos = floorTilemap.CellToWorld(cellPos) + floorTilemap.tileAnchor;

        // Tạo GameObject từ Prefab
        GameObject crate = Instantiate(destructibleCratePrefab, spawnWorldPos, Quaternion.identity);

        // Đặt Sorting Order cho Sprite Renderer của hòm gỗ để luôn hiện lên trên sàn
        SpriteRenderer crateRenderer = crate.GetComponentInChildren<SpriteRenderer>();
        if (crateRenderer != null)
        {
            crateRenderer.sortingOrder = 2; // Hòm gỗ luôn ở trên sàn (0) và tường (1)
        }

        // Đặt GameManager làm cha để giữ Hierarchy gọn gàng (tùy chọn)
        crate.transform.SetParent(this.transform);
    }
}