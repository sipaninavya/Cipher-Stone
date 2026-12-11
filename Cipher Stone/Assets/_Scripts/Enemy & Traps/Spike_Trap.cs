using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;

public class Spike_Trap : MonoBehaviour
{

    [SerializeField] private bool killsPlayer = true;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            if (!killsPlayer) return;
            Player_Controller player = other.GetComponent<Player_Controller>();
            if (player == null || player.IsDead) return;
            player.Die();
        }
    }
    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            if (!killsPlayer) return;
            Player_Controller player = other.GetComponent<Player_Controller>();
            if (player == null || player.IsDead) return;
            player.Die();
        }
    }
}
