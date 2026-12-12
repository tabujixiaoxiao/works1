using System;
using ArenaDemo;
using UnityEngine;

public class SimplePlayerController : MonoBehaviour
{
    [Header("Bullet Setup")]
    public GameObject bulletPrefab; // 指定 ObjectPoolManager.Spawn() 使用的子弹预制体。
    public Transform firePoint;     // 指定子弹生成位置。
    public float fireRate = 0.1f;   // 设置连续射击的时间间隔。

    private float nextFireTime = 0f;
    private Camera mainCamera;      // 提供鼠标坐标转换使用的相机。
    [Header("玩家属性")]
    public float maxHealth = 100f;
    private float currentHealth;
    public event Action<float, float> OnHealthChanged;
    public bool isDead = false; // 记录玩家的死亡状态。


    void Start()
    {
        mainCamera = Camera.main;
        currentHealth = maxHealth;
        // 触发 OnHealthChanged 事件更新初始血量显示。
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        StartCoroutine(ApplySavedHealth());
    }

    private System.Collections.IEnumerator ApplySavedHealth()
    {
        // 等待 InventoryManager 加载完成后应用 PlayerStats.HealthBonus。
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
        // 过滤死亡状态和指针位于界面上的射击输入。
        if (isDead || (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())) return;
        if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireRate;
            Shoot();
        }
    }

    // 调用 Shoot() 生成玩家子弹并设置伤害。
    void Shoot()
    {
        // 调用 Camera.ScreenToWorldPoint() 将鼠标位置转换到世界坐标。
        Vector3 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0;
        Vector2 shootDir = (mousePos - firePoint.position).normalized;

        // 计算枪口到鼠标的射击方向。
        // 调用 Mathf.Atan2() 计算子弹旋转角度。
        float angle = Mathf.Atan2(shootDir.y, shootDir.x) * Mathf.Rad2Deg;
        Quaternion bulletRotation = Quaternion.Euler(0, 0, angle);

        // 调用 ObjectPoolManager.Spawn() 获取 ArenaBullet。
        ArenaBullet bullet = ObjectPoolManager.Instance.Spawn<ArenaBullet>(
            bulletPrefab,
            firePoint.position,
            bulletRotation // 设置子弹初始朝向。
        );
        if (bullet != null)
        {
            // 根据预制体基础伤害和 PlayerStats.AttackBonus 设置本次伤害。
            ArenaBullet template = bulletPrefab.GetComponent<ArenaBullet>();
            if (template != null) bullet.damage = template.damage + PlayerStats.AttackBonus;
        }
    }
    public void TakeDamage(float damage)
    {
        if (currentHealth <= 0) return;
        if (StressTest.TargetCount > 0 && StressTest.ProtectPlayer) return; // 启用压测保护时跳过伤害结算。
        ArenaPlayer arenaPlayer = GetComponent<ArenaPlayer>();
        if (arenaPlayer != null && arenaPlayer.IsInvincible) return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(0, currentHealth); // 将生命值下限设为零。

        // 调用 CameraShake.Shake() 播放受击震动。
        if (damage > 0 && CameraShake.Instance != null)
            CameraShake.Instance.Shake(0.22f, 0.25f);

        // 触发 OnHealthChanged 事件通知 HUDController 更新血量。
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

        // 清零玩家刚体速度。
        GetComponent<Rigidbody2D>().velocity = Vector2.zero;

        // 调用 GameManager.GameOver() 结束对局。
        if (GameManager.Instance != null)
        {
            GameManager.Instance.GameOver();
        }
    }

}
