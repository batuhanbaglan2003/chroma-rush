using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// Arenadaki bütün düşman mermilerinin ortak havuzu.
// Düşman prefab'ları sahnedeki nesnelere bağlanamadığı için Instance üzerinden ulaşılır.
public class EnemyBulletPool : MonoBehaviour
{
    [SerializeField] private Bullet bulletPrefab;

    public static EnemyBulletPool Instance { get; private set; }

    private ObjectPool<Bullet> pool;
    private readonly HashSet<Bullet> flying = new HashSet<Bullet>();

    private void Awake()
    {
        Instance = this;
        pool = new ObjectPool<Bullet>(
            createFunc: () => Instantiate(bulletPrefab),
            actionOnGet: b => b.gameObject.SetActive(true),
            actionOnRelease: b => b.gameObject.SetActive(false),
            actionOnDestroy: b => { if (b != null) Destroy(b.gameObject); },
            collectionCheck: true, defaultCapacity: 32, maxSize: 256);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public Bullet Fire(Vector2 position, Vector2 direction, float speed, float damage, EnemyColor color, BulletArt art)
    {
        Bullet b = pool.Get();
        b.Launch(position, direction, speed, damage, Return);
        flying.Add(b);
        b.Dress(color, art);
        return b;
    }

    private void Return(Bullet b)
    {
        flying.Remove(b);
        pool.Release(b);
    }

    // Havadaki bütün düşman mermileri kalkar (Çekirdek renk değiştirince)
    public void Clear()
    {
        foreach (var b in new List<Bullet>(flying)) b.Remove();
    }
}
