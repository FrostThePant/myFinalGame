# Cat Tide — Game Design Document

> Tài liệu thiết kế game, tổng hợp từ GDD gốc (*Cat Tide*, bài giữa kỳ môn Thiết kế cơ chế & màn chơi — file `LastDance.pdf`) và **trạng thái thực tế của bản build hiện tại**.
> Mỗi mục ghi rõ: ✅ đã có trong game · 🟡 có một phần / khác GDD · ⬜ mới có trong thiết kế.
> Tài liệu liên quan: [TECHNICAL_ARCHITECTURE.md](TECHNICAL_ARCHITECTURE.md) · Bảng số liệu: [Google Sheet — Game Design](https://docs.google.com/spreadsheets/d/1R25dfYFfv6q6o27fTXrBipUdGv8NC7vdT0awzOwElaI/edit) · Wireframe: [Figma — gamecuadai](https://www.figma.com/design/PkxZXZM2RHHN4LnFTSN7yp/gamecuadai)

---

## 1. Tổng quan

| | |
|---|---|
| **Tên** | Cat Tide |
| **Thể loại** | Phản xạ – nhịp điệu, phòng thủ 5 hướng (lane defense), có meta nâng cấp |
| **Nền tảng** | PC (Steam), bàn phím. Giá dự kiến $4.99–$7.99, mua đứt, không quảng cáo |
| **Góc nhìn** | 2D pixel art, camera orthographic cố định |
| **Thời lượng 1 màn** | 30–75 giây |
| **Đối tượng** | 14–35 tuổi, yêu mèo, thích pixel art dễ thương và thử thách phản xạ nhanh |

**Một câu:** Bạn là nhân viên quán cà phê mèo, đội Mũ Cỏ Mèo trên đầu; cả bầy mèo stress lao tới đòi cỏ, bạn xoay Găng Tay theo 5 hướng để vuốt ve thu phục từng con trước khi chúng cướp sạch cỏ.

### 1.1 Bối cảnh

Một quán cà phê mèo ở làng quê yên bình. Mèo ở nơi đông người lâu ngày nên bị stress. Người chơi chơi với chúng để giảm stress; mèo được thỏa mãn sẽ rơi ra **Búi Lông** ma thuật, dùng để nâng cấp trang bị. Hai NPC trong thoại mở đầu: *Mr. Undergraduate* (người chơi — sinh viên đi làm thêm trả học phí) và *Manager* (quản lý quán).

### 1.2 Trụ cột thiết kế

1. **Nhịp điệu xúc giác đã tay** — mỗi cú xoay găng, đẩy lùi mèo, hoàn thể lực đều có âm thanh và hiệu ứng giật.
2. **Phân loại ưu tiên đa nhiệm** — 2–3 con mèo với cơ chế khác nhau ùa tới cùng lúc, người chơi phải quyết định trong tích tắc.
3. **Hỗn loạn ngọt ngào** — không bạo lực; thắng hay thua đều dễ thương, hài hước.

### 1.3 Điểm khác biệt

- Phòng thủ **5 cung góc hình quạt** (A, Q, W, E, D) quanh người chơi đứng yên.
- **Hoàn Thể Lực**: bắt thành công một con mèo được trả lại 100% thể lực đã tiêu cho nó → chơi chuẩn thì "thăng hoa liên hoàn".
- **3 kiểu tương tác theo loài**: Instant / Multi-Tap / Hold, thay vì chỉ click đơn điệu.

---

## 2. Vòng lặp chơi

### 2.1 Vòng lặp vi mô (trong 1 màn)

```
Mèo xuất hiện ở 1 trong 5 cổng → lao về phía người chơi
  → nhận diện loài (Instant / MultiTap / Hold)
  → bấm/giữ đúng hướng khi mèo đi qua Ô Hitbox
  → Bắt được: +Búi Lông, hoàn Thể Lực  |  Lọt: −1 Cỏ
  → hết mèo: THẮNG · hết Cỏ: THUA
```

### 2.2 Vòng lặp vĩ mô

```
Quán cà phê (hub) → Cửa: chọn màn → Màn chơi → nhận Búi Lông + sao
   ↑                                                     │
   └──── Quầy thu ngân: nâng Mũ / Găng, mua Cà phê ←─────┘
```

---

## 3. Điều khiển

| Ngữ cảnh | Phím | Hành động | Trạng thái |
|---|---|---|---|
| Quán | A / D | Đi trái / phải | ✅ |
| Quán | E | Tương tác (Quầy → Shop, Cửa → chọn màn) | ✅ |
| Quán | Space / Click | Qua câu thoại | ✅ |
| Quán | ESC | Đóng bảng đang mở | ✅ |
| Màn chơi | **A Q W E D** | Xoay găng sang 5 hướng; giữ phím = giữ găng | ✅ |
| Màn chơi | Space | Uống Cà phê (+Thể lực) | ✅ |
| Mọi nơi | Đổi phím, tay cầm | | ⬜ |

Góc 5 hướng: GDD gốc dùng 90°/45°/0°/−45°/−90°; bản build dùng preset **±70°, ±35°, 0°** (`NeatFan_140`) để mèo hai biên không xuất hiện sát mép màn hình. Có thể đổi preset trong `HitboxManager`.

---

## 4. Cơ chế cốt lõi

### 4.1 Ô Hitbox và thời điểm bấm ✅

Mỗi làn có một **Ô Hitbox** cách người chơi 8.5 đơn vị (khoảng ⅖ quãng đường từ cổng spawn). Ô sáng xanh khi có mèo bên trong, chớp vàng khi bấm trúng.

- **Bấm trúng** = bấm phím của làn đó khi mèo đang trong ô (cho phép bấm sớm tối đa 0.15s — *input buffer*).
- Mèo đi **qua hết ô mà chưa bị bấm trúng** → chuyển trạng thái *Lỡ* (đỏ mờ) và không bắt được nữa, sẽ cướp 1 Cỏ.
- Riêng mèo Instant còn bắt được bằng **thế thủ**: găng đang chĩa đúng làn khi mèo chạm găng.

### 4.2 Ba kiểu tương tác

| Kiểu | Cách bắt | Ví dụ | Trạng thái |
|---|---|---|---|
| **Instant** | Bấm 1 lần đúng làn (hoặc găng đã chĩa sẵn đúng làn) | Mèo Mướp | ✅ code có, ⬜ chưa có loài mèo nào dùng |
| **Multi-Tap** | Mỗi lần bấm trúng trong ô → mèo bị đẩy lùi rồi lao lại nhanh hơn 50%; bấm đủ số lần thì bắt | Mèo Cam Ú Nu (2 lần) | ✅ |
| **Hold** | Giữ phím đúng làn khi đầu mèo chạm găng, giữ đủ T giây (thân mèo co dần) | Mèo Cao Su | ✅ |

### 4.3 Khống chế: CA vs CR ✅

- Găng có **Control Ability (CA)**, mèo có **Control Resist (CR)**.
- CA ≥ CR → khống chế được. CA < CR → **Phá thủ**: găng choáng 0.5s, mèo lao thẳng vào người chơi.

### 4.4 Tài nguyên trong màn

| Tài nguyên | Quy tắc | Trạng thái |
|---|---|---|
| **Cỏ Mèo** (máu) | Mặc định 3, +1 mỗi cấp Mũ. Mèo chạm người: −1. Về 0: thua | ✅ |
| **Thể Lực** | Mặc định 100, +10 mỗi cấp Găng. Mỗi lần bấm hướng: −15. Giữ: −5/giây. Hồi +15/giây khi không giữ | ✅ |
| **Hoàn Thể Lực** | Bắt được mèo → hoàn 100% thể lực đã tiêu cho con đó | 🟡 chỉ hoạt động khi găng chạm mèo sau timing hit; xem lỗ hổng D8 |
| **Búi Lông** | Mỗi con bắt được cộng thưởng của loài đó. Thắng giữ 100%, thua giữ 25% (làm tròn xuống) | ✅ |
| **Cà phê** | Space: +20 thể lực, hồi chiêu 2s, tiêu 1 cốc. Người chơi mới có 2 cốc | ✅ |

### 4.5 Thắng / thua / sao

- **Thắng**: hết mèo của màn mà vẫn còn ≥ 1 Cỏ (kể cả khi có mèo lọt).
- **Thua**: Cỏ về 0.
- **Sao** (bản build): 3★ còn ≥ 3 Cỏ, 2★ còn 2 Cỏ, 1★ còn 1 Cỏ. → xem lỗ hổng D2.

---

## 5. Danh sách mèo

| Mã | Tên | Kiểu | CR | Cỏ cướp | Lông | Tốc độ | Tap | Đẩy lùi | Giữ | Đặc điểm | Trạng thái |
|---|---|---|---|---|---|---|---|---|---|---|---|
| CAT_01 | Mèo Mướp | Instant | 1 | 1 | 3 | 10–14 | – | – | – | Nhẹ, đông | ⬜ |
| CAT_02 | Mèo Cam Ú Nu | MultiTap | 2–3 | 1 | 4–6 | 15–20 | 2–3 | 2.5 | – | Phình to khi lao | 🟡 CR 3, 3 Lông, tốc 15, đẩy lùi 5.5, chưa phình to |
| CAT_03 | Mèo Cao Su | Hold | 3–4 | 1 | 5–8 | 12–16 | – | – | 1.5–2.0s | Trơn, tốn thể lực giữ | 🟡 CR 4, 4 Lông, tốc 12, **giữ chỉ 0.25s** |
| CAT_04 | Mèo Nhị Phân | Instant | 4 | 1 | 7 | 18–22 | – | – | – | Đổi làn zigzag cách đích 3m | ⬜ |
| CAT_05 | Mèo Xiêm Quý Tộc | MultiTap | 5–6 | 2 | 10 | 22–26 | 4 | 1.8 | – | Kháng cao, dễ phá thủ găng yếu | ⬜ |
| CAT_06 | Mèo Bóng Ma | Instant | 5 | 1 | 12 | 16 | – | – | – | Làm tối màn hình | ⬜ |
| CAT_07 | Mèo Pháo Bông | Hold | 6 | 2 | 15 | 14 | – | – | 2.5s | Nổ sau 3s nếu không giữ: −2 Cỏ, choáng | ⬜ |
| BOSS | Mèo Cam Đại Vương | MultiTap | 3–10 | 3 | 150–500 | 8–12 | 6–12 | 1.5 | – | Máu nhiều lớp, gọi lính | ⬜ |

Số liệu chi tiết và cột "giá trị hiện tại trong build" nằm ở tab **Cats** của Google Sheet.

---

## 6. Trang bị & cửa hàng

Cửa hàng ở **Quầy thu ngân** trong quán (bản build mở ngay từ đầu; GDD gốc mở sau Boss Level 10).

| Vật phẩm | Hiệu ứng mỗi cấp | Giá | Cấp tối đa | Trạng thái |
|---|---|---|---|---|
| **Mũ Cỏ Mèo** | +1 Cỏ tối đa (3 → 7) | 100 → 200 → 350 → 500 | 5 | ✅ |
| **Găng Tay Ma Thuật** | +10 Thể lực tối đa (100 → 140) | 100 → 200 → 350 → 500 | 5 | ✅ (CA không đổi — xem D3) |
| **Cà phê** | +1 cốc, +20 thể lực khi dùng | 50 | – | ✅ |
| **Cửa hàng SALE** | Gói tiền thật (placeholder) | – | – | 🟡 trái với mô hình mua đứt — xem D12 |

---

## 7. Tiến trình màn chơi

### 7.1 Bản build hiện tại

| Màn | Điều kiện mở | Nội dung |
|---|---|---|
| DAY 1 | Mặc định | 6 Mèo Cam + 4 Mèo Cao Su, 4s/con |
| DAY 2 | Mũ Lv.2 **và** Găng Lv.2 | *Giống hệt DAY 1* |
| DAY 3 | Mũ Lv.3 **và** Găng Lv.3 | *Giống hệt DAY 1* |

### 7.2 Thiết kế mục tiêu: 50 màn, 5 giai đoạn (mô hình răng cưa)

Cứ 3–4 màn tăng độ khó lại có 1 **màn nghỉ** để người chơi thư giãn và cày Lông.

| Giai đoạn | Màn | Trọng tâm | Nhịp spawn | Boss |
|---|---|---|---|---|
| 1. Làm quen | 1–10 | 5 hướng, Instant, MultiTap, hoàn thể lực | 4.5s → 3.0s, 1 làn | Mèo Cam Đại Vương |
| 2. Mở rộng | 11–20 | Hold, Mèo Nhị Phân đổi làn, áp lực 2 làn | 3.0s → 2.2s | Song Sinh Quậy Phá |
| 3. Tăng thử thách | 21–30 | Mèo CR 5–6 buộc nâng Găng, mèo bọc nệm | 2.2s → 1.6s | Chiến Thần Miêu Tộc |
| 4. Biến thể | 31–40 | Bóng Ma (giảm tầm nhìn), Pháo Bông, gió làm chậm găng | 1.8s → 1.2s | Chúa Tể Ảo Ảnh |
| 5. Bậc thầy | 41–50 | Mọi loài, 3 làn cùng lúc | 1.1s → 0.8s | Hoàng Đế Không Gian |

### 7.3 Mười màn đầu (tóm tắt)

| Màn | Mục tiêu | Mèo | Nhịp | Thưởng | Độ khó |
|---|---|---|---|---|---|
| 1 | Làm quen Q-W-E, Instant | 5 Mướp | 4.5s | 15 | 1.0 |
| 2 | Mở 2 biên A, D | 8 Mướp | 4.0s | 24 | 1.2 |
| 3 | Giới thiệu Mèo Cam (2 tap) | 6 Mướp + 4 Cam | 3.8s | 35 | 1.5 |
| 4 | Phân loại Mướp / Cam | 6 + 6 | 3.5s | 45 | 1.8 |
| 5 | *Màn nghỉ* | 8 Cam + 2 Mướp, chậm 10% | 4.0s | 40 | 1.3 |
| 6 | Mèo Cam Cỡ Bự (3 tap), nhấn mạnh hoàn thể lực | 4 + 10 | 3.2s | 55 | 2.2 |
| 7 | Hai làn đồng thời (cặp Q–E, A–D) | 15 con theo cặp | 3.0s | 65 | 2.5 |
| 8 | Tốc độ cao (Mướp 18) | 10 Mướp nhanh + 6 Cam Bự | 2.8s | 75 | 2.8 |
| 9 | Quản lý thể lực | 9 + 9 | 2.6s | 90 | 3.0 |
| 10 | **Boss** Mèo Cam Đại Vương (6 tap, gọi lính) | 19 lính + Boss | scripted | 150 + mở Shop + Mũ 4 Lá | 3.2 |

Chi tiết từng màn: tab **Levels** của Google Sheet.

---

## 8. Quán cà phê (hub) & hướng dẫn

- ✅ Lần đầu vào quán phát **thoại mở đầu** (8 câu); camera lia tới Quầy và Cửa kèm vòng sáng nhấp nháy để chỉ chỗ.
- ✅ Gợi ý "[E]" hiện khi đứng gần Quầy / Cửa.
- ⬜ Chưa có hướng dẫn **cách đánh** trong màn (GDD: đóng băng 0.5s ở con mèo đầu tiên + phím phát sáng; chữ "TAP TAP!" khi gặp Mèo Cam đầu tiên).

---

## 9. Màn hình

Wireframe (đen–trắng–xám) và các màn dự kiến: [Figma — gamecuadai](https://www.figma.com/design/PkxZXZM2RHHN4LnFTSN7yp/gamecuadai).

| Màn hình | Thành phần chính | Trạng thái |
|---|---|---|
| Quán cà phê (hub) | Nhân vật, Cửa, Quầy, gợi ý [E], nút Reset thoại (debug) | ✅ |
| Hộp thoại | Avatar 2 NPC, khung tên, khung chữ | ✅ |
| Chọn màn | Carousel 3 thẻ DAY, mũi tên, 3 sao, điều kiện mở khóa, nút Back | ✅ |
| Cửa hàng | Ví Lông, 3 thẻ sản phẩm (Cà phê / Mũ / Găng), Mèo Thần Tài "SALE", nút Back | ✅ |
| HUD màn chơi | Cỏ, Thể lực, Mèo còn lại, Lông, nút Cà phê, 5 ô hitbox, găng | ✅ |
| Popup Thắng / Thua | Tiêu đề, sao, Lông nhận, 2 nút | ✅ |
| Menu chính, Tạm dừng, Cài đặt | | ⬜ |
| Meow-Pedia (hồ sơ mèo) | | ⬜ |
| Hướng dẫn trong màn | | ⬜ |
| Thanh máu Boss | | ⬜ |

---

## 10. Nghệ thuật & âm thanh

- **Hình ảnh**: pixel art 2D ấm áp, pastel. Quán cà phê có bảng menu, poster mèo, máy pha cà phê, Mèo Thần Tài. 🟡 Đã có nền và đồ vật; **mèo, găng, nhân vật vẫn là khối màu placeholder**.
- **Nhạc**: Lofi hip-hop, BPM tăng từ 95 (màn 1) lên 140. ⬜
- **SFX**: "Poof" khi mèo biến mất, "Purr~", tiếng rít khi bị đẩy lùi, tiếng kim loại "bong" khi găng bị choáng, Đô-Rê-Mi cho chuỗi 3 tap. ⬜

---

## 11. Lỗ hổng thiết kế

Phát hiện khi chơi thử và đọc code bản build hiện tại. Mức độ: 🔴 nặng · 🟠 vừa · 🟢 nhẹ.

| # | Lỗ hổng | Mức | Vì sao là vấn đề |
|---|---|---|---|
| D1 | **Ba màn giống hệt nhau.** DAY 2/3 chỉ khác điều kiện mở khóa, nội dung y DAY 1 | 🔴 | Không có tiến trình độ khó; phá vỡ mô hình răng cưa của GDD |
| D2 | **Sao tính theo số Cỏ còn lại, chặn trên 3.** Nâng Mũ lên 4–7 Cỏ thì mất 1–4 Cỏ vẫn được 3★ | 🟠 | Nâng cấp làm sao vô nghĩa; người chơi "Skill seeker" mất mục tiêu |
| D3 | **Nâng Găng chỉ tăng thể lực, CA đứng yên ở 4.** Mèo CR 5–6 (giai đoạn 3) sẽ không bao giờ bắt được | 🔴 | Mâu thuẫn trực tiếp với GDD "ép buộc nâng cấp găng" |
| D4 | **Mở màn bằng trang bị, không bằng kỹ năng, và quá nặng cày.** Một lần thắng DAY 1 = 34 Lông. Mở DAY 2 cần 200 Lông (~6 lần thắng), DAY 3 cần thêm 400 (~18 lần thắng cộng dồn), nâng tối đa cả hai món = 2.300 Lông (~68 lần) | 🔴 | Người chơi phải lặp một màn giống hệt 6–18 lần; dễ bỏ game |
| D5 | **Thiếu mèo Instant (Mèo Mướp).** Màn đầu tiên bắt người chơi mới học ngay MultiTap + Hold | 🟠 | Đường cong học quá dốc so với GDD (màn 1–2 chỉ có Instant) |
| D6 | **Hold quá dễ:** giữ 0.25s (GDD: 1.5–2.0s), tốn 1.25 thể lực | 🟠 | Mèo Cao Su không có căng thẳng, Hold không khác Instant |
| D7 | **Thể lực gần như không bao giờ cạn.** Hồi 15/giây, mỗi con mèo chỉ tốn 15–30 → hồi lại trong 1–2 giây, nhịp spawn 4 giây | 🟠 | Trụ cột "quản lý thể lực" và "hoàn thể lực" không có ý nghĩa |
| D8 | **Hoàn thể lực không đáng tin**: chỉ hoàn khi găng chạm mèo sau timing hit; MultiTap bắt trong ô thì không hoàn; bộ đếm dùng chung cho mọi con | 🟠 | Phần thưởng cho chơi chuẩn không thấy được |
| D9 | **Bấm sai không bị phạt** ngoài 15 thể lực (vốn hồi rất nhanh) | 🟢 | Có thể bấm bừa; GDD màn 9 muốn "trượt 2 lần liên tiếp = kiệt sức" |
| D10 | **Cà phê gần như vô dụng**: +20 thể lực, trong khi tự hồi 15/giây | 🟢 | Món hàng 50 Lông không đáng mua |
| D11 | **Không có hướng dẫn cách đánh** trong màn; thoại mở đầu chỉ chỉ Quầy và Cửa | 🟠 | Người mới không biết A/Q/W/E/D và ý nghĩa ô sáng |
| D12 | **Cửa hàng "SALE" bằng tiền thật** trong game mua đứt | 🟢 | Mâu thuẫn định hướng monetization của GDD |
| D13 | **Thiếu phản hồi**: không âm thanh, không rung màn hình, không chớp khi mất Cỏ / kiệt sức / bị phá thủ | 🟠 | Mất trụ cột 1 "đã tay" |
| D14 | **Mèo nhanh có thể xuyên qua ô hitbox khi game giật** (cửa sổ bấm chỉ ~0.18s ở tốc độ dash) | 🟢 | Mất Cỏ oan trên máy yếu |
| D15 | **Không nhất quán tên gọi & số liệu**: "Búi Lông" / "Lông" / "Lông Mèo"; GDD gốc ghi Mèo Cao Su vừa là Instant vừa là Hold; góc ±90° vs ±70° | 🟢 | Gây nhầm khi cân bằng và viết UI |
| D16 | **Cửa hàng mở từ đầu** trong khi GDD mở sau Boss màn 10 (kèm phần thưởng Mũ 4 Lá) | 🟢 | Mất khoảnh khắc "mở khóa tính năng" |

---

## 12. Đề xuất cải tiến

Sắp theo thứ tự ưu tiên (tác động / công sức).

### P1. Dữ liệu hoá và làm đúng 10 màn đầu (giải quyết D1, D5)
- Mỗi màn là một `LevelData`: danh sách wave (loài, số lượng, cổng, nhịp), thưởng, điều kiện mở.
- Thêm **Mèo Mướp (Instant)** và làm theo bảng 10 màn ở §7.3.

### P2. Cân bằng lại kinh tế và điều kiện mở màn (giải quyết D4)
- Mở màn N khi **đã thắng màn N−1** (cổng kỹ năng); trang bị là *khuyến nghị*, không phải điều kiện bắt buộc. Có thể giữ vài **màn chặn bằng CR** (cần CA đủ) ở đầu mỗi giai đoạn.
- Dùng thưởng theo màn của GDD (15, 24, 35, 45…) + **thưởng lần đầu** ×2 + thưởng theo sao.
- Mục tiêu: người chơi chơi 1–2 lần mỗi màn là đủ tiền cho nâng cấp kế tiếp. Bảng giá đề xuất ở tab **Economy** của Sheet.

### P3. Sửa cách tính sao (giải quyết D2)
- 3★ = không mất Cỏ nào · 2★ = mất 1 · 1★ = mất ≥ 2 (không phụ thuộc số Cỏ tối đa).

### P4. Găng tăng CA theo cấp (giải quyết D3)
- Lv.1 CA 4 → Lv.3 CA 5 → Lv.5 CA 6; các cấp chẵn giảm 2 thể lực/lần bấm. Mỗi cấp Găng phải thay đổi được thứ người chơi cảm nhận được.

### P5. Làm thể lực có ý nghĩa (giải quyết D7, D8, D9, D10)
- Hồi 10/giây và **chỉ bắt đầu hồi sau 0.6s** không bấm.
- Hoàn thể lực **theo từng con mèo** ngay khi bắt, có chữ nổi "+30" màu xanh.
- Bấm vào làn trống: tốn gấp đôi; trượt 2 lần liên tiếp → *Kiệt sức* 1s.
- Cà phê: hồi đầy thể lực (hoặc +50), hoặc đổi thành "làm chậm thời gian 3s".

### P6. Hold có chiều sâu (giải quyết D6)
- Giữ 1.0–1.5s, tốn 8–10 thể lực/giây; trong lúc giữ vẫn có mèo khác lao tới → tạo quyết định "buông hay giữ".

### P7. Hướng dẫn trong màn (giải quyết D11)
- Màn 1: con mèo đầu tiên dừng 0.5s trước ô, phím tương ứng phát sáng trên HUD; chữ "TAP TAP!" ở con Mèo Cam đầu tiên; "GIỮ!" ở con Mèo Cao Su đầu tiên.

### P8. Phản hồi "đã tay" (giải quyết D13)
- SFX theo §10, hit-stop 40ms khi bắt, rung camera khi mất Cỏ, viền đỏ khi thể lực < 25%, **bộ đếm Combo** (cũng mở đường cho thẻ "Hương Bạc Hà" của chế độ Roguelite).

### P9. Dọn mô hình kinh doanh (giải quyết D12, D16)
- Bỏ cửa hàng tiền thật; thay ô "SALE" bằng **trang phục / skin găng** mua bằng Lông.
- Giữ cửa hàng mở từ đầu nhưng tặng **Mũ 4 Lá** sau Boss màn 10 như GDD.

### P10. Về sau
- Chế độ Vô Tận + bảng xếp hạng, Roguelite boon cards, Co-op 2 người (theo GDD §4.2).
- Đổi phím, hỗ trợ tay cầm, màu ô hitbox thân thiện người mù màu.

---

## 13. Chỉ số playtest

| Chỉ số | Kỳ vọng | Nếu lệch thì |
|---|---|---|
| Tỉ lệ thắng màn 1–5 | ≥ 95% | < 90%: nới ô hitbox (2.0 → 2.5 đơn vị dọc làn) |
| Tỉ lệ bỏ cuộc ở Boss 1 | ≤ 12% | Giảm tap của Boss 6 → 5 |
| Tỉ lệ lượt chơi bị cạn thể lực | 15–25% | > 40%: tăng hồi 15 → 18/giây |
| Số lần chơi lại trung bình để đủ tiền nâng cấp kế tiếp | 1–2 | > 3: tăng thưởng hoặc giảm giá |
