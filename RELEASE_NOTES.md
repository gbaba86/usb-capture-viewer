# v1.0.0-beta.3 — English default and UI language selection

The app now opens in English by default. Choose **UI language → English / ไทย** in the side menu; labels, settings and status messages switch immediately, and the selection is remembered. Existing settings without a language field default to English while retaining capture/audio devices, mode, cache, volume and mute. Language changes do not stop or reconnect capture. This release localizes app UI only, not game text.

เพิ่มภาษาอังกฤษเป็นค่าเริ่มต้น พร้อมตัวเลือก **UI language → English / ไทย** ในเมนูด้านข้าง เปลี่ยนเมนู หน้าตั้งค่า และสถานะได้ทันทีพร้อมจำค่า ไม่ตัดภาพ/เสียงเมื่อเปลี่ยนภาษา ค่าอุปกรณ์ โหมด cache และเสียงเดิมยังอยู่ครบ เป็นภาษา UI ของแอป ไม่ใช่รุ่น Translate สำหรับแปลเกม

Windows x64 portable, .NET 10.0.15 self-contained. No separate .NET, Python, VLC or OBS installation. Unsigned experimental build; hardware compatibility and existing capture latency limitations still apply. Tested with isolated UI language/persistence/selection checks and a synthetic video/audio clip; no user's capture card, webcam or microphone is opened for this update. Source and SHA256 checksums accompany the portable ZIP.

Native/managed third-party dependencies are unchanged from beta.2/beta.1. Keep the original notices and the unchanged dependency corresponding-source bundle:
https://github.com/gbaba86/usb-capture-viewer/releases/download/v1.0.0-beta.1/USB-Capture-Viewer-v1.0.0-beta.1-corresponding-sources.zip
SHA256: a101d6e6bd33b36a0700481bffad7e00e9194ec52be832faa0a375aee4668de7
