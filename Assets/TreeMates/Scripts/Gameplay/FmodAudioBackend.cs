using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using FMOD;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

namespace TreeMates
{
    public sealed class FmodAudioBackend : IAudioBackend
    {
        // Leave mixer headroom for music, ambience and their crossfade tails.
        private const int MaxOneShots = 20;

        private readonly Dictionary<string, EventInstance> loops = new Dictionary<string, EventInstance>();
        private readonly List<OneShot> oneShots = new List<OneShot>();
        private readonly Dictionary<string, EventInstance> releasing = new Dictionary<string, EventInstance>();
        private readonly MonoBehaviour owner;
        private bool warned;
        private bool banksChecked;
        private bool paused;

        private readonly struct OneShot
        {
            public readonly string Path;
            public readonly EventInstance Instance;
            public readonly bool Intro;
            public readonly int StartedFrame;

            public OneShot(string path, EventInstance instance, bool intro)
            {
                Path = path;
                Instance = instance;
                Intro = intro;
                StartedFrame = Time.frameCount;
            }
        }

        /// <summary>Creates an FMOD output whose loop fades run on the audio manager.</summary>
        public FmodAudioBackend(MonoBehaviour owner = null)
        {
            this.owner = owner;
        }

        private void Run(Action operation)
        {
            try
            {
                if (!banksChecked)
                {
                    ValidateEditorBanks();
                    banksChecked = true;
                }
                operation();
            }
            catch (Exception exception)
            {
                if (!warned)
                {
                    warned = true;
                    UnityEngine.Debug.LogWarning("[TreeMates][FMOD] Audio unavailable: " + exception.Message);
                }
            }
        }

        private static void ValidateEditorBanks()
        {
#if UNITY_EDITOR
            var settings = Settings.Instance;
            if (string.IsNullOrEmpty(settings.SourceBankPath))
            {
                throw new InvalidOperationException("FMOD bank source is missing. Run TreeMates/Configure FMOD.");
            }

            var folder = settings.HasPlatforms
                ? Path.Combine(settings.SourceBankPath, settings.PlayInEditorPlatform.BuildDirectory)
                : settings.SourceBankPath;
            foreach (var name in new[] { "Master", "Master.strings", "Voice", "Music", "Ambience" })
            {
                var path = Path.Combine(folder, name + ".bank");
                if (!File.Exists(path))
                {
                    throw new FileNotFoundException("Missing FMOD bank: " + path);
                }
            }
#endif
        }

        private static void Check(RESULT result)
        {
            if (result != RESULT.OK)
            {
                throw new InvalidOperationException(result.ToString());
            }
        }

        private static EventInstance Start(string path, string color = null, float volume = 1f, float pan = -1f)
        {
            var instance = RuntimeManager.CreateInstance(path);
            try
            {
                if (color != null)
                {
                    Check(instance.setParameterByNameWithLabel("Color", color));
                }
                if (pan >= 0f)
                {
                    // How far left/right this reaches is authored in FMOD Studio (Pan automation on the event).
                    Check(instance.setParameterByName("Pan", pan));
                }
                if (volume != 1f)
                {
                    Check(instance.setVolume(volume));
                }
                Check(instance.start());
                return instance;
            }
            catch
            {
                instance.release();
                throw;
            }
        }

        /// <inheritdoc/>
        public void PlayOneShot(string path, string color = null, bool intro = false, float pan = -1f)
        {
            CollectFinishedShots();
            var limit = OneShotLimit(path);
            if (oneShots.Count >= MaxOneShots || CountOneShots(path) >= limit)
            {
                return;
            }

            Run(() =>
            {
                var instance = Start(path, color, pan: pan);
                // Studio owns the released instance until playback finishes. Keep the handle for limits and cancellation.
                instance.release();
                oneShots.Add(new OneShot(path, instance, intro));
            });
        }

        private int CountOneShots(string path)
        {
            var count = 0;
            foreach (var shot in oneShots)
            {
                if (shot.Path == path)
                {
                    count++;
                }
            }
            return count;
        }

        private static int OneShotLimit(string path)
        {
            if (path == AudioEvents.S_drop)
            {
                return 4;
            }
            return path?.StartsWith("event:/Voice/", StringComparison.Ordinal) == true ? 3 : 2;
        }

        internal void CollectFinishedShots()
        {
            for (var index = oneShots.Count - 1; index >= 0; index--)
            {
                var shot = oneShots[index];
                // Studio executes start asynchronously. Keep new shots charged to this frame's budget.
                if (Time.frameCount != shot.StartedFrame && HasStopped(shot.Instance))
                {
                    oneShots.RemoveAt(index);
                }
            }
        }

        private static bool HasStopped(EventInstance instance)
        {
            return instance.getPlaybackState(out var state) != RESULT.OK || state == PLAYBACK_STATE.STOPPED;
        }

