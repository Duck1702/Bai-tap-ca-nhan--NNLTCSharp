# Thực hành tuần 07 – Tương tác cơ sở dữ liệu nâng cao

## Chạy trên Windows

1. Cài .NET 10 SDK, Visual Studio hỗ trợ .NET 10 với workload **.NET desktop development**, và SQL Server LocalDB hoặc SQL Server.
2. Kết nối tới `(localdb)\MSSQLLocalDB` bằng SQL Server Management Studio. Mở và chạy toàn bộ `SQL/ThucHanh07.sql` để tạo cơ sở dữ liệu cùng dữ liệu mẫu. Nếu dùng SQL Server instance khác, chạy script trên instance đó và sửa `ConnectionString` trong `Tuan07/dbsettings.json`.
3. Mở `Tuan07_ThucHanh.sln`, nhấn **F5**, chọn tab của đề cần chạy.

| Đề | Bài tập |
| --- | --- |
| 07a | Quản lý khoa, lọc lớp theo khoa, lọc sinh viên theo lớp, danh mục hàng hóa có ảnh và tìm kiếm, quản lý điểm theo sinh viên và môn học. |
| 07b | Quản lý khoa, tìm sinh viên theo khoa và lớp, lập phiếu nhập hàng và in phiếu. |
| 07c | Nhập trực tiếp trên lưới sinh viên, điểm và lớp học. |

**07a.** Chọn bộ lọc trên cùng để xem danh sách. Nhấn **Thêm** hoặc chọn một dòng rồi nhấn **Sửa**. Nhấn **Lưu** để ghi vào SQL Server. Trong danh mục hàng hóa, nhấn **Tìm kiếm**, điền một hoặc nhiều tiêu chí rồi nhấn **Tìm kiếm** lần nữa. Ảnh được sao chép vào thư mục `HinhAnh` cạnh chương trình.

**07b.** Trên phiếu mới, nhập mã, chọn nhà cung cấp rồi nhấn **Tạo phiếu nhập**. Chọn sản phẩm và nhập số lượng để xem trước tổng tiền sau khi thêm. **Thêm sản phẩm** cộng dồn số lượng nếu sản phẩm đã có. Để thay số lượng, chọn dòng, nhập số lượng mới, nhấp phải chính dòng đó và chọn **Sửa số lượng**. Chọn **Xóa chi tiết** để bỏ sản phẩm. **In phiếu nhập** mở bản xem trước của phiếu đang chọn.

**07c.** Nhấn **Thêm** để nhập một hoặc nhiều dòng mới. Muốn sửa, chọn một dòng rồi nhấn **Sửa** và nhập trên lưới. Nhấn **Lưu** để ghi toàn bộ thay đổi hoặc **Hủy** để bỏ thay đổi. Khóa của các dòng đã có được giữ cố định.
