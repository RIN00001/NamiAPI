using UnityEngine;

/// <summary>Changes environment sprites by water status; assign your own artwork later.</summary>
public class EnvironmentManager : MonoBehaviour
{
    [SerializeField] public ResourceManager resources;
    [SerializeField] public SpriteRenderer environmentRenderer;
    [SerializeField] public Sprite healthySprite;
    [SerializeField] public Sprite drySprite;
    [SerializeField] public Sprite droughtSprite;
    [Range(0, 100)] [SerializeField] public int dryThreshold = 60;
    [Range(0, 100)] [SerializeField] public int droughtThreshold = 25;

    private void Awake()
    {
        if (resources == null) resources = FindFirstObjectByType<ResourceManager>();
    }
    private void OnEnable()
    {
        if (resources != null) resources.StatsChanged += OnStatsChanged;
    }
    private void Start() { Refresh(); }
    private void OnDisable()
    {
        if (resources != null) resources.StatsChanged -= OnStatsChanged;
    }
    private void OnStatsChanged(ResourceSnapshot stats) { Refresh(); }
    public void Refresh()
    {
        if (resources == null || environmentRenderer == null) return;
        Sprite next = resources.Water <= droughtThreshold ? droughtSprite :
                      resources.Water <= dryThreshold ? drySprite : healthySprite;
        if (next != null) environmentRenderer.sprite = next;
    }
}
