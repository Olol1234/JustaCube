using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// Keeps a crowd of runners on the grid, each with its own colour, speed and lifetime.
// Finished runners go back into a pool and are launched again.
public class UI_GridRunnerField : MonoBehaviour
{
    [SerializeField] private UI_GridBackground grid;
    [SerializeField] private UI_GridRunner runnerPrefab;
    [SerializeField, Min(0)] private int minRunners = 20;
    [SerializeField, Min(0)] private int maxRunners = 30;
    [SerializeField] private Vector2 lifetimeRange = new Vector2(10f, 20f);
    [SerializeField] private Vector2 speedRange = new Vector2(90f, 240f);
    [Tooltip("Seconds between two launches, so they don't all appear at once.")]
    [SerializeField, Min(0f)] private float spawnInterval = 0.15f;
    [SerializeField, Range(0f, 1f)] private float saturation = 0.8f;

    private readonly List<UI_GridRunner> active = new List<UI_GridRunner>();
    private ObjectPool<UI_GridRunner> pool;
    private int target; // how many should be on screen right now
    private float spawnTimer;

    private void Awake()
    {
        pool = new ObjectPool<UI_GridRunner>(
            createFunc: () => Instantiate(runnerPrefab, grid.transform),
            actionOnGet: runner => runner.gameObject.SetActive(true),
            actionOnRelease: runner => runner.gameObject.SetActive(false),
            actionOnDestroy: runner => Destroy(runner.gameObject),
            defaultCapacity: maxRunners);

        RollTarget();
    }

    private void Update()
    {
        if (grid == null || runnerPrefab == null) return;
        if (grid.Columns < 1 || grid.Rows < 1) return; // not built yet

        ReleaseFinished();

        spawnTimer -= Time.unscaledDeltaTime;
        if (active.Count < target && spawnTimer <= 0f)
        {
            Spawn();
            spawnTimer = spawnInterval;
        }
    }

    // Backwards, so removing from the list doesn't skip entries.
    private void ReleaseFinished()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (!active[i].IsDone) continue;

            pool.Release(active[i]);
            active.RemoveAt(i);
            RollTarget();
        }
    }

    private void Spawn()
    {
        UI_GridRunner runner = pool.Get();
        Color color = Color.HSVToRGB(Random.value, saturation, 1f);
        float speed = Random.Range(speedRange.x, speedRange.y);
        float lifetime = Random.Range(lifetimeRange.x, lifetimeRange.y);
        runner.Launch(grid, speed, lifetime, color);
        active.Add(runner);
    }

    // A new target each time one leaves, so the crowd size drifts between min and max.
    private void RollTarget() => target = Random.Range(minRunners, Mathf.Max(minRunners, maxRunners) + 1);
}
