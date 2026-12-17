-- Nguồn dữ liệu tùy chọn. Không xóa database cũ.
CREATE DATABASE IF NOT EXISTS HotelHubNextSource
    CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

USE HotelHubNextSource;

CREATE TABLE IF NOT EXISTS DichVu(
    MaDV VARCHAR(20) PRIMARY KEY,
    TenDV VARCHAR(100) NOT NULL,
    DonGia DECIMAL(18,2) NOT NULL,
    DonViTinh VARCHAR(50) NOT NULL,
    TrangThai VARCHAR(30) NOT NULL,
    CHECK(DonGia>=0)
);

INSERT IGNORE INTO DichVu VALUES
    ('DV01','Ăn sáng',110000,'Suất','Đang cung cấp'),
    ('DV02','Giặt ủi',160000,'Lần','Đang cung cấp'),
    ('DV03','Đưa đón sân bay',320000,'Chuyến','Đang cung cấp'),
    ('DV06','Thuê xe máy',200000,'Ngày','Đang cung cấp'),
    ('DV07','Buffet tối',350000,'Suất','Đang cung cấp');
