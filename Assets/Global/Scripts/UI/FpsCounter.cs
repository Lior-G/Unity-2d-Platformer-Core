using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Writes the current framerate as "FPS: 160".
/// </summary>
[RequireComponent(typeof(Text))]
[AddComponentMenu("UI/FPS Counter")]
public class FpsCounter : MonoBehaviour
{
    [Tooltip("How often the label refreshes, in seconds.")]
    [SerializeField] private float _updateInterval = 0.3f;

    private Text _text;
    private float _framesAccumulated;
    private int _framesDrawn;
    private float _timeLeft;

    private void Awake()
    {
        _text = GetComponent<Text>();
        _timeLeft = _updateInterval;
        _text.text = "FPS: 0";
    }

    private void Update()
    {
        _framesDrawn++;
        _framesAccumulated += Time.unscaledDeltaTime > 0f ? 1f / Time.unscaledDeltaTime : 0f;
        _timeLeft -= Time.unscaledDeltaTime;

        if (_timeLeft > 0f)
        {
            return;
        }

        int fps = Mathf.RoundToInt(_framesAccumulated / Mathf.Max(_framesDrawn, 1));
        _text.text = "FPS: " + fps;
        _framesDrawn = 0;
        _framesAccumulated = 0f;
        _timeLeft = _updateInterval;
    }
}
