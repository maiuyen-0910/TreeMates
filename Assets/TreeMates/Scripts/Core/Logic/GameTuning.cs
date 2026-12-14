using UnityEngine;

namespace TreeMates
{
    /// <summary>
    /// Look-and-feel numbers the owner tunes in the Inspector (Resources/GameTuning.asset).
    /// Values are read when used, so edits apply from the next level or intro, even in Play mode.
    /// </summary>
    public sealed class GameTuning : ScriptableObject
    {
        private static GameTuning current;

        [Header("Cảnh báo sắp hết lượt (GDD 10, 11)")]
        [Tooltip("Còn bấy nhiêu lượt đổi cây trở xuống thì cảnh báo: ô lượt chuyển cam, chữ cam, nhạc căng thẳng và tiếng mõ mỗi lần đặt cây.")]
        [Min(1)] public int lowMovesThreshold = 5;
        [Tooltip("Lúc vừa xuống tới ngưỡng cảnh báo, cả màn hình nháy đỏ bấy nhiêu giây. 0 = tắt nháy.")]
        [Min(0f)] public float lowMovesFlashSeconds = .3f;
        [Tooltip("Màu và độ đậm (alpha) lúc nháy đỏ ở đỉnh. Alpha càng cao càng đỏ đậm.")]
        public Color lowMovesFlashColor = new Color(.9f, .1f, .1f, .38f);

        [Header("Mưa - ô che chậu (GDD 3)")]
        [Tooltip("Độ to của ô so với ô vẽ gốc. 1 = ô nhỏ cũ, 3 = che kín chậu.")]
        [Min(.1f)] public float umbrellaScale = 3f;
        [Tooltip("Vị trí ô so với tâm chậu (đơn vị ô bàn). y càng lớn ô càng cao.")]
        public Vector2 umbrellaOffset = new Vector2(0f, .78f);
        [Tooltip("Khi một chậu có nhiều ô: mỗi ô sau lệch thêm bấy nhiêu.")]
        public Vector2 umbrellaStackStep = new Vector2(0f, .08f);
        [Tooltip("Thứ tự vẽ của ô. Cao hơn chậu/cây (~0-20), thấp hơn lớp mưa (30-32).")]
        public int umbrellaSortingOrder = 28;
        [Header("Hướng dẫn vòi phun")]
        [Tooltip("Số giọt trên đường nước từ vòi tới mỗi chậu.")]
        [Range(2, 8)] public int sprinklerGuideDrops = 4;
        [Tooltip("Chiều cao giọt nước so với khoảng cách giữa hai cột chậu.")]
        [Range(.04f, .2f)] public float sprinklerGuideDropSize = .11f;
        [Tooltip("Màu giọt nước khi chỉ chậu ướt.")]
        public Color sprinklerGuideColor = new Color(.08f, .63f, .92f);
        [Tooltip("Thời gian giữa hai nhịp nước chảy trong hướng dẫn (giây).")]
        [Min(.1f)] public float sprinklerGuideSeconds = .8f;

        [Header("Mưa")]
        [Tooltip("Mưa rơi bao lâu (giây).")]
        [Min(.1f)] public float rainSeconds = 2f;
        [Tooltip("Tạnh mưa: mây, màn tối và ô mờ dần trong bấy nhiêu giây.")]
        [Min(.05f)] public float rainClearSeconds = .8f;
        [Tooltip("Số hạt mưa trên màn hình.")]
        [Range(10, 300)] public int rainDropCount = 96;

        [Header("Bản đồ màn chơi")]
        [Tooltip("Tâm của hàng chậu giữa, tính từ tâm màn hình xuống dưới (px).")]
        [Range(285f, 415f)] public float mapCenterOffset = 340f;
        [Tooltip("Khoảng cách giữa tâm hai hàng chậu trên bản đồ (px).")]
        [Range(300f, 380f)] public float mapRowPitch = 365f;
        [Tooltip("Bề rộng đường nối hai chậu liên tiếp (px).")]
        [Range(36, 84)] public int mapPathWidth = 62;
        [Tooltip("Màu đất của lối đi giữa các chậu.")]
        public Color mapPathColor = new Color(1f, .84f, .53f);

