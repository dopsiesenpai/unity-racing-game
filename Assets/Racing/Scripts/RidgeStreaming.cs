using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class RidgeStreaming : MonoBehaviour
{
    [SerializeField] private Rigidbody player;
    [SerializeField] private RaceRoute route;
    [SerializeField] private string[] sectorPaths;

    private AsyncOperation operation;
    private float nextUpdate;
    private float stationarySince;
    private int unloadedSinceCleanup;

    public static int SectorOfSample(int sample, int samples, int sectors)
    {
        int shifted = (sample + samples / (sectors * 2)) % samples;
        return shifted * sectors / samples;
    }

    private void Start()
    {
        if (gameObject.scene.name == "R33Ridge" || gameObject.scene.name == "R33Ridge White")
            gameObject.AddComponent<RidgeForest>();
        nextUpdate = Time.unscaledTime + .45f;
        stationarySince = Time.unscaledTime;
    }

    private void Update()
    {
        if (operation != null && !operation.isDone || Time.unscaledTime < nextUpdate)
            return;
        operation = null;
        nextUpdate = Time.unscaledTime + .18f;

        int samples = route.Center.Length;
        int sample = route.Nearest(player.position);
        int sectors = sectorPaths.Length;
        int current = SectorOfSample(sample, samples, sectors);
        Vector3 courseDirection = route.Center[(sample + 2) % samples] - route.Center[(sample + samples - 2) % samples];
        int direction = Vector3.Dot(player.linearVelocity, courseDirection) < -.3f ? -1 : 1;
        int ahead = (current + direction + sectors) % sectors;
        int behind = (current - direction + sectors) % sectors;

        if (player.linearVelocity.sqrMagnitude > 1)
            stationarySince = Time.unscaledTime;
        if (LoadIfNeeded(current) || LoadIfNeeded(ahead) || LoadIfNeeded(behind))
            return;

        for (int index = 1; index < sectors; index++)
        {
            if (index == current || index == ahead || index == behind)
                continue;

            Scene scene = SceneManager.GetSceneByPath(sectorPaths[index]);
            if (!scene.isLoaded)
                continue;

            operation = SceneManager.UnloadSceneAsync(scene);
            unloadedSinceCleanup++;
            return;
        }

        // Reclaim unloaded sector assets during a stop so the cleanup does not interrupt a lap.
        if (unloadedSinceCleanup >= 4 && Time.unscaledTime - stationarySince > 2f)
        {
            unloadedSinceCleanup = 0;
            operation = Resources.UnloadUnusedAssets();
        }
    }

    private bool LoadIfNeeded(int sector)
    {
        if (sector == 0 || SceneManager.GetSceneByPath(sectorPaths[sector]).isLoaded)
            return false;

        operation = SceneManager.LoadSceneAsync(sectorPaths[sector], LoadSceneMode.Additive);
        return true;
    }
}
