# THE PENCIL ROOM — Art Bible v2.0

> Cập nhật theo cốt truyện mới: họa sĩ `#04`, **Linh**, **Elias**, **Noah** và nhà máy **GRAPHITE**.  
> Mục tiêu không phải làm game “đẹp kiểu AAA”, mà tạo một thế giới cũ kỹ, cô lập, công nghiệp và dần ấm lên khi ký ức được khôi phục.

---

## 1. Định hướng thị giác

### Một câu định nghĩa
> Một nhà máy bút chì ngầm bỏ hoang, nơi ký ức được biến thành graphite: lạnh lẽo, bẩn, công nghiệp, nhưng thỉnh thoảng xuất hiện những vệt màu ấm của một ký ức chưa được xóa sạch.

Game cần cảm giác như một nơi từng có người làm việc, giờ chỉ còn máy móc, bụi graphite, giấy tờ cũ và những đơn hàng vẫn tiếp tục đến.

### Art Direction
**Stylized semi-realistic, low-to-mid poly** — không phải low-poly flat-color, không phải photorealistic. Nhắm đến phong cách “vật thể thật nhưng được đơn giản hóa”: silhouette rõ, chất liệu đọc được, chi tiết tập trung vào nơi người chơi nhìn gần.

| Yếu tố | Quyết định |
| --- | --- |
| Engine / Pipeline | Unity, URP |
| Model style | Stylized semi-realistic, low-to-mid poly |
| Texture style | Stylized PBR, bẩn vừa phải, không quá realistic |
| Lighting | Đèn thực tế, tương phản cao, bóng cứng |
| Camera | First-person, FOV 70–80 |
| UI | Giấy tờ xưởng, tem, con dấu, kiểu máy đánh chữ |
| Mood | Cô đơn, kỳ lạ, công nghiệp, hơi ám ảnh |
| Horror level | Psychological unease, không gore, không jumpscare dày |

---

## 2. Visual Pillars

Mọi model, texture, ánh sáng và UI phải phục vụ ít nhất một pillar:

1. **Cũ kỹ:** Mọi thứ phải có tuổi; kim loại có rỉ nhẹ/xước, gỗ có vân & vết cào, bê tông có ố nước/bụi, giấy ố vàng, máy móc có dầu/bụi. *(Kiểm tra: “Vật này đã tồn tại ở xưởng ít nhất 10 năm chưa?”)*
2. **Công nghiệp:** Bê tông, ống dẫn, quạt, thùng hàng, kệ kim loại, đèn huỳnh quang, biển chỉ dẫn; không decor ngẫu nhiên. *(Kiểm tra: “Vật này có giúp xưởng sản xuất bút chì không?”)*
3. **Cô lập:** Hành lang dài, trần thấp, ít cửa sổ, vùng tối nhiều, không có NPC thường trực — chỉ có dấu vết con người. *(Kiểm tra: “Người chơi có cảm giác mình đang ở một mình không?”)*
4. **Ký ức ấm lên:** Ngày 1–3 xám xanh lạnh → Ngày 4–5 xuất hiện vàng ấm/cam nhạt → Ngày 6–7 màu ấm và nét vẽ len vào nhà máy → Ending B màu ấm chủ đạo, tiếng bút chì trên giấy thay tiếng máy. *(Kiểm tra: “Chi tiết này có giúp người chơi cảm nhận ký ức đang quay lại không?”)*
5. **Kỳ lạ có kiểm soát:** Psychological unease từ chi tiết sai lệch: bút có chữ bên trong, cửa khóa từ bên trong, đơn hàng màu sắc vô lý, bóng thoáng trong gương, âm thanh vô nguồn.

---

## 3. Hai thế giới thị giác

| Yếu tố | Nhà máy GRAPHITE | Ký ức của Linh |
| --- | --- | --- |
| Màu chủ đạo | Xám xanh, graphite, kim loại | Vàng ấm, cam, hồng nhạt, xanh trời |
| Ánh sáng | Đèn huỳnh quang lạnh | Ánh nắng chiều, đèn bàn ấm |
| Không gian | Vuông vức, hẹp, bê tông | Mềm mại, mở, có cửa sổ |
| Chất liệu | Kim loại rỉ, bê tông, bụi | Gỗ sáng, giấy, vải, màu vẽ |
| Âm thanh | Máy móc, quạt, điện | Mưa, piano, tiếng bút chì |
| Cảm giác | Cô độc, kiểm soát | Thân thuộc, hoài niệm |
| Camera | Tĩnh, góc thấp, bóng dài | Mềm, hơi rung, ánh sáng lan |

