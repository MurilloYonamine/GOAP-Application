using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

namespace GOAP.GAME
{
    [RequireComponent(typeof(VideoPlayer), typeof(AudioSource))]
    public sealed class HotelRoomTv : MonoBehaviour
    {
        [SerializeField] private List<VideoClip> videos = new();
        [SerializeField] private Renderer screen;
        [SerializeField, Range(0f, 1f)] private float roomVolume = 0.45f;

        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private readonly List<VideoClip> playableVideos = new();
        private MaterialPropertyBlock screenProperties;
        private VideoPlayer player;
        private AudioSource speakers;
        private CameraManager cameraManager;
        private HotelRoom room;
        private bool requested;
        private bool prepared;
        private bool paused;

        public static float Volume { get; set; } = 1f;

        public bool HasVideo
        {
            get
            {
                foreach (VideoClip video in videos)
                    if (video != null) return true;
                return false;
            }
        }

        private void Awake()
        {
            player = GetComponent<VideoPlayer>();
            speakers = GetComponent<AudioSource>();
            cameraManager = FindFirstObjectByType<CameraManager>();
            room = GetComponentInParent<HotelRoom>();
            speakers.spatialBlend = 0f;
            RefreshAudioFocus();
            screenProperties = new MaterialPropertyBlock();
            player.prepareCompleted += OnPrepared;
            player.loopPointReached += OnEnded;
            player.errorReceived += OnError;
            SetScreen(null);
        }

        private void OnEnable()
        {
            if (cameraManager != null) cameraManager.FocusChanged += RefreshAudioFocus;
            RefreshAudioFocus();
        }

        private void RefreshAudioFocus()
        {
            Transform target = cameraManager != null && cameraManager.isActiveAndEnabled
                ? cameraManager.FocusedTarget
                : null;
            // O vídeo continua rodando fora de foco com o áudio silenciado.
            speakers.mute = room == null || target == null || !target.IsChildOf(room.transform);
        }

        public void PlayRandom()
        {
            Stop();
            playableVideos.Clear();
            foreach (VideoClip video in videos)
                if (video != null) playableVideos.Add(video);
            if (playableVideos.Count == 0) return;

            player.clip = playableVideos[Random.Range(0, playableVideos.Count)];
            player.audioOutputMode = VideoAudioOutputMode.AudioSource;
            ushort tracks = player.clip.audioTrackCount;
            player.controlledAudioTrackCount = (ushort)Mathf.Min(tracks, 1);
            if (tracks > 0) player.SetTargetAudioSource(0, speakers);

            requested = true;
            speakers.volume = Volume * roomVolume;
            player.Prepare();
        }

        public void Stop()
        {
            requested = false;
            prepared = false;
            paused = false;
            if (player != null) player.Stop();
            SetScreen(null);
        }

        private void OnPrepared(VideoPlayer source)
        {
            if (!requested) return;
            prepared = true;
            SetScreen(source.texture);
            paused = Time.timeScale == 0f;
            if (!paused) source.Play();
        }

        private void OnEnded(VideoPlayer source) => Stop();

        private void OnError(VideoPlayer source, string message)
        {
            Stop();
            Debug.LogWarning($"A TV de {transform.parent.name} não conseguiu tocar o vídeo: {message}", this);
        }

        private void Update()
        {
            if (!requested) return;
            speakers.volume = Volume * roomVolume;
            if (!prepared) return;

            bool shouldPause = Time.timeScale == 0f;
            if (shouldPause == paused) return;
            paused = shouldPause;
            if (paused) player.Pause();
            else player.Play();
        }

        private void OnDisable()
        {
            if (cameraManager != null) cameraManager.FocusChanged -= RefreshAudioFocus;
            Stop();
        }

        private void OnDestroy()
        {
            if (player == null) return;
            player.prepareCompleted -= OnPrepared;
            player.loopPointReached -= OnEnded;
            player.errorReceived -= OnError;
        }

        private void SetScreen(Texture frame)
        {
            if (screen == null || screenProperties == null) return;
            screenProperties.Clear();
            if (frame != null) screenProperties.SetTexture(BaseMap, frame);
            screenProperties.SetColor(BaseColor, frame != null ? Color.white : new Color(.04f, .05f, .07f));
            screen.SetPropertyBlock(screenProperties);
        }
    }
}