        [Header("Bàn chơi (GDD 8.3)")]
        [Tooltip("Giới hạn mép trên của sàn so với tâm vùng an toàn. Bàn cao sẽ thu nhỏ để chừa chỗ cho bảng ước muốn.")]
        [Range(3.5f, 5f)] public float maxFloorTop = 4.75f;
        [Tooltip("Tỉ lệ nhỏ nhất của bảng ước muốn khi cần thêm chỗ cho bàn nhiều hàng.")]
        [Range(.65f, 1f)] public float minWishStripScale = .76f;
        [Tooltip("Kích thước mũi tên cuộn ở hai đầu khay (px).")]
        [UnityEngine.Serialization.FormerlySerializedAs("greenhouseArrowSize")]
        [Range(36f, 62f)] public float trayArrowSize = 52f;
        [Tooltip("Chậu to nhất (đơn vị thế giới, 1 = 100px ở 1080x1920).")]
        [Min(.5f)] public float maxCellSize = 2.6f;
        [Tooltip("Bàn cao được ép hàng sát lại tới mức này so với khoảng cách cột (1 = không ép).")]
        [Range(.6f, 1f)] public float minRowPitch = .85f;

        [Header("Khay cây chờ (GDD 11 S05): cây đứng trong lòng gỗ nâu")]
        [Tooltip("Bề rộng khay gỗ (đơn vị thế giới, 1 = 100px ở 1080x1920).")]
        [Min(2f)] public float trayWidth = 10f;
        [Tooltip("Chiều cao khay. Chỉ phần lòng nâu cao thêm, viền gỗ giữ nguyên.")]
        [Min(1.6f)] public float trayHeight = 2.35f;
        [Tooltip("Chiều cao dải hình ước muốn giữa khay và bàn chơi.")]
        [Range(1.85f, 2.4f)] public float wishStripHeight = 2.12f;
        [Tooltip("Kích thước ô chạm ưu tiên khi bàn chơi có nhiều hàng.")]
        [Range(1.25f, 2f)] public float preferredTouchCell = 1.75f;
        [Tooltip("Độ cao mép dưới khay (đơn vị thế giới, 0 = giữa màn). Phải ở trên 3 nút tròn phía dưới.")]
        public float trayBottomY = -6.18f;
        [Tooltip("Cỡ cây trong khay (chiều cao cây, đơn vị thế giới).")]
        [Range(.5f, 2f)] public float trayPlantHeight = 1.05f;
        [Tooltip("Chân cây cách mép dưới khay bấy nhiêu (đơn vị thế giới). Khoảng .8 = chân cây chạm đáy lòng nâu.")]
        public float trayPlantFeet = .82f;
        [Tooltip("Khoảng cách giữa hai cây cạnh nhau trong khay.")]
        [Min(.5f)] public float trayPitch = 1.45f;
        [Tooltip("Số cây hiện cùng lúc trong khay; nhiều hơn thì vuốt ngang để cuộn.")]
        [Range(1, 10)] public int trayVisibleCount = 6;
        [Tooltip("Vùng chạm của mỗi cây trong khay (rộng x cao, đơn vị thế giới). GDD: ít nhất 1.2 (=120px).")]
        public Vector2 trayTouchSize = new Vector2(1.4f, 1.6f);

        [Header("Animation cây (GDD 9)")]
        [Tooltip("Thời gian cây lướt sang chỗ mới (đổi chỗ, về khay, làm lại), giây.")]
        [Min(.01f)] public float plantGlideSeconds = .22f;
        [Tooltip("Cây lướt theo đường cong cao tối đa bấy nhiêu (đơn vị thế giới). 0 = lướt thẳng.")]
        [Min(0f)] public float plantGlideArc = .35f;
        [Tooltip("Cây đổi chỗ ngắn hơn khoảng này mà vẫn cùng chỗ (khay cuộn) thì không lướt.")]
        [Min(0f)] public float plantGlideMinDistance = .5f;
        [Tooltip("Thời gian nảy khi cây vào chậu (giây).")]
        [Min(.01f)] public float plantLandSeconds = .25f;
        [Tooltip("Lúc chạm chậu cây bẹt ra: x = độ rộng, y = độ cao (1 = không đổi).")]
        public Vector2 plantLandSquash = new Vector2(1.15f, .85f);
        [Tooltip("Cây rũ xuống (Buồn 6°, Khóc 13°) trong bấy nhiêu giây.")]
        [Min(.01f)] public float plantDroopSeconds = .4f;

