# TREE MATE — Tài liệu thiết kế game (GDD)

> Tagline: **"Bí mật dưới tán cây"** · Thể loại: puzzle xếp chỗ · Mọi lứa tuổi · Tone: dễ thương, chữa lành · Màn hình dọc · Tiếng Việt
> Đây là tài liệu chuẩn của dự án. Code, level, art, âm thanh đều phải khớp với file này.
> Hình ảnh và cách trình bày: theo bộ bản phác giao diện (mockup) S01–S26 (mục 8).

Mục lục: 1 Concept · 2 Luật chơi · 3 Môi trường · 4 Nhu cầu · 5 Nhân vật & cốt truyện · 6 Chương & level · 7 Kinh tế & meta · 8 Art · 9 Animation · 10 Âm thanh · 11 UI/UX · 12 Kỹ thuật · 13 Kế hoạch & hoàn thiện

---

## 1. Concept

Người chơi là Cô Lúa, cô nông dân trẻ vừa thừa kế tiệm cây của bà. Mỗi màn, cô sắp xếp các cây hoa vào chậu sao cho **mọi cây đều vui**. Mỗi cây có vài ước muốn (đất ẩm/khô, vị trí, muốn cạnh/tránh cây màu khác, cần sáng/tối). Môi trường (nắng, mưa, phun nước, đèn đêm) quyết định chậu nào ẩm/khô, sáng/tối.

Cơ chế học từ thể loại "xếp chỗ theo yêu cầu nhân vật". **Toàn bộ nhân vật, tên, art, âm thanh, UI là tự làm mới.** Không dùng tên/hình/âm thanh của game khác trong tài liệu hay asset.

### Vòng lặp một màn
Thoại NPC (nếu có) → hiệu ứng môi trường mở màn → chạm cây xem ước muốn → chạm chậu để đặt → cây đổi mặt ngay → mọi cây vui = thắng → sao + Hạt giống → màn tiếp.

### Vòng lặp dài
Qua màn → mở màn kế trên bản đồ → xong màn 12 → trang nhật ký của bà + mở chương mới (+ mẫu cây mới ở chương 2, 4) → chương 5 kết truyện. Mục tiêu phụ: gom đủ 180 sao (Thành tích).

---

## 2. Luật chơi

### 2.1 Bàn chơi
- Lưới ô vuông **ẩn**, tối đa **7×7**. Mỗi level có khung `w × h` riêng, càng sát càng tốt.
- Mỗi ô là một trong: **Chậu** `P`, **Trống** `.` (lỗ, tạo hình dạng bàn), **Đèn** `L`, **Vòi phun** `S`.
- **Số chậu = số cây.** Không có chậu thừa.
- **Các chậu liền một khối, chạm nhau theo cạnh** (trên/dưới/trái/phải; chạm chéo không tính). Hình dạng tùy level (tam giác, vòng có lỗ, bậc thang…).
- Người chơi chỉ thấy chậu (và đèn/vòi) đặt trên nền. **Không vẽ kệ, khung, ô lưới.**
- Bàn chơi căn giữa phần sàn trống của nền, không đè đồ vật nền (xem mục 8.3 "Vùng bàn chơi").
- Tọa độ: `x` trái → phải, `y` trên → dưới, bắt đầu từ 0.

### 2.2 Bắt đầu màn
- Mọi cây nằm ở **khay chờ** phía dưới.
- Môi trường chạy hiệu ứng mở màn; sau đó đất mỗi chậu hiện rõ ẩm (nâu sẫm) / khô (nâu nhạt, nứt); ở màn đêm chậu sáng/tối hiện rõ.
- **Ẩm/khô và sáng/tối thuộc về CHẬU, cố định suốt màn.** Di chuyển cây không đổi đất.

### 2.3 Điều khiển
- **Chạm 1 cây** (ở khay hoặc trong chậu) → cây được chọn (nhấc lên, viền sáng) + **bảng ước muốn** hiện phía trên khay nếu cây có điều kiện cần hiển thị.
  - **Viền chậu khi chọn cây.** Chậu khóa luôn tắt. Cây tự do làm sáng tối đa mọi chậu có thể đặt, kể cả chậu đã có cây. Nếu cây có yêu cầu về đất, ánh sáng hoặc vị trí, chậu phải thỏa đồng thời tất cả các yêu cầu đó. Bỏ chọn thì tắt viền.
  - **Chương 1 và 2.** Chậu chỉ xét đất, ánh sáng và vị trí. Nếu cây chỉ yêu cầu đứng cạnh một màu, ký hiệu trên cây cho biết màu cần tìm.
  - **Chương 3 đến 5.** Với mỗi màu liên quan đã có trên bàn, điều kiện muốn cạnh cần ít nhất một cây màu đó ở ô sát ngang hoặc dọc. Điều kiện tránh yêu cầu không có cây màu đó ở các ô sát này. Ô chéo không tính. Khi một màu còn hoàn toàn trên khay, hướng dẫn tạm bỏ qua màu đó. Cây đang chọn không tự làm hàng xóm của mình. Ví dụ ở 3.01, cây vàng đầu tiên làm sáng cả bốn chậu khi chưa trồng cây tím. Khi đặt cây tím, chỉ chậu chéo với cây tím còn sáng cho cây vàng trên khay.
  - **Đổi chỗ.** Khi chuyển cây từ một chậu sang chậu có cây khác, viền tính theo vị trí sau đổi. Khi đặt từ khay, viền không gợi ý đẩy cây mang màu đang xét ra khỏi bàn. Viền sáng gợi ý chỗ đặt theo tình trạng hiện tại. Dấu tích, nét mặt và điều kiện thắng luôn xét đủ mọi ước muốn, kể cả màu chưa được trồng.
- **Chạm 1 chậu** → đặt cây vào:
  - Chậu trống: cây vào chậu.
  - Chậu có cây: **hai cây đổi chỗ**. Nếu cây được chọn đến từ khay, cây cũ bị trả về khay.
- Chạm lại cây đang chọn / chạm ra ngoài → bỏ chọn.
- Chạm giữ 1 cây (không chọn) → chỉ xem ước muốn (bong bóng + chậu phát sáng), thả tay thì ẩn.
- Kéo cây: chậu phát sáng (như trên) cũng hiện trong lúc kéo.
- **Kéo thả** vẫn dùng được (yêu cầu đồ án: Input System, Rigidbody2D, trigger chậu): kết quả giống "chạm chọn → chạm đặt". Thả ra ngoài → cây về chỗ cũ, không tốn lượt.

### 2.4 Lượt
- **Mọi lần đặt cây = 1 lượt**: từ khay vào chậu, từ chậu này sang chậu kia, đổi chỗ hai cây, đưa cây về khay — mỗi lần 1 lượt.
- Không tốn lượt: Gợi ý (cây tự bay vào chậu), thả cây ra ngoài / hủy kéo (cây về chỗ cũ), Làm lại.
- Mỗi level có `moveLimit` = **số cây + lượt dư** (thường dư 8, màn thưởng dư 18, màn thử thách dư 3). Hết lượt mà chưa thắng → **thua**. Không giới hạn thời gian.

### 2.5 Thắng / thua
- **Thắng**: mọi chậu có cây VÀ mọi cây Vui. Kiểm tra tự động sau mỗi lần đặt.
- **Thua**: `movesUsed == moveLimit` và chưa thắng → popup Hết lượt (mục 11).

### 2.6 Sao
Theo `movesUsed`, ngưỡng ghi trong level (mặc định ⭐⭐⭐ ≤ số cây + 2, ⭐⭐ ≤ số cây + 5, ⭐ thắng với nhiều lượt hơn; luôn `ngưỡng 3 sao ≤ ngưỡng 2 sao ≤ moveLimit`). Chủ động dùng "+3 lượt" được tối đa 1 sao. Lần hướng dẫn tự động ở 1.08 vẫn tính sao theo số lượt đã dùng. Làm lại không hoàn lượt (bộ đếm giữ nguyên), đưa mọi cây về khay. Sao của level giữ mức cao nhất từng đạt.

### 2.7 Trợ giúp
| Nút | Tác dụng | Giá |
|---|---|---|
| Làm lại | Mọi cây về khay. Không hoàn lượt. | Miễn phí |
| Gợi ý | 1 cây phát sáng và tự bay vào đúng chậu theo một lời giải hợp lệ (ưu tiên lời giải khớp các cây đã đặt đúng). Không tốn lượt. | 1 Gợi ý trong túi, hoặc 30 Hạt giống, hoặc xem quảng cáo |
| +3 lượt | Thêm 3 lượt, giới hạn sao còn 1 trừ lần hướng dẫn tự động ở 1.08. Dùng khi đang chơi hoặc ở popup Hết lượt. | 1 lượt trong túi, hoặc 20 Hạt giống, hoặc xem quảng cáo |

