using System.Collections.Generic;
using UnityEngine;

namespace ManagerOnDuty
{
    public class Sfx : MonoBehaviour
    {
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource voice, music;

        public bool Muted { get => AudioListener.volume == 0; set { AudioListener.volume = value ? 0 : 1; PlayerPrefs.SetInt("muted", value ? 1 : 0); } }

        void Awake()
        {
            voice = gameObject.AddComponent<AudioSource>(); music = gameObject.AddComponent<AudioSource>();
            music.clip = Clip("music"); music.loop = true; music.volume = .55f; music.Play();
            Muted = PlayerPrefs.GetInt("muted", 0) == 1;
        }

        AudioClip Clip(string name)
        {
            if (clips.TryGetValue(name, out var c)) return c;
            var data = Synth.Make(name); c = AudioClip.Create(name, data.Length, 1, Synth.Rate, false); c.SetData(data, 0);
            return clips[name] = c;
        }

        /// <summary>Changes the music: "music" is the diner, "forest" is not.</summary>
        public void Music(string name) { var c = Clip(name); if (music.clip == c) return; music.clip = c; music.Play(); }

        public void Play(string name, float volume = 1) => voice.PlayOneShot(Clip(name), volume);
    }
}
