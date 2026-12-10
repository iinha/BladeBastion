# Hướng dẫn AudioManager

## 1. Các file đã tạo

| File | Vai trò |
|---|---|
| `Assets/Scripts/AudioManager.cs` | Script singleton phát SFX + nhạc nền |
| `Assets/Resources/AudioManager.prefab` | Prefab đã gắn sẵn 9 SFX + 2 BGM |

Prefab nằm trong thư mục **Resources** nên **không cần kéo vào scene**: lần đầu có chỗ gọi `AudioManager.Instance`, script tự `Resources.Load` prefab, sinh ra và gắn `DontDestroyOnLoad`. Đổi scene vẫn giữ nguyên, nhạc không bị ngắt.

> Muốn nhạc nền chạy ngay khi vào game (kể cả khi chưa có ai gọi), kéo prefab vào scene đầu tiên (`Map_Main`). Nếu lỡ có 2 bản (một trong scene, một tự sinh), bản thứ hai tự hủy.

## 2. Cách gọi

```csharp
AudioManager.Instance.PlaySound("hit");          // phát SFX
AudioManager.Instance.PlaySound("step", 0.5f);   // phát SFX, nhỏ đi một nửa
AudioManager.Instance.ChangeBgm("war");          // đổi nhạc nền (fade mượt)
AudioManager.Instance.StopBgm();                 // tắt nhạc nền
AudioManager.Instance.SetMusicVolume(0.3f);      // 0..1, dùng cho slider setting
AudioManager.Instance.SetSfxVolume(0.8f);
string dangPhat = AudioManager.Instance.CurrentBgmKey;
```

- Key **không phân biệt hoa thường** (`"Hit"` = `"hit"`).
- Gọi sai key → Console báo warning `[AudioManager] Không tìm thấy ...`, game không lỗi.
- Gọi lại `ChangeBgm` với bài đang phát → bỏ qua, không phát lại từ đầu.

## 3. Danh sách key đã gắn sẵn

### Nhạc nền (`bgms`)

| Key | File |
|---|---|
| `inn` | `Art/Music/The_Old_Tower_Inn.mp3` (phát mặc định lúc bắt đầu — field `startBgm`) |
| `war` | `Art/Music/war theme ver 2.ogg` |

### Hiệu ứng (`sfxs`)

| Key | File | Volume | Pitch random | Min interval |
|---|---|---|---|---|
| `archer_shoot` | `SFX/archer_shoot.ogg` | 0.8 | 0.08 | 0.05 |
| `die` | `SFX/die_5.ogg` | 0.9 | 0.05 | 0.05 |
| `gold_mine` | `SFX/gold_mine_1.ogg` | 0.7 | 0.08 | 0.08 |
| `hit` | `SFX/hit_1.ogg` | 0.8 | 0.1 | 0.05 |
| `slash` | `SFX/slash_3.ogg` | 0.8 | 0.1 | 0.05 |
| `step` | `SFX/step_5.ogg` | 0.4 | 0.1 | 0.1 |
| `summon` | `SFX/summon.ogg` | 1 | 0 | 0.05 |
| `tap` | `SFX/tap.ogg` | 0.8 | 0 | 0.05 |
| `tree_hit` | `SFX/tree_hit.ogg` | 0.7 | 0.08 | 0.08 |
| `lose` | `Art/Music/e_retro_lose3.ogg` | 1 | 0 | 0.05 |

## 4. Ý nghĩa các field trong Inspector

Mở `Assets/Resources/AudioManager.prefab`:

| Field | Ý nghĩa |
|---|---|
| `Music Volume` / `Sfx Volume` | Âm lượng tổng của nhạc nền / hiệu ứng. Chỉnh khi đang Play sẽ nghe thay đổi ngay. |
| `Start Bgm` | Key nhạc nền tự phát khi AudioManager khởi tạo. Để trống = không tự phát. |
| `Bgm Fade Time` | Tổng thời gian chuyển bài (nửa đầu fade out, nửa sau fade in). 0 = cắt ngay. |
| `Sfx Channels` | Số AudioSource dành cho SFX = số SFX kêu cùng lúc tối đa. Hết kênh thì ngắt tiếng cũ nhất. |

Mỗi phần tử trong `Bgms` / `Sfxs`:

| Field | Ý nghĩa |
|---|---|
| `Key` | Tên để gọi trong code. |
| `Clips` | Một hoặc nhiều clip. Nhiều clip → mỗi lần phát chọn ngẫu nhiên 1 (vd `hit_1`, `hit_2`, `hit_3` chung key `hit`). |
| `Volume` | Âm lượng riêng của âm đó (nhân với volume tổng). |
| `Pitch Random` | Lệch cao độ ngẫu nhiên ±x mỗi lần phát, giúp tiếng lặp lại (bước chân, chém) bớt nhàm. 0 = giữ nguyên. |
| `Min Interval` | Khoảng cách tối thiểu (giây) giữa 2 lần phát cùng key. Chống trường hợp 20 lính trúng đòn cùng frame làm vỡ tiếng. |
| `Mute At Night` | Tick thì ban đêm không phát âm này. `DayNight` gọi `AudioManager.Instance.SetNight(...)` mỗi khi đổi ngày/đêm. Hiện đang tick: `tree_hit`, `gold_mine`. |

