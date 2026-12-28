using System;
using UnityEngine;

namespace Pixelive
{
    /// <summary>
    /// Lightweight multi-channel audio manager for Pixelive P02 (#14):
    /// - Separate Music, Ambience (wind + soft sleigh bells), SFX, and UI AudioSources.
    /// - Strictly defers all playback until first user gesture (WebGL autoplay compliance).
    /// - Mute preserves original master volume and survives disconnects/reconnects.
    /// - State transitions cleanly stop/fade out prior sources so audio never overlaps.
    /// </summary>
    public sealed class PixeliveAudioManager : MonoBehaviour
    {
        private const float BaseMusicGain = 0.50f;         // ~ -6 dB
        private const float BaseWindGain = 0.40f;          // ~ -8 dB
        private const float BaseBellsGain = 0.30f;         // ~ -10.5 dB
        private const float BaseSfxGain = 0.71f;           // ~ -3 dB
        private const float BaseUiGain = 0.50f;            // ~ -6 dB
        private const float TitleWindMultiplier = 0.55f;
        private const float FadeRate = 3.5f;
        private const float FootstepIntervalSeconds = 0.34f;

        private AudioSource musicSource;
        private AudioSource windSource;
        private AudioSource bellsSource;
        private AudioSource sfxSource;
        private AudioSource footstepSource;
        private AudioSource uiSource;

        private AudioClip bgmClip;
        private AudioClip windClip;
        private AudioClip bellsClip;
        private AudioClip bellChimeClip;
        private AudioClip readyCompleteClip;
        private AudioClip readyCancelClip;
        private AudioClip uiClickClip;
        private AudioClip[] footstepClips = Array.Empty<AudioClip>();

        private bool isUnlocked;
        private bool isMuted;
        private float savedMasterGain = 1.0f;
        private PixeliveAppState currentAppState = PixeliveAppState.Title;

        private float musicFade;
        private float windFade;
        private float bellsFade;
        private float targetMusicFade;
        private float targetWindFade;
        private float targetBellsFade;

        private int lastFootstepIndex = -1;
        private float nextFootstepAt;

        public bool IsMuted => isMuted;
        public bool IsUnlocked => isUnlocked;
        public float SavedMasterGain => savedMasterGain;

        public event Action<bool> MuteChanged;

        private void Awake()
        {
            musicSource = CreateChannel("Audio_Music", loop: true);
            windSource = CreateChannel("Audio_Ambience_Wind", loop: true);
            bellsSource = CreateChannel("Audio_Ambience_Bells", loop: true);
            sfxSource = CreateChannel("Audio_SFX", loop: false);
            footstepSource = CreateChannel("Audio_Footstep", loop: false);
            uiSource = CreateChannel("Audio_UI", loop: false);

            bgmClip = Resources.Load<AudioClip>("Audio/bgm_christmas_town_loop");
            windClip = Resources.Load<AudioClip>("Audio/amb_winter_wind_loop");
            bellsClip = Resources.Load<AudioClip>("Audio/amb_sleigh_bells_soft");
            bellChimeClip = Resources.Load<AudioClip>("Audio/sfx_bell_chime");
            readyCompleteClip = Resources.Load<AudioClip>("Audio/sfx_ready_complete");
            readyCancelClip = Resources.Load<AudioClip>("Audio/sfx_ready_cancel");
            uiClickClip = Resources.Load<AudioClip>("Audio/sfx_ui_click");

            var steps = new System.Collections.Generic.List<AudioClip>(3);
            for (int i = 1; i <= 3; i++)
            {
                var c = Resources.Load<AudioClip>($"Audio/sfx_footstep_snow_0{i}");
                if (c != null) steps.Add(c);
            }
            footstepClips = steps.ToArray();

            musicSource.clip = bgmClip;
            windSource.clip = windClip;
            bellsSource.clip = bellsClip;

            ApplyChannelVolumes();
        }