        [Header("Hiệu ứng hạt (GDD 9): bụi đất, lấp lánh, cánh hoa, phấn hoa / đom đóm")]
        [Tooltip("Số hạt bụi đất bắn ra khi cây vào chậu.")]
        [Range(0, 30)] public int dustCount = 8;
        [Tooltip("Cỡ mỗi hạt bụi đất (đơn vị thế giới).")]
        [Min(.01f)] public float dustSize = .18f;
        [Tooltip("Tốc độ bụi bắn ra.")]
        [Min(0f)] public float dustSpeed = 1.6f;
        [Tooltip("Bụi đất tồn tại bao lâu (giây).")]
        [Min(.05f)] public float dustSeconds = .45f;
        [Tooltip("Màu bụi đất.")]
        public Color dustColor = new Color(.55f, .38f, .24f);
        [Tooltip("Số tia lấp lánh khi cây chuyển sang Vui.")]
        [Range(0, 30)] public int sparkleCount = 10;
        [Tooltip("Cỡ mỗi tia lấp lánh.")]
        [Min(.01f)] public float sparkleSize = .26f;
        [Tooltip("Tốc độ tia lấp lánh bay ra.")]
        [Min(0f)] public float sparkleSpeed = 1.8f;
        [Tooltip("Tia lấp lánh tồn tại bao lâu (giây).")]
        [Min(.05f)] public float sparkleSeconds = .6f;
        [Tooltip("Màu tia lấp lánh (vệt Gợi ý cũng dùng màu này).")]
        public Color sparkleColor = new Color(1f, .87f, .35f);
        [Tooltip("Khi Gợi ý đưa cây bay: cứ bấy nhiêu giây để lại một đốm sáng.")]
        [Min(.01f)] public float hintTrailGap = .04f;
        [Tooltip("Cỡ mỗi đốm sáng của vệt Gợi ý.")]
        [Min(.01f)] public float hintTrailSize = .14f;
        [Tooltip("Số cánh hoa rơi khắp màn khi thắng. 0 = tắt (người dùng tắt 09/12/2026 vì rối mắt).")]
        [Range(0, 120)] public int petalCount = 0;
        [Tooltip("Cỡ mỗi cánh hoa.")]
        [Min(.05f)] public float petalSize = .32f;
        [Tooltip("Một cánh hoa rơi trong bấy nhiêu giây.")]
        [Min(.2f)] public float petalSeconds = 2.6f;
        [Tooltip("Các cánh hoa lần lượt xuất hiện trong bấy nhiêu giây đầu.")]
        [Min(0f)] public float petalSpawnSeconds = 1f;
        [Tooltip("Số đốm phấn hoa (ban ngày) / đom đóm (ban đêm) bay chậm trên nền. 0 = tắt.")]
        [Range(0, 40)] public int ambientCount = 12;
        [Tooltip("Mỗi đốm phấn hoa / đom đóm sống khoảng bấy nhiêu giây rồi mờ đi, đốm mới hiện chỗ khác.")]
        [Min(.5f)] public float ambientSeconds = 5f;
        [Tooltip("Màu phấn hoa ban ngày (a = độ đậm).")]
        public Color pollenColor = new Color(1f, .97f, .82f, .55f);
        [Tooltip("Màu đom đóm ban đêm (a = độ sáng nhất).")]
        public Color fireflyColor = new Color(.92f, .98f, .45f, .9f);
        [Tooltip("Cỡ mỗi đốm phấn hoa / đom đóm.")]
        [Min(.01f)] public float ambientSize = .16f;
        [Tooltip("Tốc độ trôi của phấn hoa / đom đóm.")]
        [Min(0f)] public float ambientSpeed = .18f;

