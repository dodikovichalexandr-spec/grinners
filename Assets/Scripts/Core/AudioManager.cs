// ============================================================================
// GRINNERS — звук: SFX из Resources/Audio, музыкальные лупы, громкости.
// ============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Grinner
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I { get; private set; }

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource musicSrc;
        AudioSource sfx2d;
        string currentMusic;

        float masterVol = 1f, musicVol = 0.7f, sfxVol = 1f;

        void Awake()
        {
            I = this;
            DontDestroyOnLoad(gameObject);
            musicSrc = gameObject.AddComponent<AudioSource>();
            musicSrc.loop = true;
            musicSrc.playOnAwake = false;
            musicSrc.spatialBlend = 0f;
            sfx2d = gameObject.AddComponent<AudioSource>();
            sfx2d.playOnAwake = false;
            sfx2d.spatialBlend = 0f;
        }

        public AudioClip Clip(string name)
        {
            if (clips.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            if (c == null) Debug.LogWarning("[Grinner] клип не найден: " + name);
            else clips[name] = c;
            return c;
        }

        public void Play2D(string name, float vol = 1f, float pitch = 1f)
        {
            var c = Clip(name);
            if (c == null) return;
            sfx2d.PlayOneShot(c, vol * sfxVol * masterVol);
            if (Mathf.Abs(pitch - 1f) > 0.01f) sfx2d.pitch = pitch;
        }

        public void PlayAt(Vector3 pos, string name, float vol = 1f, float pitch = 1f)
        {
            var c = Clip(name);
            if (c == null) return;
            // временный позиционный источник — автоуничтожение
            var go = new GameObject("Sfx_" + name);
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 1f;
            src.minDistance = 1.5f;
            src.maxDistance = 30f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.PlayOneShot(c, vol * sfxVol * masterVol);
            src.pitch = pitch;
            Destroy(go, c.length + 0.5f);
        }

        public void PlayMusic(string name)
        {
            if (currentMusic == name && musicSrc.isPlaying) return;
            var c = Clip(name);
            currentMusic = name;
            if (c == null) { musicSrc.Stop(); return; }
            musicSrc.clip = c;
            musicSrc.volume = musicVol * masterVol;
            musicSrc.loop = true;
            musicSrc.Play();
        }

        public void StopMusic()
        {
            currentMusic = null;
            musicSrc.Stop();
        }

        public void SetVolumes(float master, float music, float sfx)
        {
            masterVol = master; musicVol = music; sfxVol = sfx;
            if (musicSrc != null) musicSrc.volume = musicVol * masterVol;
        }
    }
}
