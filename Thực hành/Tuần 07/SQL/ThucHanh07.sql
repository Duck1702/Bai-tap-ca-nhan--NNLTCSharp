IF DB_ID(N'ThucHanh07') IS NULL CREATE DATABASE ThucHanh07;
GO
USE ThucHanh07;
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID('dbo.Khoa') IS NULL BEGIN
 CREATE TABLE dbo.Khoa(MaKhoa nvarchar(20) PRIMARY KEY, TenKhoa nvarchar(100) NOT NULL);
 CREATE TABLE dbo.Lop(MaLop nvarchar(20) PRIMARY KEY, TenLop nvarchar(100) NOT NULL, MaKhoa nvarchar(20) NOT NULL REFERENCES dbo.Khoa);
 CREATE TABLE dbo.SinhVien(MaSinhVien nvarchar(20) PRIMARY KEY, HoTen nvarchar(100) NOT NULL, NgaySinh date NOT NULL, MaLop nvarchar(20) NOT NULL REFERENCES dbo.Lop);
 CREATE TABLE dbo.MonHoc(MaMonHoc nvarchar(20) PRIMARY KEY, TenMonHoc nvarchar(100) NOT NULL);
 CREATE TABLE dbo.Diem(MaSinhVien nvarchar(20) REFERENCES dbo.SinhVien, MaMonHoc nvarchar(20) REFERENCES dbo.MonHoc, Diem decimal(4,2) NOT NULL CHECK(Diem BETWEEN 0 AND 10), PRIMARY KEY(MaSinhVien,MaMonHoc));
 INSERT dbo.Khoa VALUES ('CNTT',N'Công nghệ thông tin'),('KT',N'Kinh tế');
 INSERT dbo.Lop VALUES ('TH01',N'Tin học 1','CNTT'),('TH02',N'Tin học 2','CNTT'),('KT01',N'Kinh tế 1','KT');
 INSERT dbo.SinhVien VALUES ('SV01',N'Lê Minh An','20050618','TH01'),('SV02',N'Trần Thu Hà','20050910','KT01');
 INSERT dbo.MonHoc VALUES ('CS',N'Lập trình C#'),('CSDL',N'Cơ sở dữ liệu');
 INSERT dbo.Diem VALUES ('SV01','CS',8.5),('SV02','CSDL',7);
END;
IF OBJECT_ID('dbo.DMChatLieu') IS NULL BEGIN
 CREATE TABLE dbo.DMChatLieu(MaChatLieu nvarchar(20) PRIMARY KEY, TenChatLieu nvarchar(100) NOT NULL);
 CREATE TABLE dbo.DMHang(MaHang nvarchar(20) PRIMARY KEY, TenHang nvarchar(100) NOT NULL, MaChatLieu nvarchar(20) NOT NULL REFERENCES dbo.DMChatLieu, SoLuong int NOT NULL CHECK(SoLuong>=0), DonGiaNhap decimal(14,2) NOT NULL CHECK(DonGiaNhap>=0), DonGiaBan decimal(14,2) NOT NULL CHECK(DonGiaBan>=0), Hinh nvarchar(255), GhiChu nvarchar(300));
 INSERT dbo.DMChatLieu VALUES ('GO',N'Gỗ'),('NHUA',N'Nhựa');
 INSERT dbo.DMHang VALUES ('H01',N'Kệ sách','GO',5,120000,150000,NULL,NULL);
END;
IF OBJECT_ID('dbo.NCC') IS NULL BEGIN
 CREATE TABLE dbo.NCC(MaNCC nvarchar(20) PRIMARY KEY, TenNCC nvarchar(100) NOT NULL);
 CREATE TABLE dbo.SanPham(MaSP nvarchar(20) PRIMARY KEY, TenSP nvarchar(100) NOT NULL, DonGia decimal(14,2) NOT NULL CHECK(DonGia>=0));
 CREATE TABLE dbo.PhieuNhap(MaPN nvarchar(20) PRIMARY KEY, NgayNhap date NOT NULL, MaNCC nvarchar(20) NOT NULL REFERENCES dbo.NCC, ThanhTien decimal(19,2) NOT NULL DEFAULT 0);
 CREATE TABLE dbo.ChiTietPhieuNhap(MaPN nvarchar(20) REFERENCES dbo.PhieuNhap, MaSP nvarchar(20) REFERENCES dbo.SanPham, DonGia decimal(14,2) NOT NULL CHECK(DonGia>=0), SoLuong int NOT NULL CHECK(SoLuong>0), PRIMARY KEY(MaPN,MaSP));
 INSERT dbo.NCC VALUES ('N01',N'An Phát'),('N02',N'Minh Long');
 INSERT dbo.SanPham VALUES ('SP01',N'Bàn phím',180000),('SP02',N'Chuột máy tính',95000);
END;
COMMIT;
GO
