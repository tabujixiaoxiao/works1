using System;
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
    [Header("玩家属性")]
    public float maxHealth = 100f;
    private float currentHealth;
    public event Action<float, float> OnHealthChanged;
    public bool isDead = false; // 🌟 新增：死亡标记


    void Start()
    {
        mainCamera = Camera.main;
        currentHealth = maxHealth;
        // 游戏开始时，把初始血量通知给 UI
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        StartCoroutine(ApplySavedHealth());
    }

    private System.Collections.IEnumerator ApplySavedHealth()
    {
        // 等待场景中的背包从 SQLite 读取升级等级。
        while (InventoryManager.Instance != null && !InventoryManager.Instance.IsReady)
            yield return null;
        maxHealth += PlayerStats.HealthBonus;
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    void Update()
    {
        if (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.isGameOver))
        {
            return;
        }
        // 1. 检测鼠标左键
        if (isDead || (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())) return;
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
        if (bullet != null)
        {
            // 对象池每次取出时重置玩家伤害，避免重复叠加。
            ArenaBullet template = bulletPrefab.GetComponent<ArenaBullet>();
            if (template != null) bullet.damage = template.damage + PlayerStats.AttackBonus;
        }
    }
    public void TakeDamage(float damage)
    {
        if (currentHealth <= 0) return;
        if (StressTest.TargetCount > 0 && StressTest.ProtectPlayer) return; // 压测保护只在测试模式生效
        ArenaPlayer arenaPlayer = GetComponent<ArenaPlayer>();
        if (arenaPlayer != null && arenaPlayer.IsInvincible) return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(0, currentHealth); // 防止血量变成负数

        // 广播事件（告诉所有监听者，血量变了）
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
    }
    private void Die()
    {
        isDead = true;
        Debug.Log("玩家死亡！");

        // 停止移动
        GetComponent<Rigidbody2D>().velocity = Vector2.zero;

        // 🌟 通知 GameManager 游戏结束
        if (GameManager.Instance != null)
        {
            GameManager.Instance.GameOver();
        }
    }

}
