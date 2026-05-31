using UnityEngine;

public class CrowdMaterialFixer : MonoBehaviour
{
    public Material crowdMaterial;

    private void Awake()
    {
        ApplyCrowdMaterialToChildren();
    }

    private void Start()
    {
        ApplyCrowdMaterialToChildren();
    }

    [ContextMenu("Apply Crowd Material To Children")]
    public void ApplyCrowdMaterialToChildren()
    {
        if (crowdMaterial == null)
        {
            Debug.LogWarning("Crowd material is missing.");
            return;
        }

        MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>(true);

        foreach (MeshRenderer renderer in renderers)
        {
            Material[] materials = renderer.sharedMaterials;

            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = crowdMaterial;
            }

            renderer.sharedMaterials = materials;
        }

        Debug.Log("Crowd material applied to " + renderers.Length + " mesh renderers.");
    }

}