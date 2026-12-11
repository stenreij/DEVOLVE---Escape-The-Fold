using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum PaperCue { Fold, Open, Close, Teleport, Exit, Finish, Click }

// One persistent pair of 2D sources keeps music and exit sounds continuous across scenes.
public sealed class PaperAudio : MonoBehaviour
{
    [SerializeField] private AudioClip music;
    [SerializeField, Range(0, 1)] private float musicVolume = 0.10f;
    [SerializeField, Range(0, 1)] private float effectsVolume = 0.42f;
    private static PaperAudio instance;
    private AudioSource musicSource, effectsSource;
    private AudioClip[] clips;
    private bool muted;
    private float quietDoorsUntil;

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.spatialBlend = 0; musicSource.loop = true; musicSource.volume = musicVolume;
        musicSource.clip = music;
        effectsSource = gameObject.AddComponent<AudioSource>();
        effectsSource.spatialBlend = 0; effectsSource.volume = effectsVolume;
        clips = new AudioClip[Enum.GetValues(typeof(PaperCue)).Length];
        for (int i = 0; i < clips.Length; i++) clips[i] = MakeClip((PaperCue)i);
        if (music != null) musicSource.Play();
    }

    private void Update()
    {
        if (instance != this) return;
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) muted = !muted;
        musicSource.mute = effectsSource.mute = muted;
        musicSource.volume = musicVolume; effectsSource.volume = effectsVolume;
    }

    public static void Play(PaperCue cue)
    {
        if (instance == null || instance.clips == null) return;
        if ((cue == PaperCue.Open || cue == PaperCue.Close) && Time.unscaledTime < instance.quietDoorsUntil) return;
        instance.effectsSource.PlayOneShot(instance.clips[(int)cue]);
    }

    public static void PlayTransition(PaperCue cue)
    {
        if (instance == null || instance.clips == null) return;
        // Scene teardown must not mix a closing door into the exit cue.
        instance.quietDoorsUntil = Time.unscaledTime + 0.3f;
        instance.effectsSource.Stop();
        instance.effectsSource.PlayOneShot(instance.clips[(int)cue], cue == PaperCue.Exit ? 1.90f : 1.65f);
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        instance = null;
        if (clips != null) foreach (var clip in clips) Destroy(clip);
    }

    // Quiet original paper rustles and rounded musical tones, generated locally.
    private static AudioClip MakeClip(PaperCue cue)
    {
        const int rate = 22050;
        float duration = cue == PaperCue.Finish ? 1.35f : cue == PaperCue.Exit ? 0.95f : cue == PaperCue.Teleport ? 0.5f : cue == PaperCue.Open ? 0.38f : cue == PaperCue.Close ? 0.12f : 0.23f;
        var samples = new float[Mathf.CeilToInt(duration * rate)];
        var random = new System.Random(140 + (int)cue);
        float[] notes = { 392f, 493.88f, 587.33f, 783.99f };
        float filtered = 0, previous = 0, phase = 0, softNoise = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)rate, progress = t / duration;
            float noise = (float)random.NextDouble() * 2 - 1;
            filtered = Mathf.Lerp(filtered, noise, 0.14f);
            softNoise = Mathf.Lerp(softNoise, noise, 0.035f);
            float rustle = filtered - previous; previous = filtered;
            float attack = Mathf.Min(1, t / 0.014f);
            float release = Mathf.Min(1, (duration - t) / 0.04f);
            float value;
            if (cue == PaperCue.Open)
            {
                // A dry plate press followed by the soft flutter of accordion folds.
                float flutter = 0.35f + 0.65f * Mathf.Pow(Mathf.Sin(progress * Mathf.PI * 7), 2);
                float unfold = Mathf.Sin(progress * Mathf.PI) * Mathf.Exp(-progress * 1.6f);
                value = (filtered * 0.65f + softNoise * 0.8f) * flutter * unfold;
                value += Mathf.Sin(t * Mathf.PI * 2 * 95) * Mathf.Exp(-t * 42) * 0.10f;
            }
            else if (cue == PaperCue.Close)
            {
                // A quiet mechanical tap, distinct from shedding paper.
                value = Mathf.Sin(t * Mathf.PI * 2 * 145) * Mathf.Exp(-t * 42) * 0.13f
                    + filtered * Mathf.Exp(-t * 60) * 0.07f;
            }
            else if (cue == PaperCue.Fold)
            {
                float pulse = 0.45f + 0.55f * Mathf.Sin(progress * Mathf.PI * 3) * Mathf.Sin(progress * Mathf.PI * 3);
                value = rustle * 1.35f * pulse * Mathf.Exp(-progress * 2);
            }
            else if (cue == PaperCue.Teleport)
            {
                phase += Mathf.PI * 2 * Mathf.Lerp(260, 850, progress) / rate;
                value = Mathf.Sin(phase) * 0.22f * Mathf.Sin(progress * Mathf.PI) + filtered * 0.1f;
            }
            else if (cue == PaperCue.Click)
                value = Mathf.Sin(t * Mathf.PI * 2 * 580) * Mathf.Exp(-t * 65) * 0.25f + rustle * Mathf.Exp(-t * 45) * 0.2f;
            else
            {
                value = 0;
                for (int note = 0; note < (cue == PaperCue.Finish ? 4 : 3); note++)
                {
                    float elapsed = t - note * 0.14f;
                    if (elapsed < 0) continue;
                    float angle = elapsed * Mathf.PI * 2 * notes[note];
                    float resonance = Mathf.Sin(angle) + 0.22f * Mathf.Sin(angle * 2) + 0.06f * Mathf.Sin(angle * 3);
                    value += resonance * Mathf.Exp(-elapsed * 4f) * Mathf.Min(1, elapsed / 0.045f) * 0.085f;
                }
            }
            samples[i] = Mathf.Clamp(value * attack * release, -0.75f, 0.75f);
        }
        var clip = AudioClip.Create("Paper / " + cue, samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
