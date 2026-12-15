#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-click project generator. Menu: Iron Frontier > Build Milestone 1.
/// Configures sprite import settings, builds all prefabs, constructs MainMenu + Level01_SnowBase scenes, and sets Build Settings.
/// </summary>
public static class MilestoneBuilder
{
    const string Art = "Assets/Art/", Prefabs = "Assets/Prefabs/", Scenes = "Assets/Scenes/";

    [MenuItem("Iron Frontier/2 - Build Milestone 1 (prefabs + scenes)")]
    public static void BuildAll()
    {
        try
        {
            EnsureDirs(); ConfigureProject(); ImportArt(); AssetDatabase.Refresh();
            var P = BuildPrefabs();
            BuildMenuScene(); BuildLevel1(P);
            EditorBuildSettings.scenes = new[] {
                new EditorBuildSettingsScene(Scenes + "MainMenu.unity", true),
                new EditorBuildSettingsScene(Scenes + "Level01_SnowBase.unity", true) };
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(Scenes + "MainMenu.unity");
            Debug.Log("Iron Frontier: Milestone 1 built. Open MainMenu and press Play.");
        }
        catch (Exception e) { Debug.LogError("Build failed: " + e); }
    }

    [MenuItem("Iron Frontier/Validate Project")]
    public static void Validate()
    {
        int missing = 0; string[] need = { "player_idle_0", "player_run_0", "player_death_2", "soldier_idle_0", "heavy_run_3", "sniper_death_0", "bullet_player", "explosion_4", "truck", "building", "ground_top", "crate", "barrel", "pickup_health", "checkpoint", "portrait" };
        foreach (var g in AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/Art" })) { }
        foreach (var n in need) if (AssetDatabase.FindAssets(n + " t:Sprite", new[] { "Assets/Art" }).Length == 0) { Debug.LogError("Missing sprite: " + n); missing++; }
        foreach (var n in new[] { "shoot", "explosion", "jump", "pickup", "hurt", "reload", "click", "throw", "death", "shotgun", "shoot_enemy" })
            if (Resources.Load<AudioClip>("Audio/SFX/" + n) == null) { Debug.LogError("Missing SFX: " + n); missing++; }
        if (Resources.Load<AudioClip>("Audio/Music/level1") == null) { Debug.LogError("Missing music level1"); missing++; }
        Debug.Log(missing == 0 ? "Validation OK: all required Milestone 1 assets found." : "Validation FAILED: " + missing + " missing assets.");
    }

    // ------------------------------------------------------------------ setup
    static void EnsureDirs()
    {
        foreach (var d in new[] { "Assets/Prefabs/Player", "Assets/Prefabs/Enemies", "Assets/Prefabs/Weapons", "Assets/Prefabs/Environment", "Assets/Prefabs/Effects", "Assets/Scenes", "Assets/Materials", "Assets/Settings", "Assets/Documentation", "Assets/ScriptableObjects", "Assets/Animations" })
            Directory.CreateDirectory(d);
    }
    static void ConfigureProject()
    {
        PlayerSettings.productName = "Iron Frontier"; PlayerSettings.companyName = "Original Game Studio";
        PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720; PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var p = so.FindProperty("activeInputHandler");
        if (p != null && p.intValue == 1) { p.intValue = 2; so.ApplyModifiedPropertiesWithoutUndo(); Debug.LogWarning("Active Input Handling set to 'Both'. Restart the Unity Editor if prompted."); }
    }
    static void ImportArt()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid); var imp = AssetImporter.GetAtPath(path) as TextureImporter; if (imp == null) continue;
            imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single; imp.spritePixelsPerUnit = 16; imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false; imp.alphaIsTransparency = true; imp.npotScale = TextureImporterNPOTScale.None;
            var ts = new TextureImporterSettings(); imp.ReadTextureSettings(ts); ts.spriteMeshType = SpriteMeshType.FullRect; ts.spriteAlignment = (int)SpriteAlignment.Custom; imp.SetTextureSettings(ts);
            imp.spritePivot = Pivot(path); imp.SaveAndReimport();
        }
    }
    static Vector2 Pivot(string path)
    {
        string n = Path.GetFileNameWithoutExtension(path);
        if (path.Contains("/Characters/") || path.Contains("/Enemies/")) return new Vector2(0.5f, 0f);
        if (n == "rifle" || n == "smg" || n == "shotgun" || n == "enemy_rifle" || n == "sniper_rifle") return new Vector2(0f, 0.5f);
        if (n == "tree" || n == "building" || n == "truck" || n == "barrel" || n == "crate" || n == "checkpoint") return new Vector2(0.5f, 0f);
        return new Vector2(0.5f, 0.5f);
    }
    static Sprite S(string rel) { var s = AssetDatabase.LoadAssetAtPath<Sprite>(Art + rel); if (s == null) Debug.LogError("Missing sprite " + rel); return s; }
    static Sprite[] Frames(string folder, string prefix, int n) { var a = new Sprite[n]; for (int i = 0; i < n; i++) a[i] = S(folder + "/" + prefix + "_" + i + ".png"); return a; }
    static GameObject Save(GameObject go, string path) { var a = PrefabUtility.SaveAsPrefabAsset(go, path); UnityEngine.Object.DestroyImmediate(go); return a; }
    static PhysicsMaterial2D NoFriction() { return new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f }; }

    // ------------------------------------------------------------------ prefabs
    class Prefs { public GameObject player, bullet, grenade, explosion, soldier, heavy, sniper, gunner, grenadier, crate, barrel, truck, pHealth, pAmmo, pGrenade, checkpoint; }

    static Prefs BuildPrefabs()
    {
        var P = new Prefs();
        // Bullet (pooled)
        var b = new GameObject("Bullet"); var sr = b.AddComponent<SpriteRenderer>(); sr.sprite = S("Weapons/bullet_player.png"); sr.sortingOrder = 7;
        var rb = b.AddComponent<Rigidbody2D>(); rb.gravityScale = 0; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var bc = b.AddComponent<BoxCollider2D>(); bc.isTrigger = true; bc.size = new Vector2(0.45f, 0.2f);
        var pr = b.AddComponent<Projectile>(); pr.playerSprite = S("Weapons/bullet_player.png"); pr.enemySprite = S("Weapons/bullet_enemy.png");
        P.bullet = Save(b, Prefabs + "Weapons/Bullet.prefab");
        // Explosion (pooled)
        var e = new GameObject("Explosion"); var esr = e.AddComponent<SpriteRenderer>(); esr.sortingOrder = 10;
        var ea = e.AddComponent<SpriteFrameAnimator>(); ea.target = esr; ea.clips = new[] { new SpriteFrameAnimator.Clip { name = "boom", frames = Frames("Effects", "explosion", 5), fps = 14, loop = false } };
        e.AddComponent<Explosion>(); P.explosion = Save(e, Prefabs + "Effects/Explosion.prefab");
        // Grenade (pooled)
        var g = new GameObject("Grenade"); var gsr = g.AddComponent<SpriteRenderer>(); gsr.sprite = S("Weapons/grenade.png"); gsr.sortingOrder = 7;
        var grb = g.AddComponent<Rigidbody2D>(); grb.gravityScale = 3; var gcol = g.AddComponent<CircleCollider2D>(); gcol.radius = 0.2f;
        gcol.sharedMaterial = new PhysicsMaterial2D("Bouncy") { bounciness = 0.35f, friction = 0.8f };
        var gr = g.AddComponent<Grenade>(); gr.explosionPrefab = P.explosion; P.grenade = Save(g, Prefabs + "Weapons/Grenade.prefab");
        // Pickups
        P.pHealth = Pickup("Pickup_Health", "Environments/pickup_health.png", global::Pickup.Kind.Health, 40);
        P.pAmmo = Pickup("Pickup_Ammo", "Environments/pickup_ammo.png", global::Pickup.Kind.Ammo, 60);
        P.pGrenade = Pickup("Pickup_Grenade", "Environments/pickup_grenade.png", global::Pickup.Kind.Grenade, 3);
        // Destructibles
        P.crate = Destructible("Crate", "Environments/crate.png", new Vector2(1, 1), 20, 50, 0, 0, P.pAmmo, P.explosion, true, new Vector2(0, 0.5f));
        P.barrel = Destructible("ExplosiveBarrel", "Environments/barrel.png", new Vector2(0.7f, 1), 15, 50, 3.4f, 60, null, P.explosion, false, new Vector2(0, 0.5f));
        P.truck = Destructible("Truck", "Vehicles/truck.png", new Vector2(4.5f, 1.6f), 220, 300, 3.5f, 50, P.pHealth, P.explosion, true, new Vector2(0, 0.8f));
        // Checkpoint
        var cp = new GameObject("Checkpoint"); var csr = cp.AddComponent<SpriteRenderer>(); csr.sprite = S("Environments/checkpoint.png"); csr.sortingOrder = -5;
        var cc = cp.AddComponent<BoxCollider2D>(); cc.isTrigger = true; cc.size = new Vector2(1.5f, 4f); cc.offset = new Vector2(0, 2f); cp.AddComponent<Checkpoint>().flag = csr;
        P.checkpoint = Save(cp, Prefabs + "Environment/Checkpoint.prefab");

        // Player
        var weapons = new[] {
            new WeaponStats { name = "ASSAULT RIFLE", damage = 12, fireRate = 9, reloadTime = 1.3f, magSize = 30, maxReserve = 180, bulletSpeed = 24, range = 20, spread = 1.5f, automatic = true, sound = "shoot", recoilShake = 0.03f, sprite = S("Weapons/rifle.png") },
            new WeaponStats { name = "SMG", damage = 7, fireRate = 16, reloadTime = 1.1f, magSize = 40, maxReserve = 240, bulletSpeed = 22, range = 14, spread = 4f, automatic = true, sound = "shoot", recoilShake = 0.02f, sprite = S("Weapons/smg.png") },
            new WeaponStats { name = "SHOTGUN", damage = 9, fireRate = 1.7f, reloadTime = 1.8f, magSize = 6, maxReserve = 36, bulletSpeed = 20, range = 9, spread = 9f, pellets = 7, automatic = false, sound = "shotgun", recoilShake = 0.14f, sprite = S("Weapons/shotgun.png") } };
        P.player = Soldier("Player", "Characters", "player", true, weapons[0].sprite, weapons, P.bullet, P.grenade, null);
        // Enemies: all use EnemyAI with different numbers
        P.soldier = Soldier("Enemy_Soldier", "Enemies", "soldier", false, S("Weapons/enemy_rifle.png"), null, P.bullet, P.grenade, ai => { ai.maxHP = 30; ai.score = 100; });
        P.heavy = Soldier("Enemy_Heavy", "Enemies", "heavy", false, S("Weapons/enemy_rifle.png"), null, P.bullet, P.grenade, ai => { ai.maxHP = 120; ai.score = 400; ai.ai.chaseSpeed = 1.8f; ai.ai.burstCount = 3; ai.ai.burstDelay = 0.15f; ai.ai.bulletDamage = 7; ai.ai.fireInterval = 1.8f; ai.scale = 1.15f; });
        P.sniper = Soldier("Enemy_Sniper", "Enemies", "sniper", false, S("Weapons/sniper_rifle.png"), null, P.bullet, P.grenade, ai => { ai.maxHP = 25; ai.score = 250; var a = ai.ai; a.holdPosition = true; a.detectRange = 20; a.attackRange = 18; a.loseRange = 26; a.fireInterval = 2.6f; a.bulletDamage = 25; a.bulletSpeed = 30; a.accuracy = 1; a.patrolRadius = 0; });
        P.gunner = Soldier("Enemy_MachineGunner", "Enemies", "soldier", false, S("Weapons/smg.png"), null, P.bullet, P.grenade, ai => { ai.maxHP = 50; ai.score = 250; var a = ai.ai; a.burstCount = 6; a.burstDelay = 0.08f; a.fireInterval = 2f; a.bulletDamage = 5; a.chaseSpeed = 1.5f; a.accuracy = 7; ai.tint = new Color(1f, 0.78f, 0.7f); });
        P.grenadier = Soldier("Enemy_Grenadier", "Enemies", "soldier", false, S("Weapons/enemy_rifle.png"), null, P.bullet, P.grenade, ai => { ai.maxHP = 40; ai.score = 250; ai.ai.grenadeInterval = 4f; ai.ai.fireInterval = 2f; ai.tint = new Color(0.75f, 1f, 0.75f); });
        return P;
    }

    class Cfg { public float maxHP = 30; public int score = 100; public float scale = 1; public Color tint = Color.white; public EnemyAI ai; }

    static GameObject Pickup(string name, string sprite, global::Pickup.Kind kind, int amount)
    {
        var go = new GameObject(name); var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = S(sprite); sr.sortingOrder = 3;
        var c = go.AddComponent<CircleCollider2D>(); c.isTrigger = true; c.radius = 0.6f; var p = go.AddComponent<global::Pickup>(); p.kind = kind; p.amount = amount;
        return Save(go, Prefabs + "Environment/" + name + ".prefab");
    }
    static GameObject Destructible(string name, string sprite, Vector2 colSize, float hp, int score, float expRadius, float expDmg, GameObject drop, GameObject expl, bool ground, Vector2 colOffset)
    {
        var go = new GameObject(name); var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = S(sprite); sr.sortingOrder = 1;
        var c = go.AddComponent<BoxCollider2D>(); c.size = colSize; c.offset = colOffset;
        var h = go.AddComponent<Health>(); h.team = Team.Neutral; h.maxHealth = hp; h.scoreValue = score;
        var d = go.AddComponent<DeathEffects>(); d.explosionPrefab = expl; d.dropPrefab = drop; d.explodeRadius = expRadius; d.explodeDamage = expDmg;
        if (ground) go.AddComponent<Ground>();
        return Save(go, Prefabs + "Environment/" + name + ".prefab");
    }

    static GameObject Soldier(string name, string folder, string prefix, bool player, Sprite gunSprite, WeaponStats[] weapons, GameObject bullet, GameObject grenade, Action<Cfg> cfgFn)
    {
        var cfg = new Cfg(); var root = new GameObject(name);
        var rb = root.AddComponent<Rigidbody2D>(); rb.gravityScale = 3; rb.freezeRotation = true; rb.interpolation = RigidbodyInterpolation2D.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var col = root.AddComponent<BoxCollider2D>(); col.size = new Vector2(0.8f, 1.8f); col.offset = new Vector2(0, 0.9f); col.sharedMaterial = NoFriction();
        var h = root.AddComponent<Health>();
        var bodyGO = new GameObject("Body"); bodyGO.transform.SetParent(root.transform, false);
        var body = bodyGO.AddComponent<SpriteRenderer>(); body.sortingOrder = 5; body.sprite = S(folder + "/" + prefix + "_idle_0.png");
        var anim = bodyGO.AddComponent<SpriteFrameAnimator>(); anim.target = body;
        anim.clips = new[] {
            new SpriteFrameAnimator.Clip { name = "idle", frames = Frames(folder, prefix + "_idle", 2), fps = 2 },
            new SpriteFrameAnimator.Clip { name = "run", frames = Frames(folder, prefix + "_run", 4), fps = 10 },
            new SpriteFrameAnimator.Clip { name = "jump", frames = Frames(folder, prefix + "_jump", 1), fps = 1 },
            new SpriteFrameAnimator.Clip { name = "crouch", frames = Frames(folder, prefix + "_crouch", 1), fps = 1 },
            new SpriteFrameAnimator.Clip { name = "death", frames = Frames(folder, prefix + "_death", 3), fps = 7, loop = false } };
        var pivot = new GameObject("GunPivot"); pivot.transform.SetParent(root.transform, false); pivot.transform.localPosition = new Vector3(0, 1.2f, 0);
        var gun = new GameObject("Gun"); gun.transform.SetParent(pivot.transform, false); gun.transform.localPosition = new Vector3(0.1f, 0, 0);
        var gsr = gun.AddComponent<SpriteRenderer>(); gsr.sprite = gunSprite; gsr.sortingOrder = 6;
        var muzzle = new GameObject("Muzzle").transform; muzzle.SetParent(pivot.transform, false); muzzle.localPosition = new Vector3(1.25f, 0.05f, 0);
        var fl = new GameObject("Flash"); fl.transform.SetParent(muzzle, false); fl.transform.localPosition = new Vector3(0.3f, 0, 0);
        var fsr = fl.AddComponent<SpriteRenderer>(); fsr.sprite = S("Effects/muzzle_flash.png"); fsr.sortingOrder = 8; fsr.enabled = false;
        if (player)
        {
            h.team = Team.Player; h.maxHealth = 100;
            var pc = root.AddComponent<PlayerController>(); pc.body = body; pc.anim = anim; pc.gunPivot = pivot.transform;
            var cb = root.AddComponent<PlayerCombat>(); cb.weapons = weapons; cb.gunPivot = pivot.transform; cb.muzzle = muzzle; cb.gunSprite = gsr; cb.flash = fsr; cb.bulletPrefab = bullet; cb.grenadePrefab = grenade;
            root.AddComponent<PlayerHealth>().body = body;
            return Save(root, Prefabs + "Player/" + name + ".prefab");
        }
        var ai = root.AddComponent<EnemyAI>(); ai.body = body; ai.gunSprite = gsr; ai.anim = anim; ai.gunPivot = pivot.transform; ai.muzzle = muzzle; ai.bulletPrefab = bullet; ai.grenadePrefab = grenade;
        cfg.ai = ai; cfgFn?.Invoke(cfg);
        h.team = Team.Enemy; h.maxHealth = cfg.maxHP; h.scoreValue = cfg.score; body.color = cfg.tint; root.transform.localScale = Vector3.one * cfg.scale;
        return Save(root, Prefabs + "Enemies/" + name + ".prefab");
    }

    // ------------------------------------------------------------------ scenes
    static Camera MakeCamera(Color bg)
    {
        var go = new GameObject("Main Camera"); go.tag = "MainCamera"; var cam = go.AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 6; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = bg;
        go.transform.position = new Vector3(0, 3.5f, -10); go.AddComponent<AudioListener>(); return cam;
    }
    static void BuildMenuScene()
    {
        var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeCamera(new Color(0.1f, 0.12f, 0.2f)); new GameObject("MainMenuController").AddComponent<MainMenuController>().portrait = S("UI/portrait.png");
        EditorSceneManager.SaveScene(sc, Scenes + "MainMenu.unity");
    }

    static GameObject Place(GameObject prefab, float x, float y) { var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab); g.transform.position = new Vector3(x, y, 0); return g; }
    static SpriteRenderer Deco(string name, string sprite, float x, float y, int order, float scale = 1)
    {
        var g = new GameObject(name); g.transform.position = new Vector3(x, y, 0); g.transform.localScale = Vector3.one * scale; var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = S(sprite); sr.sortingOrder = order; return sr;
    }
    static void GroundSegment(float x0, float x1)
    {
        float len = x1 - x0, cx = (x0 + x1) / 2f;
        var root = new GameObject("Ground"); root.transform.position = new Vector3(cx, 0, 0); root.AddComponent<Ground>();
        var bc = root.AddComponent<BoxCollider2D>(); bc.size = new Vector2(len, 4); bc.offset = new Vector2(0, -2); bc.sharedMaterial = NoFriction();
        var top = new GameObject("Top"); top.transform.SetParent(root.transform, false); top.transform.localPosition = new Vector3(0, -0.5f, 0);
        var t = top.AddComponent<SpriteRenderer>(); t.sprite = S("Environments/ground_top.png"); t.drawMode = SpriteDrawMode.Tiled; t.size = new Vector2(len, 1); t.sortingOrder = 0;
        var fill = new GameObject("Fill"); fill.transform.SetParent(root.transform, false); fill.transform.localPosition = new Vector3(0, -2.5f, 0);
        var f = fill.AddComponent<SpriteRenderer>(); f.sprite = S("Environments/ground_fill.png"); f.drawMode = SpriteDrawMode.Tiled; f.size = new Vector2(len, 3); f.sortingOrder = 0;
    }
    static void Platform(float x0, float x1, float topY)
    {
        float len = x1 - x0; var g = new GameObject("Platform"); g.transform.position = new Vector3((x0 + x1) / 2f, topY - 0.5f, 0); g.AddComponent<Ground>();
        var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = S("Environments/platform.png"); sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(len, 1); sr.sortingOrder = 1;
        var bc = g.AddComponent<BoxCollider2D>(); bc.size = new Vector2(len, 0.75f); bc.offset = new Vector2(0, 0.125f);
    }
    static void Wall(float x) { var g = new GameObject("Wall"); g.transform.position = new Vector3(x, 8, 0); g.AddComponent<BoxCollider2D>().size = new Vector2(2, 40); }

    static void BuildLevel1(Prefs P)
    {
        var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = MakeCamera(new Color(0.55f, 0.62f, 0.75f)); var cc = cam.gameObject.AddComponent<CameraController>(); cc.minX = 0; cc.maxX = 208;
        // Sky + parallax far ruins
        var sky = Deco("Sky", "Environments/sky.png", 0, 5, -100); sky.transform.localScale = new Vector3(120, 2.5f, 1); sky.gameObject.AddComponent<ParallaxLayer>().factor = 1f; sky.GetComponent<ParallaxLayer>().tileWidth = 1000; sky.GetComponent<ParallaxLayer>().y = 5;
        var far = Deco("FarRuins", "Environments/far_ruins.png", 0, 3.3f, -90); far.drawMode = SpriteDrawMode.Tiled; far.size = new Vector2(80, 5.6f);
        var pl = far.gameObject.AddComponent<ParallaxLayer>(); pl.factor = 0.7f; pl.tileWidth = 8; pl.y = 3.3f; far.color = new Color(1, 1, 1, 0.9f);
        // Ground with 2 pits (4 units wide: jumpable)
        GroundSegment(-10, 60); GroundSegment(64, 130); GroundSegment(134, 222);
        Wall(-8); Wall(224);
        var kz = new GameObject("KillZone"); kz.transform.position = new Vector3(100, -14, 0); var kc = kz.AddComponent<BoxCollider2D>(); kc.isTrigger = true; kc.size = new Vector2(500, 6); kz.AddComponent<KillZone>();
        // Scenery
        float[] bx = { 8, 26, 46, 70, 92, 112, 140, 166, 190, 212 }; for (int i = 0; i < bx.Length; i++) Deco("Building", "Environments/building.png", bx[i], -0.2f, -50, i % 2 == 0 ? 1f : 0.85f).color = new Color(0.85f, 0.88f, 0.95f);
        float[] tx = { 4, 15, 33, 57, 75, 100, 125, 145, 170, 200 }; foreach (var x in tx) Deco("Tree", "Environments/tree.png", x, -0.1f, -20, 1.6f);
        // Platforms
        Platform(68, 76, 2.5f); Platform(160, 168, 2.5f); Platform(92, 97, 3.2f);
        // Zone 1: intro
        Place(P.soldier, 20, 0.1f); Place(P.soldier, 26, 0.1f); Place(P.crate, 30, 0); Place(P.crate, 31, 0); Place(P.crate, 30.5f, 1); Place(P.soldier, 36, 0.1f); Place(P.barrel, 38, 0); Place(P.pGrenade, 28, 0.8f);
        Place(P.checkpoint, 45, 0);
        // Zone 2: truck ambush
        Place(P.truck, 53, 0); Place(P.soldier, 51.5f, 1.7f); Place(P.soldier, 53, 1.7f); Place(P.gunner, 58, 0.1f); Place(P.pAmmo, 46, 0.8f);
        Place(P.crate, 66, 0); Place(P.crate, 67, 0); Place(P.sniper, 72, 2.6f); Place(P.pHealth, 75, 3.3f);
        // Zone 3: courtyard
        Place(P.soldier, 82, 0.1f); Place(P.soldier, 88, 0.1f); Place(P.crate, 93, 0); Place(P.pAmmo, 94.5f, 3.9f);
        var spawner = new GameObject("AmbushSpawner"); spawner.transform.position = new Vector3(103, 0.2f, 0); var sp = spawner.AddComponent<EnemySpawner>(); sp.enemyPrefab = P.soldier; sp.count = 3; sp.interval = 2.5f; sp.triggerDistance = 10;
        Place(P.grenadier, 108, 0.1f); Place(P.barrel, 112, 0); Place(P.barrel, 113, 0); Place(P.heavy, 116, 0.1f);
        Place(P.checkpoint, 124, 0); Place(P.pHealth, 126, 0.8f);
        // Zone 4: final push + commander
        Place(P.soldier, 140, 0.1f); Place(P.soldier, 146, 0.1f); Place(P.truck, 153, 0); Place(P.soldier, 151.5f, 1.7f); Place(P.soldier, 153, 1.7f); Place(P.gunner, 158, 0.1f);
        Place(P.sniper, 164, 2.6f); Place(P.pAmmo, 170, 0.8f); Place(P.pGrenade, 172, 0.8f); Place(P.grenadier, 176, 0.1f); Place(P.barrel, 180, 0); Place(P.heavy, 183, 0.1f); Place(P.heavy, 187, 0.1f);
        Place(P.checkpoint, 192, 0); Place(P.pHealth, 194, 0.8f);
        var boss = Place(P.heavy, 206, 0.1f); boss.transform.localScale = Vector3.one * 1.6f; boss.name = "Commander (mini-boss)";
        var bh = boss.GetComponent<Health>(); bh.maxHealth = 500; bh.scoreValue = 2000; var bai = boss.GetComponent<EnemyAI>(); bai.burstCount = 5; bai.bulletDamage = 9; bai.fireInterval = 1.5f; bai.grenadeInterval = 5; bai.detectRange = 16; bai.attackRange = 12; bai.patrolRadius = 3;
        // Goal
        var goal = new GameObject("LevelGoal"); goal.transform.position = new Vector3(218, 0, 0); var gc = goal.AddComponent<BoxCollider2D>(); gc.isTrigger = true; gc.size = new Vector2(2, 12); gc.offset = new Vector2(0, 6);
        goal.AddComponent<LevelGoal>().required = new[] { bh }; Deco("GoalArrow", "UI/go_arrow.png", 218, 1.5f, 2, 1.5f);
        // Snow particles attached to camera
        BuildSnow(cam.transform);
        // Managers
        var gmGO = new GameObject("GameManager"); var gm = gmGO.AddComponent<GameManager>(); var spawn = new GameObject("PlayerSpawn"); spawn.transform.position = new Vector3(2, 0.3f, 0); gm.playerSpawn = spawn.transform; gm.playerPrefab = P.player;
        var hud = gmGO.AddComponent<HUDController>(); hud.portrait = S("UI/portrait.png"); hud.goArrow = S("UI/go_arrow.png"); hud.whiteSprite = S("UI/white.png");
        EditorSceneManager.SaveScene(sc, Scenes + "Level01_SnowBase.unity");
    }

    static void BuildSnow(Transform cam)
    {
        var mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Effects/snow_flake.png") };
        AssetDatabase.DeleteAsset("Assets/Materials/SnowParticle.mat"); AssetDatabase.CreateAsset(mat, "Assets/Materials/SnowParticle.mat");
        var go = new GameObject("Snow"); go.transform.SetParent(cam, false); go.transform.localPosition = new Vector3(0, 8, 5); go.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var ps = go.AddComponent<ParticleSystem>(); var main = ps.main; main.startLifetime = 6f; main.startSpeed = 0.5f; main.startSize = 0.12f; main.maxParticles = 400; main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = 0.15f;
        var em = ps.emission; em.rateOverTime = 70; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(28, 1, 1);
        var rend = go.GetComponent<ParticleSystemRenderer>(); rend.sharedMaterial = mat; rend.sortingOrder = 20;
    }
}
#endif
