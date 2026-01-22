using UnityEngine;
using UnityEngine.Video;
using System.IO;

namespace ContentFramework
{
    [RequireComponent(typeof(VideoPlayer))]
    public class VideoBinder : MonoBehaviour
    {
        [SerializeField] private string contentId;
        [SerializeField] private bool playOnLoad = true;
        [SerializeField] private bool loop = true;

        private VideoPlayer _videoPlayer;

        private void Awake()
        {
            _videoPlayer = GetComponent<VideoPlayer>();
            _videoPlayer.playOnAwake = false; // We control this manually
            _videoPlayer.isLooping = loop;
            
            // Render to Near Plane (standard for UI videos) or Texture depending on your setup
            // _videoPlayer.renderMode = VideoRenderMode.CameraNearPlane; 
        }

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
            string relativePath = ContentManager.Instance.GetPath(contentId, ContentType.Video);
            
            if (string.IsNullOrEmpty(relativePath))
            {
                _videoPlayer.Stop();
                return;
            }

            string fullPath = Path.Combine(Application.streamingAssetsPath, relativePath);

            // VideoPlayer handles file I/O internally, so we just pass the path.
            // On Android/WebGL, explicit 'file://' prefix might be safer, but Path.Combine usually works.
            _videoPlayer.url = fullPath;
            
            if (playOnLoad)
            {
                _videoPlayer.Play();
            }
        }
    }
}