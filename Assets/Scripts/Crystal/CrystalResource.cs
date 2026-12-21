using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoxCollider), typeof(MeshRenderer))]
public class CrystalResource : MonoBehaviour
{
    [Header("Crystal Settings")]

    [Tooltip("Gravity energy gained after harvesting.")]
    [SerializeField, Min(1f)]
    private float energyAmount = 20f;

    [Tooltip("Time required to harvest the crystal in seconds.")]
    [SerializeField, Min(0.1f)]
    private float harvestDuration = 2f;

    [Tooltip("Time required for the crystal to respawn in seconds.")]
    [SerializeField, Min(0f)]
    private float respawnTime = 15f;


    private MeshRenderer crystalRenderer;
    private BoxCollider crystalCollider;

    public bool IsAvailable { get; private set; } = true;

    public float EnergyAmount => energyAmount;
    public float HarvestDuration => harvestDuration;


    private void Awake()
    {
        crystalRenderer = GetComponent<MeshRenderer>();
        crystalCollider = GetComponent<BoxCollider>();

        // Enable physical collision.
        crystalCollider.isTrigger = false;
    }


    public bool TryHarvest(GravityEnergy playerEnergy)
    {
        if (!IsAvailable || playerEnergy == null)
            return false;

        if (playerEnergy.CurrentEnergy >= playerEnergy.MaxEnergy)
            return false;

        IsAvailable = false;

        // Restore the player's gravity energy.
        playerEnergy.ChangeEnergy(energyAmount);

        // Hide the crystal and disable physical collision.
        crystalRenderer.enabled = false;
        crystalCollider.enabled = false;

        StartCoroutine(Respawn());

        return true;
    }


    private IEnumerator Respawn()
    {
        yield return new WaitForSeconds(respawnTime);

        // Restore the crystal and physical collision.
        crystalRenderer.enabled = true;
        crystalCollider.enabled = true;

        IsAvailable = true;
    }
}