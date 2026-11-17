using System.Collections.Generic;
using UnityEngine;

// Frees the meshes generated for one piece when it goes: build-mode previews are remade on every re-roll.
public class OwnedMeshes : MonoBehaviour
{
    public readonly List<Mesh> Meshes = new List<Mesh>();

    void OnDestroy()
    {
        foreach (var m in Meshes) if (m) Destroy(m);
    }
}