Chấm đỏ có số trên nút = số vật phẩm còn trong túi. Không đủ Hạt giống → popup "Chưa đủ Hạt giống" (xem quảng cáo / Để sau).
Nút +3 lượt dùng biểu tượng **đồng hồ cát** (cùng kiểu với các nút tròn khác) và chữ "+3 lượt"; không dùng hình "+3" riêng. Dùng +3 lượt → chữ "+3" bay **từ nút dưới lên ô "Còn n lượt"** ở thanh trên, số lượt cộng khi chạm (ô nảy nhẹ).

**Quy tắc chung:** mỗi lần người chơi **được cộng** Hạt giống hay vật phẩm (thưởng màn, quà, mua ở Sạp, +3 lượt) đều phải thấy món đó **bay từ chỗ nhận lên chỗ đếm** của nó, số cộng dần khi chạm, ô đếm nảy nhẹ — không cộng im lặng.

### 2.8 Tâm trạng cây
`n` = số ước muốn, `k` = số ước muốn đang thỏa (chỉ tính khi cây ở trong chậu).

| Tâm trạng | Điều kiện | Mặt | Màu | Dáng |
|---|---|---|---|---|
| **Chờ** | Ở khay | Bình thường, chớp mắt | Màu gốc | Đung đưa nhẹ |
| **Vui** | `k == n` (không có ước muốn → luôn Vui) | Mắt cong ^^, cười | Sáng hơn 15% | Thẳng, nảy nhẹ |
| **Buồn** | `0 < k < n` | Lông mày chéo, mếu | Xỉn 25% | Hơi rũ |
| **Khóc** | `k == 0`, `n > 0` | Nhắm mắt, 2 giọt lệ | Xỉn 45%, ngả nâu | Rũ hẳn |
| **Cười** (1 lần) | Vừa chuyển sang Vui | Cười toe | Bùng sáng | Nảy + hiệu ứng vui (mục 7.4) |

Bong bóng ước muốn: ước muốn đang thỏa có dấu ✓ xanh lá nhỏ, chưa thỏa thì icon hơi mờ. **Không chứa ước muốn vị trí** (vị trí thể hiện bằng chậu phát sáng, mục 2.3). Cây chỉ có ước muốn vị trí → không hiện bong bóng, chỉ phát sáng chậu.

**Chậu phát sáng (mục 2.3)**: viền sáng vàng kem `#FFE9A8` ôm quanh vành chậu, nhịp thở nhẹ (độ đậm 60% ↔ 100%, chu kỳ 1.2s). Không đổi màu đất (để không lẫn với đất ẩm/khô hay chậu sáng/tối ở màn đêm), không tia, không lấp lánh. Đặt cây vào chậu phát sáng → mọi ước muốn về chậu thỏa; cây Vui khi ước muốn cạnh cây (nếu có) cũng thỏa.

---

## 3. Môi trường (mỗi level đúng 1 môi trường)

| Môi trường | Mã | Đất | Ánh sáng | Hiệu ứng mở màn |
|---|---|---|---|---|
| **Nắng** | `sun` | Mọi chậu **khô** | Không dùng | Nắng nhẹ, chim hót |
| **Mưa** | `rain` | Chậu được NPC che ô (`rainCovered`) **khô**, còn lại **ẩm** | Không dùng | NPC chạy ra che ô (ô **to, che kín cả chậu**) → mưa 2s → tạnh → **ô biến mất** cùng mây → đất đổi màu. Ô **chỉ có lúc mưa**; sau đó chậu khô nhận ra qua đất khô nứt |
| **Phun nước** | `spray` | Chậu trong **8 ô quanh** vòi `S` **ẩm**, còn lại khô | Không dùng | NPC bật vòi → nước phun → đất đổi màu |
| **Đêm** | `night` | Mọi chậu **khô** | Chậu trong **8 ô quanh** đèn `L` **sáng**, còn lại **tối** | Nền tối → NPC bật đèn → chậu sáng hiện rõ |

- Được nhiều đèn/vòi trong 1 level. Không có vật cản.
- Ước muốn đất chỉ có ở `rain`/`spray`. Ước muốn sáng/tối chỉ có ở `night`.
- Màn đêm: chậu sáng phân biệt bằng **đất sáng màu hơn**; không vẽ vầng sáng, không vòng tròn quanh đèn.

---

## 4. Ước muốn (nhu cầu)

Mỗi cây tối đa **5 ước muốn**, không có ước muốn ẩn. Chỉ hiện khi chạm vào cây.

| Mã `type` | Giá trị | Ý nghĩa | Thỏa khi | Icon |
|---|---|---|---|---|
| `soil` | `wet` / `dry` | Muốn đất ẩm / khô | Chậu ẩm / khô | **Chỉ mảng đất, không vẽ chậu**: mảng đất nâu sẫm ẩm / mảng đất nâu nhạt nứt |
| `position` | `edge` | Muốn ở rìa | Chậu nằm ở cột trái nhất / phải nhất hoặc hàng trên nhất / dưới nhất **trong số các chậu** (đèn/vòi không tính vào khung) | Không có icon — chậu hợp lệ phát sáng |
| `position` | `center` | Muốn ở giữa | Không phải rìa | Không có icon — chậu hợp lệ phát sáng |
| `position` | `top` | Muốn ở hàng trên cùng | `y ==` hàng nhỏ nhất có chậu | Không có icon — chậu hợp lệ phát sáng |
| `position` | `bottom` | Muốn ở hàng dưới cùng | `y ==` hàng lớn nhất có chậu | Không có icon — chậu hợp lệ phát sáng |
| `near` | màu X | Muốn cạnh cây màu X | ≥1 cây màu X ở **4 ô kề** | **Chỉ màu**: chấm màu X trong **vòng xanh lá**, tim nhỏ ở góc (không vẽ hình nhận diện màu) |
| `avoid` | màu X | Không muốn cạnh cây màu X | Không có cây màu X ở 4 ô kề | **Chỉ màu**: chấm màu X trong **vòng đỏ**, **✕ đỏ đè lên giữa chấm** như biển cấm (không để ✕ bên cạnh) |
| `light` | `lit` / `dark` | Muốn chỗ sáng / tối | Chậu sáng / tối | Bóng đèn bật / tắt |

Quy ước: quan hệ giữa cây = **4 hướng**; vùng đèn/vòi = **8 hướng**. Cây không tính với chính nó. `near`/`avoid` áp dụng cho **mọi** cây màu đó, kể cả cùng màu với nó.

**Mọi trường hợp của ước muốn cạnh cây (người chơi phải hiểu đúng như sau):**
- Chỉ xét **màu**. Không có "cây A muốn cạnh cây B": cây màu X **nào** cũng được tính như nhau.
- "Cạnh" = chậu sát **trên / dưới / trái / phải**. **Đứng chéo không tính.** Hai chậu cách nhau một ô trống, đèn hoặc vòi **không** phải cạnh.
- `near` X: chỉ cần **ít nhất 1** cây X đứng cạnh (có thêm cây X hay cây màu khác cũng không sao).
- `avoid` X: **không cây X nào** được đứng cạnh (cây màu khác thì được; đứng chéo thì được).
- Ước muốn cùng màu với chính cây (vd cây hồng muốn cạnh hồng) = muốn cạnh **một cây hồng khác** (thẻ ví dụ vẽ hai cây hồng đứng sát).
- Chậu trống và cây còn ở khay không tính. Vì vậy ước muốn cạnh cây có thể đang ✓ rồi mất khi đặt thêm cây (hoặc ngược lại) — đúng luật; thắng chỉ xét lúc **mọi chậu đã đầy**.
- Thắng chỉ cần mọi cây Vui theo luật, **không** cần khớp lời giải mẫu: mọi cách xếp đúng luật đều thắng.

### Lộ trình mở ước muốn
| Chương | Ước muốn mới | Số ước muốn/cây |
|---|---|---|
| 1 Tiệm cây | Đặt cây, `position`, xem trước và đổi chỗ | 0–2 |
| 2 Vườn | `near` theo màu và hình, phun nước ở 2.03, `soil` ở 2.05 | 0–2 |
| 3 Ban công | `avoid`, bàn có lỗ, mưa ở 3.05 | 0–3 |
| 4 Chợ hoa | Kề đủ hai màu, đêm và ước muốn sáng/tối ở 4.07 | 0–3 |
| 5 Nhà kính | Tránh đồng thời hai màu | 0–3 |

### Popup "Ước muốn" (lần đầu gặp, bản phác S18) — **chỉ hình, không chữ mô tả**
**Mô tả ước muốn chỉ bằng hình ảnh, không dùng từ ngữ** (popup, hướng dẫn, trang Cách chơi). Popup gồm: tiêu đề "Ước muốn", **biểu tượng ước muốn** đúng như trong bong bóng (vị trí: không có biểu tượng), dưới là **2 thẻ ví dụ**: thẻ xanh nhạt **✓** (cây ở giữa **cười**) và thẻ hồng nhạt **✗** (cây ở giữa **khóc**); nút "Đã hiểu". Thẻ dùng cây thật (đúng màu, theo cài đặt Hình nhận diện màu), chậu thật. Hình 3×3: 4 chậu góc mờ (chéo không tính).

