using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// One script for the whole collectible HUD: keys, gems and coins.
/// Put it on any object in your Canvas (for example the HUD panel) and drag each text in.
/// Leave a text empty if you don't want to show that count.
///
/// It only updates when a count changes, so there is no per-frame work.
/// </summary>
public class Counter_UI : MonoBehaviour
{
    [Tooltip("Auto-found if left empty.")]
    [SerializeField] private Player_Controller player;

    [Header("Keys")]
    [FormerlySerializedAs("label")]
    [SerializeField] private TMP_Text keyText;
    [Tooltip("{0} is replaced by the number. Examples: 'x {0}', 'Keys: {0}', '{0}'.")]
    [FormerlySerializedAs("format")]
    [SerializeField] private string keyFormat = "x {0}";

    [Header("Gems")]
    [SerializeField] private TMP_Text gemText;
    [SerializeField] private string gemFormat = "x {0}";

    [Header("Coins")]
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private string coinFormat = "x {0}";

    [Header("Moves (optional)")]
    [Tooltip("Auto-found if left empty. Only needed when a Moves Text is assigned.")]
    [SerializeField] private Level_Manager levelManager;


    private void Awake()
    {
        if (player == null) player = FindFirstObjectByType<Player_Controller>();

        if (player == null)
            Debug.LogError("Key_Counter_UI: no Player_Controller found in the scene.", this);
            Debug.LogWarning("Key_Counter_UI: no text is assigned, so nothing will be shown.", this);
    }

    private void OnEnable()
    {
        if (player != null)
        {
            player.KeyCountChanged += RefreshKeys;
            player.GemCountChanged += RefreshGems;
            player.CoinCountChanged += RefreshCoins;

            // Show the current values immediately.
            RefreshKeys(player.KeyCount);
            RefreshGems(player.GemCount);
            RefreshCoins(player.CoinCount);
        }

    }

    private void OnDisable()
    {
        if (player != null)
        {
            player.KeyCountChanged -= RefreshKeys;
            player.GemCountChanged -= RefreshGems;
            player.CoinCountChanged -= RefreshCoins;
        }

    }

    private void RefreshKeys(int count) => SetText(keyText, keyFormat, count);
    private void RefreshGems(int count) => SetText(gemText, gemFormat, count);
    private void RefreshCoins(int count) => SetText(coinText, coinFormat, count);


    private static void SetText(TMP_Text label, string format, int count)
    {
        if (label != null) label.text = format.Replace("{0}", count.ToString());
    }
}