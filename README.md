# CarJam

Unity source cho bản Android **1.0.6/code106**. Project FMOD Studio đi kèm trong [FMOD/CarJam_FMOD_Studio.zip](FMOD/CarJam_FMOD_Studio.zip).

## Mở source

1. Cài Git LFS trước khi clone repo để tải đủ texture/model/plugin binary đang dùng LFS; nếu đã clone, chạy `git lfs pull`.
2. Giải nén bằng PowerShell khi đang đứng tại thư mục repo:
```powershell
Expand-Archive -LiteralPath '.\FMOD\CarJam_FMOD_Studio.zip' -DestinationPath '.\FMOD'
```
3. Mở thư mục repo bằng Unity **6000.3.22f1**. Mở scene `Assets/Game/Scenes/Loading.unity` để chạy đúng startup.
4. Muốn chỉnh âm thanh, mở `FMOD/CarJam/CarJam.fspro` bằng FMOD Studio rồi Build Banks. Unity đã dùng đường dẫn tương đối tới bản đi kèm.

ZIP FMOD chứa `.fspro`, Assets âm thanh, Metadata (31 event) và 4 bank Studio đang dùng trong APK 1.0.6.

Build APK: menu **CarJam > Submission > Build APK** (kiểm tra project, đặt version, xuất APK vào `Builds/` và copy sang Downloads).

## Phạm vi bản hiện tại

- Mới vào có 800G; Normal 20G/Hard 40G/VeryHard 60G.
- Thắng1–9: Next sang màn kế. Thắng10+: Next vềHome; các lần khởi động tiếp theo vàoHome.
- Android ARM64/IL2CPP, OpenGLES3, minAPI25/target35.