| Ước muốn | Thẻ đúng ✓ | Thẻ sai ✗ |
|---|---|---|
| `soil` ẩm / khô | Cây trong chậu đất ẩm / khô | Cây trong chậu đất ngược lại |
| `light` sáng / tối | Cây trong chậu sáng cạnh đèn bật / chậu tối | Ngược lại |
| `position` | 3×3, chậu hợp phát sáng, cây đứng ở chậu sáng | Cây đứng ở chậu không sáng |
| `near` X | 3×3, cây X đứng **sát** (bên phải) | Cây X chỉ đứng **chéo** |
| `avoid` X | Cây X đứng **chéo**, cây màu khác đứng sát | Cây X đứng **sát** |

---

## 5. Nhân vật & cốt truyện

### 5.1 Cây — 5 màu hoa, 1 khung hình
Không có loài cây, không tên, không tính cách riêng. Ghép bộ phận (vẽ 1 lần, tô màu bằng code/shader):
- **Đầu-hoa** (~60% chiều cao) = khuôn mặt: 6–8 cánh tròn mập quanh mặt tròn, viền mềm.
- **Thân** ngắn xanh lá, **2 lá nhỏ** hai bên.
- **Mặt**: lớp riêng theo tâm trạng (Chờ/Vui/Buồn/Khóc/Cười), má hồng.
- **Huy hiệu hình dạng** trên đỉnh đầu (cho người mù màu).
- Có 3 mẫu ngoại hình mở dần (mục 7.4); mọi mẫu giữ màu + huy hiệu + 5 mặt.

| Màu | Mã | Hình dạng | Pastel gốc |
|---|---|---|---|
| Hồng (chữ hiện "hồng", trước là "đỏ") | `red` | Tròn ● | `#F4A3A8` |
| Vàng | `yellow` | Sao ★ | `#F7D978` |
| Xanh dương | `blue` | Giọt 💧 | `#9CC8F0` |
| Tím | `purple` | Tim ♥ | `#C7A8E8` |
| Cam | `orange` | Tam giác ▲ | `#F8BC8A` |

### 5.2 NPC
- **Cô Lúa** (nhân vật chính): nón lá, áo xanh lá nhạt, tạp dề nâu, tóc tết.
- **Chú Mạ** (hàng xóm, chủ Sạp): mũ rơm, áo caro cam, quần yếm.
- Hoạt động: che ô (mưa), cầm vòi (phun), bật đèn (đêm), nói thoại đầu chương (nửa người + bảng tên, bản phác S17).

### 5.3 Cốt truyện
Cô Lúa thừa kế tiệm cây nhỏ của bà. Mỗi chương cô mở rộng sang nơi mới và nhặt được 1 trang nhật ký của bà. Chương 5 (Nhà kính) hé lộ "bí mật dưới tán cây": bà đã gieo một hạt giống đặc biệt dành cho cô.

| Chương | Thoại mở đầu | Trang nhật ký (xong màn 12) |
|---|---|---|
| 1 Tiệm cây | Lúa: "Tiệm của bà giờ là của mình rồi!" · Mạ: "Cây nào cũng có ước muốn riêng đó cháu." | Ngày đầu bà mở tiệm, cây đầu tiên bà trồng. |
| 2 Vườn | Lúa: "Bà để lại cho mình cả một khu vườn!" · Mạ: "Cháu xem cây nào muốn đứng cạnh nhau nhé." | Những đêm bà thắp đèn trong vườn. |
| 3 Ban công | Lúa: "Cây trên ban công hơi khó tính…" | Bà dặn: có cây không hợp nhau, đừng ép đứng cạnh. |
| 4 Chợ hoa | Mạ nói “Ra chợ hoa thôi, đông vui lắm!” rồi nhắc “Có một số cây ưa sáng hoặc tối đó nhé!” | Bà kể về chậu cây nhỏ ở cuối sạp. |
| 5 Nhà kính | Lúa: "Chìa khóa nhà kính… bà giấu ở đây!" | Hạt giống đặc biệt bà để lại cho Lúa. Kết game. |

Mỗi đoạn thoại 2–4 bong bóng, ≤ 60 ký tự/bong bóng, có nút "Tiếp" và "Bỏ qua". Chữ nằm trong `vi.json`.

---

## 6. Chương & level

5 chương × 12 màn = **60 màn** (39 thường, 16 thưởng, 5 thử thách). Thắng một màn để mở màn kế. Màn 12 là thử thách khó nhất chương, mở nhật ký và chương tiếp theo. Phần thưởng giữ theo mục 7.

Mỗi cơ chế chỉ được giới thiệu một lần. Nắng là trạng thái mặc định, không thêm yêu cầu cho cây. Ở 2.03 vòi nằm trên cột giữa. Tay chỉ chậu ướt ngay dưới vòi, rồi chỉ chậu ướt bên phải trong khi hai đường nước tỏa chéo sang hai bên. Hàng dưới khô. Người chơi chỉ cần áp dụng luật vị trí đã học. Đến 2.05 cây mới yêu cầu đất ẩm hoặc khô. Ở 4.07, gộp phần đèn và ước muốn sáng/tối vào cùng một bài. Màn 4.08 dùng đèn cùng điều kiện đứng cạnh. Màn 4.09 là mưa, 4.10 là vòi phun, 4.11 là nắng, 4.12 là đêm. Thời tiết mới xuất hiện cách nhau 14 màn, lần lượt là nắng ở 1.01, phun nước ở 2.03, mưa ở 3.05 và đêm ở 4.07.

| Chương | Điểm mục tiêu V6.8 và môi trường từ 01 đến 12 (N nắng, P phun, M mưa, Đ đêm) | Màn thưởng |
|---|---|---|
| 1 | 10N · 11N · 12N · 13N · 12N · 16N · 23N · 17N · 27N · 30N · 28N · 33N | 5, 11 |
| 2 | 25N · 26N · 27P · 28N · 27P · 31N · 36N · 41P · 30N · 39P · 37N · 44P | 5, 9, 11 |
| 3 | 35N · 37P · 38N · 37N · 43M · 46P · 44M · 50N · 47P · 53M · 56P · 60M | 4, 7, 9, 11 |
| 4 | 43N · 46P · 45M · 50N · 55M · 60P · 58Đ · 52Đ · 58M · 60P · 62N · 66Đ | 3, 7, 8 |
| 5 | 49P · 51Đ · 58Đ · 62P · 61Đ · 64P · 54P · 59Đ · 66Đ · 64P · 72Đ · 75P | 2, 5, 7, 10 |

Ở 4.07, người chơi thấy câu “Chậu quanh đèn hợp với cây ưa sáng.” Tiếp theo là hình minh họa ước muốn ánh sáng. Cây xanh cần chậu sáng, cây tím cần chậu tối, hai cây còn lại đứng ở đâu cũng được. Bỏ qua thì kết thúc cả hai bước. Nếu đã xem bài đèn cũ, người chơi chỉ xem phần ước muốn còn thiếu khi vào lại 4.07. Màn 4.12 có hai đèn ở phía trên cột 1 và cột 5, đèn thứ ba ở ô trống hàng 3 cột 4. Hai đèn phía trên chiếu bốn chậu, đèn ở giữa chiếu tám chậu quanh nó. Còn lại chín chậu tối. Giữ 21 cây, 63 điều kiện, 29 lượt, ngưỡng 3 sao là 23 lượt và 2 sao là 26 lượt. Điểm bộ giải là 63, điểm mục tiêu là 66.

### Độ khó của màn giới thiệu

15 màn giới thiệu có tối đa hai cây có yêu cầu và tối đa hai điều kiện cho cả bàn. Bàn đầu có hai cây tự do. 1.01 giữ nguyên bước “Chạm vào chậu để đặt cây”. Màn 3.02 vẫn có lỗ và không hiện lại hướng dẫn này. Các bài còn lại dùng bốn cây, riêng 2.03 và 5.01 dùng sáu để minh họa phạm vi tưới và tránh hai màu. Riêng 4.07 dạy cả vùng đèn và ước muốn sáng/tối. Những cây khác có thể đứng ở mọi chậu. Bàn 2.01 có một cây tím muốn cạnh cây cam, hai màu và bốn chậu. Đứng chéo không tính.

