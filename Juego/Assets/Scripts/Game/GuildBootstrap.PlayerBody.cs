using UnityEngine;
using UnityEngine.InputSystem;

// The player's own body, as made in the character creator, and the V key that swaps first person for a camera behind it.
// The camera only moves back in LateUpdate and returns to the eye at the start of the next Update, so every look ray,
// interaction and reach check of the game still runs from the eye.
public partial class GuildBootstrap
{
    const float ThirdPersonDistance = 2.6f; // metres behind the eye
    const float ThirdPersonLift = 0.3f;     // metres above the eye
    const float ThirdPersonWallGap = 0.2f;  // kept between the camera and a wall behind it
    static readonly Vector3 EyeLocal = new Vector3(0, 0.7f, 0); // as Start places the camera

    AdventurerFigure playerFigure;
    bool thirdPerson;

    // Rebuilt whenever the look changes: on load and when a character is created. No look yet: no body, first person only.
    void SpawnPlayerBody()
    {
        if (playerFigure) Destroy(playerFigure.gameObject);
        playerFigure = null;
        var look = guild.PlayerLook;
        if (look == null || !player) { thirdPerson = false; return; }
        var root = new GameObject("CuerpoJefe").transform;
        root.SetParent(player.transform, false); // the figure hangs 1 m below its root, as the CharacterController's centre sits
        playerFigure = AdventurerFigure.CreatePlayer(root, Attire.Worker, look,
            PaletteAt(SkinPalette, look.Get("skin_color")),
            PaletteAt(HairPalette, look.Get("hair_color")),
            PaletteAt(EyePalette, look.Get("eye_color")));
        playerFigure.FaceWhileWalking = true; // steps sideways and back while facing where the player looks
        playerFigure.Show(thirdPerson);
    }

    void PlayerViewKeys(Keyboard keyboard)
    {
        if (!keyboard.vKey.wasPressedThisFrame || !playerFigure) return;
        thirdPerson = !thirdPerson;
        playerFigure.Show(thirdPerson);
    }

    void RestoreEyeCamera()
    {
        if (cam) cam.localPosition = EyeLocal;
    }

    void LateUpdate()
    {
        if (!playerFigure || !cam) return;
        playerFigure.Tick(Time.deltaTime, player.transform.position + player.transform.forward * 2f, false);
        if (!thirdPerson) return;
        Vector3 eye = player.transform.TransformPoint(EyeLocal) + Vector3.up * ThirdPersonLift;
        float distance = ThirdPersonDistance;
        // The ray starts inside the player's own capsule, which a raycast does not hit.
        if (Physics.Raycast(eye, -cam.forward, out var hit, ThirdPersonDistance, ~0, QueryTriggerInteraction.Ignore))
            distance = Mathf.Max(0f, hit.distance - ThirdPersonWallGap);
        cam.position = eye - cam.forward * distance;
    }
}
