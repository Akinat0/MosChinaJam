using UnityEngine;

namespace TradeSim.Audio
{
    public class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        AudioSource _sfx;
        AudioSource _music;
        AudioClip _button;
        AudioClip _messageSent;
        AudioClip _messageArrived;
        AudioClip _dragStart;
        AudioClip _dragEnd;
        AudioClip _placed;
        AudioClip _exchange;
        AudioClip _levelEnd;
        AudioClip _musicClip;

        public static void Ensure()
        {
            if (Instance != null)
                return;
            var go = new GameObject(nameof(GameAudio));
            DontDestroyOnLoad(go);
            go.AddComponent<GameAudio>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _sfx.spatialBlend = 0f;

            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.spatialBlend = 0f;

            _button = Resources.Load<AudioClip>("SFX/button");
            _messageSent = Resources.Load<AudioClip>("SFX/message_sent");
            _messageArrived = Resources.Load<AudioClip>("SFX/message_arrived");
            _dragStart = Resources.Load<AudioClip>("SFX/drag_start");
            _dragEnd = Resources.Load<AudioClip>("SFX/drag_end");
            _placed = Resources.Load<AudioClip>("SFX/placed");
            _exchange = Resources.Load<AudioClip>("SFX/exchange");
            _levelEnd = Resources.Load<AudioClip>("SFX/level_end");
            _musicClip = Resources.Load<AudioClip>("SFX/music");
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public static void PlayButton() => PlaySfx(Instance?._button);
        public static void PlayMessageSent() => PlaySfx(Instance?._messageSent);
        public static void PlayMessageArrived() => PlaySfx(Instance?._messageArrived);
        public static void PlayDragStart() => PlaySfx(Instance?._dragStart);
        public static void PlayDragEnd() => PlaySfx(Instance?._dragEnd);
        public static void PlayPlaced() => PlaySfx(Instance?._placed);
        public static void PlayExchange() => PlaySfx(Instance?._exchange);
        public static void PlayLevelEnd() => PlaySfx(Instance?._levelEnd);

        public static void PlayMusic()
        {
            Ensure();
            if (Instance == null || Instance._musicClip == null || Instance._music == null)
                return;
            if (Instance._music.isPlaying && Instance._music.clip == Instance._musicClip)
                return;
            Instance._music.clip = Instance._musicClip;
            Instance._music.Play();
        }

        static void PlaySfx(AudioClip clip)
        {
            Ensure();
            if (Instance == null || clip == null || Instance._sfx == null)
                return;
            Instance._sfx.PlayOneShot(clip);
        }
    }
}
