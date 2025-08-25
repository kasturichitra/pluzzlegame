using System.Collections;
using UnityEngine;

public class M3Animation : MonoBehaviour
{
    static M3Animation instance = null;

    [SerializeField] MergeAnimVariables _Merge;
    [SerializeField] FillAnimVariables _Fill;

    public static M3Animation Instance
    {
        get => instance;
        private set
        {
            if (instance == null)
            {
                instance = value;
                DontDestroyOnLoad(value.gameObject);
            }
            else if (instance != value)
                Destroy(value.gameObject);
        }
    }

    void Awake()
    {
        Instance = this;
    }

    // Animate merge by moving all objs to the anchor (objs[0]) while scaling, then pop the newObj
    public Coroutine AnimateMergeFollow(GameObject[] objs, GameObject newObj, System.Action InMid = null, System.Action OnComplete = null)
    {
        return StartCoroutine(Co_AnimateMergeFollow(objs, newObj, InMid, OnComplete));
    }

    IEnumerator Co_AnimateMergeFollow(GameObject[] objs, GameObject newObj, System.Action InMid = null, System.Action OnComplete = null)
    {
        if (objs == null || objs.Length == 0 || newObj == null) yield break;

        newObj.SetActive(false);

        // Run all movers concurrently
        int movers = objs.Length;
        int finished = 0;
        float percentageTotalTime = _Merge.moveTime * objs.Length * _Merge.percentMid;
        float timer = 0;

        for (int i = 0; i < objs.Length; i++)
        {
            StartCoroutine(Co_MoveAndScaleTowardAnchor(
                objs[i].transform,
                () => objs[0].transform.position,
                _Merge.moveTime * i,
                _Merge.mergableScale,
                _Merge.moveEase,
                _Merge.scaleEase,
                () => finished++
            ));
        }

        while (timer < percentageTotalTime) { timer += Time.deltaTime; yield return null; }

        InMid?.Invoke();

        // Wait for all to complete
        while (finished < movers) yield return null;

        // Activate the new object at the current anchor position
        newObj.transform.position = objs[0].transform.position;
        newObj.SetActive(true);

        // // Deactivate old objects
        // for (int i = 0; i < objs.Length; i++)
        //     objs[i].SetActive(false);

        // Punch/bounce scale
        yield return StartCoroutine(Co_PunchScale(newObj.transform, _Merge.bounceScale, _Merge.bounceTime));

        OnComplete?.Invoke();
    }

    // Fill animation: arc jump from item to container that keeps following moving container
    public Coroutine AnimateFillFollow(GameObject item, GameObject container, System.Action OnComplete = null)
    {
        return StartCoroutine(Co_AnimateFillFollow(item, container, OnComplete));
    }

    IEnumerator Co_AnimateFillFollow(GameObject item, GameObject container, System.Action OnComplete)
    {
        if (item == null || container == null) yield break;

        Vector3 start = item.transform.position;
        float duration = Mathf.Max(_Fill.time, 0.0001f);
        float t = 0f;

        while (t < duration)
        {
            float u = t / duration;
            u = GetEase(u, _Fill.ease);

            Vector3 end = container.transform.position;

            Vector3 pos = Vector3.Lerp(start, end, u);
            float arc = 4f * _Fill.height * u * (1f - u);
            pos.y = Mathf.Lerp(start.y, end.y, u) + arc;

            item.transform.position = pos;

            t += Time.deltaTime;
            yield return null;
        }

        // Snap to final container position
        item.transform.position = container.transform.position;

        // Hide item and punch container
        item.SetActive(false);
        yield return StartCoroutine(Co_PunchScale(container.transform, _Fill.bounceScale, _Fill.bounceTime));

        OnComplete?.Invoke();
    }

    // Move toward a dynamic anchor getter while scaling relatively, both over duration
    IEnumerator Co_MoveAndScaleTowardAnchor(
        Transform tr,
        System.Func<Vector3> anchorGetter,
        float duration,
        Vector3 relativeScale,
        Ease moveEase,
        Ease scaleEase,
        System.Action onDone)
    {
        if (tr == null || anchorGetter == null)
        {
            onDone?.Invoke();
            yield break;
        }

        float t = 0f;
        Vector3 startPos = tr.position;
        Vector3 startScale = tr.localScale;
        Vector3 endScale = startScale + relativeScale;

        while (t < duration)
        {
            float u = t / duration;
            float um = GetEase(u, moveEase);
            float us = GetEase(u, scaleEase);

            Vector3 target = anchorGetter();
            tr.position = Vector3.Lerp(startPos, target, um);
            tr.localScale = Vector3.LerpUnclamped(startScale, endScale, us);

            t += Time.deltaTime;
            yield return null;
        }

        // Final snap
        tr.position = anchorGetter();
        tr.localScale = startScale + relativeScale;
        tr.gameObject.SetActive(false);

        onDone?.Invoke();
    }

