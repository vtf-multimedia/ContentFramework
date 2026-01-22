using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using Cysharp.Threading.Tasks;
using System.IO;
using System.Threading;

namespace ContentFramework
{
    [RequireComponent(typeof(RawImage))]
    public class ImageBinder : MonoBehaviour
    {
        [SerializeField] private string contentId;
        
        private RawImage _imageComp;
        private CancellationTokenSource _cts;
        private Texture2D _createdTexture; // Track what we created to avoid destroying default assets

        private void Awake() => _imageComp = GetComponent<RawImage>();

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

            CancelPendingLoad();
            UnloadCurrentTexture();
        }

        public void Refresh()
        {
            string relativePath = ContentManager.Instance.GetPath(contentId, ContentType.Image);
            if (string.IsNullOrEmpty(relativePath)) return;

            CancelPendingLoad();
            
            _cts = new CancellationTokenSource();
            LoadTexture(relativePath, _cts.Token).Forget();
        }

        private async UniTaskVoid LoadTexture(string relativePath, CancellationToken token)
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, relativePath);

            using (UnityWebRequest uwr = UnityWebRequestTexture.GetTexture(fullPath))
            {
                try
                {
                    await uwr.SendWebRequest().ToUniTask(cancellationToken: token);
                }
                catch (System.OperationCanceledException) { return; }

                if (uwr.result == UnityWebRequest.Result.Success)
                {
                    // Clean up OLD texture before assigning NEW one
                    UnloadCurrentTexture();

                    _createdTexture = DownloadHandlerTexture.GetContent(uwr);
                    _createdTexture.name = relativePath; // Helpful for Memory Profiler
                    
                    _imageComp.texture = _createdTexture;
                    _imageComp.color = Color.white;
                }
                else
                {
                    Debug.LogError($"[ImageBinder] Failed to load: {fullPath}");
                }
            }
        }

        private void CancelPendingLoad()
        {
            if (_cts != null)
            {
                _cts.Cancel();
                _cts.Dispose();
                _cts = null;
            }
        }

        private void UnloadCurrentTexture()
        {
            // Only destroy the texture if WE created it.
            // This prevents destroying a default "placeholder" texture assigned in the Inspector.
            if (_createdTexture != null)
            {
                if (_imageComp.texture == _createdTexture)
                    _imageComp.texture = null;

                Destroy(_createdTexture);
                _createdTexture = null;
            }
        }
    }
}