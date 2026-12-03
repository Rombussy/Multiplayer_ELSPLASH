using Fusion;
using UnityEngine;

public class PlayerWeapon : NetworkBehaviour
{
    public static PlayerWeapon Local { get; private set; }

    [Header("VFX / SFX")]
    public ParticleSystem muzzleFlash;  // child of the muzzle, Looping OFF, Play On Awake OFF
    public AudioSource muzzleAudio;
    public AudioSource reloadAudio;
    public AudioClip rifleShot;
    public AudioClip shotgunShot;
    public AudioClip reloadClip;
    [Networked] private int FireCount { get; set; }
    private ChangeDetector changes;

    [Header("Weapon")]
    public GameRole role = GameRole.Rifle;

    [Header("References")]
    public Transform fireOrigin;
    public Transform muzzle;
    public NetworkPrefabRef bulletPrefab;

    [Header("Rifle")]
    public float rifleDamage = 18f;
    public float rifleFireRate = 0.12f;
    public float rifleRange = 120f;
    public float rifleSpread = 0.6f;

    [Header("Shotgun")]
    public float shotgunDamage = 9f;
    public float shotgunFireRate = 0.75f;
    public float shotgunRange = 40f;
    public int shotgunPellets = 8;
    public float shotgunSpread = 5f;

    [Header("Ammo & Reload")]
    public int magazineSize = 30;
    public int startingReserve = 120;
    public float reloadTime = 1.4f;
    public bool infiniteReserve = true;

    [Header("Bullet")]
    public float bulletSpeed = 60f;

    [Networked] private TickTimer FireCooldown { get; set; }
    [Networked] private TickTimer ReloadEnd { get; set; }
    [Networked] private NetworkBool Reloading { get; set; }
    [Networked] private int Ammo { get; set; }
    [Networked] private int Reserve { get; set; }

    private PlayerHealth health;

    public int CurrentAmmo => Ammo;
    public int CurrentReserve => Reserve;
    public bool IsReloading => Reloading;
    public string AmmoDisplay => Reloading
        ? "RELOADING..."
        : Ammo + " / " + (infiniteReserve ? "INF" : Reserve.ToString());

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();

        if (fireOrigin == null)
        {
            Camera cam = GetComponentInChildren<Camera>(true);
            if (cam != null)
                fireOrigin = cam.transform;
        }
    }

    public override void Spawned()
    {
        changes = GetChangeDetector(ChangeDetector.Source.SimulationState);

        if (Object.HasInputAuthority)
            Local = this;

        if (Object.HasStateAuthority)
        {
            Ammo = magazineSize;
            Reserve = Mathf.Max(0, startingReserve);
        }
    }

    public override void Render()
    {
        foreach (var change in changes.DetectChanges(this))
        {
            if (change == nameof(FireCount))
            {
                if (muzzleFlash != null)
                    muzzleFlash.Play();

                PlayShotSound();
            }
            else if (change == nameof(Reloading))
            {
                if (Reloading)
                    PlayReloadSound();
                else
                    StopReloadSound();
            }
        }
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (Local == this)
            Local = null;
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority || !Object.InputAuthority.IsRealPlayer)
            return;

        if (health != null && health.IsDead)
            return;

        if (Reloading)
        {
            if (!ReloadEnd.ExpiredOrNotRunning(Runner))
                return;

            FinishReload();
        }

        if (!GetInput(out NetworkInputData data))
            return;

        if (data.reload && Ammo < magazineSize && (infiniteReserve || Reserve > 0))
        {
            BeginReload();
            return;
        }

        if (!data.fire || !FireCooldown.ExpiredOrNotRunning(Runner))
            return;

        if (Ammo <= 0)
        {
            if (infiniteReserve || Reserve > 0)
                BeginReload();

            return;
        }

        Fire(role);
        Ammo--;
    }

    private void BeginReload()
    {
        Reloading = true;
        ReloadEnd = TickTimer.CreateFromSeconds(Runner, Mathf.Max(0.1f, reloadTime));
    }

    private void FinishReload()
    {
        int needed = Mathf.Max(0, magazineSize - Ammo);
        int taken = infiniteReserve ? needed : Mathf.Min(needed, Reserve);

        Ammo += taken;
        if (!infiniteReserve)
            Reserve -= taken;

        ReloadEnd = default;
        Reloading = false;
    }

    private void Fire(GameRole roleType)
    {
        bool shotgun = roleType == GameRole.Shotgun;

        float fireRate = shotgun ? shotgunFireRate : rifleFireRate;
        FireCooldown = TickTimer.CreateFromSeconds(Runner, fireRate);

        Transform aim = fireOrigin != null ? fireOrigin : transform;
        Vector3 muzzlePosition = muzzle != null ? muzzle.position : aim.position;

        int pellets = shotgun ? shotgunPellets : 1;
        float spread = shotgun ? shotgunSpread : rifleSpread;
        float damage = shotgun ? shotgunDamage : rifleDamage;
        float range = shotgun ? shotgunRange : rifleRange;

        for (int i = 0; i < pellets; i++)
        {
            Vector3 direction = Quaternion.Euler(
                UnityEngine.Random.Range(-spread, spread),
                UnityEngine.Random.Range(-spread, spread),
                0f) * aim.forward;

            SpawnBullet(muzzlePosition, direction, damage, range);
        }

        FireCount++; // after the loop, once per shot
    }

    private void SpawnBullet(Vector3 position, Vector3 direction, float damage, float range)
    {
        if (!bulletPrefab.IsValid)
            return;

        NetworkObject bulletObject = Runner.Spawn(
            bulletPrefab,
            position + direction * 0.2f,
            Quaternion.LookRotation(direction));

        if (bulletObject == null)
            return;

        WaterBullet bullet = bulletObject.GetComponent<WaterBullet>();

        if (bullet == null)
            return;

        bullet.damage = damage;
        bullet.maxDistance = range;
        bullet.speed = bulletSpeed;
    }

    private void PlayShotSound()
    {
        if (muzzleAudio == null) return;

        AudioClip clip = role == GameRole.Shotgun ? shotgunShot : rifleShot;
        if (clip == null) return;

        muzzleAudio.pitch = Random.Range(0.95f, 1.05f); // tiny variation so it doesn't sound robotic
        muzzleAudio.PlayOneShot(clip);
    }
    private void PlayReloadSound()
    {
        if (reloadAudio == null || reloadClip == null) return;

        reloadAudio.clip = reloadClip;
        reloadAudio.Play();
    }

    private void StopReloadSound()
    {
        // Reload got interrupted (player died, etc.), so cut the sound
        if (reloadAudio != null && reloadAudio.isPlaying)
            reloadAudio.Stop();
    }
}
