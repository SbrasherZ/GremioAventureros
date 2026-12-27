using UnityEngine;

// Carries a chandelier's rod up to the roof: the modelled hall's is far above the old tie beams its models were made to hang from.
public sealed class HangingChain : MonoBehaviour
{
    const float From = 3.8f, Into = 0.1f, Radius = 0.012f; // metres: inside the model's own rod; into the timber

    Transform rod;
    Vector3 hungAt = Vector3.positiveInfinity;

    void LateUpdate()
    {
        if ((transform.position - hungAt).sqrMagnitude < 1e-6f) return; // the player carries it around while placing it
        hungAt = transform.position;
        float roof = GuildHall.RoofOver(hungAt);
        bool hangs = roof > From;
        if (!rod && hangs)
        {
            var kit = new FurnitureKit(0, FurnitureStyle.FromSeed(0));
            kit.Rod(kit.S.Metal, Vector3.zero, Vector3.up, Radius);
            rod = kit.Build("Cadena").transform;
            rod.SetParent(transform, false);
        }
        if (!rod) return;
        rod.gameObject.SetActive(hangs);
        if (!hangs) return;
        rod.localPosition = Vector3.up * From;
        rod.localScale = new Vector3(1f, roof + Into - From, 1f);
    }
}
