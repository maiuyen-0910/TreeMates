using UnityEngine;

namespace TreeMates
{
    /// <summary>Cài đặt đo dữ liệu người chơi (gửi ẩn danh lên Google Sheet). Chỉnh trong Inspector.</summary>
    public sealed class TelemetrySettings : ScriptableObject
    {
        private static TelemetrySettings current;

        [Tooltip("Tắt = không đo, không hỏi người chơi, không gửi gì.")]
        public bool enabled = true;
        [Tooltip("Địa chỉ web app của Google Apps Script (kết thúc bằng /exec). Để trống = chưa bật đo.")]
        public string endpointUrl = "";
        [Tooltip("Mật khẩu chung, phải trùng hằng TOKEN trong Code.gs (chống người lạ gửi rác).")]
        public string token = "";
        [Tooltip("Cứ bấy nhiêu giây thì gửi các dòng dữ liệu đang chờ.")]
        [Min(5f)] public float flushSeconds = 20f;
        [Tooltip("Số dòng tối đa gửi trong một lần.")]
        [Min(1)] public int batchSize = 40;
        [Tooltip("Số dòng tối đa giữ khi chưa có mạng; quá số này thì bỏ dòng cũ nhất.")]
        [Min(50)] public int maxQueue = 2000;

        public static TelemetrySettings Current =>
            current ? current : (current = Resources.Load<TelemetrySettings>("TelemetrySettings"));
    }
}
