using System.Collections;
using UnityEngine;
/// <summary>Weapon manager + firing for the player: shooting, reload, switching, grenades, muzzle flash, recoil shake.</summary>
public class PlayerCombat : MonoBehaviour
{
    public WeaponStats[] weapons; public Transform gunPivot, muzzle; public SpriteRenderer gunSprite, flash;
    public GameObject bulletPrefab, grenadePrefab; public int grenades = 5, maxGrenades = 9;
    public int[] mag, reserve; public int Current { get; private set; }
    public bool Reloading { get; private set; }
    float nextFire; Health health; Vector2 aimDir = Vector2.right;
    public WeaponStats Weapon => weapons[Current];
    void Awake()
    {
        health = GetComponent<Health>(); mag = new int[weapons.Length]; reserve = new int[weapons.Length];
        for (int i = 0; i < weapons.Length; i++) { mag[i] = weapons[i].magSize; reserve[i] = weapons[i].maxReserve / 2; }
        Equip(0);
    }
    public void SetAim(Vector2 dir) { aimDir = dir; }
    public void Equip(int i)
    {
        Current = (i + weapons.Length) % weapons.Length; Reloading = false; StopAllCoroutines();
        if (gunSprite != null) gunSprite.sprite = weapons[Current].sprite; GameManager.Instance?.NotifyChanged();
    }
    void Update()
    {
        if (health.IsDead || Time.timeScale == 0) return;
        if (ControlsConfig.Down(GameAction.NextWeapon)) Equip(Current + 1);
        if (ControlsConfig.Down(GameAction.PrevWeapon)) Equip(Current - 1);
        if (ControlsConfig.Down(GameAction.Reload)) TryReload();
        if (ControlsConfig.Down(GameAction.Grenade)) ThrowGrenade();
        var w = Weapon; bool fire = w.automatic ? GameInput.MouseHeld() : GameInput.MouseDown();
        if (fire && Time.time >= nextFire && !Reloading)
        {
            if (mag[Current] <= 0) { TryReload(); return; }
            Fire(w); nextFire = Time.time + 1f / w.fireRate;
        }
    }
    void Fire(WeaponStats w)
    {
        mag[Current]--; AudioManager.Play(w.sound);
        for (int i = 0; i < w.pellets; i++)
        {
            float ang = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg + Random.Range(-w.spread, w.spread);
            Vector2 d = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
            var b = ObjectPooler.Get(bulletPrefab, muzzle.position, Quaternion.identity);
            if (b != null) b.GetComponent<Projectile>().Init(Team.Player, w.damage, d, w.bulletSpeed, w.range);
        }
        StartCoroutine(Flash());
        var cam = FindObjectOfType<CameraController>(); if (cam != null) cam.Shake(w.recoilShake, 0.08f);
        GameManager.Instance?.NotifyChanged();
    }
    IEnumerator Flash() { if (flash == null) yield break; flash.enabled = true; yield return new WaitForSeconds(0.04f); flash.enabled = false; }
    public void TryReload()
    {
        if (Reloading || mag[Current] >= Weapon.magSize || reserve[Current] <= 0) return;
        StartCoroutine(ReloadRoutine());
    }
    IEnumerator ReloadRoutine()
    {
        Reloading = true; AudioManager.Play("reload"); GameManager.Instance?.NotifyChanged();
        yield return new WaitForSeconds(Weapon.reloadTime);
        int need = Weapon.magSize - mag[Current], take = Mathf.Min(need, reserve[Current]);
        mag[Current] += take; reserve[Current] -= take; Reloading = false; GameManager.Instance?.NotifyChanged();
    }
    public void ThrowGrenade()
    {
        if (grenades <= 0 || grenadePrefab == null) return;
        grenades--; AudioManager.Play("throw");
        var g = ObjectPooler.Get(grenadePrefab, muzzle.position, Quaternion.identity);
        if (g != null) g.GetComponent<Grenade>().Throw(Team.Player, aimDir * 11f + Vector2.up * 4f);
        GameManager.Instance?.NotifyChanged();
    }
    public bool AddAmmo(int amount) { var r = reserve[Current]; reserve[Current] = Mathf.Min(Weapon.maxReserve, r + amount); GameManager.Instance?.NotifyChanged(); return true; }
    public void AddGrenades(int n) { grenades = Mathf.Min(maxGrenades, grenades + n); GameManager.Instance?.NotifyChanged(); }
}