Giữ điểm mục tiêu V6.8, loại màn và độ khó của cả 5 màn cuối. Lịch thời tiết của từng chương theo bảng dưới đây. 2.02, 2.04 và 2.06 là màn chơi thường. Các biểu tượng trên cây giúp nhận ra màu và không tạo luật mới. Người chơi tự đặt cây ngay từ đầu. Điểm bộ giải của màn giới thiệu không được tăng. Giữ số lượt dư, ngưỡng sao tính theo số cây mới. Khi chọn cây tự do, viền chậu sáng liên tục ở mức tối đa và tắt ngay khi bỏ chọn.

### Lịch giới thiệu cơ chế

| Chương | Màn giới thiệu theo thứ tự | Nắng | Phun | Mưa | Đêm |
|---|---|---:|---:|---:|---:|
| 1 · Tiệm cây | 01 đặt cây, 02 vị trí, 03 kéo xem trước, 04 đổi chỗ, 05 làm lại, 06 gợi ý, 08 thêm 3 lượt | 12 | 0 | 0 | 0 |
| 2 · Vườn | 01 kề màu, 03 vòi phun, 05 đất ẩm/khô | 7 | 5 | 0 | 0 |
| 3 · Ban công | 01 tránh nhau, 05 mưa và ô che | 4 | 4 | 4 | 0 |
| 4 · Chợ hoa | 01 kề hai màu, 07 vùng đèn và ước muốn sáng/tối | 3 | 3 | 3 | 3 |
| 5 · Nhà kính | 01 tránh hai màu. Các màn sau kết hợp luật cũ | 0 | 6 | 0 | 6 |

### Thời tiết trong Nhà kính

Nhà kính chỉ có đêm và phun nước. Giữ nguyên điểm độ khó, số cây, số điều kiện, số lượt và ngưỡng sao từng màn. Màn 5.01 vẫn giới thiệu tránh hai màu và 5.12 vẫn là thử thách khó nhất chương.

- Mỗi màn đêm có từ hai đến bốn đèn. Mỗi đèn chiếu ít nhất một chậu mà các đèn khác không chiếu tới. Đèn có thể nằm trên bàn ở ô trống, ở hàng ngay trên hoặc sát hai cạnh bên. Chỉ đèn trong Nhà kính được dùng cột ngoài cùng bên trái hoặc bên phải, ngang hàng với chậu. Đèn không làm thay đổi cách xác định vị trí rìa và giữa.
- Giữ nguyên vị trí tất cả chậu, màu và thứ tự cây cùng lời giải mẫu. Điều chỉnh yêu cầu ưa sáng hoặc tối theo vùng đèn của từng màn.
- Màn 5.04 và 5.10 dùng hai vòi phun tưới đúng hàng trên. Cây cần hàng trên chuyển sang cần đất ẩm.
- Màn 5.07 có 12 chậu, vòi ở hàng 2 cột 1 tưới hàng 1 cột 1, hàng 1 cột 2 và hàng 3 cột 2. Đổi yêu cầu ẩm và khô để giữ các nhóm vị trí phù hợp với từng cây.
- Màn 5.08 vẫn có cây 5 cần sáng, cây 3 và 14 cần tối. Các yêu cầu kề và tránh giữ nguyên.

| Màn | Số đèn | Chậu sáng | Chậu tối |
|---|---:|---:|---:|
| 5.02 | 2 | 4 | 8 |
| 5.03 | 3 | 10 | 7 |
| 5.05 | 3 | 9 | 7 |
| 5.08 | 4 | 8 | 8 |
| 5.09 | 3 | 11 | 9 |
| 5.11 | 4 | 13 | 6 |

### Quy trình tạo level
- Bảng duyệt [Tree_Mate_60.csv](tools/levels/Tree_Mate_60.csv) lưu mã màn gốc V6.8, điểm, lượt và ngưỡng sao. Giữ số lượt dư của từng màn, kể cả các màn được thêm 2 lượt.
- [Tree_Mate_60.json](tools/levels/Tree_Mate_60.json) lưu bố cục, thời tiết, cây theo thứ tự khay, ước muốn và lời giải. Đánh số chậu từ 0 theo hàng từ trên xuống, bỏ qua ô trống.
- Trong Unity chọn **TreeMates → Levels → Import approved levels...** để nạp lại. Công cụ kiểm tra lời giải và điểm trước khi ghi đè các chương được chọn. Game đọc asset trong GameCatalog, không cần nạp tệp thiết kế khi chạy.
- Kiểm tra bằng CampaignLevelTests và báo cáo `Logs/TreeMates/difficulty.csv`. Màn 12 phải đứng đầu từng chương theo cả điểm mục tiêu lẫn điểm bộ giải.

### Dữ liệu level
Trong Unity, level là **ScriptableObject** `LevelDefinition` trong `LevelCatalog`. Đây là bản ghi thật của màn 1.01 trong mảng `levels` của tệp nhập.

```json
{
  "id": "c1-l01",
  "source": "c1-l01",
  "kind": 0,
  "environment": 0,
  "grid": [
    "PP"
  ],
  "fixtures": [],
  "moveLimit": 10,
  "threeStarMoves": 4,
  "twoStarMoves": 7,
  "targetDifficulty": 10,
  "score": 9.288,
  "plants": [
    {
      "color": 0,
      "slot": 0,
      "needs": []
    },
    {
      "color": 1,
      "slot": 1,
      "needs": []
    }
  ]
}
```
- `kind` nhận 0 (thường), 1 (thưởng) hoặc 2 (thử thách). `environment` nhận 0 (nắng), 1 (mưa), 2 (phun) hoặc 3 (đêm).
- Mỗi hàng trong `grid` gồm chậu `P` và ô trống `.`. `fixtures` lưu tọa độ mái che, vòi phun hoặc đèn theo môi trường. `plants[i].slot` là chỉ số chậu trong lời giải.
- `source` lưu ID gốc V6.8 để đối chiếu. `score` là điểm bộ giải đếm tối đa 50 lời giải.

---

## 7. Kinh tế & meta

### 7.1 Hạt giống 🌱 (tiền duy nhất)
| Nguồn | Số |
|---|---|
| Mỗi sao lần đầu đạt | +10 |
| Màn thưởng (lần đầu) | +50 |
| Màn thử thách (lần đầu) | +100 + 1 Gợi ý + 1 lần +3 lượt |
| Gói Sạp | +500 |
Chỉ tiêu cho **Gợi ý (30)** và **+3 lượt (20)**. Chơi lại màn cũ chỉ nhận thêm Hạt giống cho sao mới đạt.

### 7.2 Sạp (Chú Mạ, bản phác S14)
- Vật phẩm: Gợi ý (30 🌱, hoặc xem quảng cáo), +3 lượt (20 🌱, hoặc xem quảng cáo). Mua xong vào túi.
- Mỗi ô hàng có **chấm đỏ số** trên hình món hàng (giống chấm số trên nút Gợi ý / +3 lượt trong màn chơi) = số đang có trong túi. Bấm mua → Hạt giống trừ ngay (ô Hạt giống nảy nhẹ), món vừa mua **bay từ nút mua (dưới) lên hình món hàng (trên)**, chấm số +1, nảy.
- Gói đặc biệt: "Gỡ quảng cáo + 500 Hạt giống" (IAP duy nhất).
- **Không có đồ trang trí, không có màn Tiệm**.

### 7.3 Quảng cáo
Chỉ quảng cáo có thưởng, người chơi tự bấm xem. Không có quảng cáo ép xem. Bản đầu (Phase 1) có thể chưa bật quảng cáo: nút xem quảng cáo ẩn đi.

### 7.4 Sổ cây — mẫu cây và hiệu ứng vui (bản phác S25)
Nơi **chọn ngoại hình** cho từng màu hoa. Chỉ đổi hình/hiệu ứng, **không đổi luật**, không bán, không quảng cáo.

| Bậc | Mẫu cây | Hiệu ứng khi cây chuyển sang Vui | Mở khi |
|---|---|---|---|
| 1 | Nụ hoa (mẫu gốc) | Tim bay | Có sẵn |
| 2 | Hoa nở to, nhiều cánh | Cánh hoa bay | Xong màn 12 Chương 2 |
| 3 | Hoa to có vương miện lá | Cầu vồng nhỏ + tim | Xong màn 12 Chương 4 |

- Mỗi màu chọn riêng 1 mẫu + 1 hiệu ứng đã mở; khi mở bậc mới, mặc định tự chuyển sang bậc mới.
- Khi mở: popup "Mẫu mới!" (sau popup Chương mới), nút "Xem" (mở Sổ cây) / "Để sau"; nút Sổ cây ở menu có chấm đỏ đến khi mở xem.

### 7.5 Thành tích (bản phác S26)
Tổng sao `x/180`; 5 dòng chương `x/36` + thanh tiến độ (chương khóa màu xám); dòng "Qua màn không dùng Gợi ý: n". Chỉ để xem, không có thưởng.

### 7.6 Nhật ký (bản phác S16)
5 trang, mỗi trang mở khi xong màn 12 của chương. Sổ gáy xoắn, chữ viết tay, hình minh họa nhỏ; mũi tên trái/phải và chấm số trang (trang khóa có ổ khóa). Nút Nhật ký có chấm đỏ khi có trang mới.

