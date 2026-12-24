
using UnityEngine;

[RequireComponent(typeof(EnemyStats))]
public class EnemyReward : MonoBehaviour
{
    private EnemyStats stats;
    private bool rewardClaimed;

    private void Awake()
    {
        stats = GetComponent<EnemyStats>();
    }

    public void GrantReward()
    {
        if (rewardClaimed)
            return;

        rewardClaimed = true;

        GameObject player =
            GameObject.FindGameObjectWithTag("Player");

        if (player == null)
        {
            Debug.LogWarning(
                "Player not found. Enemy reward was not granted."
            );
            return;
        }

        GravityEnergy playerEnergy =
            player.GetComponent<GravityEnergy>();

        if (playerEnergy == null)
        {
            Debug.LogWarning(
                "Player GravityEnergy component not found."
            );
            return;
        }

        playerEnergy.ChangeEnergy(stats.CrystalReward);

        Debug.Log(
            "Player received " +
            stats.CrystalReward +
            " gravity energy."
        );
    }
}

