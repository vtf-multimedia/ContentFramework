using UnityEngine;
using UnityEngine.Networking;
using Cysharp.Threading.Tasks;
using System.IO;
using System.Threading; // Required for CancellationToken

namespace ContentFramework
{
    [RequireComponent(typeof(AudioSource))]
    public class AudioBinder : MonoBehaviour
    {
        [SerializeField] private string contentId;
        [SerializeField] private bool playOnLoad = false;
        [SerializeField] private bool loop = false;

        private AudioSource _audioSource;
        private CancellationTokenSource _cts;

        private void Awake() => _audioSource = GetComponent<AudioSource>();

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
            // 1. Clean up event subscription
            if (ContentManager.Instance != null)
                ContentManager.Instance.OnContentRefreshed -= Refresh;

            // 2. Cancel any pending downloads
            CancelPendingLoad();

            // 3. Unload the actual audio data from memory
            UnloadCurrentClip();
        }

        public void Refresh()
        {
            string relativePath = ContentManager.Instance.GetPath(contentId, ContentType.Audio);
            
            // If path is empty, we might want to stop playing
            if (string.IsNullOrEmpty(relativePath)) return;

            // Cancel previous load if one is still running (Hot Reload spam protection)
            CancelPendingLoad();

            _cts = new CancellationTokenSource();
            LoadAudio(relativePath, _cts.Token).Forget();
        }

        private async UniTaskVoid LoadAudio(string relativePath, CancellationToken token)
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, relativePath);

            // Auto-detect type
            AudioType audioType = AudioType.WAV;
            if (relativePath.EndsWith(".mp3")) audioType = AudioType.MPEG;
            else if (relativePath.EndsWith(".ogg")) audioType = AudioType.OGGVORBIS;

            using (UnityWebRequest uwr = UnityWebRequestMultimedia.GetAudioClip(fullPath, audioType))
            {
                try
                {
                    // Pass token to allow cancellation
                    await uwr.SendWebRequest().ToUniTask(cancellationToken: token);
                }
                catch (System.OperationCanceledException) 
                { 
                    // Download was cancelled, exit gracefully
                    return; 
                }

                if (uwr.result == UnityWebRequest.Result.Success)
                {
                    // CRITICAL: Destroy the OLD clip before assigning the NEW one
                    UnloadCurrentClip();

                    AudioClip clip = DownloadHandlerAudioClip.GetContent(uwr);
                    clip.name = relativePath.Substring(relativePath.LastIndexOf('/') + 1);
                    
                    _audioSource.clip = clip;
                    _audioSource.loop = loop;

                    if (playOnLoad && !_audioSource.isPlaying)
                        _audioSource.Play();
                }
                else
                {
                    Debug.LogError($"[AudioBinder] Failed to load: {fullPath} ({uwr.error})");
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

        private void UnloadCurrentClip()
        {
            if (_audioSource.clip != null)
            {
                // Stop playing first
                _audioSource.Stop();
                
                // Destroy the asset to free RAM immediately
                Destroy(_audioSource.clip);
                _audioSource.clip = null;
            }
        }
    }
}