> Ký ức không tách làm cutscene hoàn toàn tách biệt mà “rò rỉ” vào nhà máy: vệt màu trên tường bê tông, bông hoa mọc từ khe sàn, ánh nắng trên mặt bàn không có cửa sổ, hoặc nét vẽ trên dây chuyền.

---

## 4. Bảng màu

### Palette nhà máy GRAPHITE

| Vai trò | Màu | Hex | Dùng ở đâu | Tỷ lệ |
| --- | --- | --- | --- | --- |
| Nền chính | Xám xanh bê tông | `#3A4045` | Tường, sàn, trần | 35% |
| Nền tối | Xám xanh đậm | `#262B30` | Bóng, khe, khu tối | 20% |
| Gỗ | Nâu gỗ ấm | `#8A5A33` | Thanh gỗ, bàn, kệ | 12% |
| Kim loại cũ | Xám xanh rỉ | `#6E747A` | Máy, kẹp, ống | 12% |
| Graphite | Xám đen | `#2A2A2C` | Lõi bút, bụi, chữ | 8% |
| Giấy | Ngà cũ | `#D8CDB4` | Đơn hàng, ghi chú, UI | 6% |
| Cảnh báo | Đỏ gỉ | `#B23A2E` | Nút khẩn, tem cấm, lỗi | 4% |
| Đèn | Vàng xanh nhạt | `#D9D9A6` | Đèn huỳnh quang | 3% |

### Palette ký ức của Linh

| Vai trò | Màu | Hex | Dùng ở đâu |
| --- | --- | --- | --- |
| Ánh nắng | Vàng nhạt | `#F2D98D` | Cửa sổ, ánh sáng ký ức |
| Gỗ sáng | Nâu vàng | `#C08A4C` | Bàn vẽ, khung tranh |
| Màu vẽ | Xanh dương nhạt | `#7FA8C9` | Tranh, mực, ký ức |
| Hồng ấm | Hồng đất | `#C97A6A` | Quần áo Linh, hoa, chi tiết cảm xúc |
| Trắng giấy | Trắng ngà | `#EFE6D2` | Giấy vẽ, ký ức sáng |
| Xanh mưa | Xanh xám | `#5B6E7A` | Đêm mưa, ký ức buồn |

### Quy tắc màu & Tiến trình Memory Level
- **0–20%:** Xám xanh, tối, lạnh (Mất trí, cô lập).
- **21–40%:** Xuất hiện vàng đèn bàn (Tò mò, hơi ấm).
- **41–60%:** Màu gỗ và giấy rõ hơn (Bắt đầu nhớ).
- **61–80%:** Xuất hiện xanh trời `#7FA8C9`, hồng đất `#C97A6A` (Ký ức Linh rõ hơn).
- **81–100%:** Ánh nắng `#F2D98D`, màu vẽ, không gian mềm (Chấp nhận, chữa lành).
- Không dùng màu neon, tím fantasy, xanh lá sáng, hồng neon.

---

## 5. Shape Language & Tỷ lệ

- **Bút chì:** Hình trụ dài, đầu nhọn, đuôi có tẩy; chuẩn `17–18 cm` thực tế (hero scale trong game giữ dễ nhìn khi cầm `0.35–0.55 m` trước camera).
- **Dao gọt:** Lưỡi dài, cán cầm chắc, đọc ra ngay là công cụ nguy hiểm.
- **Máy móc:** Khối hộp/khối trụ, có cần, đèn trạng thái, ống.
- **Thùng hàng:** Hộp chữ nhật, dán nhãn.
- **Bức tranh Linh:** Khung chữ nhật, nét vẽ chưa hoàn thành.
- **Tỷ lệ kiến trúc:** Bàn làm việc cao `0.75–0.85 m`; Cửa cao `2.1 m`; Trần hành lang `2.6–3.0 m`; Trần khu máy `3.0–3.5 m`; Kệ cao `1.8–2.2 m`.

---

## 6. Material Logic (“Bẩn có chủ đích”)

