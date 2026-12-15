using System;
using UnityEngine;
/// <summary>Data-driven weapon definition. One reusable firing code path (PlayerCombat) handles every gun.</summary>
[Serializable]
public class WeaponStats
{
    public string name = "Rifle";
    public float damage = 10, fireRate = 8, reloadTime = 1.2f, bulletSpeed = 22, range = 18, spread = 1.5f, recoilShake = 0.03f;
    public int magSize = 30, maxReserve = 180, pellets = 1; public bool automatic = true;
    public string sound = "shoot"; public Sprite sprite;
}