        [Header("Nút bấm (GDD 9)")]
        [Tooltip("Lúc nhấn nút thu nhỏ còn bấy nhiêu (1 = không đổi).")]
        [Range(.5f, 1f)] public float buttonPressScale = .92f;
        [Tooltip("Thời gian nút thu nhỏ / trở lại (giây).")]
        [Min(.01f)] public float buttonPressSeconds = .1f;

        [Header("Chuyển động phản hồi UI")]
        [Tooltip("Giảm chuyển động trang trí, giữ dấu chọn, trạng thái, âm thanh và kết quả chơi.")]
        public bool reduceUiMotion;
        [Tooltip("Thời gian hiện hộp thoại, giây.")]
        [Min(.01f)] public float popupOpenSeconds = .3f;
        [Tooltip("Thời gian mờ lớp phủ sau khi đóng, giây.")]
        [Min(0f)] public float popupCloseSeconds = .14f;
        [Tooltip("Thời gian một nửa hiệu ứng lá chuyển cảnh, giây.")]
        [Min(.01f)] public float transitionHalfSeconds = .25f;
        [Tooltip("Thời gian nảy của số mới, dấu báo và nút mở khóa, giây.")]
        [Min(.01f)] public float feedbackPulseSeconds = .24f;
        [Tooltip("Tỉ lệ lớn nhất của nhịp nảy phản hồi.")]
        [Range(1f, 1.25f)] public float feedbackPulseScale = 1.12f;
        [Tooltip("Thời gian viền chậu phản hồi sau thao tác đặt, giây.")]
        [Min(.01f)] public float placementFeedbackSeconds = .28f;
        [Tooltip("Thời gian cây nhấc lên khi được chọn, giây.")]
        [Min(.01f)] public float plantSelectSeconds = .15f;
        [Tooltip("Thời gian cây bay khi dùng gợi ý, giây.")]
        [Min(.01f)] public float hintFlightSeconds = .4f;
        [Tooltip("Chu kỳ viền chậu phát sáng, giây.")]
        [Min(.01f)] public float wishBreathSeconds = 1.2f;
        [Tooltip("Thời gian sao rơi và khoảng cách giữa hai sao, giây.")]
        [Min(.01f)] public float starDropSeconds = .4f;
        [Tooltip("Thời gian cây reo vui trước khi hiện popup thắng, giây.")]
        [Min(0f)] public float victoryBounceSeconds = 1.2f;
        [Tooltip("Khoảng cuộn để phát tiếng phản hồi tiếp theo, tính theo đơn vị của canvas.")]
        [Min(1f)] public float scrollTickDistance = 150f;
        [Tooltip("Cửa sổ phát âm do con lăn hoặc quán tính cuối thao tác, giây.")]
        [Min(.01f)] public float scrollTickWindow = .18f;

        [Header("Ước muốn cạnh cây: biểu tượng muốn / không muốn (GDD 4)")]
        [Tooltip("Cỡ vòng ngoài, tính theo cỡ cả biểu tượng (1 = to bằng biểu tượng đất/đèn).")]
        [Range(.3f, 1.2f)] public float relationRingSize = .96f;
        [Tooltip("Cỡ chấm màu cây ở giữa vòng (theo cỡ cả biểu tượng).")]
        [Range(.2f, 1f)] public float relationColorSize = .7f;
        [Tooltip("Độ dày nét viền nâu quanh vòng và quanh chấm màu (theo cỡ cả biểu tượng).")]
        [Range(0f, .15f)] public float relationOutline = .035f;
        [Tooltip("Chiều dài mỗi nét của dấu X đỏ đè lên chấm màu (không muốn đứng cạnh).")]
        [Range(.2f, 1.2f)] public float relationCrossSize = .7f;
        [Tooltip("Độ dày nét dấu X. Mảnh thì nhìn rõ màu cây hơn.")]
        [Range(.03f, .4f)] public float relationCrossThickness = .13f;
        [Tooltip("Cỡ trái tim nhỏ ở góc (muốn đứng cạnh).")]
        [Range(.1f, .8f)] public float relationHeartSize = .42f;
        [Tooltip("Vị trí trái tim so với tâm biểu tượng (theo cỡ cả biểu tượng). x phải, y lên.")]
        public Vector2 relationHeartOffset = new Vector2(.36f, .34f);
        [Tooltip("Màu vòng ngoài khi cây MUỐN đứng cạnh màu đó.")]
        public Color nearRingColor = new Color(.49f, .75f, .29f);
        [Tooltip("Màu vòng ngoài khi cây KHÔNG muốn đứng cạnh màu đó.")]
        public Color avoidRingColor = new Color(.89f, .27f, .24f);

