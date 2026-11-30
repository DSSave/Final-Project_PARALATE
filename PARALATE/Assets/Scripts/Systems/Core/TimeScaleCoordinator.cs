using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>รวมคำขอปรับเวลา: priority สูงสุดเป็นผู้กำหนดค่า Time.timeScale.</summary>
public sealed class TimeScaleCoordinator : MonoBehaviour
{
    private struct Request
    {
        public int priority;
        public float scale;
    }

    private static readonly Dictionary<object, Request> requests = new Dictionary<object, Request>();
    private static TimeScaleCoordinator instance;
    private static float defaultFixedDeltaTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        requests.Clear();
        instance = null;
        defaultFixedDeltaTime = 0f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        EnsureExists();
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    public static void Acquire(object owner, int priority, float scale)
    {
        if (owner == null)
            return;

        EnsureExists();
        requests[owner] = new Request { priority = priority, scale = Mathf.Clamp01(scale) };
        Apply();
    }

    public static void Release(object owner)
    {
        if (owner != null && requests.Remove(owner))
            Apply();
    }

    public static void Reset()
    {
        requests.Clear();
        Apply();
    }

    private static void EnsureExists()
    {
        if (instance != null)
            return;

        GameObject go = new GameObject("TimeScaleCoordinator (Auto)") { hideFlags = HideFlags.HideInHierarchy };
        DontDestroyOnLoad(go);
        instance = go.AddComponent<TimeScaleCoordinator>();
        defaultFixedDeltaTime = Time.fixedDeltaTime;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            Reset();
    }

    private void Update()
    {
        bool removed = false;
        List<object> expired = null;

        foreach (KeyValuePair<object, Request> pair in requests)
        {
            if (!(pair.Key is Object unityOwner) || unityOwner != null)
                continue;

            if (expired == null)
                expired = new List<object>();
            expired.Add(pair.Key);
        }

        if (expired == null)
            return;

        for (int i = 0; i < expired.Count; i++)
            removed |= requests.Remove(expired[i]);

        if (removed)
            Apply();
    }

    private static void Apply()
    {
        float scale = 1f;
        int priority = int.MinValue;

        foreach (Request request in requests.Values)
        {
            if (request.priority <= priority)
                continue;

            priority = request.priority;
            scale = request.scale;
        }

        Time.timeScale = scale;
        if (scale > 0f)
            Time.fixedDeltaTime = defaultFixedDeltaTime * scale;
    }
}
