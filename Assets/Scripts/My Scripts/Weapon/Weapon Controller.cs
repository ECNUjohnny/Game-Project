using System.Collections;
using UnityEngine;
using System;


public class WeaponController : MonoBehaviour
{
    [Header("Weapon Setting")]

    public GameObject trace;
    
    public Transform gunMuzzle;

    public float nextFireTime { get; private set; }

    public WeaponData weaponData; 

    public LayerMask layerMask;

    public bool IsReloading { get; private set; }

    public int CurrentAmmo { get; private set; } // 当前枪里还有多少子弹

    public float weaponDrawnIncrement = 4.0f; // How fast can weapon shoot after drawing it out

    private Vector3 visualEndPoint;

    public PlayerCombat combatScript;

    public PlayerShooter shooterScript;

    public event Action<bool> OnAmmoChanged;

    public AudioSource audioSource;

    private float timeScale;

    private float? damageOverride;

    public float CurrentDamage => damageOverride ?? (weaponData != null ? weaponData.damage : 0f);

    public void SetDamageOverride(float damage)
    {
        if (float.IsNaN(damage) || float.IsInfinity(damage)) return;
        damageOverride = Mathf.Max(0f, damage);
    }

    public void ResetDamageOverride()
    {
        damageOverride = null;
    }

    public void Init(WeaponData data)
    {
        nextFireTime = 0;

        CurrentAmmo = data.clipSize;

        OnAmmoChanged?.Invoke(false);

        weaponData = data;
        ResetDamageOverride();
    }

    public void Shoot(Vector3 aimOrigin, Vector3 aimDirection)
    {
        if (Time.unscaledTime < nextFireTime || IsReloading || CurrentAmmo <= 0) return;

        // Debug.Log(gunMuzzle.position);

        // timeScale = combatScript.GetCurrentPlayerTimeScale();


        if (shooterScript != null && shooterScript.isWeaponDrawn) nextFireTime = Time.unscaledTime + weaponData.fireRate / weaponDrawnIncrement; 
        else nextFireTime = Time.unscaledTime + weaponData.fireRate;

        CurrentAmmo--;

        OnAmmoChanged?.Invoke(false);

        GameObject fire = Instantiate(weaponData.muzzleFlash, gunMuzzle.position, Quaternion.LookRotation(gunMuzzle.forward)).gameObject;

        audioSource.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
        audioSource.PlayOneShot(weaponData.fireSound);

        // Debug.Log($"Shooted!{Time.unscaledTime}");

        Destroy(fire, 0.25f);

        if (Physics.Raycast(aimOrigin, aimDirection, out RaycastHit hitInfo, weaponData.range, layerMask))
        {
            visualEndPoint = hitInfo.point;

            
            if (hitInfo.collider.TryGetComponent<IDamageable>(out var damageable))
            {
                damageable.TakeDamage(CurrentDamage, hitInfo.point, hitInfo.normal);
            }
        }
        else
        {
            visualEndPoint = aimOrigin + aimDirection * weaponData.range;
        }
    
        GameObject newTrace = Instantiate(trace);
        newTrace.GetComponent<TracerBehavior>().Init(gunMuzzle.position, visualEndPoint);
    }

    public void Reload(int bulletsReceived)
    {
        if (IsReloading || bulletsReceived <= 0) return;

        audioSource.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
        audioSource.PlayOneShot(weaponData.reloadSound);

        StartCoroutine(Reloading(bulletsReceived));
    }

    private IEnumerator Reloading(int bulletsReceived)
    {
        IsReloading = true;

        yield return new WaitForSeconds(weaponData.reloadRate);

        CurrentAmmo += bulletsReceived;

        OnAmmoChanged?.Invoke(false);

        IsReloading = false;
    }
}
