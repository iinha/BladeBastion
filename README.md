# ⚔ Blade&Bastion

![Platform](https://img.shields.io/badge/Platform-Android%20%7C%20Web-9B6253?style=for-the-badge&labelColor=161C2E)
![Engine](https://img.shields.io/badge/Engine-Unity%206-41919D?style=for-the-badge&logo=unity&logoColor=white&labelColor=161C2E)
[![Chơi trên itch.io](https://img.shields.io/badge/Ch%C6%A1i%20tr%C3%AAn-itch.io-F65555?style=for-the-badge&logo=itchdotio&logoColor=white&labelColor=161C2E)](https://aiinha.itch.io/blade-bastion)
[![Tải về Android](https://img.shields.io/badge/T%E1%BA%A3i%20v%E1%BB%81-Android-80AC5E?style=for-the-badge&logo=android&logoColor=white&labelColor=161C2E)]([https://drive.google.com/file/d/1eT5A2j1l9L0aWp-2x8WXBtwwsqV0e6_K/view?usp=sharing](https://drive.google.com/file/d/1_HQFluOjOzF2CCkOhN9rDiynfyXx8faS/view?usp=sharing))

**Blade&Bastion** là game giải trí thể loại chiến thuật sinh tồn 2D trên Android. Người chơi vào vai một hiệp sĩ, quản lý tài nguyên, xây dựng căn cứ và chỉ huy binh lính để bảo vệ Nhà chính trước những đợt quân địch kéo tới mỗi đêm. Game giúp người chơi thư giãn và rèn luyện tư duy chiến thuật. Mục tiêu là sống sót qua càng nhiều ngày càng tốt.

**📲 [Tải APK cho Android](https://drive.google.com/file/d/1eT5A2j1l9L0aWp-2x8WXBtwwsqV0e6_K/view?usp=sharing)**

---

<p align="center">
  <img src="docs/gameplay.webp" width="800" alt="Ảnh gameplay Blade&Bastion">
</p>

## 🔁 Vòng lặp game

```
┌──────────────────────┐      ┌──────────────────────────┐
│  ☀ NGÀY  (3 phút)    │ ───► |  🌙 ĐÊM  (1,5 phút)     │
│  Khai thác gỗ, vàng  │      │  Quân địch tấn công      │
│  Xây công trình      │      │  Phòng thủ Nhà chính     │
│  Thuê binh lính      │      │                          │
└──────────────────────┘      └──────────────────────────┘
           ▲                                │
           └──────── Ngày mới, địch mạnh hơn ◄┘
```

- Mỗi đêm vượt qua, bộ đếm ngày tăng lên và quân địch mạnh hơn.
- Mỗi sáng, Nhà chính, hiệp sĩ và binh lính còn sống được hồi đầy máu.
- Không có điểm kết thúc: game tiếp diễn cho tới khi Nhà chính bị phá hủy.

## 🏰 Xây dựng & thuê quân

Dùng gỗ và vàng để đặt công trình lên lưới xây dựng. Mỗi công trình cho phép thuê một loại đơn vị.

| Công trình | Đơn vị thuê | Vai trò |
|---|---|---|
| Monastery | Dân làng | Tự động chặt gỗ, đào vàng và mang về căn cứ |
| Barracks | Kỵ thương | Cận chiến, chặn quân địch ở tuyến đầu |
| Tower | Cung thủ | Tấn công tầm xa, hỗ trợ phòng thủ |

- Mỗi công trình giới hạn số lính còn sống cùng lúc.
- Chạm vào công trình để mở bảng thuê lính.

## 🌲 Tài nguyên

- Có hai loại tài nguyên: **gỗ** (từ cây) và **vàng** (từ mỏ).
- Dân làng tự tìm nơi khai thác gần nhất và tránh vật cản trên đường đi.
- Cây và mỏ vàng mọc lại theo thời gian ở cả hai bờ sông.

## 👹 Quân địch & trại địch

- Các trại địch sinh quân không giới hạn. Ban ngày quân địch canh trại, ban đêm phần lớn hành quân theo các tuyến đường về căn cứ.
- Quân địch mạnh dần theo số ngày, và số lượng địch cũng tăng.
- Tuyến đường thứ 2 mở từ đêm 3, tuyến thứ 3 mở từ đêm 5.
- Phá công trình trong trại địch để nhận gỗ và vàng. Trại sẽ được dựng lại sau một thời gian.

## 🏆 Thắng thua

1. Hiệp sĩ gục ngã sẽ hồi sinh sau vài giây.
2. Còi báo động vang lên và nút Nhà chính rung ở góc trái khi Nhà chính bị tấn công, tắt sau 2 giây yên bình.
3. Nhà chính bị phá hủy là thua cuộc.
4. Màn hình kết quả hiển thị số ngày đã sống sót và kỷ lục cao nhất.

## 🕹 Điều khiển

| Hành động | Cảm ứng |
|---|---|
| Di chuyển | Kéo joystick ảo |
| Tấn công | Nhấn nút tấn công |
| Xây công trình | Mở menu xây dựng, chọn công trình rồi chạm vào ô trống |
| Thuê lính | Chạm vào công trình |

## ⚙ Tính năng khác

- Bảng Cài đặt chỉnh âm lượng nhạc nền và hiệu ứng, tự lưu cho lần chơi sau.
- Hướng dẫn 4 trang minh họa, mở được từ menu chính và trong trận.
- Nút Chơi lại và Về menu ngay trong bảng Cài đặt.
- Game tự tạm dừng khi chuyển sang ứng dụng khác.

## 🛠 Công nghệ sử dụng

- Unity 6 (6000.0.75f1), C#
- Universal Render Pipeline (URP 2D)
- Unity Input System, TextMesh Pro, Unity UI
- Tilemap 2D, Cinemachine

## 📥 Cài đặt

### Chơi trên điện thoại

1. Tải file APK tại [đây](https://drive.google.com/file/d/1_HQFluOjOzF2CCkOhN9rDiynfyXx8faS/view?usp=sharing).
2. Mở file vừa tải. Nếu máy hỏi, cho phép **Cài ứng dụng không rõ nguồn gốc**.
3. Nhấn **Cài đặt** rồi mở game.

### Chơi trên web itch.io

1. Vào link [này](https://aiinha.itch.io/blade-bastion).
2. Nhấn **Run game** rồi đợi một lát để bắt đầu chơi game.

## 🎨 Ghi nguồn

- **Đồ họa:** [Tiny Swords](https://pixelfrog-assets.itch.io/tiny-swords) – Pixel Frog
- **Font:** Grenze Gotisch, Texturina – Google Fonts
- **Nhạc nền:** The Old Tower Inn, war theme ver 2 – [OpenGameArt](https://opengameart.org)
- **Âm thanh:** e_retro_lose3 và hiệu ứng âm thanh (SFX) – [Kenney](https://kenney.nl/assets)
