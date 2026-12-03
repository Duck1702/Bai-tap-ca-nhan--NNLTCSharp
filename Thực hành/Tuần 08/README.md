# Thực hành tuần 08 · Crystal Reports

## Chạy bằng VS Code trên Windows 64-bit

1. Giải nén vào thư mục gốc của repository. Solution nằm ở `D:\CSharp\Thực hành\Tuần 08\Tuan08_ThucHanh.sln`.
2. Chuẩn bị .NET Framework 4.8, .NET SDK 10 để build từ Terminal, SQL Server hoặc LocalDB, và **SAP Crystal Reports runtime engine for .NET Framework (64-bit)**. Chọn runtime x64 trong [trang tải chính thức của SAP](https://help.sap.com/docs/support_content/crystalreports/3354091173.html). Dự án ưu tiên DLL của runtime đã cài có assembly version 13.0.4000.0. Khi build chéo, NuGet cung cấp các tham chiếu SP33.
3. Trong SSMS, kết nối `(localdb)\MSSQLLocalDB`, mở `SQL\ThucHanh08.sql` và nhấn **Execute**. Script tạo cơ sở dữ liệu riêng `ThucHanh08` cùng dữ liệu mẫu. Nếu dùng instance khác, sửa giá trị `Server` trong `Tuan08\App.config` cho khớp với SSMS.
4. Trong Terminal PowerShell của VS Code, chạy:

```powershell
cd "D:\CSharp\Thực hành\Tuần 08"
dotnet build .\Tuan08_ThucHanh.sln -c Release
.\Tuan08\bin\Release\net48\Tuan08.exe
```

## Các bài trong PDF

| Mục trên màn hình chính | Thao tác |
| --- | --- |
| Bài mẫu | Nhấn **Show Report** để xem toàn bộ sinh viên. |
| Bài 1 | Chọn tên lớp rồi nhấn **Show Report**. Báo cáo hiển thị mã lớp, tên lớp, STT, mã sinh viên, họ tên, ngày sinh và tổng số sinh viên. Lớp trống có tổng bằng 0. |
| Bài 2 | Chọn khoa và lớp, nhấn **Tìm kiếm**, sau đó **Xem in** để in danh sách đang hiển thị. Form có chức năng thêm, sửa, lưu, hủy và xóa sinh viên. |
| Bài 13 ở cuối PDF | Lập phiếu nhập, chọn nhà cung cấp và sản phẩm, nhập số lượng. Thêm lại sản phẩm để cộng dồn. Chọn dòng rồi dùng menu chuột phải để sửa số lượng hoặc xóa chi tiết. |

**In và xuất báo cáo.** Dùng biểu tượng máy in hoặc xuất tệp trên thanh công cụ CrystalReportViewer. Bài mẫu, bài 1 và bài 2 dùng chung tệp thiết kế `Tuan08\Reports\MyReport.rpt`. Có thể mở tệp này bằng Crystal Reports Designer. Chương trình nạp dữ liệu từ SQL bằng Windows Authentication và truyền danh sách đã lọc cho báo cáo.

**Thử nhanh với dữ liệu mẫu.** Chọn lớp TH01 để thấy Lê Minh An, lớp KT01 để thấy Trần Thu Hà và lớp TH02 để kiểm tra danh sách trống.
