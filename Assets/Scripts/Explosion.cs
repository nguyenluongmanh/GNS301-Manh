using UnityEngine;

public class Explosion : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Thời gian tồn tại của tia lửa nổ trước khi tự hủy.")]
    public float destroyDelay = 0.4f;

    void Start()
    {
        // Tự động biến mất sau thời gian trễ để giải phóng bộ nhớ
        Destroy(gameObject, destroyDelay);
    }
}
