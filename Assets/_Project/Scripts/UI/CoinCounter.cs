using TMPro;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public sealed class CoinCounter : MonoBehaviour
{
    [SerializeField] TMP_Text balance;
    CanvasGroup group;

    void Awake() => group = GetComponent<CanvasGroup>();

    void OnEnable()
    {
        GameSession.CoinsChanged += Show;
        Show(GameSession.Coins);
    }

    void OnDisable() => GameSession.CoinsChanged -= Show;

    void Show(int coins)
    {
        balance.text = coins.ToString();
        var panel = (RectTransform)transform;
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
            Mathf.Max(208, Mathf.Ceil(balance.preferredWidth) + 126));
    }

    void LateUpdate()
    {
        float opacity = GameplayState.MenuOpen || GameplayState.Transitioning ? 0f : 1f;
        if (group.alpha != opacity) group.alpha = opacity;
    }
}
