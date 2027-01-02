using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The "Level Complete" screen with three stars.
///
///   Goal 1: the level was completed.
///   Goal 2: every gem AND coin in the level was collected.
///   Goal 3: the level was finished within the par number of moves.
///
/// Stars always fill in from the left: the number of goals met is the number of stars lit,
/// whichever goals they were. The optional details text shows which goals were met and which were missed.
///
/// IMPORTANT: put this script on an object that is ALWAYS active (the Canvas, or an empty object under it),
/// NOT on the panel itself. A switched-off panel cannot listen for the level being completed.
/// </summary>
public class Level_Complete_UI : MonoBehaviour
{
    [Tooltip("Auto-found if left empty.")]
    [SerializeField] private Level_Manager levelManager;

    [Header("Panel")]
    [Tooltip("The panel that is switched on when a level is completed. It must be a CHILD object, not the object holding this script.")]
    [SerializeField] private GameObject panel;

    [Tooltip("Pause after reaching the exit, so the player sees the last step before the panel appears.")]
    [SerializeField, Min(0f)] private float showDelay = 0.4f;

    [Header("Title (optional)")]
    [SerializeField] private TMP_Text titleText;
    [Tooltip("{0} is replaced by the level label, for example '2-5'.")]
    [SerializeField] private string titleFormat = "Level {0} Complete!";

    [Header("Stars (exactly 3, left to right)")]
    [SerializeField] private Image[] stars = new Image[3];

    [SerializeField] private Color earnedColor = new Color(1f, 0.82f, 0.1f, 1f);
    [SerializeField] private Color missedColor = new Color(1f, 1f, 1f, 0.2f);

    [Header("Star Animation")]
    [SerializeField, Min(0f)] private float starRevealDelay = 0.35f;
    [SerializeField, Min(0.01f)] private float starPopDuration = 0.25f;
    [SerializeField, Min(1f)] private float starPopScale = 1.4f;

    [Header("Buttons")]
    [SerializeField] private Button nextButton;
    [SerializeField] private Button restartButton;

    private void Awake()
    {
        if (levelManager == null) levelManager = FindFirstObjectByType<Level_Manager>();

        if (levelManager == null)
            Debug.LogError("Level_Complete_UI: no Level_Manager found in the scene.", this);

        if (panel == null)
        {
            Debug.LogError("Level_Complete_UI: assign the Panel.", this);
        }
        else if (panel == gameObject)
        {
            Debug.LogError("Level_Complete_UI: this script must NOT be on the panel itself. " +
                           "Move it to the Canvas (or an empty object) and drag the panel into the Panel field.", this);
        }
        else
        {
            panel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (levelManager != null)
        {
            levelManager.LevelCompleted += OnLevelCompleted;
            levelManager.LevelLoaded += OnLevelLoaded;
        }

        if (nextButton != null) nextButton.onClick.AddListener(OnNextClicked);
        if (restartButton != null) restartButton.onClick.AddListener(OnRestartClicked);
    }

    private void OnDisable()
    {
        if (levelManager != null)
        {
            levelManager.LevelCompleted -= OnLevelCompleted;
            levelManager.LevelLoaded -= OnLevelLoaded;
        }

        if (nextButton != null) nextButton.onClick.RemoveListener(OnNextClicked);
        if (restartButton != null) restartButton.onClick.RemoveListener(OnRestartClicked);
    }

    // ------------------------------------------------------------------ Events

    private void OnLevelCompleted(LevelResult result)
    {
        StopAllCoroutines();
        StartCoroutine(ShowRoutine(result));
    }

    private void OnLevelLoaded(int levelIndex)
    {
        // A new level (next, or a restart) started: the panel goes away.
        StopAllCoroutines();
        if (panel != null) panel.SetActive(false);
    }

    private void OnNextClicked() => levelManager.NextLevel();
    private void OnRestartClicked() => levelManager.RestartLevel();

    // ------------------------------------------------------------------ Showing the result

    private IEnumerator ShowRoutine(LevelResult r)
    {
        FillTexts(r);
        ResetStars();
        if (nextButton != null) nextButton.gameObject.SetActive(r.HasNextLevel);

        yield return new WaitForSecondsRealtime(showDelay);
        if (panel != null) panel.SetActive(true);

        // Stars always fill in from the left: 2 goals met = the first 2 stars, whichever goals they were.
        for (int i = 0; i < 3 && i < stars.Length; i++)
        {
            yield return new WaitForSecondsRealtime(starRevealDelay);

            if (stars[i] == null || i >= r.Stars) continue; // the remaining stars just stay dim

            stars[i].color = earnedColor;
            yield return PopStar(stars[i].transform);
        }
    }

    private IEnumerator PopStar(Transform star)
    {
        float time = 0f;
        while (time < starPopDuration)
        {
            time += Time.unscaledDeltaTime;
            float bump = Mathf.Sin(Mathf.Clamp01(time / starPopDuration) * Mathf.PI); // 0 -> 1 -> 0
            star.localScale = Vector3.one * (1f + (starPopScale - 1f) * bump);
            yield return null;
        }
        star.localScale = Vector3.one;
    }

    private void ResetStars()
    {
        for (int i = 0; i < stars.Length; i++)
        {
            if (stars[i] == null) continue;
            stars[i].color = missedColor;
            stars[i].transform.localScale = Vector3.one;
        }
    }

    private void FillTexts(LevelResult r)
    {
        if (titleText != null)
        {
            string label = levelManager.Database != null
                ? levelManager.Database.GetLevelLabel(r.LevelIndex)
                : (r.LevelIndex + 1).ToString();
            titleText.text = titleFormat.Replace("{0}", label);
        }
    }

}