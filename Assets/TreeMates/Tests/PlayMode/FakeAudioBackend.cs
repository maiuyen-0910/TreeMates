using System.Collections.Generic;
using UnityEngine;

namespace TreeMates
{
    public sealed class FakeAudioBackend : IAudioBackend
    {
        public readonly List<(string Path, string Color, float At, bool Intro)> Shots =
            new List<(string, string, float, bool)>();
        public readonly List<(string Path, float Fade)> Starts = new List<(string, float)>();
        public readonly List<(string Path, bool Immediate)> Stops = new List<(string, bool)>();
        public readonly List<bool> IntroStops = new List<bool>();
        public readonly Dictionary<string, float> Volumes = new Dictionary<string, float>();
        public readonly Dictionary<string, bool> Snapshots = new Dictionary<string, bool>();
        public readonly Dictionary<string, float> Parameters = new Dictionary<string, float>();
        public readonly Dictionary<string, string> Labels = new Dictionary<string, string>();
        public bool Paused { get; private set; }

        /// <inheritdoc/>
        public readonly List<(string Path, float Pan)> Pans = new List<(string, float)>();

        /// <inheritdoc/>
        public void PlayOneShot(string path, string color = null, bool intro = false, float pan = -1f)
        {
            Shots.Add((path, color, Time.realtimeSinceStartup, intro));
            if (pan >= 0f)
            {
                Pans.Add((path, pan));
            }
        }

        /// <inheritdoc/>
        public void StartLoop(string path, float fadeIn = 0f) => Starts.Add((path, fadeIn));

        /// <inheritdoc/>
        public void StopLoop(string path, bool immediate = false) => Stops.Add((path, immediate));

        /// <inheritdoc/>
        public void StopIntro(bool immediate = true) => IntroStops.Add(immediate);

        /// <inheritdoc/>
        public void SetVca(string name, float volume) => Volumes[name] = volume;

        /// <inheritdoc/>
        public void SetParameter(string name, float value) => Parameters[name] = value;

        /// <inheritdoc/>
        public void SetParameter(string name, string label) => Labels[name] = label;

        /// <inheritdoc/>
        public void SetSnapshot(string path, bool active) => Snapshots[path] = active;

        /// <inheritdoc/>
        public void SetPaused(bool paused) => Paused = paused;

        /// <inheritdoc/>
        public void Dispose() { }
    }
}
