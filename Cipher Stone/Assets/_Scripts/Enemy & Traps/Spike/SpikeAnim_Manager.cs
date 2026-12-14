using System.Collections;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class SpikeAnim_Manager : MonoBehaviour
{
    [SerializeField] private GameObject[] spikes;

    [Tooltip("Seconds between one spike starting and the next one starting.")]
    [SerializeField, Min(0f)] private float delayBetweenSpikes = 1f;

    private Animator[] animators;
    private float[] originalSpeeds;

    private void Awake()
    {
        int count = spikes != null ? spikes.Length : 0;
        animators = new Animator[count];
        originalSpeeds = new float[count];

        for (int i = 0; i < count; i++)
        {
            if (spikes[i] == null)
            {
                Debug.LogWarning($"Spike_Manager '{name}': slot {i} is empty.", this);
                continue;
            }

            Animator a = spikes[i].GetComponentInChildren<Animator>(true);
            if (a == null)
            {
                Debug.LogWarning($"Spike_Manager '{name}': '{spikes[i].name}' has no Animator.", spikes[i]);
                continue;
            }

            animators[i] = a;
            originalSpeeds[i] = a.speed;
            a.speed = 0f; // hold on the first frame until this spike's turn
        }
    }

    private IEnumerator Start()
    {
        WaitForSeconds wait = new WaitForSeconds(delayBetweenSpikes);
        bool first = true;

        for (int i = 0; i < animators.Length; i++)
        {
            if (animators[i] == null) continue;

            if (!first) yield return wait;
            first = false;

            animators[i].speed = originalSpeeds[i];
        }
    }

    [ContextMenu("Fill Spikes From Children")]
    private void FillSpikesFromChildren()
    {
#if UNITY_EDITOR
        Undo.RecordObject(this, "Fill Spikes From Children");
#endif
        spikes = new GameObject[transform.childCount];
        for (int i = 0; i < transform.childCount; i++)
            spikes[i] = transform.GetChild(i).gameObject;
    }
}