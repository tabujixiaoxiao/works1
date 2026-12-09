using ArenaDemo;
using UnityEngine;

public class SimplePlayerController : MonoBehaviour
{
    [Header("Bullet Setup")]
    public GameObject bulletPrefab; // 在面板里把你的 Cube 拖进来
    public Transform firePoint;     // 枪口位置（可以在玩家下面建个空物体当枪口）
    public float fireRate = 0.1f;   // 射速（每0.1秒一发）

    private float nextFireTime = 0f;
    private Camera mainCamera;      // 用于让子弹朝向鼠标

    void Start()
    {
        mainCamera = Camera.main;
    }

    void Update()
    {
        // 1. 检测鼠标左键
        if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireRate;
            Shoot();
        }
    }

    // 假设你检测到鼠标左键按下了
    void Shoot()
    {
        // 1. 获取鼠标方向
        Vector3 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0;
        Vector2 shootDir = (mousePos - firePoint.position).normalized;

        // 2. 计算子弹的旋转角度（重点：让子弹头对准鼠标）
        // 2D 游戏里，计算朝向通常用 Atan2 算出角度，再转成四元数
        float angle = Mathf.Atan2(shootDir.y, shootDir.x) * Mathf.Rad2Deg;
        Quaternion bulletRotation = Quaternion.Euler(0, 0, angle);

        // 3. 从对象池拿子弹，传入计算好的角度
        ArenaBullet bullet = ObjectPoolManager.Instance.Spawn<ArenaBullet>(
            bulletPrefab,
            firePoint.position,
            bulletRotation // 这里改成了计算好的角度
        );
    }
}