### 7.7 Analytics (khi phát hành)
Bắt đầu/thắng/thua mỗi level, số lượt, số gợi ý, level bỏ cuộc → tìm level quá khó.

---

## 8. Art

### 8.1 Chuẩn hình ảnh = bộ bản phác giao diện
Bộ bản phác giao diện S01–S26 là **chuẩn bắt buộc** về phong cách và cách trình bày. Game phải nhìn giống các ảnh này. Nếu ảnh và luật khác nhau → làm theo luật, giữ phong cách của ảnh.

- **Nét vẽ**: 2D phẳng kiểu sticker, viền nâu đậm `#5A3E2B` dày đều (~6px ở 1080), không viền đen, bóng đổ mềm rất nhẹ, mọi góc bo tròn, tone pastel ấm.
- **Cây**: như mục 5.1, mặt to, má hồng.
- **Chậu**: đất nung cam nâu vành dày; đất khô nâu nhạt có vết nứt, đất ẩm nâu sẫm. Bàn chơi chỉ có chậu liền cạnh trên nền: **không kệ, không lưới, không giọt nước, không vòng gợi ý, không vầng sáng đèn**. Ngoại lệ duy nhất: viền sáng chậu hợp lệ khi đang chọn cây có ước muốn vị trí (mục 2.8).
- **Nền**: mỗi chương 1 tranh nền ấm (tiệm gỗ, vườn, ban công, chợ hoa, nhà kính) có cây treo, cửa sổ; giảm tương phản để chậu và cây nổi lên. Đêm: cùng tranh, tông xanh tím.
- **Chữ**: font tròn mập đủ dấu tiếng Việt, màu nâu `#5A3E2B`, tiêu đề to đậm, **không chữ cong/vòm**.
- **Gọn**: không lấp lánh, không pháo giấy, không vầng sáng trong popup.

### 8.2 Bảng màu
| Nhóm | Màu |
|---|---|
| Đất khô / ẩm | `#D2B48C` / `#6B4A2E` |
| Chậu | thân `#B7744F`, vành `#C98B66`, viền `#8A5236` |
| Nền ngày | kem `#FFF6E5`, xanh lá nhạt `#D8EFC8`, trời `#CDEBFA` |
| Nền đêm | xanh đêm `#2B3352`, tím đêm `#3D3560`, đèn `#FFE9A8` |
| UI | xanh lá `#8CCB7E`, kem `#FFF6E5`, nâu chữ `#5A3E2B`, cam `#F6A65A`, hồng `#F4A3A8` |

Chậu và đất dùng chung mọi chương. Màn đêm phủ tối bằng code; chậu sáng giữ màu đất sáng hơn.

### 8.3 Kích thước
- Thiết kế chuẩn **1080×1920** dọc, co giãn theo safe-area.
- **Không bao giờ kéo giãn/méo hình** ở bất kỳ tỉ lệ màn hình nào (9:16, 9:19.5, 9:20, 3:4…). Mọi hình (nền, chậu, cây, mặt, nhân vật, icon, nút tròn) chỉ phóng to/thu nhỏ **đều hai chiều**. Chỉ khung 9-slice (popup, nhãn bo tròn, khay, nút chữ nhật) được đổi dài/rộng, góc và viền giữ nguyên.
- **Nền phủ kín cả màn hình** kiểu "cover" (phóng đều tới khi kín, phần thừa ở mép bị cắt), **không có viền đen**. Giao diện và bàn chơi nằm trong khung 1080×1920 an toàn ở giữa; màn dài/rộng hơn chỉ lộ thêm nền.
- Bàn chơi tự co theo map, theo **Vùng bàn chơi** dưới đây.

#### Vùng bàn chơi (màn chơi)
- Là **phần sàn trống** của nền chương: từ ngay dưới đáy đồ vật nền (quầy, bình tưới, bảng, ghế, cổng hoa, lan can, sạp hoa, kệ…) xuống tới trên mép khay chờ, chừa lề ~24px mỗi phía.
- Mép trên vùng (tính theo tỉ lệ chiều cao ảnh nền, từ trên xuống), lưu trong dữ liệu chương để chỉnh được: Ch1 Tiệm `0.32` · Ch2 Vườn `0.32` · Ch3 Ban công `0.34` · Ch4 Chợ hoa `0.40` · Ch5 Nhà kính `0.37`. Màn đêm dùng cùng số với chương đó.
- Cả năm chương dùng chung cách căn sàn. Phóng nền đồng đều để phủ kín màn hình và căn đường bắt đầu sàn theo chiều cao bàn. Giới hạn trên của sàn là `GameTuning.maxFloorTop` so với tâm vùng an toàn. Tính cả đèn, vòi phun và cây đã trồng khi căn giữa bàn. Hàng hoa đầu chừa khoảng cách với đèn và vòi ở phía trên.
- Bảng ước muốn nằm giữa bàn và khay, căn ngang theo tâm vùng an toàn. Chỉ dành chỗ nếu màn có ít nhất một điều kiện hiển thị trên bảng. Bàn nhiều hàng có thể thu nhỏ bảng đồng đều đến `GameTuning.minWishStripScale`. Vị trí chậu giữ nguyên khi đổi cây. Mũi tên cuộn nằm trong khay, phía còn cây.
- Trong phần giới thiệu thời tiết, căn nút Bỏ qua dưới bộ đếm hạt giống. Nhân vật đứng bên cạnh chậu khi trời nắng hoặc cạnh thiết bị khi bật vòi hay đèn.
- **Chậu và cây trong chậu nằm gọn trong vùng này**, không đè lên đồ vật nền, khay, thanh trên hay thanh nút dưới. Bàn chơi **căn giữa** vùng cả ngang lẫn dọc. Bong bóng ước muốn và hiệu ứng tạm được phép nổi đè lên nền.
- Chậu xếp **sát đều**: khoảng cách cột/hàng cố định theo cỡ chậu (cây hàng dưới được phép che chân cây hàng trên). Bàn cao (bị giới hạn theo chiều dọc, như 6–7 hàng) được **xếp hàng khít hơn** (khoảng hàng tối thiểu ~85% khoảng cột) để chậu to hơn; vẫn phải thấy rõ đất ẩm/khô của mọi chậu. **Không giãn khoảng cách để lấp chỗ trống**: bàn nhỏ thì cỡ chậu dừng ở mức tối đa (~260px/ô ở 1080×1920) và để trống xung quanh.
- Bàn lớn thu nhỏ đều cho vừa vùng. Vùng chạm mỗi chậu = cả ô của nó (bàn 6–7 hàng có thể dưới 120px; chấp nhận, không vượt ra ngoài ô).
- Sprite cây/chậu **512×512**, đóng gói Sprite Atlas.

### 8.4 Bộ khung giao diện (dùng lại cho mọi màn)
| Thành phần | Mẫu | Quy định |
|---|---|---|
| **Popup** | S10 | Phủ tối ~55% lên màn sau; khung kem viền nâu dày bo 48px; **dải tiêu đề** viên thuốc nhô lên mép trên; nút X tròn cam góc phải (nếu đóng được); ruột trơn. Popup thưởng cao bằng nhau (S22 = S23). |
| **Màu dải tiêu đề** | S08–S26 | Tuyệt vời! vàng · Hết lượt rồi… xanh xám · Tạm dừng kem cam · Cài đặt cam đất · Bắt đầu lại? hồng · Chưa đủ Hạt giống vàng · Ước muốn xanh lá nhạt · Chương mới! vàng · Mẫu mới! hồng · Tiếp tục xanh lá nhạt · Quà thưởng! vàng · Thử thách xong! cam đậm + vương miện nhỏ · Cách chơi xanh lá · Sổ cây cam · Thành tích vàng |
| **Trang toàn màn** | S24–S26 | Nền kem, khung lớn cùng kiểu popup, dải tiêu đề + nút X. |
| **Nút chính** | S08 "Tiếp" | Viên thuốc xanh lá viền nâu, chữ nâu đậm, icon trái nếu là hành động. Mỗi màn 1 nút chính. |
| **Nút phụ** | S08 "Chơi lại" | Viên thuốc kem viền nâu, nhỏ hơn. |
| **Nút nguy hiểm / mua** | S12, S14 | Hồng / cam. |
| **Nút tròn** | S02, S05 | Tròn kem viền nâu, icon + chữ dưới; "+3 lượt" nền cam; chấm đỏ số ở góc. |
| **Thanh trên** | S05 | Viên thuốc kem: [Tạm dừng] [Chương x · Màn y] [Còn n lượt] [🌱 120 +]. |
| **Ô quà** | S22, S23 | Ô vuông kem viền vàng, icon to + số to, tên bên dưới. |
| **Thẻ** | S03, S26 | Thẻ kem viền nâu; khóa = xám + ổ khóa + dòng lý do. |
| **Thanh tiến độ / trượt / công tắc** | S11, S26 | Rãnh xám nhạt, phần đầy xanh lá, núm trắng viền nâu. |