        [Header("Bảng Ước muốn: chỉ hình, thẻ ví dụ đúng / sai (GDD 4)")]
        [Tooltip("Độ cao (px, khung 1080x1920) của biểu tượng ước muốn phía trên hai thẻ, tính từ tâm bảng.")]
        public float wishIconY = 360f;
        [Tooltip("Cỡ biểu tượng ước muốn phía trên (px).")]
        [Min(40f)] public float wishIconSize = 150f;
        [Tooltip("Kích thước mỗi thẻ ví dụ (px): rộng x cao.")]
        public Vector2 wishCardSize = new Vector2(410f, 560f);
        [Tooltip("Khoảng cách giữa thẻ đúng và thẻ sai (px).")]
        [Min(0f)] public float wishCardGap = 40f;
        [Tooltip("Độ cao tâm hai thẻ so với tâm bảng (px). Âm = thấp xuống.")]
        public float wishCardY = -15f;
        [Tooltip("Cỡ hình ví dụ trong thẻ (px): bề rộng lưới 3x3 chậu.")]
        [Min(60f)] public float wishExampleSize = 340f;
        [Tooltip("Độ cao hình ví dụ so với tâm thẻ (px).")]
        public float wishExampleY = 40f;
        [Tooltip("Cỡ dấu đúng / sai ở chân thẻ (px).")]
        [Min(20f)] public float wishMarkSize = 96f;
        [Tooltip("Độ cao dấu đúng / sai so với tâm thẻ (px).")]
        public float wishMarkY = -210f;
        [Tooltip("Màu nền thẻ ĐÚNG (cây cười).")]
        public Color wishGoodCardColor = new Color(.89f, .95f, .81f);
        [Tooltip("Màu nền thẻ SAI (cây khóc).")]
        public Color wishBadCardColor = new Color(.98f, .85f, .83f);
        [Tooltip("Màu viền sáng chậu hợp trong hình ví dụ vị trí (đậm hơn trong game vì thẻ nền sáng).")]
        public Color wishExampleGlowColor = new Color(.96f, .76f, .2f);
        [Tooltip("Độ to viền sáng so với chậu trong hình ví dụ (1 = bằng chậu).")]
        [Range(1f, 1.5f)] public float wishExampleGlowScale = 1.2f;
        [Tooltip("Độ mờ 4 chậu góc trong hình 3x3 (chéo, không tính là cạnh). 0 = ẩn, 1 = rõ như chậu thường.")]
        [Range(0f, 1f)] public float neighbourCornerAlpha = .3f;
        [Tooltip("Cỡ cây trong hình ví dụ, so với khoảng cách một chậu.")]
        [Range(.3f, 1.5f)] public float neighbourPlantScale = .95f;