Âm thanh dùng thời gian thực (`unscaledTime`) nên vẫn chạy khi `Time.timeScale = 0` (pause).

## 5. Thêm âm thanh mới

1. Kéo file vào `Assets/Art/Music/SFX` (hoặc `Assets/Art/Music` nếu là nhạc nền).
2. Mở prefab `Assets/Resources/AudioManager.prefab`.
3. Ở list `Sfxs` (hoặc `Bgms`) bấm **+**, đặt `Key`, kéo file vào `Clips`, chỉnh `Volume`.
4. Lưu prefab, trong code gọi `AudioManager.Instance.PlaySound("key_moi")`.

## 6. Các chỗ đã gắn âm thanh trong code

Nút UI dùng extension `button.AddTapSound()` trong `UiTools.cs`. `hit` chỉ kêu khi còn sống, đòn kết liễu kêu `die`. Bước chân hiện chỉ gắn cho Player (clip `Warrior_Run_Blue`, event ở 0.1s và 0.4s).

| Âm | Gắn ở đâu |
|---|---|
| `archer_shoot` | `ArcherAI.cs` — ngay sau dòng `Instantiate(arrowPrefab, ...)` |
| `hit` | `HealthSystem.TakeDamage` — đầu hàm |
| `die` | `HealthSystem.Die` |
| `lose` | `GameResult.Lose`, khi nhà chính bị phá |
| `slash` | `PlayerController.Attack` (và đòn đánh của `LancerAI`) |
| `tree_hit` / `gold_mine` | `PawnAI` — lúc lính thợ chặt cây / đào vàng mỗi nhát |
| `summon` | Khi thuê lính thành công (`TryHire` của building) |
| `tap` | Các nút UI (`button.AddTapSound()`): `BuildMenu`, `HirePanel`, `Hud`, `GameResult`, `MainMenu`, `SettingsMenu`, `Tutorial` (Next/Skip). Slider SFX trong `SettingsMenu` phát `tap` khi thả tay để nghe thử âm lượng |
| `step` | Animation Event của animation chạy (xem bên dưới) |
| BGM `war` / `inn` | `DayNight.NightChanged`: đêm → `war`, ngày → `inn` |
| BGM `inn` ở menu | `MainMenu.Start`. Vào game `DayNight` gọi lại `inn` nên nhạc chạy liền mạch, không phát lại từ đầu |

Ví dụ đổi nhạc theo ngày/đêm (đặt trong script nào đó có tham chiếu `DayNight`):

```csharp
void OnEnable()  => dayNight.NightChanged += OnNightChanged;
void OnDisable() => dayNight.NightChanged -= OnNightChanged;

void OnNightChanged(bool night)
{
    AudioManager.Instance.ChangeBgm(night ? "war" : "inn");
}
```

Ví dụ nút UI:

```csharp
hammerButton.onClick.AddListener(() => AudioManager.Instance.PlaySound("tap"));
```

### Gắn âm bằng Animation Event (bước chân, nhát chém đúng frame)

Animation Event chỉ gọi được hàm trên component **cùng GameObject với Animator**, nên dùng script `Assets/Scripts/AnimSound.cs` (đã tạo, đã gắn vào `Player`):

```csharp
using UnityEngine;

public class AnimSound : MonoBehaviour
{
    public void PlaySound(string key) => AudioManager.Instance.PlaySound(key);
}
```

1. Gắn `AnimSound` vào GameObject có Animator (vd `Player`, `Blue_Lancer`).
2. Mở cửa sổ **Animation**, chọn clip (vd `Run`), tới frame chân chạm đất.
3. Bấm **Add Event**, chọn hàm `PlaySound (string)`, ô String nhập `step`.

## 7. Lưu ý import nhạc nền

Hai file BGM khá nặng (2.5 MB và 6.9 MB). Nên chọn từng file trong Project → Inspector:

- **Load Type**: `Streaming` (không nạp hết vào RAM)
- Bỏ tick **Preload Audio Data** (đang tắt sẵn)

SFX ngắn để mặc định `Decompress On Load` là được.

## 8. Kiểm tra nhanh

| Bước | Kết quả mong đợi |
|---|---|
| Kéo prefab vào `Map_Main`, bấm Play | Nhạc `inn` fade in trong 0.5 s |
| Hierarchy lúc Play | `AudioManager` nằm trong mục `DontDestroyOnLoad` |
| Chỉnh `Music Volume` trong Inspector khi đang Play | Nhạc to/nhỏ ngay |
| Gọi `ChangeBgm("war")` | Nhạc cũ nhỏ dần, `war` to dần |
| Gọi `PlaySound("abc")` | Warning trong Console, game không lỗi |
| Xóa prefab khỏi scene, gọi `PlaySound("tap")` từ 1 nút | Tự sinh `AudioManager` và phát tiếng |
