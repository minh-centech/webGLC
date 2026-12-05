USE [everWareHouse-CFS-GLC]
GO

-- 1. Tạo hoặc cập nhật SP Upsert (Chuẩn SQL Server 2014)
IF OBJECT_ID(N'[dbo].[sp_UpsertDanhMucKhachHang]', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE [dbo].[sp_UpsertDanhMucKhachHang] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE [dbo].[sp_UpsertDanhMucKhachHang]
    @MaSoThue            NVARCHAR(128),
    @TenCongTy           NVARCHAR(255) = NULL,
    @DiaChi              NVARCHAR(512) = NULL,
    @EmailNguoiCapNhat   NVARCHAR(128) = 'EPORT'
AS
BEGIN
    SET NOCOUNT ON;

    SET @MaSoThue = NULLIF(dbo.ChuanHoaChuoi(@MaSoThue), '');
    SET @TenCongTy = NULLIF(dbo.ChuanHoaChuoi(@TenCongTy), '');
    SET @DiaChi = NULLIF(dbo.ChuanHoaChuoi(@DiaChi), '');
    SET @EmailNguoiCapNhat = ISNULL(NULLIF(dbo.ChuanHoaChuoi(@EmailNguoiCapNhat), ''), 'EPORT');

    IF @MaSoThue IS NULL
    BEGIN
        RAISERROR(N'Mã số thuế không được để trống!', 16, 1);
        RETURN;
    END

    DECLARE @ThoiGianHienTai DATETIME = GETDATE();
    DECLARE @ThoiGianStr VARCHAR(30) = CONVERT(VARCHAR(8), @ThoiGianHienTai, 108) + ' ' + CONVERT(VARCHAR(10), @ThoiGianHienTai, 103);
    DECLARE @LogNote NVARCHAR(255) = @EmailNguoiCapNhat + N' update ' + @ThoiGianStr + N'; ';

    DECLARE @IDNguoiSuDung BIGINT;
    SELECT TOP 1 @IDNguoiSuDung = ID FROM [dbo].[DanhMucNguoiSuDung] WHERE Ma = 'EPORT';

    IF @IDNguoiSuDung IS NULL
    BEGIN
        RAISERROR(N'Không tìm thấy người sử dụng có mã EPORT!', 16, 1);
        RETURN;
    END

    DECLARE @ID BIGINT,
            @IDDanhMucDonVi BIGINT,
            @IDDanhMucLoaiDoiTuong BIGINT,
            @Ma NVARCHAR(128),
            @TenCu NVARCHAR(255),
            @DiaChiCu NVARCHAR(512),
            @NguoiDaiDien NVARCHAR(128),
            @ChucVuNguoiDaiDien NVARCHAR(128),
            @Email NVARCHAR(512),
            @SoDienThoai NVARCHAR(128),
            @IDDanhMucNhomKhachHang BIGINT,
            @NgungSuDung BIT,
            @GhiChuCu NVARCHAR(512);

    SELECT TOP 1 
        @ID = ID,
        @IDDanhMucDonVi = IDDanhMucDonVi,
        @IDDanhMucLoaiDoiTuong = IDDanhMucLoaiDoiTuong,
        @Ma = Ma,
        @TenCu = Ten,
        @DiaChiCu = DiaChi,
        @NguoiDaiDien = NguoiDaiDien,
        @ChucVuNguoiDaiDien = ChucVuNguoiDaiDien,
        @Email = Email,
        @SoDienThoai = SoDienThoai,
        @IDDanhMucNhomKhachHang = IDDanhMucNhomKhachHang,
        @NgungSuDung = NgungSuDung,
        @GhiChuCu = GhiChu
    FROM [dbo].[DanhMucKhachHang]
    WHERE MaSoThue = @MaSoThue;

    IF @ID IS NOT NULL
    BEGIN
        DECLARE @TenMoi NVARCHAR(255) = COALESCE(@TenCongTy, @TenCu);
        DECLARE @DiaChiMoi NVARCHAR(512) = COALESCE(@DiaChi, @DiaChiCu);
        -- Giới hạn 255 ký tự và đưa log mới nhất lên đầu để không bị chặn bởi Update_DanhMucDoiTuong
        DECLARE @GhiChuUpdate NVARCHAR(255) = LEFT(@LogNote + ISNULL(@GhiChuCu, N''), 255);
        DECLARE @EditDate DATETIME;

        EXEC [dbo].[Update_DanhMucKhachHang]
            @ID                         = @ID,
            @IDDanhMucDonVi             = @IDDanhMucDonVi,
            @IDDanhMucLoaiDoiTuong      = @IDDanhMucLoaiDoiTuong,
            @Ma                         = @Ma,
            @Ten                        = @TenMoi,
            @DiaChi                     = @DiaChiMoi,
            @MaSoThue                   = @MaSoThue,
            @NguoiDaiDien               = @NguoiDaiDien,
            @ChucVuNguoiDaiDien         = @ChucVuNguoiDaiDien,
            @Email                      = @Email,
            @SoDienThoai                = @SoDienThoai,
            @IDDanhMucNhomKhachHang     = @IDDanhMucNhomKhachHang,
            @NgungSuDung                = @NgungSuDung,
            @GhiChu                     = @GhiChuUpdate,
            @IDDanhMucNguoiSuDungEdit   = @IDNguoiSuDung,
            @EditDate                   = @EditDate OUT;
    END
    ELSE
    BEGIN
        IF @TenCongTy IS NULL OR @DiaChi IS NULL
        BEGIN
            RAISERROR(N'Khách hàng chưa tồn tại. Vui lòng nhập đầy đủ Mã số thuế, Tên công ty và Địa chỉ!', 16, 1);
            RETURN;
        END

        SELECT TOP 1 @IDDanhMucLoaiDoiTuong = ID 
        FROM [dbo].[DanhMucLoaiDoiTuong] 
        WHERE Ma = 'KhachHang';

        SELECT TOP 1 @IDDanhMucNhomKhachHang = ID 
        FROM [dbo].[DanhMucDoiTuong] 
        WHERE IDDanhMucLoaiDoiTuong = (
            SELECT TOP 1 ID FROM [dbo].[DanhMucLoaiDoiTuong] 
            WHERE Ma = (SELECT TOP 1 GiaTri FROM [dbo].[DanhMucThamSoHeThong] WHERE Ma = 'MaLoaiDoiTuong_NhomKhachHang')
        )
        ORDER BY ID ASC;

        DECLARE @CreateDate DATETIME;
        DECLARE @GhiChuInsert NVARCHAR(255) = LEFT(@LogNote, 255);

        EXEC [dbo].[Insert_DanhMucKhachHang]
            @ID                         = @ID OUT,
            @IDDanhMucDonVi             = 1,
            @IDDanhMucLoaiDoiTuong      = @IDDanhMucLoaiDoiTuong,
            @Ma                         = @MaSoThue,
            @Ten                        = @TenCongTy,
            @DiaChi                     = @DiaChi,
            @MaSoThue                   = @MaSoThue,
            @IDDanhMucNhomKhachHang     = @IDDanhMucNhomKhachHang,
            @NgungSuDung                = 0,
            @GhiChu                     = @GhiChuInsert,
            @IDDanhMucNguoiSuDungCreate = @IDNguoiSuDung,
            @CreateDate                 = @CreateDate OUT;
    END

    -- Lưu lại lịch sử thao tác của Email
    IF @ID IS NOT NULL
    BEGIN
        INSERT INTO [dbo].[LichSuCapNhatKhachHang] ([Email], [IDDanhMucKhachHang], [ThoiGian])
        VALUES (@EmailNguoiCapNhat, @ID, @ThoiGianHienTai);
    END
END
GO

-- 2. Tạo hoặc cập nhật SP lấy lịch sử theo Email (Chuẩn SQL Server 2014)
IF OBJECT_ID(N'[dbo].[sp_GetLichSuCapNhatKhachHang]', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE [dbo].[sp_GetLichSuCapNhatKhachHang] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE [dbo].[sp_GetLichSuCapNhatKhachHang]
    @Email NVARCHAR(128)
AS
BEGIN
    SET NOCOUNT ON;

    SET @Email = NULLIF(dbo.ChuanHoaChuoi(@Email), '');

    SELECT 
        ls.ID AS IDLichSu,
        ls.Email,
        ls.IDDanhMucKhachHang,
        ls.ThoiGian,
        kh.MaSoThue,
        kh.Ten AS TenCongTy,
        kh.DiaChi
    FROM [dbo].[LichSuCapNhatKhachHang] ls
    INNER JOIN [dbo].[DanhMucKhachHang] kh ON ls.IDDanhMucKhachHang = kh.ID
    WHERE ls.Email = @Email
    ORDER BY ls.ThoiGian DESC;
END
GO