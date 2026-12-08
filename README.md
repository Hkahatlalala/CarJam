# CarJam

Unity source cho bản Android **1.0.2/code102**, gồm sửa startup sau level10 và chớp trắng trước collision/reset. Project FMOD Studio đi kèm trong [FMOD/CarJam_FMOD_Studio.zip](FMOD/CarJam_FMOD_Studio.zip).

## Mở source

1. Cài Git LFS trước khi clone repo để tải đủ texture/model/plugin binary đang dùng LFS; nếu đã clone, chạy `git lfs pull`.
2. Giải nén `FMOD/CarJam_FMOD_Studio.zip` **vào thư mục FMOD**. ZIP đã chứa thư mục gốc `CarJam`, nên kết quả cần có `FMOD/CarJam/CarJam.fspro` và `FMOD/CarJam/Build/Desktop/*.bank`. Không giải nén thành `FMOD/CarJam/CarJam/`.
3. Mở thư mục repo bằng Unity **6000.3.22f1**. Mở scene `Assets/Game/Scenes/Loading.unity` để chạy đúng startup.
4. Muốn chỉnh âm thanh, mở `FMOD/CarJam/CarJam.fspro` bằng FMOD Studio rồi Build Banks. Unity đã dùng đường dẫn tương đối tới bản đi kèm.

Ví dụ giải nén bằng PowerShell khi đang đứng tại thư mục repo:

```powershell
Expand-Archive -LiteralPath '.\FMOD\CarJam_FMOD_Studio.zip' -DestinationPath '.\FMOD'
```

ZIP FMOD chứa `.fspro`, Assets âm thanh, Metadata (21 event) và 4 bank Studio đã dùng trong APK1.0.2. Không chứa `.cache`, `.user`, `.unsaved`. Thư mục đã giải nén `FMOD/CarJam/` được Git bỏ qua để tránh lưu trùng.

## Phạm vi bản hiện tại

- Mới vào có800G; Normal20G/Hard40G/VeryHard60G.
- Thắng1–9: Next sang màn kế. Thắng10+: Next vềHome; các lần khởi động tiếp theo vàoHome.
- Collision/dầu/bom: chớp trắng rồi reset xe về spawn, giữ rotation đường và thời gian còn lại.
- Builder giữ icon/Company người dùng chọn; Android ARM64/IL2CPP, OpenGLES3, minAPI25/target35.

APK để riêng trên Drive, không đưa APK/Library/Temp/Logs vào Git. Bản1.0.2 đã build0error;26kiểm tra collision VFX và645preflight đạt. Chưa chơi lại APK1.0.2 trên điện thoại vật lý. ZIP FMOD kiểm hash đầy đủ; bank trùng byte với APK1.0.2.
