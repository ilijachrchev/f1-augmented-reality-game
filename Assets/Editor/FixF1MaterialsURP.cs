using UnityEngine;
using UnityEditor;

public static class FixF1MaterialsURP
{
    [MenuItem("Tools/F1/Fix F1 Materials For URP")]
    public static void FixMaterials()
    {
        string[] materialGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/F1" });

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");

        if (urpLit == null)
        {
            Debug.LogError("URP Lit shader not found. Make sure your project uses Universal Render Pipeline.");
            return;
        }

        int fixedCount = 0;

        foreach (string guid in materialGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (mat == null)
                continue;

            mat.shader = urpLit;

            string lowerName = mat.name.ToLower();

            if (lowerName.Contains("red"))
            {
                mat.SetColor("_BaseColor", Color.red);
            }
            else if (lowerName.Contains("blue"))
            {
                mat.SetColor("_BaseColor", Color.blue);
            }
            else if (lowerName.Contains("yellow"))
            {
                mat.SetColor("_BaseColor", Color.yellow);
            }
            else if (lowerName.Contains("black") || lowerName.Contains("tire") || lowerName.Contains("tyre") || lowerName.Contains("wheel"))
            {
                mat.SetColor("_BaseColor", Color.black);
            }
            else if (lowerName.Contains("body"))
            {
                mat.SetColor("_BaseColor", Color.red);
            }
            else
            {
                mat.SetColor("_BaseColor", new Color(0.08f, 0.08f, 0.08f));
            }

            EditorUtility.SetDirty(mat);
            fixedCount++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Fixed F1 materials for URP. Materials updated: " + fixedCount);
    }

}