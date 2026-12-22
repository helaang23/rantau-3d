using UnityEngine;

namespace Rantau.UI
{
    /// <summary>Menjaga isi HUD di luar notch dan bar gestur.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        Rect applied;
        Vector2Int screen;

        void OnEnable() => Fit();
        void Update() => Fit();

        void Fit()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            if (Screen.safeArea == applied && size == screen || size.x == 0 || size.y == 0) return;
            applied = Screen.safeArea;
            screen = size;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(applied.xMin / size.x, applied.yMin / size.y);
            rt.anchorMax = new Vector2(applied.xMax / size.x, applied.yMax / size.y);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
