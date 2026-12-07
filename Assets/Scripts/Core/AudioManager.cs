using System.Collections;
using UnityEngine;

namespace Revenant
{
    /// <summary>Sahnedeki ses yöneticisi: efekt kaynakları havuzu ve iki kanallı müzik geçişi.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I { get; private set; }

        public AudioSource[] sfxSources;
        public AudioSource musicA;
        public AudioSource musicB;
        public AudioClip startMusic;

        int next;
        AudioSource activeMusic;
        Coroutine fade;

        void Awake()
        {
            I = this;
            SaveData.ApplySettings();
        }

        void Start()
        {
            if (startMusic != null) PlayMusic(startMusic, 1.5f);
        }

        public void PlaySfx(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || sfxSources == null || sfxSources.Length == 0) return;
            var s = sfxSources[next];
            next = (next + 1) % sfxSources.Length;
            s.clip = clip;
            s.volume = volume * SaveData.SfxVolume;
            s.pitch = pitch;
            s.Play();
        }

        public void PlayMusic(AudioClip clip, float fadeTime = 1.5f)
        {
            if (clip == null) return;
            if (activeMusic != null && activeMusic.clip == clip && activeMusic.isPlaying) return;
            var from = activeMusic;
            var to = activeMusic == musicA ? musicB : musicA;
            to.clip = clip;
            to.volume = 0f;
            to.loop = true;
            to.Play();
            activeMusic = to;
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(Crossfade(from, to, fadeTime));
        }

        public void RefreshMusicVolume()
        {
            if (activeMusic != null && fade == null) activeMusic.volume = SaveData.MusicVolume;
        }

        IEnumerator Crossfade(AudioSource from, AudioSource to, float time)
        {
            float t = 0f;
            float fromStart = from != null ? from.volume : 0f;
            while (t < time)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / time);
                to.volume = k * SaveData.MusicVolume;
                if (from != null) from.volume = fromStart * (1f - k);
                yield return null;
            }
            if (from != null) from.Stop();
            to.volume = SaveData.MusicVolume;
            fade = null;
        }
    }

    /// <summary>Kısa yol: Sfx.Play(klipler, ses, perde).</summary>
    public static class Sfx
    {
        public static void Play(AudioClip[] clips, float volume = 1f, float pitch = 1f, float pitchVariance = 0.08f)
        {
            if (clips == null || clips.Length == 0 || AudioManager.I == null) return;
            AudioManager.I.PlaySfx(clips[Random.Range(0, clips.Length)], volume, pitch + Random.Range(-pitchVariance, pitchVariance));
        }
    }
}
