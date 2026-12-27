using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelLoader : MonoBehaviour
{
    public Animator transition;
    public float transitionTime = 1f;
    string retryScene;
    float warningUntil;
    public void LoadNextLevel()
    {
        int next = SceneManager.GetActiveScene().buildIndex + 1;
        if (next < SceneManager.sceneCountInBuildSettings) LoadScene(SceneUtility.GetScenePathByBuildIndex(next));
    }
    public void LoadScene(string scene) => Travel(scene, false);

    // Some minigame exits have already closed their lesson or results screen.
    public void LoadSceneWithRetry(string scene) => Travel(scene, true);

    void Travel(string scene, bool retry)
    {
        if (GameplayState.Transitioning || string.IsNullOrEmpty(scene)) return;
        if (!Application.CanStreamedLevelBeLoaded(scene)) { Debug.LogError($"Scene is not included in the build: {scene}", this); return; }
        if (!SaveController.SaveBeforeTravel())
        {
            if (!retry && ItemPickupUIController.instance)
                ItemPickupUIController.instance.ShowPopup("Could not save. Please try again.", null);
            else
            {
                // Home's loader normally runs only when called by the door.
                enabled = true;
                retryScene = retry ? scene : null;
                warningUntil = Time.unscaledTime + 4;
            }
            return;
        }
        BeginTransition(scene);
    }

    public bool TryReturnToMenu(SaveController saver)
    {
        if (GameplayState.Transitioning || !Application.CanStreamedLevelBeLoaded("menu")) return false;
        if (!saver.TrySaveGame()) return false;
        Time.timeScale = 1f;
        BeginTransition("menu");
        return true;
    }

    void BeginTransition(string scene)
    {
        retryScene = null;
        warningUntil = 0;
        GameplayState.Transitioning = true;
        StartCoroutine(Load(scene));
    }

    void OnGUI()
    {
        bool retry = retryScene != null;
        if (!retry && Time.unscaledTime >= warningUntil) return;
        var style = new GUIStyle(retry ? GUI.skin.button : GUI.skin.box) {
            alignment = TextAnchor.MiddleCenter, wordWrap = true,
            fontSize = Mathf.Clamp(Mathf.Min(Screen.height / 28, Screen.width / 30), 14, 96)
        };
        style.normal.textColor = new Color(1, .94f, .81f);
        float width = Mathf.Min(Screen.width * .95f, style.fontSize * 28);
        // Keep transient notices above the pause and results controls.
        float height = style.fontSize * (retry ? 4 : 2.5f);
        var rect = new Rect((Screen.width - width) / 2, retry ? (Screen.height - height) / 2 : 0, width, height);
        var previous = GUI.color;
        GUI.color = new Color(.105f, .067f, .14f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
        if (!retry) GUI.Box(rect, "Could not save. Please try again.", style);
        else if (GUI.Button(rect, "Could not save. Check available space.\nEnter or click to retry", style) ||
                 Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return)
            LoadSceneWithRetry(retryScene);
    }
    IEnumerator Load(string scene)
    {
        if (NPC.Active != null) NPC.Active.closeButton();
        if (transition != null) { transition.SetTrigger("Start"); yield return new WaitForSecondsRealtime(Mathf.Max(0, transitionTime)); }
        Time.timeScale = 1;
        GameplayState.MenuOpen = false;
        var operation = SceneManager.LoadSceneAsync(scene);
        if (operation != null) yield return operation;
        GameplayState.Transitioning = false;
    }
    void OnDestroy() { GameplayState.Transitioning = false; GameplayState.MenuOpen = false; }
}
