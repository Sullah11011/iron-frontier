using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
/// <summary>Main menu: Play, Level Select (unlock-aware), Settings (volume + control list), Exit.</summary>
public class MainMenuController : MonoBehaviour
{
    public Sprite portrait; GameObject main, levels, settings;
    void Start()
    {
        Time.timeScale = 1f; if (FindObjectOfType<AudioManager>() == null) new GameObject("AudioManager").AddComponent<AudioManager>();
        var c = UIFactory.MakeCanvas("Menu"); var C = new Vector2(.5f, .5f);
        UIFactory.Img(c.transform, "Bg", C, Vector2.zero, new Vector2(3000, 2000), new Color(0.12f, 0.16f, 0.24f));
        UIFactory.Img(c.transform, "Snow", C, new Vector2(0, -300), new Vector2(3000, 300), new Color(0.9f, 0.94f, 0.98f));
        UIFactory.Text(c.transform, "Title", "IRON  FRONTIER", C, new Vector2(0, 255), 84, TextAlignmentOptions.Center, UIFactory.Orange).rectTransform.sizeDelta = new Vector2(1400, 140);
        UIFactory.Text(c.transform, "Sub", "SNOWBOUND  ASSAULT", C, new Vector2(0, 175), 34, TextAlignmentOptions.Center, UIFactory.Steel);
        main = Group(c.transform); levels = Group(c.transform); settings = Group(c.transform);
        UIFactory.MakeButton(main.transform, "Play", new Vector2(0, 80), () => Load(1));
        UIFactory.MakeButton(main.transform, "Level Select", new Vector2(0, 10), () => Show(levels));
        UIFactory.MakeButton(main.transform, "Settings", new Vector2(0, -60), () => Show(settings));
        UIFactory.MakeButton(main.transform, "Exit", new Vector2(0, -130), Quit);
        int unlocked = SaveSystem.Load().unlockedLevel; int total = SceneManager.sceneCountInBuildSettings - 1;
        UIFactory.Text(levels.transform, "H", "SELECT MISSION", C, new Vector2(0, 100), 40);
        for (int i = 1; i <= Mathf.Max(1, total); i++)
        {
            int lv = i; var b = UIFactory.MakeButton(levels.transform, "Mission " + i + (i <= unlocked ? "" : " (locked)"), new Vector2(0, 40 - (i - 1) * 70), () => Load(lv)); b.interactable = i <= unlocked;
        }
        UIFactory.Text(levels.transform, "Soon", "More missions: jungle, city, bunker - coming in later milestones", C, new Vector2(0, -150), 20, TextAlignmentOptions.Center, UIFactory.Steel);
        UIFactory.MakeButton(levels.transform, "Back", new Vector2(0, -210), () => Show(main));
        UIFactory.Text(settings.transform, "H", "SETTINGS", C, new Vector2(0, 110), 40);
        MakeSlider(settings.transform, "Music", new Vector2(0, 50), AudioManager.MusicVolume, v => AudioManager.MusicVolume = v);
        MakeSlider(settings.transform, "SFX", new Vector2(0, -10), AudioManager.SfxVolume, v => AudioManager.SfxVolume = v);
        string ctl = ""; foreach (GameAction a in System.Enum.GetValues(typeof(GameAction))) ctl += a + ": " + ControlsConfig.Label(a) + "   ";
        UIFactory.Text(settings.transform, "Keys", ctl + "\nShoot: Left Mouse  Aim: Mouse", C, new Vector2(0, -80), 18, TextAlignmentOptions.Center, UIFactory.Steel).rectTransform.sizeDelta = new Vector2(1100, 80);
        UIFactory.MakeButton(settings.transform, "Back", new Vector2(0, -170), () => Show(main));
        UIFactory.Text(c.transform, "Hint", "Highest score: " + SaveSystem.Load().highScore, C, new Vector2(0, -320), 22, TextAlignmentOptions.Center, new Color(.2f, .2f, .3f));
        Show(main);
    }
    GameObject Group(Transform p) { var g = UIFactory.Rect(p, "Group", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); g.anchorMin = Vector2.zero; g.anchorMax = Vector2.one; g.offsetMin = g.offsetMax = Vector2.zero; return g.gameObject; }
    void Show(GameObject g) { main.SetActive(g == main); levels.SetActive(g == levels); settings.SetActive(g == settings); }
    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    void Update()
    {
        // Keyboard fallback: Enter / Space starts the game from the main menu.
        if (main != null && main.activeSelf && (GameInput.GetKeyDown(KeyCode.Return) || GameInput.GetKeyDown(KeyCode.KeypadEnter) || GameInput.GetKeyDown(KeyCode.Space))) Load(1);
    }
    void Load(int i)
    {
        if (i < SceneManager.sceneCountInBuildSettings) { Time.timeScale = 1f; SceneManager.LoadScene(i); }
        else Debug.LogWarning("Iron Frontier: scene index " + i + " is not in Build Settings. Run Iron Frontier > 2 - Build Milestone 1, or add the scenes via File > Build Profiles > Scene List.");
    }
    Slider MakeSlider(Transform p, string label, Vector2 pos, float val, UnityEngine.Events.UnityAction<float> cb)
    {
        var C = new Vector2(.5f, .5f);
        UIFactory.Text(p, label, label, C, pos + new Vector2(-260, 0), 26, TextAlignmentOptions.Right);
        var bg = UIFactory.Img(p, label + "Slider", C, pos + new Vector2(60, 0), new Vector2(300, 22), new Color(0, 0, 0, .7f));
        var fill = UIFactory.Img(bg.transform, "Fill", new Vector2(0, .5f), Vector2.zero, new Vector2(300, 22), UIFactory.Orange);
        fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = Vector2.one; fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
        var s = bg.gameObject.AddComponent<Slider>(); s.fillRect = fill.rectTransform; s.targetGraphic = bg; s.value = val; s.onValueChanged.AddListener(cb); return s;
    }
}
