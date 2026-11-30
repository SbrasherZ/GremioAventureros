using UnityEngine;

// On the root of a weapon assembled from the Blender parts (WeaponModel.Pieces.cs): its meshes are shared by every copy of the
// same weapon and are freed with the last of them. Its model is already one mesh: nothing to flatten.
public class WeaponMeshLease : MonoBehaviour
{
    internal WeaponModel.Assembled Assembled;

    void OnDestroy() => WeaponModel.Release(Assembled);
}