        /// <inheritdoc/>
        public void StartLoop(string path, float fadeIn = 0f)
        {
            if (loops.ContainsKey(path))
            {
                return;
            }

            Run(() =>
            {
                StopReleaseTail(path);
                var fade = CanRunCoroutines && fadeIn > 0f;
                var instance = Start(path, volume: fade ? 0f : 1f);
                loops.Add(path, instance);
                if (fade)
                {
                    owner.StartCoroutine(FadeIn(path, instance, fadeIn));
                }
            });
        }

        private IEnumerator FadeIn(string path, EventInstance instance, float duration)
        {
            var elapsed = 0f;
            while (loops.TryGetValue(path, out var current) && current.Equals(instance) && instance.isValid())
            {
                if (!paused)
                {
                    elapsed += Time.unscaledDeltaTime;
                }
                instance.setVolume(Mathf.Clamp01(elapsed / duration));
                if (elapsed >= duration)
                {
                    yield break;
                }
                yield return null;
            }
        }

        /// <inheritdoc/>
        public void StopLoop(string path, bool immediate = false)
        {
            if (immediate)
            {
                StopReleaseTail(path);
            }
            if (!loops.TryGetValue(path, out var instance))
            {
                return;
            }

            loops.Remove(path);
            if (!immediate && CanRunCoroutines && instance.isValid())
            {
                instance.stop(STOP_MODE.ALLOWFADEOUT);
                releasing.Add(path, instance);
                owner.StartCoroutine(ReleaseWhenStopped(path, instance));
            }
            else
            {
                Stop(instance, immediate);
            }
        }

        private void StopReleaseTail(string path)
        {
            if (releasing.TryGetValue(path, out var instance))
            {
                releasing.Remove(path);
                Stop(instance, true);
            }
        }

        private IEnumerator ReleaseWhenStopped(string path, EventInstance instance)
        {
            // Wait for at least one Studio update before checking an asynchronously stopped instance.
            yield return null;
            while (releasing.TryGetValue(path, out var tail) && tail.Equals(instance))
            {
                if (HasStopped(instance))
                {
                    releasing.Remove(path);
                    instance.release();
                    yield break;
                }
                yield return null;
            }
        }

        // Khi tắt game / thoát Play, GameAudio đã bị tắt: không chạy coroutine được nữa, dừng âm theo cách thường
        // (FMOD vẫn cho âm nhỏ dần rồi tự giải phóng).
        private bool CanRunCoroutines => owner && owner.isActiveAndEnabled;

        private static void Stop(EventInstance instance, bool immediate)
        {
            if (instance.isValid())
            {
                instance.stop(immediate ? STOP_MODE.IMMEDIATE : STOP_MODE.ALLOWFADEOUT);
                instance.release();
            }
        }

        /// <inheritdoc/>
        public void StopIntro(bool immediate = true)
        {
            if (!immediate)
            {
                return;
            }

            StopReleaseTail(AudioEvents.S_rain_loop);
            for (var index = oneShots.Count - 1; index >= 0; index--)
            {
                if (oneShots[index].Intro)
                {
                    oneShots[index].Instance.stop(STOP_MODE.IMMEDIATE);
                    oneShots.RemoveAt(index);
                }
            }
        }

        /// <inheritdoc/>
        public void SetVca(string name, float volume)
        {
            // "Master" = âm lượng tổng: chỉnh thẳng bus gốc của FMOD, mọi âm thanh đều đi qua đó.
            Run(() => Check(name == "Master"
                ? RuntimeManager.GetBus("bus:/").setVolume(volume)
                : RuntimeManager.GetVCA("vca:/" + name).setVolume(volume)));
        }

        /// <inheritdoc/>
        public void SetParameter(string name, float value)
        {
            Run(() => Check(RuntimeManager.StudioSystem.setParameterByName(name, value)));
        }

        /// <inheritdoc/>
        public void SetParameter(string name, string label)
        {
            Run(() => Check(RuntimeManager.StudioSystem.setParameterByNameWithLabel(name, label)));
        }

        /// <inheritdoc/>
        public void SetSnapshot(string path, bool active)
        {
            if (active)
            {
                StartLoop(path);
            }
            else
            {
                StopLoop(path);
            }
        }

        /// <inheritdoc/>
        public void SetPaused(bool paused)
        {
            this.paused = paused;
            Run(() => RuntimeManager.PauseAllEvents(paused));
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            foreach (var shot in oneShots)
            {
                shot.Instance.stop(STOP_MODE.IMMEDIATE);
            }
            oneShots.Clear();
            foreach (var instance in loops.Values)
            {
                Stop(instance, true);
            }
            loops.Clear();
            foreach (var instance in releasing.Values)
            {
                Stop(instance, true);
            }
            releasing.Clear();
        }
    }
}
