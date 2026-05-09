using UnityEngine;

public static class ARPlaceholderTrackFactory
{
    public static GameObject Create()
    {
        var root = new GameObject("Placeholder Track Prototype");

        var basePlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        basePlate.name = "Green Base";
        basePlate.transform.SetParent(root.transform, false);
        basePlate.transform.localPosition = new Vector3(0f, 0.005f, 0f);
        basePlate.transform.localScale = new Vector3(0.6f, 0.01f, 0.4f);
        basePlate.GetComponent<Renderer>().material.color = new Color(0.05f, 0.36f, 0.14f);

        var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
        road.name = "Placeholder Asphalt";
        road.transform.SetParent(root.transform, false);
        road.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        road.transform.localScale = new Vector3(0.45f, 0.01f, 0.25f);
        road.GetComponent<Renderer>().material.color = new Color(0.04f, 0.04f, 0.045f);

        var startLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
        startLine.name = "Start Finish Line";
        startLine.transform.SetParent(root.transform, false);
        startLine.transform.localPosition = new Vector3(-0.17f, 0.03f, 0f);
        startLine.transform.localScale = new Vector3(0.015f, 0.01f, 0.25f);
        startLine.GetComponent<Renderer>().material.color = Color.white;

        return root;
    }
}
