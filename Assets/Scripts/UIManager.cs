using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public GameObject main, options, controls, confirm;
    public Button resume, newGame, settings, help, quit, accept, cancel;
    public Button quieter, louder, display, closeSettings, closeControls;
    public TMP_Text heading, message, volume, displayMode;
    public AudioSource music;
    public AudioClip click;
    const string VolumeKey = "Wiss.MasterVolume";
    const string ScreenKey = "Wiss.Fullscreen";
    bool restarting, fullscreen;
    Button returnTo;
    int level;

    void Start()
    {
        level = Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey, 10), 0, 10);
        fullscreen = PlayerPrefs.GetInt(ScreenKey, Screen.fullScreen ? 1 : 0) == 1;
        if (!Application.isEditor && Screen.fullScreen != fullscreen) Screen.fullScreen = fullscreen;
        RefreshSettings();
        resume.gameObject.SetActive(GameSession.CanContinue);
        if (!resume.gameObject.activeSelf)
        {
            foreach (var b in new[] { newGame, settings, help, quit })
                b.transform.localPosition += Vector3.up * 47;
        }
        Bind(resume, playGame);
        Bind(newGame, () => { if (File.Exists(GameSession.SavePath)) Ask(true); else Begin(); });
        Bind(settings, () => Show(options, quieter, settings));
        Bind(help, () => Show(controls, closeControls, help));
        Bind(quit, () => Ask(false));
        Bind(accept, () => { if (restarting) Begin(); else quitGame(); });
        Bind(cancel, Back);
        Bind(closeControls, Back);
        Bind(closeSettings, Back);
        Bind(quieter, () => Adjust(-1));
        Bind(louder, () => Adjust(1));
        var nights = Instantiate(display, display.transform.parent);
        nights.name = "Brighter nights";
        var label = nights.GetComponentInChildren<TMP_Text>(true);
        label.fontSize = 27;
        void RefreshNight() => label.text = "Brighter nights  " + (DayNight.WorldClock.Brighter ? "On" : "Off");
        RefreshNight();
        Bind(nights, () => { DayNight.WorldClock.Brighter = !DayNight.WorldClock.Brighter; RefreshNight(); });
        var rows = new[] { display, nights, closeSettings };
        for (int i=0; i<rows.Length; i++)
        {
            var rect = (RectTransform)rows[i].transform;
            rect.anchoredPosition = new Vector2(0,-47-i*73);
            rect.localScale = new Vector3(1,.76f,1);
            rows[i].navigation = new Navigation { mode = Navigation.Mode.Automatic };
        }
        Bind(display, () =>
        {
            fullscreen = !fullscreen;
            if (!Application.isEditor) Screen.fullScreen = fullscreen;
            PlayerPrefs.SetInt(ScreenKey, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
            RefreshSettings();
        });
        Show(main, resume.gameObject.activeSelf ? resume : newGame);
    }

    void Bind(Button button, UnityEngine.Events.UnityAction action)
    {
        button.onClick.AddListener(() => music.PlayOneShot(click, .6f));
        button.onClick.AddListener(action);
    }

    void Adjust(int delta)
    {
        level = Mathf.Clamp(level + delta, 0, 10);
        PlayerPrefs.SetInt(VolumeKey, level);
        PlayerPrefs.Save();
        RefreshSettings();
    }

    void RefreshSettings()
    {
        AudioListener.volume = level / 10f;
        volume.text = level * 10 + "%";
        displayMode.text = fullscreen ? "Fullscreen" : "Windowed";
    }

    void Show(GameObject page, Button first, Button origin = null)
    {
        returnTo = origin;
        main.SetActive(page == main);
        options.SetActive(page == options);
        controls.SetActive(page == controls);
        confirm.SetActive(page == confirm);
        EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    void Back() => Show(main, returnTo);

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (main.activeSelf) Ask(false);
        else Back();
    }

    void Ask(bool restart)
    {
        restarting = restart;
        heading.text = restart ? "New game?" : "Quit game?";
        message.text = restart ? "Start over? Your old save will be archived." : "Leave the village and close the game?";
        if (restart && GameSession.NewerSave)
            message.text = "Your save needs a newer version. Start over and archive it?";
        accept.gameObject.SetActive(true);
        accept.GetComponentInChildren<TMP_Text>().text = restart ? "Start over" : "Quit";
        Show(confirm, cancel, restart ? newGame : quit);
    }

    void Begin()
    {
        if (GameSession.StartNewGame()) { playGame(); return; }
        heading.text = "Save failed";
        message.text = "Check your save folder and available space.";
        accept.gameObject.SetActive(false);
        Show(confirm, cancel, newGame);
    }

    public void playGame()
    {
        Time.timeScale = 1;
        GameSession.StartFromMenu();
        SceneManager.LoadScene((BirthdayMorning.ShouldPlay || BirthdayFinale.BirthdayFinale.Pending) ? "home" : "EnterLobby");
    }

    public void quitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