        private AudioSource CreateChannel(string childName, bool loop)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            src.volume = loop ? 0f : 1f;
            return src;
        }

        /// <summary>
        /// Must be invoked from a genuine user pointer/click/key gesture before any sound plays.
        /// Required for Chrome/Edge/Safari WebGL AudioContext unlock.
        /// </summary>
        public void NotifyUserGesture()
        {
            if (isUnlocked) return;
            isUnlocked = true;
            SyncLoopsForCurrentState(immediateStop: false);
        }

        public void ToggleMute()
        {
            NotifyUserGesture();
            SetMuted(!isMuted);
        }

        public void SetMuted(bool muted)
        {
            if (isMuted == muted) return;
            isMuted = muted;
            ApplyChannelVolumes();
            MuteChanged?.Invoke(isMuted);
        }

        public void SetMasterGain(float gain01)
        {
            savedMasterGain = Mathf.Clamp01(gain01);
            ApplyChannelVolumes();
        }

        /// <summary>
        /// Transitions music and ambience cleanly across Title / RoleSelect / Connecting / InTown / Disconnected.
        /// Never allows overlapping BGM or ambience sources when leaving and re-entering town.
        /// </summary>
        public void ApplyAppState(PixeliveAppState state)
        {
            bool leavingTown = currentAppState == PixeliveAppState.InTown && state != PixeliveAppState.InTown;
            currentAppState = state;
            nextFootstepAt = 0f;

            switch (state)
            {
                case PixeliveAppState.Title:
                case PixeliveAppState.RoleSelect:
                    targetMusicFade = 0f;
                    targetWindFade = TitleWindMultiplier;
                    targetBellsFade = 0f;
                    break;
                case PixeliveAppState.Connecting:
                case PixeliveAppState.Disconnected:
                    targetMusicFade = 0f;
                    targetWindFade = 0f;
                    targetBellsFade = 0f;
                    break;
                case PixeliveAppState.InTown:
                    targetMusicFade = 1f;
                    targetWindFade = 1f;
                    targetBellsFade = 1f;
                    break;
            }

            SyncLoopsForCurrentState(immediateStop: leavingTown || state == PixeliveAppState.Disconnected);
        }

        private void SyncLoopsForCurrentState(bool immediateStop)
        {
            if (immediateStop)
            {
                StopLoopChannel(musicSource, ref musicFade);
                StopLoopChannel(bellsSource, ref bellsFade);
                if (targetWindFade <= 0f)
                {
                    StopLoopChannel(windSource, ref windFade);
                }
                if (footstepSource != null) footstepSource.Stop();
            }

            if (!isUnlocked) return;

            EnsureLoopState(musicSource, targetMusicFade);
            EnsureLoopState(windSource, targetWindFade);
            EnsureLoopState(bellsSource, targetBellsFade);
            ApplyChannelVolumes();
        }

        private static void StopLoopChannel(AudioSource src, ref float fade)
        {
            fade = 0f;
            if (src != null)
            {
                src.volume = 0f;
                if (src.isPlaying) src.Stop();
            }
        }

        private static void EnsureLoopState(AudioSource src, float targetFade)
        {
            if (src == null || src.clip == null) return;
            if (targetFade > 0.001f)
            {
                if (!src.isPlaying) src.Play();
            }
        }

        public void PlayUiClick()
        {
            if (!isUnlocked || isMuted || uiSource == null || uiClickClip == null) return;
            uiSource.pitch = 1f;
            uiSource.PlayOneShot(uiClickClip, EffectiveMasterGain() * BaseUiGain);
        }

        public void PlayBellChime()
        {
            PlaySfxOneShot(bellChimeClip, 1f, 1f);
        }

        public void PlayReadyComplete()
        {
            PlaySfxOneShot(readyCompleteClip, 1f, 1f);
        }

        public void PlayReadyCancel()
        {
            PlaySfxOneShot(readyCancelClip, 0.9f, 1f);
        }

