using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class LootDropController : MonoBehaviour
{
    private const float m_ammoLifetime = 30f;
    private const float m_gunSpacing = 1.35f;

    [SerializeField] private AmmoPickup m_pistolAmmoPrefab;
    [SerializeField] private AmmoPickup m_rifleAmmoPrefab;
    [SerializeField] private AmmoPickup m_shotgunAmmoPrefab;
    [SerializeField] private WeaponPickup m_gunPrefab;

    private readonly List<(AmmoPickup Pickup, float ExpiresAt)> m_activeAmmo = new();
    private readonly List<WeaponPickup> m_activeGuns = new();
    private ZombieSpawner m_spawner;
    private PlayerController m_player;
    private ObjectPooling m_pool;
    private Action<ZombieController> m_killedHandler;
    private Action<AmmoPickup> m_releaseAmmoHandler;
    private Action<WeaponPickup> m_releaseGunHandler;
    private Action<WeaponKind, int, Vector3> m_ammoCollectedHandler;
    private int m_runVersion;
    private float m_elapsedSeconds;

    internal Func<float> AmmoChanceRoll { get; set; } = () => Random.value;
    internal Func<int, int> AmmoKindIndex { get; set; } = count => Random.Range(0, count);

    public void BeginRun(PlayerController player, ZombieSpawner spawner, int runVersion)
    {
        EndRun();
        m_pool = ObjectPooling.Instance;
        if (player == null || spawner == null || m_pool == null || !isActiveAndEnabled)
            return;

        m_runVersion = runVersion;
        m_player = player;
        m_spawner = spawner;
        m_elapsedSeconds = 0f;
        m_releaseAmmoHandler ??= ReleaseAmmo;
        m_releaseGunHandler ??= ReleaseGun;
        m_ammoCollectedHandler = (kind, rounds, _) => ShowAmmoPickup(kind, rounds, runVersion);
        m_killedHandler = zombie => OnZombieKilled(zombie, runVersion);
        m_spawner.ZombieKilled += m_killedHandler;
    }

    public void UpdateRunTime(float elapsedSeconds)
    {
        m_elapsedSeconds = elapsedSeconds;
        for (int i = m_activeAmmo.Count - 1; i >= 0; i--)
        {
            var entry = m_activeAmmo[i];
            if (entry.Pickup == null || entry.ExpiresAt <= elapsedSeconds)
            {
                m_activeAmmo.RemoveAt(i);
                DespawnAmmo(entry.Pickup);
            }
        }
    }

    public void EndRun()
    {
        if (m_spawner != null)
            m_spawner.ZombieKilled -= m_killedHandler;
        m_spawner = null;
        m_player = null;
        m_killedHandler = null;
        m_ammoCollectedHandler = null;

        for (int i = m_activeAmmo.Count - 1; i >= 0; i--)
            DespawnAmmo(m_activeAmmo[i].Pickup);
        m_activeAmmo.Clear();

        for (int i = m_activeGuns.Count - 1; i >= 0; i--)
            DespawnGun(m_activeGuns[i]);
        m_activeGuns.Clear();
        m_pool = null;
    }

    private void OnDisable() => EndRun();

    private bool IsCurrentRun(int runVersion)
    {
        return m_runVersion == runVersion && m_spawner != null && m_player != null;
    }

    private void OnZombieKilled(ZombieController zombie, int runVersion)
    {
        if (!IsCurrentRun(runVersion) || zombie == null)
            return;

        Vector3 position = zombie.transform.position;
        ZombieScriptableObject data = zombie.Stats.Data;
        if (data == null)
            return;

        float chance = data.AmmoDropChance;
        WeaponScriptableObject gun = data.GuaranteedGunDrop;
        WeaponKind? ammoKind = null;
        if (chance > 0f)
        {
            float roll = AmmoChanceRoll();
            if (!IsCurrentRun(runVersion))
                return;
            if (roll < chance)
                ammoKind = ChooseAmmoKind();
        }
        if (!IsCurrentRun(runVersion))
            return;

        bool ammoDropped = ammoKind.HasValue && SpawnAmmo(ammoKind.Value, position, runVersion);
        if (gun != null && IsCurrentRun(runVersion))
            SpawnGun(gun, ammoDropped ? position + Vector3.right * m_gunSpacing : position, runVersion);
    }

    private WeaponKind? ChooseAmmoKind()
    {
        Span<WeaponKind> eligible = stackalloc WeaponKind[3];
        int count = 0;
        for (WeaponKind kind = WeaponKind.Pistol; kind <= WeaponKind.Shotgun; kind++)
        {
            if (m_player.GetAmmoRoom(kind) > 0)
                eligible[count++] = kind;
        }
        return count > 0 ? eligible[AmmoKindIndex(count)] : (WeaponKind?)null;
    }

    private bool SpawnAmmo(WeaponKind kind, Vector3 position, int runVersion)
    {
        AmmoPickup prefab = kind switch
        {
            WeaponKind.Pistol => m_pistolAmmoPrefab,
            WeaponKind.Rifle => m_rifleAmmoPrefab,
            WeaponKind.Shotgun => m_shotgunAmmoPrefab,
            _ => null
        };
        int rounds = m_player.GetMagazineCapacity(kind);
        if (prefab == null || rounds <= 0)
            return false;

        GameObject instance = m_pool.AcquireInactive(prefab.gameObject, transform);
        AmmoPickup pickup = instance.GetComponent<AmmoPickup>();
        instance.transform.SetPositionAndRotation(position, Quaternion.identity);
        pickup.Configure(kind, rounds, runVersion,
            m_releaseAmmoHandler, m_ammoCollectedHandler);
        m_activeAmmo.Add((pickup, m_elapsedSeconds + m_ammoLifetime));
        instance.SetActive(true);
        return true;
    }

    private void SpawnGun(WeaponScriptableObject data, Vector3 position, int runVersion)
    {
        if (m_gunPrefab == null)
            return;

        GameObject instance = m_pool.AcquireInactive(m_gunPrefab.gameObject, transform);
        WeaponPickup pickup = instance.GetComponent<WeaponPickup>();
        instance.transform.SetPositionAndRotation(position, Quaternion.identity);
        pickup.ConfigureDynamic(data, runVersion, m_releaseGunHandler);
        m_activeGuns.Add(pickup);
        instance.SetActive(true);
    }

    private void ReleaseAmmo(AmmoPickup pickup)
    {
        if (!IsCurrentRun(pickup.RunVersion))
            return;

        for (int i = m_activeAmmo.Count - 1; i >= 0; i--)
        {
            if (m_activeAmmo[i].Pickup != pickup)
                continue;

            m_activeAmmo.RemoveAt(i);
            DespawnAmmo(pickup);
            return;
        }
    }

    private void ReleaseGun(WeaponPickup pickup)
    {
        if (m_activeGuns.Remove(pickup))
            DespawnGun(pickup);
    }

    private void DespawnAmmo(AmmoPickup pickup)
    {
        if (pickup == null)
            return;
        pickup.ResetForPool();
        m_pool.Despawn(pickup.gameObject);
    }

    private void DespawnGun(WeaponPickup pickup)
    {
        if (pickup == null)
            return;
        pickup.ResetForPool();
        m_pool.Despawn(pickup.gameObject);
    }

    private void ShowAmmoPickup(WeaponKind kind, int rounds, int runVersion)
    {
        if (IsCurrentRun(runVersion) && GamePlayController.Instance != null)
            GamePlayController.Instance.OnGetUIIngame()?.ShowAmmoPickup(kind, rounds);
    }
}
