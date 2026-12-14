# TreeMates

Game giải đố trồng cây trên Unity. Mỗi chương có 12 màn. Năm chương có tổng cộng 60 màn và 180 sao.

Bản chơi thử mở sẵn tất cả các màn. Để mở màn theo tiến độ, bỏ chọn Unlock All Levels trong `Assets/TreeMates/Resources/DevSettings.asset`. Tính năng gửi thống kê được tắt trong bản mã nguồn này.

Hai tệp [dữ liệu màn chơi](tools/levels/Tree_Mate_60.json) và [bảng cân bằng](tools/levels/Tree_Mate_60.csv) đi kèm dự án. Unity đã có đủ 60 màn trong GameCatalog.

## Chơi thử
1. Cài **Unity 2022.3.62f3** (đúng phiên bản này) qua Unity Hub.
2. Unity Hub → **Add** → chọn thư mục này. Lần mở đầu Unity nhập tài nguyên mất vài phút.
3. Mở cảnh `Assets/TreeMates/Scenes/Bootstrap.unity` rồi bấm **Play**.

Âm thanh dùng FMOD (thư viện đã kèm trong `Assets/Plugins/FMOD`, bank âm thanh trong `FMOD/TreeMates/Build` và `Assets/StreamingAssets/TreeMatesFMOD`).

## Thiết kế
- `GDD.md`: tài liệu thiết kế game (luật chơi, màn chơi, hình ảnh, âm thanh, giao diện).

## Code
- `Assets/TreeMates/Scripts/`: toàn bộ code game (namespace `TreeMates`).
- `Assets/TreeMates/Tests/`: test EditMode và PlayMode (Window → General → Test Runner).
- Các con số chỉnh giao diện, hiệu ứng nằm ở `Assets/TreeMates/Resources/GameTuning.asset` (Inspector).

## Nguồn tài nguyên
- Nhạc: Saucer Lane, Puzzle Loops (CC0).
- Hiệu ứng âm thanh: Kenney (kenney.nl, CC0), SpritePilot (CC0).
- Một số âm thanh và giọng nhân vật: ElevenLabs (elevenlabs.io).
- Âm thanh chạy bằng FMOD Studio của Firelight Technologies (fmod.com).
- Phông chữ: Liberation Sans (SIL Open Font License).
