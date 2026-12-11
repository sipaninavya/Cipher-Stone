using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Level_Restarter : MonoBehaviour
{
    [SerializeField] private Player_Controller player;
    [SerializeField, Min(0f)] private float restartDelay = 0.8f;
    private bool restarting;

    private void Awake()
    {
        if (player != null) return;
#if UNITY_2023_1_OR_NEWER
        player = FindFirstObjectByType<Player_Controller>();
#else
        player = FindObjectOfType<Player_Controller>();
#endif
        if (player == null) Debug.LogError("Level_Restarter: no Player_Controller found.", this);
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

    public void RestartNow() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
}
