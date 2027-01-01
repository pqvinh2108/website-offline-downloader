# Giai đoạn 2 — Smoke check nền tảng

**Trạng thái:** BLOCKED — chưa chạy được ứng dụng hoặc khởi tạo DB runtime.

## Môi trường đã kiểm tra

- Workspace: Windows PowerShell, root `D:\WEBSITE_OFFLINE_DOWNLOADER`.
- Lệnh `python`/`python3` phân giải tới alias `C:\Users\admin\AppData\Local\Microsoft\WindowsApps\python.exe` và không chạy được.
- Không tìm thấy lệnh `py` hoặc `sqlite3` trong PATH.
- Không có Python interpreter tại các thư mục cài đặt Python phổ biến đã kiểm tra.
- Chưa thể xác nhận dependency Flask, Flask-WTF, Requests, BeautifulSoup4, tinycss2 hoặc python-dotenv đã cài.

## Kết quả

| Kiểm tra | Kết quả | Ghi chú |
| --- | --- | --- |
| Python 3.11+ | BLOCKED | Python command bị Windows Store alias chặn; chưa có runtime khả dụng. |
| Cài dependencies từ `requirements.txt` | BLOCKED | Cần Python/pip; chưa chạy cài đặt. |
| Flask app startup | BLOCKED | Không thể import/run Flask khi chưa có Python/dependencies. |
| SQLite schema initialization | BLOCKED | Schema có tại `Database/schema.sql`; runtime DB chưa được tạo vì app chưa chạy. |
| `GET /api/health` | BLOCKED | Chưa có server để gửi request. |

Không có ca nào được đánh dấu PASS. Source đã được rà soát tĩnh, nhưng việc đọc code không thay thế smoke check thực thi.

## Cách tiếp tục xác minh

1. Cài Python 3.11+ và mở terminal mới để `py -3.11 --version` chạy thành công.
2. Từ workspace root, tạo/activate `.venv` và chạy `python -m pip install -r requirements.txt`.
3. Chạy `python .\Source\run.py`; xác nhận file `Database\offline_downloader.sqlite3` được tạo.
4. Mở `http://127.0.0.1:5000/api/health`; kỳ vọng HTTP 200 và JSON `{"database":"ok","status":"ok"}`.
5. Cập nhật kết quả thực tế tại đây, bao gồm phiên bản Python, dependency và thời điểm chạy.