- **Gỗ cedar:** Nâu ấm `#8A5A33`, vân gỗ dọc, vết cào dao, bụi gỗ bám mép.
- **Graphite:** `#2A2A2C`, mịn có bụi, bám lên tay, bàn, khay, giấy.
- **Kim loại cũ:** `#6E747A`, trầy xước và rỉ nhẹ ở mép (xưởng vẫn đang hoạt động, không phải phế tích).
- **Bê tông:** `#3A4045` / `#262B30`, ố nước gần sàn/ống, vết nứt nhỏ.
- **Giấy:** `#D8CDB4`, ố vàng, gấp nếp, vết mực.
- **Vị trí bẩn:** Bẩn tay chạm (tay cầm, nút, kẹp); bụi ít chạm (góc tường, trên kệ, dưới máy); vệt màu vẽ chỉ ở khu ký ức hoặc khi Memory tăng.

---

## 7. Ánh sáng & Flicker

- **Phòng ngủ công nhân:** Đèn bàn vàng ấm (Cô đơn, riêng tư).
- **Hành lang:** Đèn huỳnh quang vàng xanh lạnh `#D9D9A6` (Lạnh, căng thẳng).
- **Bàn làm việc:** Đèn bàn vàng ấm `#F2D98D` (“Vùng an toàn” tập trung).
- **Kho nguyên liệu:** Trắng vàng thực dụng.
- **Khu máy móc:** Xanh nhạt + đèn trạng thái (Cơ khí, vô nhân).
- **Kho lưu trữ / Khu quan sát Noah:** Xám xanh / Trắng lạnh.
- **Hầm điều khiển:** Đỏ gỉ `#B23A2E` + màn hình xanh.
- **Flicker:** Hiếm và có chủ đích (bình thường tĩnh/nhẹ; narrative 2–4 nhịp; lỗi máy nhanh kèm tiếng điện; khu cấm chỉ còn đèn khẩn đỏ).

---

## 8. Camera & URP Post-Processing

- **Camera:** FOV `70–80` (mặc định `74°`), mắt cao `1.62–1.68 m`, head bob nhẹ khi di chuyển, cầm vật `0.38–0.52 m` trước mặt, soi bút gần bằng `[RMB]`.
- **URP Volume:**
  - `Bloom`: Thấp (`0.22`), đèn huỳnh quang & đèn khẩn loé nhẹ.
  - `Vignette`: Nhẹ (`0.24`), tạo cảm giác tập trung & cô lập.
  - `Film Grain`: Rất nhẹ (`0.18`), chất tài liệu giám sát cũ.
  - `Color Adjustments`: Hơi lạnh xám xanh ở Memory thấp, ấm dần theo Memory level.
  - `Depth of Field`: Bật nhẹ khi soi cận cảnh `[RMB]`.

---

## 9. UI & 2D (Giấy tờ xưởng cũ)

- **Bảng màu UI:** Nền giấy ngà `#D8CDB4`, viền đen mảnh `#262B30`, chữ mực đen/xám `#2A2A2C`, con dấu & tem đỏ gỉ `#B23A2E` (*"ĐÃ DUYỆT"*, *"TỪ CHỐI"*, *"KHÔNG ĐẠT"*).
- **HUD:**
  - Trên trái: Ngày, giờ, quota (giấy ngà/bảng tối viền mảnh).
  - Trên phải: Credits, danh tiếng.
  - Dưới giữa: Tên vật đang cầm / chỉ dẫn ngắn.
  - Dưới phải: Trạng thái máy (đèn xanh/vàng/đỏ).
  - Dưới trái: **Memory Fragment / Inspection** (`0–100%`).
  - Trung tâm: Tem thông báo trạng thái.

---

## 10. Model Budget, Quy ước đặt tên & Cấu trúc thư mục

- **Budget:** Hero prop `800–3,000 tris` (`1024px`); Environment `500–5,000 tris` (`512px`); Modular `100–2,000 tris` (`1024px` atlas); Machine `3,000–10,000 tris` (`1024–2048px`); Hand/glove `3,000–8,000 tris`.
- **Naming:** `SM_`, `M_`, `T_`, `MAT_`, `PREFAB_`, `VFX_`, `SFX_`, `VO_`.
- **Folders:** `Art/`, `Materials/`, `Textures/`, `Prefabs/`, `VFX/`, `Audio/`, `Scripts/`, `Scenes/`.