        /// <summary>
        /// Plays local-player snow footsteps with shuffle + avoid-repeat + subtle pitch/gain variation.
        /// Remote players are intentionally excluded so 8 simultaneous players never create noise clutter.
        /// </summary>
        public void TickLocalFootstep(bool isMoving)
        {
            if (!isMoving || !isUnlocked || isMuted || footstepClips.Length == 0) return;
            if (Time.unscaledTime < nextFootstepAt) return;
            nextFootstepAt = Time.unscaledTime + FootstepIntervalSeconds;

            int idx = 0;
            if (footstepClips.Length > 1)
            {
                idx = UnityEngine.Random.Range(0, footstepClips.Length);
                if (idx == lastFootstepIndex)
                    idx = (idx + 1) % footstepClips.Length;
            }
            lastFootstepIndex = idx;

            float pitch = UnityEngine.Random.Range(0.94f, 1.06f);
            float gainVar = UnityEngine.Random.Range(0.80f, 1.0f);
            PlayFootstepOneShot(footstepClips[idx], 0.72f * gainVar, pitch);
        }

        private void PlayFootstepOneShot(AudioClip clip, float scale, float pitch)
        {
            if (!isUnlocked || isMuted || footstepSource == null || clip == null) return;
            footstepSource.pitch = pitch;
            footstepSource.PlayOneShot(clip, EffectiveMasterGain() * BaseSfxGain * scale);
        }

        private void PlaySfxOneShot(AudioClip clip, float scale, float pitch)
        {
            if (!isUnlocked || isMuted || sfxSource == null || clip == null) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, EffectiveMasterGain() * BaseSfxGain * scale);
        }

        private float EffectiveMasterGain()
        {
            if (isMuted) return 0f;
            // Perceptual taper matching audio-design / README_AUDIO_INTEGRATION.md
            return savedMasterGain * savedMasterGain;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool dirty = false;

            dirty |= StepFade(musicSource, ref musicFade, targetMusicFade, dt);
            dirty |= StepFade(windSource, ref windFade, targetWindFade, dt);
            dirty |= StepFade(bellsSource, ref bellsFade, targetBellsFade, dt);

            if (dirty) ApplyChannelVolumes();
        }

        private static bool StepFade(AudioSource src, ref float current, float target, float dt)
        {
            if (Mathf.Approximately(current, target))
            {
                if (target <= 0.001f && src != null && src.isPlaying)
                {
                    src.Stop();
                }
                return false;
            }

            current = Mathf.MoveTowards(current, target, FadeRate * dt);
            if (current <= 0.001f && target <= 0.001f)
            {
                current = 0f;
                if (src != null && src.isPlaying) src.Stop();
            }
            return true;
        }

        private void ApplyChannelVolumes()
        {
            float master = EffectiveMasterGain();
            if (musicSource != null) musicSource.volume = master * BaseMusicGain * musicFade;
            if (windSource != null) windSource.volume = master * BaseWindGain * windFade;
            if (bellsSource != null) bellsSource.volume = master * BaseBellsGain * bellsFade;

            float oneShotVolume = isMuted ? 0f : 1f;
            ApplyOneShotChannelState(sfxSource, oneShotVolume, isMuted);
            ApplyOneShotChannelState(footstepSource, oneShotVolume, isMuted);
            ApplyOneShotChannelState(uiSource, oneShotVolume, isMuted);
        }

        private static void ApplyOneShotChannelState(AudioSource src, float volume, bool muted)
        {
            if (src == null) return;
            src.volume = volume;
            src.mute = muted;
        }

        private void OnDestroy()
        {
            StopLoopChannel(musicSource, ref musicFade);
            StopLoopChannel(windSource, ref windFade);
            StopLoopChannel(bellsSource, ref bellsFade);
            if (sfxSource != null) sfxSource.Stop();
            if (footstepSource != null) footstepSource.Stop();
            if (uiSource != null) uiSource.Stop();
        }
    }
}
