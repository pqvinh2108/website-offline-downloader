from pptx import Presentation
from pptx.util import Inches,Pt
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE
from pathlib import Path
base=Path(__file__).resolve().parent
deck=Presentation()
deck.slide_width=Inches(13.333)
deck.slide_height=Inches(7.5)
blue='195EE6'
ink='142849'
grey='486383'
def box(x,y,w,h,c):
    shape=slide.shapes.add_shape(MSO_SHAPE.RECTANGLE,*map(Inches,(x,y,w,h)))
    shape.fill.solid()
    shape.fill.fore_color.rgb=RGBColor.from_string(c)
    shape.line.fill.background()
def label(x,y,w,h,t,size,c=ink,bold=False):
    frame=slide.shapes.add_textbox(*map(Inches,(x,y,w,h))).text_frame
    frame.word_wrap=True
    p=frame.paragraphs[0]
    p.text=t
    p.font.name='Arial'
    p.font.size=Pt(size)
    p.font.bold=bold
    p.font.color.rgb=RGBColor.from_string(c)
def start(topic,title):
    global slide
    slide=deck.slides.add_slide(deck.slide_layouts[6])
    box(0,0,13.333,7.5,'F3F6FC')
    box(0,0,.14,7.5,blue)
    label(.7,.38,11,.4,'WEBVAULT     /     '+topic,14,blue,True)
    label(12,.38,1,.4,f'{len(deck.slides):02}',14,grey,True)
    label(.7,1,12.1,1,title,31,ink,True)
def rows(*items):
    for i,(a,b) in enumerate(items):
        y=2.12+1.6*i
        box(.8,y,11.7,1.4,'FFFFFF')
        label(1.05,y+.32,3.2,.9,a,19,blue,True)
        label(4.25,y+.16,7.85,1.1,b,18)
def screen(file,items):
    slide.shapes.add_picture(str(base.parent/'Testing'/file), Inches(.8), Inches(2.05),width=Inches(8.25))
    for i,text in enumerate(items):label(9.35,2.3+1.5*i,3.3,1.45,text,17,grey)
start('ĐỒ ÁN ASP.NET CORE MVC','Website Offline Downloader')
screen('Dashboard.png',['Lưu website tĩnh để đọc lại qua mạng LAN.','Phạm vi gồm trang gốc và hai cấp liên kết.','C#  /  .NET 8  /  SQLite'])
start('KIẾN TRÚC','Một máy chủ phục vụ các trình duyệt trong LAN')
rows(('Máy khách','Trình duyệt gửi URL và độ sâu qua IPv4. Razor và Bootstrap hiển thị tiến trình mỗi 1,5 giây.'),('Web → Core','Controller tạo job. Hai worker xử lý hàng đợi, phân tích HTML và CSS rồi chuyển đổi liên kết.'),('Máy chủ','SQLite giữ trạng thái. Mỗi lần tải có một thư mục riêng dưới DownloadedWebsites.'))
start('THUẬT TOÁN','BFS duyệt hết một cấp trước khi đi sâu hơn')
rows(('Cấp 0','Đưa trang gốc vào hàng đợi. Chuẩn hóa URL và lưu trang đầu thành index.html.'),('Cấp 1','Thu thập các liên kết cùng hostname. Bỏ fragment khi so trùng và giữ lại khi viết liên kết local.'),('Cấp 2','Tải các trang con tiếp theo rồi dừng mở rộng. Tải tài nguyên riêng theo giới hạn byte và số tệp.'))
start('DỮ LIỆU','Ba bảng nghiệp vụ cho mỗi bản lưu')
rows(('Websites','Khóa chính GUID, tên miền, đường dẫn thư mục, trạng thái và các tổng số thực tế.'),('1 → 1   CrawlJobs','WebsiteId duy nhất. Theo dõi số trang phát hiện, lỗi, tiến độ và thời gian.'),('1 → n   DownloadedFiles','URL và tên tệp duy nhất trong từng bản lưu. Khóa ngoại cascade khi xóa metadata.'))
start('BẢO VỆ','Kiểm tra cả dữ liệu vào và nội dung đã tải')
rows(('Kết nối','Chỉ dùng HTTP/HTTPS cổng chuẩn. Kiểm tra địa chỉ DNS khi mở socket và kiểm tra từng redirect.'),('Giới hạn','Đọc robots.txt, đặt timeout, giới hạn số trang và dung lượng. Không gửi thông tin đăng nhập.'),('Xem lại','Chỉ phục vụ tệp có trong database. Sandbox và CSP vô hiệu hóa script và gửi biểu mẫu.'))
start('DEMO','Mở bản lưu sau khi tải')
screen('Preview.png',['Tải example.org và xem trạng thái Completed.','Tìm lại website và mở chi tiết.','Kiểm tra điều hướng trên một website nhiều trang.'])
start('KIỂM THỬ','Kết quả chạy trên Windows và Chrome')
rows(('24/24 xUnit','Kiểm tra BFS, IP, redirect, robots, timeout, tài nguyên, SQLite, hủy và xóa độc lập.'),('3 trang + 8 tệp','Thử books.toscrape.com với giới hạn thấp. Partial ghi nhận phần còn thiếu. Trang con, 3 CSS và 5 ảnh mở từ máy chủ.'),('IPv4','Đã truy cập địa chỉ LAN từ chính máy chủ. Cần nghiệm thu thêm bằng máy khách vật lý thứ hai.'))
start('TRÌNH DIỄN','Kịch bản nghiệm thu tại phòng máy')
rows(('01   Kết nối','Máy khách mở http://<IPv4-máy-chủ>:5000 trên LAN riêng. Hai máy cùng quan sát một tác vụ.'),('02   Xem offline','Giữ LAN, ngắt đường Internet bên ngoài. Mở lại bản lưu và nhấp liên kết trang con.'),('03   Đối chiếu','Hủy một tác vụ khác và xóa bản thử. Kiểm tra dữ liệu cũ còn nguyên. SPA và nội dung cần đăng nhập nằm ngoài phạm vi.'))
deck.save(base/'WebVault.pptx')
assert len(Presentation(base/'WebVault.pptx').slides)==8