        [Header("Nhận quà: quà bay lên cộng vào ô đếm (GDD 11, S22/S23)")]
        [Tooltip("Mỗi hạt bay lên tượng trưng cho bấy nhiêu Hạt giống (50 Hạt giống / 10 = 5 hạt bay).")]
        [Min(1)] public int rewardSeedsPerIcon = 10;
        [Tooltip("Số hạt bay nhiều nhất trong một lần nhận quà.")]
        [Range(1, 30)] public int rewardMaxSeedIcons = 10;
        [Tooltip("Cỡ mỗi hạt / món quà đang bay (px, khung 1080x1920).")]
        [Min(20f)] public float rewardIconSize = 96f;
        [Tooltip("Lúc đầu quà bung ra khỏi ô quà xa tối đa bấy nhiêu px.")]
        [Min(0f)] public float rewardBurstRadius = 150f;
        [Tooltip("Thời gian bung ra (giây).")]
        [Min(.01f)] public float rewardBurstSeconds = .22f;
        [Tooltip("Thời gian bay từ chỗ bung tới ô đếm (giây).")]
        [Min(.05f)] public float rewardFlySeconds = .6f;
        [Tooltip("Hạt sau bay chậm hơn hạt trước bấy nhiêu giây (tạo thành chuỗi).")]
        [Min(0f)] public float rewardStagger = .07f;
        [Tooltip("Độ cong đường bay (px). 0 = bay thẳng.")]
        [Min(0f)] public float rewardArc = 260f;
        [Tooltip("Cỡ quà lúc chạm ô đếm so với lúc bay (1 = giữ nguyên).")]
        [Range(.1f, 1.5f)] public float rewardEndScale = .6f;
        [Tooltip("Ô đếm nảy to tới mức này mỗi khi quà chạm vào.")]
        [Range(1f, 2f)] public float rewardPopScale = 1.25f;
        [Tooltip("Thời gian một lần nảy của ô đếm (giây).")]
        [Min(.02f)] public float rewardPopSeconds = .22f;
        [Tooltip("Tiếng leng keng khi quà chạm cách nhau ít nhất bấy nhiêu giây (tránh rè).")]
        [Min(0f)] public float rewardCoinSoundGap = .12f;
        [Tooltip("Bay xong chờ bấy nhiêu giây rồi mới sang bước tiếp.")]
        [Min(0f)] public float rewardEndDelay = .3f;
        [Tooltip("Bảng Thắng (S08) hiện được bấy nhiêu giây thì Hạt giống thưởng màn mới bay lên ô Hạt giống. Đặt sau lúc sao rơi xong.")]
        [Min(0f)] public float levelSeedDelay = 1.4f;

        [Header("Ô đếm Hạt giống (GDD 11): lá và dấu + nằm gọn trong hai đầu tròn")]
        [Tooltip("Tâm chiếc lá cách mép trái ô bấy nhiêu, tính theo chiều cao ô (.5 = giữa đầu tròn).")]
        [Range(.2f, 1.2f)] public float counterIconInset = .5f;
        [Tooltip("Cỡ chiếc lá, tính theo chiều cao ô.")]
        [Range(.2f, .9f)] public float counterIconSize = .5f;
        [Tooltip("Tâm dấu + cách mép phải ô bấy nhiêu, tính theo chiều cao ô (.5 = giữa đầu tròn).")]
        [Range(.2f, 1.2f)] public float counterPlusInset = .5f;
        [Tooltip("Cỡ dấu +, tính theo chiều cao ô.")]
        [Range(.2f, .9f)] public float counterPlusSize = .5f;
        [Tooltip("Khoảng trống giữa con số và chiếc lá / dấu + (px).")]
        [Min(0f)] public float counterGap = 4f;
        [Tooltip("Cỡ chữ con số, tính theo chiều cao ô.")]
        [Range(.2f, .7f)] public float counterFontScale = .4f;
        [Tooltip("Ô Hạt giống ở menu chính (px, khung 1080x1920): rộng x cao.")]
        public Vector2 menuSeedCounterSize = new Vector2(280f, 120f);
        [Tooltip("Ô Hạt giống trên thanh trên lúc chơi (px): rộng x cao.")]
        public Vector2 gameplaySeedCounterSize = new Vector2(310f, 116f);
        [Tooltip("Cạnh nút tạm dừng và trợ giúp trên màn chơi (px).")]
        [Range(132, 164)] public int hudTopButtonSize = 154;
        [Tooltip("Đường kính vùng chạm của ba nút dưới khay cây (px).")]
        [Range(240, 286)] public int hudActionSize = 276;
        [Tooltip("Cỡ chữ tên màn và số lượt ở khung 1080 px.")]
        [Range(46, 60)] public int hudTextSize = 56;
        [Tooltip("Cỡ chữ dưới biểu tượng các nút thao tác khi chơi.")]
        [Range(40, 50)] public int hudActionTextSize = 46;

