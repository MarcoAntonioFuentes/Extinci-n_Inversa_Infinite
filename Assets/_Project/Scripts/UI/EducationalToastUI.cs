using System.Collections;
using UnityEngine;
using TMPro;
using ExtincionInversa.Ecosystem;

namespace ExtincionInversa.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public class EducationalToastUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI messageText;
        [SerializeField] private float displayDuration = 4f;
        [SerializeField] private float fadeDuration = 0.5f;

        private CanvasGroup _canvasGroup;
        private Coroutine _activeRoutine;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _canvasGroup.alpha = 0f;
        }

        private void OnEnable()
        {
            EducationalMessageTrigger.OnMessage += HandleMessage;
        }

        private void OnDisable()
        {
            EducationalMessageTrigger.OnMessage -= HandleMessage;
        }

        private void HandleMessage(string message)
        {
            if (messageText != null)
            {
                messageText.text = message;
            }

            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
            }

            _activeRoutine = StartCoroutine(ShowAndHideRoutine());
        }

        private IEnumerator ShowAndHideRoutine()
        {
            yield return Fade(1f, fadeDuration);
            yield return new WaitForSeconds(displayDuration);
            yield return Fade(0f, fadeDuration);
        }

        private IEnumerator Fade(float targetAlpha, float duration)
        {
            float startAlpha = _canvasGroup.alpha;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                _canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
                yield return null;
            }

            _canvasGroup.alpha = targetAlpha;
        }
    }
}