    // Punch scale: scale to start+delta and back with a smooth impulse
    IEnumerator Co_PunchScale(Transform tr, Vector3 relativePunch, float time)
    {
        if (tr == null || time <= 0f) yield break;

        Vector3 baseScale = tr.localScale;
        float half = time * 0.5f;
        float t = 0f;

        // Out (to base + punch)
        while (t < half)
        {
            float u = t / half;
            u = SmoothOut(u);
            tr.localScale = Vector3.LerpUnclamped(baseScale, baseScale + relativePunch, u);
            t += Time.deltaTime;
            yield return null;
        }
        tr.localScale = baseScale + relativePunch;

        // Back to base
        t = 0f;
        while (t < half)
        {
            float u = t / half;
            u = SmoothIn(u);
            tr.localScale = Vector3.LerpUnclamped(baseScale + relativePunch, baseScale, u);
            t += Time.deltaTime;
            yield return null;
        }
        tr.localScale = baseScale;
    }

    // Easing helpers
    float GetEase(float x, Ease e)
    {
        switch (e)
        {
            case Ease.Linear: return x;
            case Ease.InSine: return 1f - Mathf.Cos((x * Mathf.PI) / 2f);
            case Ease.OutSine: return Mathf.Sin((x * Mathf.PI) / 2f);
            case Ease.InOutSine: return -(Mathf.Cos(Mathf.PI * x) - 1f) / 2f;
            case Ease.InQuad: return x * x;
            case Ease.OutQuad: return 1f - (1f - x) * (1f - x);
            case Ease.InOutQuad: return x < 0.5f ? 2f * x * x : 1f - Mathf.Pow(-2f * x + 2f, 2f) / 2f;
            case Ease.InCubic: return x * x * x;
            case Ease.OutCubic: return 1f - Mathf.Pow(1f - x, 3f);
            case Ease.InOutCubic: return x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f;
            case Ease.InQuart: return x * x * x * x;
            case Ease.OutQuart: return 1f - Mathf.Pow(1f - x, 4f);
            case Ease.InOutQuart: return x < 0.5f ? 8f * x * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 4f) / 2f;
            case Ease.InQuint: return x * x * x * x * x;
            case Ease.OutQuint: return 1f - Mathf.Pow(1f - x, 5f);
            case Ease.InOutQuint: return x < 0.5f ? 16f * x * x * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 5f) / 2f;
            case Ease.InExpo: return x == 0f ? 0f : Mathf.Pow(2f, 10f * x - 10f);
            case Ease.OutExpo: return x == 1f ? 1f : 1f - Mathf.Pow(2f, -10f * x);
            case Ease.InOutExpo:
                if (x == 0f) return 0f;
                if (x == 1f) return 1f;
                return x < 0.5f ? Mathf.Pow(2f, 20f * x - 10f) / 2f : (2f - Mathf.Pow(2f, -20f * x + 10f)) / 2f;
            case Ease.InCirc: return 1f - Mathf.Sqrt(1f - Mathf.Pow(x, 2f));
            case Ease.OutCirc: return Mathf.Sqrt(1f - Mathf.Pow(x - 1f, 2f));
            case Ease.InOutCirc:
                return x < 0.5f
                    ? (1f - Mathf.Sqrt(1f - Mathf.Pow(2f * x, 2f))) / 2f
                    : (Mathf.Sqrt(1f - Mathf.Pow(-2f * x + 2f, 2f)) + 1f) / 2f;
            default: return x;
        }
    }

    float SmoothOut(float x) => 1f - (1f - x) * (1f - x);
    float SmoothIn(float x) => x * x;

    [System.Serializable]
    public struct MergeAnimVariables
    {
        public float moveTime;
        public float bounceTime;
        public Vector3 mergableScale;
        public Vector3 bounceScale;
        public Ease moveEase;
        public Ease scaleEase;
        [Range(0, 1)] public float percentMid;
    }

    [System.Serializable]
    public struct FillAnimVariables
    {
        public float time;
        public float height;
        public float bounceTime;
        public Vector3 bounceScale;
        public Ease ease;
    }

    public enum Ease
    {
        Linear,
        InSine, OutSine, InOutSine,
        InQuad, OutQuad, InOutQuad,
        InCubic, OutCubic, InOutCubic,
        InQuart, OutQuart, InOutQuart,
        InQuint, OutQuint, InOutQuint,
        InExpo, OutExpo, InOutExpo,
        InCirc, OutCirc, InOutCirc
    }
}
