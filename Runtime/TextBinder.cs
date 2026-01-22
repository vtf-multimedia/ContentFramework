using TMPro;
using UnityEngine;

namespace ContentFramework
{
    [RequireComponent(typeof(TMP_Text))]
    public class TextBinder : MonoBehaviour
    {
        [Tooltip("The ID key in content.json")]
        [SerializeField] private string contentId;

        private TMP_Text _textComp;

        private void Awake() => _textComp = GetComponent<TMP_Text>();

        private void Start()
        {
            if (ContentManager.Instance != null)
            {
                ContentManager.Instance.OnContentRefreshed += Refresh;
                Refresh();
            }
        }

        private void OnDestroy()
        {
            if (ContentManager.Instance != null)
                ContentManager.Instance.OnContentRefreshed -= Refresh;
        }

        public void Refresh()
        {
            if (_textComp != null)
            {
                _textComp.text = ContentManager.Instance.GetText(contentId);
            }
        }
    }
}