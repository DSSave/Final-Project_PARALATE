using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// จอดำ Fade + หน้า Loading ใช้ตอนเปลี่ยน Scene และวาร์ป (เวลาแบบ unscaled ใช้ได้ตอนเกม Pause)
/// สคริปต์นี้ = การทำงาน ส่วนหน้าตาอยู่ที่ SceneFaderView (Prefab Resources/UI/SceneFader ปรับใน Editor ได้ทั้งหมด)
/// ไม่ต้องวางใน Scene: สร้างเองตอนเริ่มเกมแล้วอยู่ข้าม Scene
/// </summary>
[RequireComponent(typeof(SceneFaderView))]
public class SceneFader : MonoBehaviour
{
    public static SceneFader Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null)
            return;

        SceneFaderView view = UIPrefabs.Spawn(SceneFaderView.PrefabName, SceneFaderView.BuildDefault);
        if (view.GetComponent<SceneFader>() == null)
            view.gameObject.AddComponent<SceneFader>();
    }

    private SceneFaderView view;
    private bool wasPreviewing;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        view = GetComponent<SceneFaderView>();
        SetAlpha(0f);

        SceneManager.sceneLoaded += OnSceneLoadedRecover;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoadedRecover;
            Instance = null;
        }
    }

    // กันจอดำค้าง: ถ้าโหลด Scene เสร็จแล้วแต่จอยังดำและไม่มี LevelManager ทำงานอยู่ (เช่น ถูกทำลายตอนเปลี่ยน Scene)
    // จะเปิดจอให้เองหลังรอ 3 วินาที
    private void OnSceneLoadedRecover(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Additive)
            StartCoroutine(RecoverIfStuck());
    }

    private IEnumerator RecoverIfStuck()
    {
        yield return new WaitForSecondsRealtime(3f);

        if (!view.previewLoading && view.group.alpha > 0.99f && !LevelManager.IsTransitionRunning)
        {
            Debug.LogWarning("SceneFader: จอดำค้างโดยไม่มีการเปลี่ยน Scene ที่ทำงานอยู่ จึงเปิดจอให้อัตโนมัติ");
            yield return Fade(0f, 0.4f);
        }
    }

    private void Update()
    {
        if (view.previewLoading || wasPreviewing)
            ApplyPreview();

        // จุด ... วิ่งต่อท้ายข้อความ (ใช้เวลา unscaled)
        if (view.animateDots && view.loadingLabel != null && view.loadingLabel.isActiveAndEnabled)
        {
            int dots = (int)(Time.unscaledTime * view.dotsPerSecond) % 4;
            view.loadingLabel.text = view.loadingMessage + new string('.', dots);
        }
    }

    private void ApplyPreview()
    {
        if (view.previewLoading)
        {
            SetAlpha(1f);
            SetLoadingVisible(true);
            SetProgress(view.previewProgress);
        }
        else if (wasPreviewing)
        {
            SetAlpha(0f);
        }

        wasPreviewing = view.previewLoading;
    }

    public IEnumerator FadeOut(float duration)
    {
        return Fade(1f, duration);
    }

    public IEnumerator FadeIn(float duration)
    {
        return Fade(0f, duration);
    }

    private IEnumerator Fade(float target, float duration)
    {
        float start = view.group.alpha;

        if (duration <= 0f)
        {
            SetAlpha(target);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }

        SetAlpha(target);
    }

    /// <summary>โหลด Scene แบบ Async พร้อมหลอด Loading (เรียกตอนจอดำสนิทแล้ว)</summary>
    public IEnumerator LoadSceneRoutine(string sceneName, float minLoadingTime)
    {
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        if (operation == null)
            yield break; // ชื่อ Scene ไม่ถูกต้อง/ไม่อยู่ใน Build Settings (Unity แจ้ง error ให้แล้ว)

        operation.allowSceneActivation = false;
        SetLoadingVisible(true);
        SetProgress(0f);

        float elapsed = 0f;

        // progress หยุดที่ 0.9 จนกว่าจะอนุญาตให้เปลี่ยน Scene
        while (operation.progress < 0.9f || elapsed < minLoadingTime)
        {
            elapsed += Time.unscaledDeltaTime;
            SetProgress(Mathf.Clamp01(operation.progress / 0.9f));
            yield return null;
        }

        SetProgress(1f);
        operation.allowSceneActivation = true;

        while (!operation.isDone)
            yield return null;

        SetLoadingVisible(false);
    }

    public void SetLoadingVisible(bool visible)
    {
        if (view.loadingRoot == null)
            return;

        if (visible && !view.loadingRoot.activeSelf && view.loadingLabel != null)
            view.loadingLabel.text = view.loadingMessage;

        view.loadingRoot.SetActive(visible);
    }

    private void SetProgress(float value)
    {
        Image fill = view.progressFill;
        if (fill == null)
            return;

        // Image แบบ Filled ใช้ Fill Amount (เช่นวงกลมหมุน) แบบอื่นยืดตาม Anchor
        if (fill.type == Image.Type.Filled)
            fill.fillAmount = Mathf.Clamp01(value);
        else
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value), fill.rectTransform.anchorMax.y);
    }

    private void SetAlpha(float alpha)
    {
        view.group.alpha = alpha;
        view.group.blocksRaycasts = alpha > 0.001f; // จอดำบังอยู่ = กันคลิกปุ่มข้างใต้

        if (alpha <= 0.001f)
            SetLoadingVisible(false);
    }
}
