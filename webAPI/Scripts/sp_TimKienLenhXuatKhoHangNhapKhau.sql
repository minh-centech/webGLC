USE [GLC-TEST]
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

IF OBJECT_ID('dbo.sp_KiemTraVaLayThongTinLenhXuatKho', 'P') IS NOT NULL
    DROP PROCEDURE dbo.sp_KiemTraVaLayThongTinLenhXuatKho;
GO

CREATE PROCEDURE [dbo].[sp_KiemTraVaLayThongTinLenhXuatKho]
    @SoLenhXuat NVARCHAR(35)
AS
BEGIN
    SET NOCOUNT ON;

    SET @SoLenhXuat = LTRIM(RTRIM(ISNULL(@SoLenhXuat, N'')));

    DECLARE @ID_LenhXuat BIGINT = NULL;
    DECLARE @LoaiLenh NVARCHAR(10) = N'';

    -- Phân loại tiền tố
    IF LEFT(@SoLenhXuat, 3) = N'XKT'
        SET @LoaiLenh = N'ONLINE';
    ELSE IF LEFT(@SoLenhXuat, 3) = N'LXN'
        SET @LoaiLenh = N'OFFLINE';
    ELSE
    BEGIN
        RAISERROR(N'Định dạng số lệnh xuất không hợp lệ (phải bắt đầu bằng XKT hoặc LXN).', 16, 1);
        RETURN;
    END

    -- =========================================================================
    -- LUỒNG 1: LỆNH ONLINE (XKT)
    -- =========================================================================
    IF @LoaiLenh = N'ONLINE'
    BEGIN
        -- Bước 1: Check tồn tại trong bảng Temp
        IF NOT EXISTS (
            SELECT 1 
            FROM [dbo].[ctLenhXuatKhoHangNhapKhauTemp] 
            WHERE [So] = @SoLenhXuat
        )
        BEGIN
            RAISERROR(N'Không tìm thấy lệnh xuất có số: %s', 16, 1, @SoLenhXuat);
            RETURN;
        END

        -- Bước 2: Check đã đẩy sang bảng chính chưa (trạng thái thanh toán)
        SELECT @ID_LenhXuat = [ID]
        FROM [dbo].[ctLenhXuatKhoHangNhapKhau]
        WHERE [So] = @SoLenhXuat;

        IF @ID_LenhXuat IS NULL
        BEGIN
            RAISERROR(N'Lệnh xuất %s chưa hoàn tất thanh toán online.', 16, 1, @SoLenhXuat);
            RETURN;
        END
    END
    -- =========================================================================
    -- LUỒNG 2: LỆNH OFFLINE (LXN)
    -- =========================================================================
    ELSE IF @LoaiLenh = N'OFFLINE'
    BEGIN
        -- Bước 1: Check tồn tại trong bảng chính
        SELECT @ID_LenhXuat = [ID]
        FROM [dbo].[ctLenhXuatKhoHangNhapKhau]
        WHERE [So] = @SoLenhXuat;

        IF @ID_LenhXuat IS NULL
        BEGIN
            RAISERROR(N'Không tìm thấy lệnh xuất có số: %s', 16, 1, @SoLenhXuat);
            RETURN;
        END
    END

    -- =========================================================================
    -- BƯỚC CUỐI (CHUNG): Check đã xác nhận hoàn thành xuất kho chưa
    -- =========================================================================
    IF EXISTS (
        SELECT 1 
        FROM [dbo].[ctXacNhanHoanThanhXuatKhoHangNhapKhau] 
        WHERE [IDctLenhXuatKhoHangNhapKhau] = @ID_LenhXuat
    )
    BEGIN
        RAISERROR(N'Lệnh xuất %s đã hoàn thành xuất kho.', 16, 1, @SoLenhXuat);
        RETURN;
    END

    -- =========================================================================
    -- THỎA MÃN TẤT CẢ ĐIỀU KIỆN -> TRẢ VỀ CHI TIẾT LỆNH TỪ BẢNG CHÍNH
    -- =========================================================================
    SELECT 
        @LoaiLenh AS LoaiDuLieu,
        lx.[ID],
        lx.[IDDanhMucDonVi],
        lx.[IDDanhMucChungTu],
        lx.[IDDanhMucChungTuTrangThai],
        lx.[So],
        lx.[NgayLap],
        lx.[NgayGiaHan],
        lx.[IDctLenhNhapKhoHangNhapKhauChiTiet],
        lx.[HoTenNguoiNhanHang],
        lx.[SoCMND],
        lx.[SoDienThoaiNguoiNhanHang],
        lx.[NgoaiGio],
        lx.[HangNguyHiem],
        lx.[SoLuongQuaKho],
        lx.[SoLuongQuaTai],
        lx.[IDDanhMucKhachHang],
        lx.[MaDanhMucKhachHang],
        lx.[TenDanhMucKhachHang],
        lx.[DiaChi],
        lx.[MaSoThue],
        lx.[SoLuongKienXuat],
        lx.[KhoiLuongXuat],
        lx.[CBMXuat],
        lx.[IDDanhMucCuaLamHang],
        clh.[Ten] AS [TenCuaLamHang],
        lx.[SoLuongBangChu],
        lx.[SoToKhai],
        lx.[QRCode],
        lx.[GhiChu],
        lx.[IDDanhMucNguoiSuDungCreate],
        lx.[CreateDate],
        lx.[IDDanhMucNguoiSuDungEdit],
        lx.[EditDate],
        tmp.[IDDanhMucKhachHangDoiLenh],
        tmp.[SoXe]
    FROM [dbo].[ctLenhXuatKhoHangNhapKhau] lx
    LEFT JOIN [dbo].[DanhMucCuaLamHang] clh 
        ON lx.[IDDanhMucCuaLamHang] = clh.[ID]
    LEFT JOIN [dbo].[ctLenhXuatKhoHangNhapKhauTemp] tmp 
        ON lx.[So] = tmp.[So] AND @LoaiLenh = N'ONLINE'
    WHERE lx.[ID] = @ID_LenhXuat;
END
GO