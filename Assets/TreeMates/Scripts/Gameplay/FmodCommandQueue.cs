using System;
using FMODUnity;
using UnityEngine;

namespace TreeMates
{
    /// <summary>Sets the FMOD Studio command buffer before the system starts, so bursts of sounds
    /// (ambience scatterers, layered music, UI) never make it grow at run time.</summary>
    [CreateAssetMenu(fileName = "FmodCommandQueue", menuName = "TreeMates/FMOD Command Queue")]
    public sealed class FmodCommandQueue : PlatformCallbackHandler
    {
        [SerializeField, Min(32), Tooltip("Kích thước bộ đệm lệnh của FMOD Studio (KB). Mặc định của FMOD là 32 KB; " +
            "để đủ lớn thì FMOD không phải nới thêm khi nhiều tiếng phát cùng lúc.")]
        private int commandQueueKilobytes = 128;

        public override void PreInitialize(FMOD.Studio.System system, Action<FMOD.RESULT, string> reportResult)
        {
            var settings = new FMOD.Studio.ADVANCEDSETTINGS { commandqueuesize = commandQueueKilobytes * 1024 };
            reportResult(system.setAdvancedSettings(settings), "FMOD.Studio.System.setAdvancedSettings");
        }
    }
}
