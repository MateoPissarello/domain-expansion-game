using UnityEngine;

public class TokenVisual : MonoBehaviour
{
    [Header("Modelo 3D del personaje")]
    public GameObject modelPrefab;
    public Texture2D modelTexture;

    [Header("Ajustes de posicion y escala")]
    public Vector3 modelOffset = new Vector3(0f, 0.5f, 0f);
    public Vector3 modelRotation = new Vector3(90f, 180f, 0f);
    public float modelScale = 1.5f;

    private GameObject spawnedModel;

    void Start()
    {
        if (modelPrefab == null) return;

        Transform defaultVisual = transform.Find("Visual");
        if (defaultVisual != null) defaultVisual.gameObject.SetActive(false);

        spawnedModel = Instantiate(modelPrefab, transform);
        spawnedModel.transform.localPosition = modelOffset;
        spawnedModel.transform.localEulerAngles = modelRotation;
        spawnedModel.transform.localScale = Vector3.one * modelScale;

        if (modelTexture != null)
            ApplyTexture(spawnedModel, modelTexture);

        SetLayerRecursive(spawnedModel, LayerMask.NameToLayer("Token"));
    }

    void ApplyTexture(GameObject obj, Texture2D tex)
    {
        foreach (Renderer r in obj.GetComponentsInChildren<Renderer>())
        {
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (mat.shader.name == "Hidden/InternalErrorShader")
                mat = new Material(Shader.Find("HDRP/Lit"));
            mat.mainTexture = tex;
            r.material = mat;
        }
    }

    void SetLayerRecursive(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform)
            SetLayerRecursive(child.gameObject, layer);
    }
}