Kích thước ở 1080×1920: nút chính cao 150px, rộng ~70% khung; nút tròn 170px; chữ tiêu đề 64px, chữ nút 52px, chữ thường ≥ 36px; vùng chạm ≥ 120px.

### 8.5 Bảng màn ↔ bản phác
| Màn | Bản phác |
|---|---|
| Splash | S01 |
| Menu chính | S02 |
| Chọn chương | S03a, S03b |
| Bản đồ level | S04a–e (nền 5 chương) + S04 (chậu, sao, mũi tên, khóa, trăng) |
| Gameplay ngày / đang chọn cây / đêm | S05, S06, S07 |
| Thắng / Hết lượt / Tạm dừng | S08, S09, S10 |
| Cài đặt / Bắt đầu lại | S11, S12 |
| Sạp / Chưa đủ Hạt giống | S14, S15 |
| Nhật ký / Thoại mở chương | S16, S17 |
| Ước muốn / Hướng dẫn 1-1 | S18, S19 |
| Chương mới / Tiếp tục | S20, S21 |
| Quà thưởng / Thử thách xong | S22, S23 |
| Cách chơi / Sổ cây / Thành tích | S24, S25, S26 |

Ghi chú: popup "Mẫu mới!" dùng khuôn S20.

### 8.6 Đưa art vào Unity
Không dùng nguyên bản phác làm UI. Tách từng phần (khung popup 9-slice, dải tiêu đề, nút, icon, nền chương, chậu, cây, mặt) thành sprite riêng trên nền trong suốt → `Assets/TreeMates/Resources/...`, ghi nguồn từng file. **Chữ luôn là TextMeshPro** lấy từ `vi.json`, không vẽ chữ vào ảnh.

---

## 9. Animation

Công cụ: tween bằng code (coroutine / LateUpdate, không cài DOTween), hạt hiệu ứng vẽ bằng sprite. Không dùng Spine. **Mọi thời gian, cỡ, số hạt, màu của animation/hiệu ứng chỉnh trong Inspector** (`GameTuning`). Không rung lắc màn hình; hạt hiệu ứng không che bong bóng ước muốn và không làm méo hình.

| Đối tượng | Animation | Thời lượng | Cách làm |
|---|---|---|---|
| Cây | Đung đưa (loop) | 2.4s | xoay ±3° |
| Cây | Nhấc lên khi chọn | 0.15s | scale 1.1, y +20px |
| Cây | Lướt khi đổi chỗ / bị đẩy về khay / Làm lại / thả tay sau khi kéo | 0.22s | bay vòng cung nhẹ từ chỗ cũ tới chỗ mới, không nhảy tức thì |
| Cây | Nảy khi vào chậu | 0.25s | squash 1.15/0.85 → 1, chân cây đứng yên + **bụi đất** nhỏ bắn ra hai bên miệng chậu |
| Cây | Chuyển Vui | 0.6s | đổi mặt + hiệu ứng vui đang chọn (tim / cánh hoa / cầu vồng) + **tia lấp lánh** vàng tỏa ra quanh cây + **vài cánh hoa cùng màu hoa của cây rơi xuống đất trong chậu, nảy nhẹ rồi mờ** (vật lý thật: Rigidbody2D + Collider2D; số chỉnh trong `GameTuning`) |
| Cây | Chuyển Buồn/Khóc | 0.4s | màu tối đổi ngay + **rũ dần** 6° (Khóc 13°) |
| Cây | Gợi ý bay vào chậu | 0.4s | vệt lấp lánh rơi theo đường bay |
| Cây | Nước mắt (loop) | 1.2s | 4 frame |
| Cây | Chớp mắt ngẫu nhiên 3–6s | 0.12s | đổi sprite mặt |
| NPC | Che ô / phun nước / bật đèn | 1.0 / 1.2 / 0.6s | frame + particle |
| NPC | Nói (loop) | – | nhún 2 frame |
| Môi trường | Mưa toàn màn → tạnh | 2.0s + 0.8s | particle + fade |
| Môi trường | Nước phun | 1.0s | particle vòng cung |
| Môi trường | Đất đổi màu | 0.5s | tween màu lan từ tâm |
| Môi trường | Đèn bật, chậu sáng dần | 0.7s | tween màu đất |
| Môi trường | Phấn hoa (ngày) / đom đóm (đêm) | loop | vài chấm sáng mờ trôi chậm trên sàn (đom đóm nhấp nháy), sau chậu và cây, không cản chạm |
| UI | Nút nhấn | 0.1s | scale 0.92 → 1 |
| UI | Popup hiện | 0.3s | scale 0.8 → 1.05 → 1 (không rung, không lóe) |
| UI | Thắng màn | 1.2s | mọi cây nảy lên cùng lúc → popup. (Cánh hoa rơi khắp màn: tắt mặc định cho đỡ rối mắt; bật bằng `petalCount` trong `GameTuning`) |
| UI | Sao rơi vào | 0.4s/sao | lần lượt, có tiếng |
| UI | Nhận quà (S22, S23) | ~1.3s | hạt giống / Gợi ý / +3 lượt bung ra rồi bay vòng cung vào ô đếm, số cộng dần, ô nảy 1.25 → 1; mọi số trong `GameTuning` |
| UI | Hạt giống thưởng màn (S08) | ~1.2s | sao rơi xong → hạt bung ra từ dòng "+30 🌱" bay lên ô Hạt giống ở thanh trên (thanh trên nổi trên lớp tối của popup), số cộng dần; cùng kiểu "Nhận quà" |
| UI | Dùng +3 lượt | ~0.8s | chữ "+3" bay từ nút +3 lượt (hoặc nút ở popup Hết lượt) lên ô "Còn n lượt", số lượt cộng khi chạm, ô nảy |
| UI | Mua ở Sạp (S14) | ~0.8s | món vừa mua bay từ nút mua lên hình món hàng, chấm số +1, chấm nảy |
| UI | Menu chính (S02) | mở màn ~0.7s + loop | logo rơi xuống nảy nhẹ rồi nhấp nhô chậm; Cô Lúa đung đưa/thở; 3 cây nhỏ lần lượt nhảy; nút "Chơi" phập phồng; 4 nút tròn bật lên lần lượt; vài chiếc lá/cánh hoa trôi chậm trên nền |
| UI | Chuyển cảnh | 0.5s | vòng lá che màn |

---

## 10. Âm thanh

Dùng **FMOD** (Studio + FMOD for Unity 2.03.15). Gồm 50 event, bus/VCA, snapshot và tham số (mục 10.5).

Nguồn: thư viện **CC0** (Kenney, Freesound CC0, OpenGameArt CC0) và nguồn có giấy phép khác. Ghi nguồn + giấy phép cho từng file (danh sách trong `README.md`).
Kỹ thuật: SFX `.wav` 44.1kHz mono; nhạc `.ogg` stereo loop liền. Nhạc −18 LUFS, SFX −14 LUFS. Âm lượng tổng (chỉnh mọi âm thanh) + 3 kênh: Nhạc / Hiệu ứng / Giọng cây.

### 10.1 Nhạc nền
| Bài | Dùng ở | Cảm giác | Nhạc cụ | Tempo |
|---|---|---|---|---|
| M1 Menu | Menu, bản đồ | Ấm áp | Ukulele, glockenspiel | 90 |
| M2 Tiệm cây | Ch1 | Nhẹ, tò mò | Piano, pizzicato | 95 |
| M3 Ngoài trời ngày | Ch2–4 ngày | Tươi, gió nhẹ | Guitar mộc, sáo | 100 |
| M4 Đêm | Ch2–5 đêm | Yên tĩnh | Music box, pad ấm | 70 |
| M5 Nhà kính | Ch5 ngày | Kỳ diệu | Kalimba, đàn dây | 85 |
| M6 Thử thách | Màn 12 | Tập trung | Marimba | 105 |

### 10.2 Giọng cây (ú ớ dễ thương, mỗi màu 1 cao độ; đỏ thấp nhất → vàng cao nhất)
V_pick "Ơ?" · V_think "Ừm~" · V_happy "Yay~" · V_sad "Hừm…" · V_cry "Hu hu" nhỏ dần · V_win hợp xướng "Yay!".

### 10.3 SFX gameplay
S_pick (pốp đất) · S_drop (bịch mềm + lá) · S_swap (2 tiếng vút) · S_return (tuột nhẹ) · S_wilt (héo trầm, nhỏ dần) · S_bloom (chuông nhỏ) · S_move_low (gõ gỗ khi còn ≤ 5 lượt) · S_rain_loop · S_rain_stop · S_umbrella · S_spray · S_soil_wet · S_lamp_on · S_win (fanfare 2s) · S_star1/2/3 · S_lose (2 nốt xuống nhẹ nhàng) · S_hint · S_coin · S_reward (bấm Nhận quà, S22/S23).

