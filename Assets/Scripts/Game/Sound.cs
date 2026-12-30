using UnityEngine;

namespace Match3.Game
{
    public sealed class Sound : MonoBehaviour
    {
        private static Sound instance;
        private AudioSource effects, melody;
        private GameAssets assets;
        private bool on = true;

        public static Sound Create(GameObject host, GameAssets assets)
        {
            instance = host.AddComponent<Sound>();
            instance.assets = assets;
            instance.effects = host.AddComponent<AudioSource>();
            instance.effects.playOnAwake = false;
            instance.melody = host.AddComponent<AudioSource>();
            instance.melody.playOnAwake = false;
            instance.melody.loop = true;
            instance.melody.clip = assets.Sound("music");
            return instance;
        }

        public void Apply(bool sound, bool music)
        {
            on = sound;
            if (music && !melody.isPlaying) melody.Play();
            if (!music && melody.isPlaying) melody.Stop();
        }

        /// <summary>На время рекламы звук игры молчит.</summary>
        public static void Mute(bool mute) { AudioListener.pause = mute; }

        public static void Play(string id)
        {
            if (instance == null || !instance.on || Tweens.Speed < .1f) return;
            var clip = instance.assets.Sound(id);
            if (clip != null) instance.effects.PlayOneShot(clip);
        }

        /// <summary>Чем длиннее цепочка, тем выше нота.</summary>
        public static void Match(int combo) => Play("match" + Mathf.Min(combo, 9));
    }
}
