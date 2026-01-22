using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;
using Cysharp.Threading.Tasks;

namespace ContentFramework
{
    // --- DTOs ---
    public enum ContentType { Text, Image, Audio, Video }

    [Serializable]
    public class ContentItem
    {
        public ContentType type;
        public string value; // Text content OR relative file path
    }

    public class ContentManifest
    {
        public Dictionary<string, ContentItem> resources;
    }

    // --- Manager ---
    public class ContentManager : MonoBehaviour
    {
        public static ContentManager Instance { get; private set; }

        // State
        private Dictionary<string, ContentItem> _contentMap = new Dictionary<string, ContentItem>();
        private string _filePath;
        private FileSystemWatcher _watcher;

        // Events
        public event Action OnContentRefreshed;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _filePath = Path.Combine(Application.streamingAssetsPath, "content.json");

            LoadContent();

#if UNITY_EDITOR || UNITY_STANDALONE
            SetupHotReload();
#endif
        }

        // --- Public API ---

        /// <summary>
        /// Returns the raw text value for a given ID.
        /// </summary>
        public string GetText(string id)
        {
            if (_contentMap.TryGetValue(id, out var item) && item.type == ContentType.Text)
            {
                return item.value;
            }
            return $"<MISSING: {id}>";
        }

        /// <summary>
        /// Returns the relative path for Image or Audio assets.
        /// </summary>
        public string GetPath(string id, ContentType expectedType)
        {
            if (_contentMap.TryGetValue(id, out var item) && item.type == expectedType)
            {
                return item.value;
            }
            Debug.LogWarning($"[ContentManager] ID '{id}' not found or type mismatch (Expected {expectedType}).");
            return null;
        }

        // --- Core Logic ---

        private void LoadContent()
        {
            if (!File.Exists(_filePath))
            {
                Debug.LogError($"[ContentManager] File not found at: {_filePath}");
                return;
            }

            try
            {
                // FileShare.ReadWrite is crucial for hot-reloading while the file is open in an editor
                using (var stream = File.Open(_filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new StreamReader(stream))
                {
                    var json = reader.ReadToEnd();
                    var manifest = JsonConvert.DeserializeObject<ContentManifest>(json);

                    if (manifest?.resources != null)
                    {
                        _contentMap = manifest.resources;
                        Debug.Log($"<color=cyan>[ContentManager]</color> Loaded {_contentMap.Count} items.");
                    }
                }

                // Notify Binders
                OnContentRefreshed?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogError($"[ContentManager] Parse Error: {e.Message}");
            }
        }

        private void SetupHotReload()
        {
            _watcher = new FileSystemWatcher(Application.streamingAssetsPath, "content.json");
            _watcher.NotifyFilter = NotifyFilters.LastWrite;

            _watcher.Changed += (s, e) =>
            {
                // Debounce to prevent duplicate events from editors
                UniTask.Void(async () => {
                    await UniTask.Delay(200);
                    await UniTask.SwitchToMainThread();
                    LoadContent();
                });
            };

            _watcher.EnableRaisingEvents = true;
        }

        private void OnDestroy() => _watcher?.Dispose();
    }
}