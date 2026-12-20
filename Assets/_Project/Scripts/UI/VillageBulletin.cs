using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class VillageBulletin : MonoBehaviour, IInteractable
{
    [System.Serializable]
    public class Notice
    {
        public Button button;
        public TMP_Text title;
        public Image illustration;
        [TextArea] public string message;
        public string reward;
    }

    public Notice[] notes;
    public Sprite paw, hammer;
    public GameObject panel, shade;
    public RectTransform letter, arrow;
    public Image portrait;
    public TMP_Text heading, body, reward;
    public Button close, back;
    public AudioSource rustle;
    public PlayerInteraction player;
    public Camera worldCamera;

    Canvas canvas;
    float opened;
    Notice HelpingPaw => notes[1];
    bool reading;
    static SaveData Save => GameSession.Data;

    void Awake()
    {
        canvas = arrow.GetComponentInParent<Canvas>(true);
        foreach (var note in notes)
            note.button.onClick.AddListener(() => Read(note));
        close.onClick.AddListener(Close);
        back.onClick.AddListener(Back);
    }

    public string GetInteractPrompt() => "E  Read bulletin";

    public void Interact()
    {
        if (GameplayState.WorldInputBlocked) return;
        reading = GameplayState.ModalOpen = true;
        Save.bulletinRead = true;
        arrow.gameObject.SetActive(false);
        SetRoofNotice(Save.storm.introduced);
        panel.SetActive(true);
        Back();
    }

    void SetRoofNotice(bool storm)
    {
        var help = HelpingPaw;
        help.title.text = storm ? "Leaky Roof" : "A Helping Paw";
        help.illustration.sprite = storm ? hammer : paw;
        help.message = storm
            ? "Meet me in Honeywick square. Tap the marked nails to patch the leaky roofs before time runs out!"
            : "There's always something to do around Honeywick! Take a stroll through the village and see if anyone needs a helping paw.";
    }

    void Read(Notice selected)
    {
        portrait.sprite = selected.illustration.sprite;
        heading.text = selected.title.text;
        body.text = selected.message;
        reward.text = selected.reward;
        shade.SetActive(true);
        opened = Time.unscaledTime;
        letter.localScale = new Vector3(.85f, .5f, 1);
        rustle.Play();
    }

    void Back() => shade.SetActive(false);

    void Close()
    {
        if (!reading) return;
        Back();
        panel.SetActive(false);
        reading = GameplayState.ModalOpen = false;
    }

    void OnDisable() => Close();

    void Update()
    {
        if (!reading) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (shade.activeSelf) Back();
            else Close();
            return;
        }
        if (shade.activeSelf)
        {
            float t = Mathf.SmoothStep(0, 1, (Time.unscaledTime - opened) / .16f);
            letter.localScale = new Vector3(.85f + .15f*t, .5f + .5f*t, 1);
            return;
        }
        foreach (var note in notes)
        {
            var rect = (RectTransform)note.button.transform;
            bool over = RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition);
            rect.localScale = Vector3.MoveTowards(rect.localScale, Vector3.one * (over ? 1.07f : 1), Time.unscaledDeltaTime);
        }
    }

    void LateUpdate()
    {
        bool visible = Save.birthdayOpeningSeen && !Save.bulletinRead &&
            !GameplayState.WorldInputBlocked && !ReferenceEquals(player.Selected, this);
        arrow.gameObject.SetActive(visible);
        if (!visible) return;
        Vector2 here = player.transform.position;
        Vector2 delta = Waypoint(here) - here;
        float scale = canvas.scaleFactor;
        Vector2 origin = worldCamera.WorldToScreenPoint(here);
        Vector2 pos = origin + delta.normalized * ((136 + 7 * Mathf.Sin(Time.time * 4)) * scale);
        float inset = 40 * scale;
        arrow.position = new Vector2(Mathf.Clamp(pos.x, inset, Screen.width-inset), Mathf.Clamp(pos.y, inset, Screen.height-inset));
        arrow.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }

    // Approach the island from the main path and cross the footbridge.
    Vector2 Waypoint(Vector2 p)
    {
        if (p.y > 21.5f) return new Vector2(1.5f, 19);
        if (p.x < -9)
        {
            if (p.y > 5) return new Vector2(-22, 3);
            return new Vector2(p.x < -14 ? -14 : -8, -2);
        }
        if (p.x > 7 && p.y < 5) return new Vector2(p.x > 14 ? 13 : 5, 3);
        if (p.x < -1.4f && p.y < 0) return new Vector2(-.5f, -1.7f);
        if (p.y < 5) return new Vector2(1.5f, 6);
        if (p.x < 4) return new Vector2(p.y < 15.5f || p.y > 16.5f ? 3 : 6, 16);
        return p.x < 9 ? new Vector2(10, 16) : (Vector2)transform.position;
    }
}