### 10.4 SFX UI & nền
U_tap · U_back · U_popup_open/close · U_locked · U_unlock (mở chương / mẫu cây) · U_page (lật nhật ký) · U_npc_talk · A_day_amb · A_night_amb · A_market_amb.

### 10.5 Xử lý âm nâng cao (FMOD)
Giữ chất dễ thương, nhẹ; hiệu ứng nghe ra được nhưng không lấn át.
- **Vang theo nơi chốn:** tiệm cây ấm và ngắn · vườn/ban công thoáng · chợ hoa vừa · nhà kính vang rõ nhất. Nhạc và tiếng nút không vang.
- **Tự hạ nhạc:** nhạc và nền lùi xuống khi giọng cây hoặc tiếng thắng/thua/quà đang phát, rồi trở lại êm.
- **Mưa:** khi đang mưa, nhạc và nền nghe mờ (lọc bớt tiếng cao); tạnh thì trong lại dần.
- **Đêm:** nhạc và nền dịu tiếng cao hơn ban ngày một chút.
- **Nhạc thích ứng:** lớp gõ gỗ nhẹ khi còn ≤ 5 lượt; lớp chuông lấp lánh dày dần theo số cây đang vui.
- **Cân âm cho loa điện thoại:** EQ bớt ù và chói, nén nhẹ + giới hạn đỉnh ở đầu ra.
- Không làm âm trái/phải theo vị trí chậu (game 2D).

### 10.6 Phủ kín âm thanh
**Mọi thao tác của người chơi và mọi chuyển động đáng chú ý trên màn hình đều có tiếng phản hồi:** chạm, kéo, cuộn/vuốt (kể cả khay cây chờ và bản đồ), thả, di cây qua chậu, bỏ chọn, thanh trượt, công tắc, chuyển tab/trang, nút đang khóa, thoại, bỏ qua. Tiếng lặp nhanh (cuộn, trượt) phải rất nhỏ, ngắn và giãn cách để không rè. Không để hai tiếng chồng cho cùng một thao tác.

---

## 11. UI/UX

### 11.1 Sơ đồ màn hình
```
Splash → [lần đầu: Hướng dẫn màn 1-1]
  → Menu chính ─┬─ Chơi → (có màn dở: popup Tiếp tục) → Chọn chương → Bản đồ level → Gameplay → Thắng / Hết lượt
                ├─ Sạp
                ├─ Sổ cây
                ├─ Thành tích
                ├─ Nhật ký
                └─ Cài đặt ─┬─ Cách chơi
                            └─ Bắt đầu lại (xác nhận)
Gameplay: Tạm dừng · "?" (Cách chơi) · popup Ước muốn · popup Chưa đủ Hạt giống
Sau màn 12: Quà thử thách → trang Nhật ký mới → Chương mới! → (Mẫu mới! ở Ch2, Ch4)
```

### 11.2 Chi tiết từng màn
- **Splash (S01)**: logo "Tree Mate", cây hồng nảy, thanh "Đang tưới cây…", tải dữ liệu.
- **Menu chính (S02)**: Cô Lúa trước tiệm. Trên: ô Hạt giống (trái, "+" → Sạp), nút Cài đặt (phải). Giữa: logo, **hạ thấp hơn mép trên một chút** để không đè đèn/cửa sổ (vị trí, cỡ chỉnh trong `GameTuning`). Nút "Chơi" (~65% rộng). Hàng cuối 4 nút tròn: Sạp, Sổ cây, Thành tích, Nhật ký (chấm đỏ khi có mẫu/trang mới). Có animation (mục 9).
- **Ô Hạt giống** (mọi màn): khung viên thuốc **đầu tròn đúng hình gốc** (không bị ép thành hình hạt chanh); lá nằm gọn trong đầu tròn bên trái, "+" gọn trong đầu tròn bên phải, số ở giữa — không icon nào đè lên viền. Tỉ lệ chỉnh trong `GameTuning`.
- **Chọn chương (S03)**: nút quay lại + tiêu đề **trong khung viên thuốc kem, chữ nâu** (như tiêu đề bản đồ / Sạp; chữ không chìm vào lá nền) + Hạt giống; 5 thẻ cuộn dọc: ảnh bối cảnh, "Chương n · Tên", sao `x/36`, nhãn "Đang chơi"; thẻ khóa xám + "Hoàn thành màn 12 chương trước"; cuối danh sách "Còn nhiều chương nữa sắp ra mắt…".
- **Bản đồ level (S04)**: 12 chậu 3 hàng × 4 cột, đánh số zigzag (1→4 trái-phải, 5→8 phải-trái, …, 12 góc dưới phải) trên nền riêng của từng chương. Đường nối theo tâm các chậu liên tiếp, rẽ xuống từ 4 đến 5 và từ 8 đến 9, dừng ở chậu 12. Dùng chung tọa độ để đường đi khớp khi thay khoảng cách hàng. Chậu nâu đất nung có chồi, số to, 1–3 sao trên. Màn hiện tại viền sáng + mũi tên cam; chưa mở xám + khóa. Màn 12 to hơn ~15% có vương miện lá. Màn thưởng không tô khác. Màn đêm có trăng nhỏ cạnh chậu.
- **Gameplay (S05–S07)**, từ trên xuống: thanh trên (Tạm dừng · "Chương 2 · Màn 7" · "Còn n lượt" đổi cam khi ≤ 5 (số chỉnh ở `GameTuning.lowMovesThreshold`) · Hạt giống · "?"); bong bóng NPC khi có thoại; **các chậu** ở giữa; **khay chờ** (gỗ, cuộn ngang nếu nhiều; **cây đứng gọn trong lòng gỗ nâu của khay**, chân chạm đáy khay, không thò lên trên mép — người dùng chốt 08/12/2026; chỉ phần lòng nâu được kéo cao, viền gỗ giữ nguyên; cỡ khay, cỡ cây, khoảng cách cây chỉnh trong `GameTuning`); thanh dưới 3 nút tròn: Làm lại · Gợi ý (chấm số) · +3 lượt (cam). Màn đêm: nền tông tối, đèn đứng trong ô của nó, chậu sáng đất sáng hơn.
- **Bảng ước muốn** nằm trên khay, tối đa 5 icon một hàng, ✓ cho ước muốn đang thỏa. Không có icon vị trí; thay vào đó các chậu hợp lệ phát sáng (mục 2.8). Icon đất là mảng đất, không có chậu.
- **Thắng (S08)**: "Tuyệt vời!", 3 sao rơi, cây vui, "+30 🌱"; nút "Tiếp" (chính), "Chơi lại", "Bản đồ". Sao rơi xong, Hạt giống thưởng **bay từ "+30 🌱" lên ô Hạt giống** ở thanh trên (trước đó thanh trên hiện số chưa cộng).
- **Hết lượt (S09)**: "Hết lượt rồi…", cây buồn; nút "+3 lượt · 20 🌱" (chính), "Xem quảng cáo", "Chơi lại", "Bản đồ".
- **Tạm dừng (S10)**: Tiếp tục (chính), Chơi lại, Cài đặt, Về bản đồ; X đóng.
- **Cài đặt (S11)**: Âm lượng tổng (trượt, hàng đầu), Nhạc (trượt), Hiệu ứng (trượt), Giọng cây (công tắc), Rung (mặc định tắt), Ngôn ngữ (Tiếng Việt), Hình nhận diện màu (mặc định bật), nút "Bắt đầu lại" (hồng), link "Cách chơi".
- **Bắt đầu lại? (S12)**: cây buồn, "Bạn sẽ mất hết sao, Hạt giống và mẫu cây đã mở. Không thể hoàn tác."; "Giữ lại" (xanh) / "Bắt đầu lại" (hồng).
- **Sạp (S14)**: Chú Mạ ở quầy; "Vật phẩm": Gợi ý 30, +3 lượt 20 (mỗi ô "hoặc xem quảng cáo"); "Gói đặc biệt": Gỡ quảng cáo + 500 Hạt giống, nút "Mua".
- **Chưa đủ Hạt giống (S15)**: túi hạt, "Bạn cần 30 Hạt giống để dùng Gợi ý."; "Xem quảng cáo để nhận" / "Để sau".
- **Nhật ký (S16)**: như mục 7.6.
- **Thoại mở chương (S17)**: nền chương làm mờ, NPC nửa người, bảng tên, bong bóng, "Tiếp", "Bỏ qua" góc trên.
- **Ước muốn (S18)**: hình minh họa + 1 câu (mục 4), "Đã hiểu".
- **Hướng dẫn 1-1 (S19)**: phủ tối, khoét sáng vùng cần chạm, bàn tay chỉ, bong bóng chữ.
- **Chương mới! (S20)**: ảnh chương với ổ khóa mở, "Chương 2 · Vườn", "Đi thôi!".
- **Mẫu mới!**: khuôn S20, ảnh mẫu cây mới, "Xem" / "Để sau".
- **Tiếp tục (S21)**: thẻ "Chương 2 · Màn 10", 3 sao rỗng, "Còn 4 lượt"; "Chơi" (chính) / "Bỏ màn".
- **Quà thưởng! (S22)** / **Thử thách xong! (S23)**: "Bạn nhận được", ô quà (1 ô to / 3 ô), "Nhận". Không hộp quà, không nút ×2, không hiệu ứng sáng. **Bấm "Nhận":** popup đóng, quà **bay lên cộng vào đúng chỗ của nó**: nhiều hạt giống bung nhẹ khỏi ô quà rồi bay vòng cung lên ô Hạt giống ở thanh trên, số Hạt giống **cộng dần** theo từng hạt chạm vào (ô nảy nhẹ); Gợi ý bay vào nút Gợi ý, +3 lượt bay vào nút +3 lượt (chấm số tăng 1, nảy nhẹ). Tiếng **S_reward** lúc bấm Nhận + **S_coin** leng keng khi quà chạm (giãn cách, không rè). Trong lúc bay không bấm được gì; bay xong mới sang bước tiếp (màn sau / Chương mới! / bản đồ). Trước khi bấm Nhận, thanh trên hiện số **chưa cộng quà**.
- **Cách chơi (S24)**: mỗi dòng một ước muốn, **chỉ có biểu tượng** (đất ẩm, đất khô, sáng/tối, muốn cạnh, không muốn cạnh, vị trí = cụm chậu phát sáng) và nút ▶; **chạm dòng → mở thẻ ví dụ ✓/✗** như popup Ước muốn (không chữ mô tả). Dòng Tâm trạng cây (4 mặt); dòng "Xếp mọi cây thật vui để qua màn!"; "Đã hiểu".
- **Sổ cây (S25)**: hàng tab 5 cây hoa; cây đang chọn to ở giữa; "Mẫu cây" 3 ô, "Hiệu ứng khi vui" 3 ô; ô đang dùng viền xanh + ✓; ô khóa xám + "Xong Chương 2/4"; chạm ô hiệu ứng → cây diễn thử.
- **Thành tích (S26)**: như mục 7.5.

