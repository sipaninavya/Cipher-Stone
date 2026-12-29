using TMPro;
using UnityEngine;

/// <summary>
/// Shows how many keys the player has. Put it on the key-count text object.
/// It updates only when the count changes (no per-frame work).
/// </summary>
public class Key_Counter_UI : MonoBehaviour
{
    [Tooltip("Auto-found if left empty.")]
    [SerializeField] private Player_Controller player;

    [Tooltip("Auto-found on this object if left empty.")]
    [SerializeField] private TMP_Text label;

    [Tooltip("{0} is replaced by the number of keys. Examples: 'x {0}', 'Keys: {0}', '{0}'.")]
    [SerializeField] private string format = "x {0}";

    private void Awake()
    {
        if (label == null) label = GetComponent<TMP_Text>();

        if (player == null)
        {
#if UNITY_2023_1_OR_NEWER
            player = FindFirstObjectByType<Player_Controller>();
#else
            player = FindObjectOfType<Player_Controller>();
#endif
        }

        if (label == null || player == null)
            Debug.LogError("Key_Counter_UI: needs a TMP text and the Player in the scene.", this);
    }

    private void OnEnable()
    {
        if (player == null) return;
        player.KeyCountChanged += Refresh;
        Refresh(player.KeyCount); // show the current value immediately
    }

    private void OnDisable()
    {
        if (player != null) player.KeyCountChanged -= Refresh;
    }

    private void Refresh(int count)
    {
        if (label != null) label.text = format.Replace("{0}", count.ToString());
    }
}