using UnityEngine;

public class HoverOutline : MonoBehaviour
{
    [Header("Outline Box Settings")]
    public Color outlineColor = Color.white;
    public float lineWidth = 0.02f;
    public float padding = 0.01f;
    public bool includeChildren = true;

    private GameObject lineObj;
    private LineRenderer lineRenderer;
    private Material lineMaterial;
    private bool isHighlighted = false;
    private bool initialized = false;

    void Awake()
    {
        EnsureSetup();
        ForceHighlightState(false);
    }

    void Start()
    {
        EnsureSetup();
        ForceHighlightState(false);
    }

    void LateUpdate()
    {
        if (!initialized)
        {
            EnsureSetup();
        }

        if (!isHighlighted)
        {
            if (lineRenderer != null && lineRenderer.enabled)
            {
                lineRenderer.enabled = false;
            }
            if (lineObj != null && lineObj.activeSelf)
            {
                lineObj.SetActive(false);
            }
        }
    }

    void EnsureSetup()
    {
        if (initialized) return;

        // Clean up any stale runtime outline children if re-initializing
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child != null && child.name.EndsWith("_BoundsOutline"))
            {
                Destroy(child.gameObject);
            }
        }

        lineObj = new GameObject(gameObject.name + "_BoundsOutline");
        lineObj.transform.SetParent(transform, false);
        lineObj.transform.localPosition = Vector3.zero;
        lineObj.transform.localRotation = Quaternion.identity;
        lineObj.transform.localScale = Vector3.one;

        lineRenderer = lineObj.AddComponent<LineRenderer>();
        lineRenderer.useWorldSpace = true;
        lineRenderer.loop = false;
        lineRenderer.positionCount = 16;
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lineRenderer.receiveShadows = false;

        Shader unlitShader = Shader.Find("Sprites/Default");
        if (unlitShader != null)
        {
            lineMaterial = new Material(unlitShader);
            lineMaterial.color = outlineColor;
            lineRenderer.sharedMaterial = lineMaterial;
        }

        lineRenderer.enabled = false;
        lineObj.SetActive(false);
        initialized = true;
    }

    void UpdateBoxPoints()
    {
        if (lineRenderer == null) return;

        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        if (lineMaterial != null)
        {
            lineMaterial.color = outlineColor;
        }

        Bounds combinedBounds;
        if (!TryGetColliderBounds(out combinedBounds)) return;

        combinedBounds.Expand(padding * 2f);

        Vector3 min = combinedBounds.min;
        Vector3 max = combinedBounds.max;

        Vector3 p000 = new Vector3(min.x, min.y, min.z);
        Vector3 p100 = new Vector3(max.x, min.y, min.z);
        Vector3 p101 = new Vector3(max.x, min.y, max.z);
        Vector3 p001 = new Vector3(min.x, min.y, max.z);

        Vector3 p010 = new Vector3(min.x, max.y, min.z);
        Vector3 p110 = new Vector3(max.x, max.y, min.z);
        Vector3 p111 = new Vector3(max.x, max.y, max.z);
        Vector3 p011 = new Vector3(min.x, max.y, max.z);

        Vector3[] path = new Vector3[]
        {
            p000, p100, p101, p001, p000,
            p010, p110, p111, p011, p010,
            p110, p100,
            p101, p111,
            p011, p001
        };

        lineRenderer.SetPositions(path);
    }

    bool TryGetColliderBounds(out Bounds result)
    {
        result = new Bounds(transform.position, Vector3.one * 0.2f);
        bool found = false;

        MeshCollider[] meshColliders = includeChildren
            ? GetComponentsInChildren<MeshCollider>()
            : GetComponents<MeshCollider>();

        foreach (MeshCollider mc in meshColliders)
        {
            if (mc == null || !mc.enabled) continue;
            if (!found)
            {
                result = mc.bounds;
                found = true;
            }
            else
            {
                result.Encapsulate(mc.bounds);
            }
        }

        if (!found)
        {
            Collider[] colliders = includeChildren
                ? GetComponentsInChildren<Collider>()
                : GetComponents<Collider>();

            foreach (Collider c in colliders)
            {
                if (c == null || !c.enabled) continue;
                if (!found)
                {
                    result = c.bounds;
                    found = true;
                }
                else
                {
                    result.Encapsulate(c.bounds);
                }
            }
        }

        if (!found)
        {
            Renderer[] renderers = includeChildren
                ? GetComponentsInChildren<Renderer>()
                : GetComponents<Renderer>();

            foreach (Renderer r in renderers)
            {
                if (r == null || r == lineRenderer) continue;
                if (!found)
                {
                    result = r.bounds;
                    found = true;
                }
                else
                {
                    result.Encapsulate(r.bounds);
                }
            }
        }

        return found;
    }

    public void SetHighlighted(bool highlighted)
    {
        EnsureSetup();
        isHighlighted = highlighted;
        ForceHighlightState(highlighted);
    }

    void ForceHighlightState(bool highlighted)
    {
        isHighlighted = highlighted;

        if (highlighted)
        {
            UpdateBoxPoints();
        }

        if (lineObj != null)
        {
            lineObj.SetActive(highlighted);
        }

        if (lineRenderer != null)
        {
            lineRenderer.enabled = highlighted;
        }
    }
}