        [Header("Sạp (GDD 7.2): số vật phẩm đang có")]
        [Tooltip("Chấm đỏ ghi số vật phẩm đang có: lệch so với tâm hình vật phẩm bấy nhiêu px (x sang phải, y lên trên).")]
        public Vector2 shopBadgeOffset = new Vector2(78f, 78f);

        [Header("Chọn chương (GDD 11 S03): tiêu đề nằm trong khung")]
        [Tooltip("Vị trí tâm khung tiêu đề \"Chọn chương\" (px, khung 1080x1920; 0,0 = giữa màn).")]
        public Vector2 chapterTitlePosition = new Vector2(-60f, 849f);
        [Tooltip("Kích thước khung tiêu đề (px): rộng x cao.")]
        public Vector2 chapterTitleSize = new Vector2(560f, 120f);
        [Tooltip("Cỡ chữ tiêu đề.")]
        [Range(20, 100)] public int chapterTitleFont = 60;

        [Header("Menu chính (GDD 11 S02 + GDD 9)")]
        [Tooltip("Vị trí tâm logo (px, khung 1080x1920; 0,0 = giữa màn). y nhỏ hơn = thấp xuống.")]
        public Vector2 menuLogoPosition = new Vector2(0f, 540f);
        [Tooltip("Kích thước logo (px): rộng x cao.")]
        public Vector2 menuLogoSize = new Vector2(920f, 250f);
        [Tooltip("Lúc mở menu: logo rơi xuống, các nút bật lên trong bấy nhiêu giây.")]
        [Min(.05f)] public float menuIntroSeconds = .7f;
        [Tooltip("Logo rơi từ cao hơn chỗ đứng bấy nhiêu px.")]
        [Min(0f)] public float logoDropHeight = 240f;
        [Tooltip("Logo nhấp nhô lên xuống bấy nhiêu px. 0 = đứng yên.")]
        [Min(0f)] public float logoFloatAmplitude = 10f;
        [Tooltip("Một vòng nhấp nhô của logo (giây).")]
        [Min(.2f)] public float logoFloatSeconds = 3.2f;
        [Tooltip("Cô Lúa đung đưa nghiêng tối đa bấy nhiêu độ. 0 = đứng yên.")]
        [Range(0f, 10f)] public float npcSwayDegrees = 1.5f;
        [Tooltip("Một vòng đung đưa của Cô Lúa (giây).")]
        [Min(.2f)] public float npcSwaySeconds = 3.6f;
        [Tooltip("Cô Lúa \"thở\": cao lên tối đa bấy nhiêu phần (0.015 = 1.5%).")]
        [Range(0f, .1f)] public float npcBreath = .015f;
        [Tooltip("Ba cây nhỏ nhảy cao bấy nhiêu px.")]
        [Min(0f)] public float flowerHopHeight = 26f;
        [Tooltip("Một cú nhảy của cây nhỏ (giây).")]
        [Min(.05f)] public float flowerHopSeconds = .45f;
        [Tooltip("Cả ba cây nhảy xong thì nghỉ bấy nhiêu giây rồi nhảy lại.")]
        [Min(0f)] public float flowerHopRest = 2.2f;
        [Tooltip("Nút Chơi phập phồng to tới mức này (1 = đứng yên).")]
        [Range(1f, 1.2f)] public float playPulseScale = 1.04f;
        [Tooltip("Một nhịp phập phồng của nút Chơi (giây).")]
        [Min(.2f)] public float playPulseSeconds = 1.6f;
        [Tooltip("4 nút tròn dưới cùng bật lên cách nhau bấy nhiêu giây.")]
        [Min(0f)] public float menuButtonStagger = .08f;
        [Tooltip("Lúc mở menu, nút Chơi và 4 nút tròn bắt đầu từ cỡ này rồi bật lên đủ cỡ (1 = không bật).")]
        [Range(.1f, 1f)] public float menuPopStartScale = .6f;
        [Tooltip("Số chiếc lá / cánh hoa trôi chậm trên nền menu. 0 = tắt.")]
        [Range(0, 30)] public int menuLeafCount = 7;
        [Tooltip("Cỡ mỗi chiếc lá / cánh hoa (px).")]
        [Min(5f)] public float menuLeafSize = 44f;
        [Tooltip("Một chiếc lá trôi hết màn trong khoảng bấy nhiêu giây.")]
        [Min(1f)] public float menuLeafSeconds = 10f;
        [Tooltip("Độ đậm của lá / cánh hoa (0 = trong suốt, 1 = rõ).")]
        [Range(0f, 1f)] public float menuLeafAlpha = .85f;
        [Tooltip("Màu các chiếc lá / cánh hoa trôi (lần lượt dùng từng màu).")]
        public Color[] menuLeafColors =
        {
            new Color(1f, .78f, .85f), new Color(.82f, .92f, .65f), new Color(1f, .95f, .8f)
        };

