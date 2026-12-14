using System;

namespace TreeMates
{
    public interface IAudioBackend : IDisposable
    {
        /// <summary>Plays an event and optionally assigns a labeled plant color and a stereo
        /// position (event parameter "Pan": 0 left, 1 right; negative leaves it unset).</summary>
        void PlayOneShot(string path, string color = null, bool intro = false, float pan = -1f);
        /// <summary>Starts a persistent event instance.</summary>
        void StartLoop(string path, float fadeIn = 0f);
        /// <summary>Stops a persistent event, normally allowing its authored release.</summary>
        void StopLoop(string path, bool immediate = false);
        /// <summary>Stops all transient intro sounds immediately.</summary>
        void StopIntro(bool immediate = true);
        /// <summary>Sets a mixer VCA volume between zero and one.</summary>
        void SetVca(string name, float volume);
        /// <summary>Sets a numeric global mixer parameter.</summary>
        void SetParameter(string name, float value);
        /// <summary>Sets a labeled global mixer parameter.</summary>
        void SetParameter(string name, string label);
        /// <summary>Activates or deactivates a mixer snapshot.</summary>
        void SetSnapshot(string path, bool active);
        /// <summary>Pauses or resumes the mixer.</summary>
        void SetPaused(bool paused);
    }
}
