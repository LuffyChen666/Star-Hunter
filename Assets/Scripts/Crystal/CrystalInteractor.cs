using UnityEngine;

[RequireComponent(typeof(GravityEnergy))]
public class CrystalInteractor : MonoBehaviour
{
    [Header("Interaction Settings")]

    [Tooltip("Maximum distance for detecting crystals.")]
    [SerializeField, Min(0.1f)]
    private float interactionDistance = 2f;

    [Tooltip("Layer containing collectible crystals.")]
    [SerializeField]
    private LayerMask crystalLayer;

    [Tooltip("Key used to harvest crystals.")]
    [SerializeField]
    private KeyCode harvestKey = KeyCode.E;


    private GravityEnergy gravityEnergy;

    private CrystalResource nearbyCrystal;
    private CrystalResource activeCrystal;

    private float harvestElapsed;

    public bool HasCrystalNearby =>
        nearbyCrystal != null && nearbyCrystal.IsAvailable;

    private bool IsEnergyFull =>
        gravityEnergy.CurrentEnergy >= gravityEnergy.MaxEnergy;


    private void Awake()
    {
        gravityEnergy = GetComponent<GravityEnergy>();
    }


    private void Update()
    {
        nearbyCrystal = FindNearestCrystal();

        if (activeCrystal != null)
        {
            if (nearbyCrystal != activeCrystal ||
                !Input.GetKey(harvestKey) ||
                IsEnergyFull)
            {
                ResetHarvest();
                return;
            }

            harvestElapsed += Time.deltaTime;

            if (harvestElapsed >= activeCrystal.HarvestDuration)
            {
                activeCrystal.TryHarvest(gravityEnergy);

                ResetHarvest();
            }

            return;
        }

        if (HasCrystalNearby &&
            !IsEnergyFull &&
            Input.GetKeyDown(harvestKey))
        {
            activeCrystal = nearbyCrystal;
            harvestElapsed = 0f;
        }
    }


    private CrystalResource FindNearestCrystal()
    {
        Collider[] hits = Physics.OverlapSphere(
            transform.position,
            interactionDistance,
            crystalLayer,
            QueryTriggerInteraction.Collide
        );

        CrystalResource nearest = null;
        float nearestDistance = float.PositiveInfinity;

        foreach (Collider hit in hits)
        {
            CrystalResource crystal =
                hit.GetComponent<CrystalResource>();

            if (crystal == null || !crystal.IsAvailable)
                continue;

            if (crystal == activeCrystal)
            {
                return activeCrystal;
            }

            float distance = Vector3.SqrMagnitude(
                crystal.transform.position - transform.position
            );

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = crystal;
            }
        }

        return nearest;
    }


    private void ResetHarvest()
    {
        activeCrystal = null;
        harvestElapsed = 0f;
    }


    private void OnGUI()
    {
        if (!HasCrystalNearby)
            return;

        float width = Mathf.Min(320f, Screen.width - 20f);

        float x = (Screen.width - width) / 2f;
        float y = Screen.height - 110f;

        Rect panel = new Rect(x, y, width, 50f);

        if (IsEnergyFull)
        {
            GUI.Box(panel, "Gravity Energy Full");
            return;
        }

        if (activeCrystal == null)
        {
            float reward = Mathf.Min(
                nearbyCrystal.EnergyAmount,
                gravityEnergy.MaxEnergy - gravityEnergy.CurrentEnergy
            );

            GUI.Box(
                panel,
                $"Hold {harvestKey} to Harvest\n" +
                $"+{reward:0.#} Gravity Energy"
            );

            return;
        }

        float progress = Mathf.Clamp01(
            harvestElapsed / activeCrystal.HarvestDuration
        );

        GUI.Box(
            panel,
            $"Harvesting... {progress * 100f:0}%"
        );

        Rect bar = new Rect(x, y + 55f, width, 16f);

        GUI.Box(bar, GUIContent.none);

        Color previousColor = GUI.color;

        GUI.color = new Color(1f, 0.8f, 0.15f);

        Rect fill = new Rect(
            bar.x + 2f,
            bar.y + 2f,
            (bar.width - 4f) * progress,
            bar.height - 4f
        );

        if (progress > 0f)
        {
            GUI.DrawTexture(fill, Texture2D.whiteTexture);
        }

        GUI.color = previousColor;
    }


    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            interactionDistance
        );
    }
}