        [Header("Cánh hoa rơi khi cây vui (va chạm vật lý thật: Rigidbody2D + Collider2D)")]
        [Tooltip("Số cánh hoa rơi từ một cây vừa vui. 0 = tắt.")]
        [Range(0, 10)] public int cheerPetalCount = 3;
        [Tooltip("Tối đa bấy nhiêu cánh hoa cùng lúc trên màn (đủ thì cây vui sau không thả thêm, cho máy yếu chạy mượt).")]
        [Range(0, 60)] public int cheerPetalMaxAlive = 18;
        [Tooltip("Cỡ mỗi cánh hoa (đơn vị thế giới).")]
        [Min(.02f)] public float cheerPetalSize = .26f;
        [Tooltip("Trọng lực nhân với số này: lớn hơn = rơi nhanh hơn.")]
        [Min(0f)] public float cheerPetalGravity = .6f;
        [Tooltip("Độ nảy khi chạm đất trong chậu (0 = không nảy, 1 = nảy như bóng).")]
        [Range(0f, 1f)] public float cheerPetalBounce = .35f;
        [Tooltip("Cánh hoa văng ngang xa tối đa bấy nhiêu phần nửa mặt đất trong chậu (0 = rơi thẳng, 1 = tới mép chậu).")]
        [Range(0f, 1f)] public float cheerPetalPush = .6f;
        [Tooltip("Cánh hoa nằm trên đất bấy nhiêu giây rồi mờ dần.")]
        [Min(.1f)] public float cheerPetalSeconds = 2.2f;
        [Tooltip("Mờ dần trong bấy nhiêu giây.")]
        [Min(.05f)] public float cheerPetalFadeSeconds = .5f;
        [Tooltip("Cánh hoa bắt đầu rơi từ cao hơn gốc cây bấy nhiêu phần chiều cao chậu.")]
        [Min(0f)] public float cheerPetalStartHeight = 1.1f;
        [Tooltip("Mặt đất cánh hoa chạm vào: cao hơn tâm chậu bấy nhiêu phần chiều cao chậu.")]
        public float cheerPetalGroundHeight = .25f;
        [Tooltip("Bề ngang mặt đất trong chậu, tính theo chiều cao chậu.")]
        [Min(.1f)] public float cheerPetalGroundWidth = .9f;

        [Header("Bảng Cài đặt (GDD 11)")]
        [Tooltip("Chiều cao bảng Cài đặt (px, khung 1080x1920).")]
        [Min(600f)] public float settingsPopupHeight = 1360f;
        [Tooltip("Vị trí hàng đầu tiên (Âm lượng tổng) tính từ giữa bảng (px). Lớn hơn = cao lên.")]
        public float settingsRowTop = 488f;
        [Tooltip("Khoảng cách giữa hai hàng (px).")]
        [Min(60f)] public float settingsRowStep = 132f;
        [Tooltip("Vị trí nút Chơi lại từ đầu (px, tính từ giữa bảng).")]
        public float settingsResetY = -441f;
        [Tooltip("Vị trí nút Cách chơi (px, tính từ giữa bảng).")]
        public float settingsHelpY = -586f;

        public static GameTuning Current
        {
            get
            {
                if (!current)
                {
                    current = Resources.Load<GameTuning>("GameTuning");
                }

                if (!current)
                {
                    // Keep the defaults above when the asset is missing (e.g. a fresh checkout).
                    current = CreateInstance<GameTuning>();
                    current.hideFlags = HideFlags.DontSave;
                }

                return current;
            }
        }
    }
}
