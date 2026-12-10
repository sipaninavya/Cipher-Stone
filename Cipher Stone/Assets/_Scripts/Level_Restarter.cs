using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Restarts the current level a moment after the player dies.
/// Put it on an empty "LevelManager" object. Later you can replace this with your
/// death screen / revive-by-ad popup: just listen to Player_Controller.Died instead.
/// </summary>
public class Level_Restarter : MonoBehaviour
{
    [Tooltip("Auto-found if left empty.")]
    [SerializeField] private Player_Controller player;

    [Tooltip("Seconds between dying and the level reloading. Gives the player time to see what killed them.")]
    [SerializeField, Min(0f)] private float restartDelay = 0.8f;

    private bool restarting;

    private void Awake()
    {
        if (player == null)
        {
#if UNITY_2023_1_OR_NEWER
            player = GameObject.Find("Player").GetComponent<Player_Controller>();
#else
            player = FindObjectOfType<Player_Controller>();
#endif
        }

        if (player == null)
            Debug.LogError("Level_Restarter: no Player_Controller found in the scene.", this);
    }

    private void OnEnable()
    {
        if (player != null) player.Died += OnPlayerDied;
    }

    private void OnDisable()
    {
        if (player != null) player.Died -= OnPlayerDied;
    }

    private void OnPlayerDied()
    {
        if (!restarting) StartCoroutine(RestartRoutine());
    }

    private IEnumerator RestartRoutine()
    {
        restarting = true;
        yield return new WaitForSecondsRealtime(restartDelay);
        RestartNow();
    }

    /// <summary>Can also be wired to a UI "Restart" button.</summary>
    public void RestartNow()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}