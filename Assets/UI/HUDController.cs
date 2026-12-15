using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>In-game HUD, pause menu, game-over and victory screens. Built at runtime; listens to GameManager.Changed.</summary>
public class HUDController : MonoBehaviour
{
    public Sprite portrait, goArrow; public Sprite whiteSprite;
    GameManager gm; Image healthFill; TextMeshProUGUI lives, score, weapon, ammo, grenades, banner, goText, endTitle, endScore;
    GameObject pausePanel, endPanel; Button nextBtn; Health ph; PlayerCombat pc; float goTimer;
    void Start()
    {
        gm = GameManager.Instance; var c = UIFactory.MakeCanvas("HUD");
        var TL = new Vector2(0, 1); var TR = new Vector2(1, 1); var BL = new Vector2(0, 0); var C = new Vector2(.5f, .5f);
        UIFactory.Img(c.transform, "PortraitFrame", TL, new Vector2(46, -46), new Vector2(76, 76), UIFactory.Panel);
        UIFactory.Img(c.transform, "Portrait", TL, new Vector2(46, -46), new Vector2(64, 64), Color.white, portrait);
        UIFactory.Img(c.transform, "BarBack", TL, new Vector2(300, -34), new Vector2(380, 26), new Color(0, 0, 0, 0.8f));
        healthFill = UIFactory.Img(c.transform, "BarFill", TL, new Vector2(300, -34), new Vector2(372, 18), UIFactory.Orange, whiteSprite);
        healthFill.type = Image.Type.Filled; healthFill.fillMethod = Image.FillMethod.Horizontal;
        lives = UIFactory.Text(c.transform, "Lives", "x3", TL, new Vector2(140, -76), 28, TextAlignmentOptions.Left, Color.white);
        score = UIFactory.Text(c.transform, "Score", "0000000", TL, new Vector2(390, -76), 30, TextAlignmentOptions.Left, new Color(1f, 0.9f, 0.3f));
        weapon = UIFactory.Text(c.transform, "Weapon", "", TR, new Vector2(-300, -32), 26, TextAlignmentOptions.Right);
        ammo = UIFactory.Text(c.transform, "Ammo", "", TR, new Vector2(-300, -66), 28, TextAlignmentOptions.Right, new Color(1f, 0.9f, 0.3f));
        grenades = UIFactory.Text(c.transform, "Grenades", "", TR, new Vector2(-300, -106), 24, TextAlignmentOptions.Right, new Color(0.6f, 0.9f, 0.5f));
        banner = UIFactory.Text(c.transform, "Banner", "", C, new Vector2(0, 100), 40);
        goText = UIFactory.Text(c.transform, "Go", "GO >>", new Vector2(1, .5f), new Vector2(-120, 60), 54, TextAlignmentOptions.Center, UIFactory.Orange); goText.gameObject.SetActive(false);
        // Pause panel
        pausePanel = UIFactory.Img(c.transform, "Pause", C, Vector2.zero, new Vector2(2000, 2000), new Color(0, 0, 0, 0.65f)).gameObject;
        UIFactory.Text(pausePanel.transform, "T", "PAUSED", C, new Vector2(0, 170), 60, TextAlignmentOptions.Center, UIFactory.Orange);
        UIFactory.MakeButton(pausePanel.transform, "Resume", new Vector2(0, 60), () => gm.SetPaused(false));
        UIFactory.MakeButton(pausePanel.transform, "Restart Level", new Vector2(0, -10), gm.Restart);
        UIFactory.MakeButton(pausePanel.transform, "Main Menu", new Vector2(0, -80), gm.ToMenu);
        UIFactory.Text(pausePanel.transform, "Help", "A/D move  SHIFT run  SPACE jump  S crouch  MOUSE aim/shoot  G grenade  R reload  Q/E weapon", C, new Vector2(0, -170), 20);
        // End panel
        endPanel = UIFactory.Img(c.transform, "End", C, Vector2.zero, new Vector2(2000, 2000), new Color(0, 0, 0, 0.75f)).gameObject;
        endTitle = UIFactory.Text(endPanel.transform, "T", "", C, new Vector2(0, 170), 64, TextAlignmentOptions.Center, UIFactory.Orange);
        endScore = UIFactory.Text(endPanel.transform, "S", "", C, new Vector2(0, 100), 36);
        nextBtn = UIFactory.MakeButton(endPanel.transform, "Next Level", new Vector2(0, 20), gm.NextLevel);
        UIFactory.MakeButton(endPanel.transform, "Restart", new Vector2(0, -50), gm.Restart);
        UIFactory.MakeButton(endPanel.transform, "Main Menu", new Vector2(0, -120), gm.ToMenu);
        pausePanel.SetActive(false); endPanel.SetActive(false);
        gm.Changed += Refresh; gm.Ended += OnEnded; Refresh();
        banner.text = "MISSION 1: SNOW BASE"; Invoke(nameof(ClearBanner), 3f);
    }
    void ClearBanner() { if (banner != null) banner.text = ""; }
    void OnDestroy() { if (gm != null) { gm.Changed -= Refresh; gm.Ended -= OnEnded; } }
    void OnEnded(bool win)
    {
        endPanel.SetActive(true); endTitle.text = win ? "MISSION COMPLETE" : "GAME OVER";
        endScore.text = "SCORE  " + gm.Score.ToString("0000000") + "   HIGH  " + SaveSystem.Load().highScore.ToString("0000000");
        nextBtn.gameObject.SetActive(win && gm.HasNextLevel);
    }
    void Refresh()
    {
        if (gm == null || lives == null) return;
        if (ph == null && gm.Player != null) { ph = gm.Player.GetComponent<Health>(); pc = gm.Player.GetComponent<PlayerCombat>(); }
        lives.text = "x" + gm.Lives; score.text = gm.Score.ToString("0000000"); pausePanel.SetActive(gm.Paused && !gm.Over && !gm.Won);
        if (ph != null) healthFill.fillAmount = ph.Current / ph.maxHealth;
        if (pc != null)
        {
            weapon.text = pc.Weapon.name; ammo.text = pc.Reloading ? "RELOADING..." : pc.mag[pc.Current] + " / " + pc.reserve[pc.Current]; grenades.text = "GRENADES  " + pc.grenades;
        }
    }
    void Update()
    {
        // Player instance is replaced on respawn: re-bind.
        if (gm != null && gm.Player != null && (ph == null || ph.gameObject != gm.Player.gameObject)) { ph = null; pc = null; Refresh(); }
        // Blink GO arrow when the player has cleared nearby enemies
        goTimer += Time.deltaTime; if (goTimer > 0.5f) { goTimer = 0; goText.gameObject.SetActive(!goText.gameObject.activeSelf && NoEnemiesNear()); }
    }
    bool NoEnemiesNear()
    {
        if (gm == null || gm.Player == null) return false;
        foreach (var e in FindObjectsOfType<EnemyAI>()) if (Mathf.Abs(e.transform.position.x - gm.Player.transform.position.x) < 14f) return false;
        return true;
    }
}