### 11.3 Hướng dẫn
- 1-1: 2 chậu, 2 cây; bàn tay chỉ "chạm cây" → "chạm chậu"; giới thiệu bong bóng ước muốn.
- 1-2: ước muốn vị trí: bàn tay chỉ chạm cây → các chậu hợp lệ phát sáng → chạm chậu phát sáng; giới thiệu mặt Buồn/Khóc/Vui.
- 1-3: kéo cây qua chậu để xem trước cảm xúc.
- 1-4: đặt 2 cây (mỗi lần 1 lượt) rồi đổi chỗ hai cây + bộ đếm lượt ("Mỗi lần đặt hay đổi chỗ cây tốn 1 lượt").
- 1-5 mở Làm lại, 1-6 mở Gợi ý, 1-8 mở +3 lượt.
- Ước muốn/môi trường mới ở chương sau: popup Ước muốn + thoại NPC ngắn.

### 11.4 Lưu tiến trình
- Bộ 60 màn dùng khóa riêng `TreeMates.PlayerProgress.Campaign60`. Khi chuyển từ V6.8 lần đầu, sao chép cài đặt, hạt giống và vật phẩm. Sao, nhật ký, hướng dẫn và bàn dở bắt đầu mới. Giữ nguyên hồ sơ V6.8.
- Sau khi gộp bài đèn ở 4.07, bản lưu đang chơi dở 4.08, 4.09 hoặc 4.10 có số chậu theo bố cục cũ sẽ mở lại đúng màn đó từ đầu. Giữ sao đã đạt, hạt giống và các màn đã mở.
- Lưu cục bộ (PlayerPrefs/JSON): sao từng level, Hạt giống, túi vật phẩm, mẫu + hiệu ứng đang chọn mỗi màu, trang nhật ký đã mở, ước muốn đã giới thiệu, cài đặt, hướng dẫn đã xem.
- Thoát giữa màn: lưu vị trí cây + lượt đã dùng → popup Tiếp tục.
- Lưu ngay sau mỗi lần đặt cây và khi app vào nền.

### 11.5 Khả năng tiếp cận
Màu cây luôn đi kèm hình dạng · chữ ≥ 36px · vùng chạm ≥ 120px · không rung lắc màn hình · rung máy mặc định tắt.

---

## 12. Kỹ thuật

| Mục | Lựa chọn |
|---|---|
| Engine | **Unity 2022.3.62f3 LTS**, không nâng cấp |
| Nền tảng | Android (APK/AAB) trước → WebGL → iOS sau |
| Dữ liệu level | ScriptableObject `LevelDefinition`, `LevelCatalog` |
| Chữ | Tiếng Việt, mọi chữ trong `Resources/Strings/vi.json`; TextMeshPro, font đủ dấu |
| Kiến trúc | Logic (`Scripts/Core/Logic`) tách khỏi View/UI, giao tiếp qua `GameplayEvents` |
| Scene | Bootstrap → StartMenu → Gameplay → Results (popup dựng trong scene) |
| Test | EditMode + PlayMode trong Unity Test Framework |
| Quản lý code | git, mỗi việc xong 1 commit |

### Thư mục
```
TreeMates/
├─ FMOD/                         ← dự án FMOD Studio (event, bus, bank)
├─ tools/                        ← công cụ cắt sprite
└─ Assets/TreeMates/             ← Scripts, ScriptableObjects, Prefabs, Scenes, Resources, Tests
```

### Đặt tên asset
`loai_ten_trangthai_kichthuoc.png`, chữ thường, không dấu. Ví dụ: `tree_head_t2_512.png`, `face_happy_512.png`, `pot_body_512.png`, `soil_wet_512.png`, `bg_garden_day_1080x1920.png`, `ui_popup_frame.png`, `ui_btn_hint.png`, `fx_petals.png`, `sfx_drop.wav`, `music_night.ogg`.

---

## 13. Kế hoạch & hoàn thiện

### 13.1 Milestone
| Giai đoạn | Nội dung | Xong khi |
|---|---|---|
| M0 Luật | Luật mới, solver, 10 level thử | Xong |
| M1 Demo 5 màn | Mỗi chương 1 màn, đủ cơ chế | Xong |
| M2 Art + UI | Tách sprite, dựng mọi màn mục 11 theo S01–S26 | Mọi màn khớp bản phác |
| M3 Vertical slice | Chương 1 đủ 12 level, âm thanh, APK | Cài APK chơi được Ch1 |
| M4 Alpha | 5 chương, 60 level, Sổ cây, Nhật ký, Thành tích | Chơi hết game |
| M5 Beta | Cân bằng, sửa lỗi, test máy yếu | Không còn lỗi nghiêm trọng |
| M6 Phát hành | Icon, store, quảng cáo thưởng | Lên Google Play |

### 13.2 Danh sách hoàn thiện
**Gameplay**
- [ ] Luật mục 2–4, test tự động pass.
- [ ] 60 level qua solver, màn 12 khó nhất từng chương, playtest tay từng chương.
- [ ] Lưu/tiếp tục giữa màn.

**Hình ảnh**
- [ ] Cây 5 màu × 3 mẫu × 5 mặt; 3 hiệu ứng vui.
- [ ] Chậu, đất ẩm/khô, đèn, vòi, ô che mưa.
- [ ] 2 NPC (đứng, nói, che ô, phun nước, bật đèn).
- [ ] 5 nền gameplay (ngày + đêm) + 5 nền bản đồ + menu/splash.
- [ ] Bộ UI mục 8.4; mọi màn mục 8.5 đối chiếu bản phác.

**Âm thanh**: 6 nhạc, giọng cây, SFX mục 10, ghi nguồn.

**Nội dung**: thoại 5 chương, 5 trang nhật ký, chữ trong `vi.json`, không lỗi chính tả.

**Phát hành**: icon 512px, 5 ảnh store, mô tả, chính sách quyền riêng tư, AAB ký, 60 FPS trên máy yếu.

### 13.3 Kế hoạch test
- **Luật**: unit test từng ước muốn, từng môi trường, lượt, sao, trợ giúp.
- **Level**: solver chạy toàn bộ 60 level mỗi lần sửa.
- **Cân bằng**: ghi số lượt trung bình khi playtest, chỉnh `moveLimit`.
- **Hiệu năng**: máy Android RAM 2–3GB, 60 FPS, tải màn < 1s.
- **UI**: chụp từng màn trong Unity đặt cạnh bản phác S01–S26 để so.
