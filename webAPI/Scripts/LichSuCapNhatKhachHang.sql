USE [GLC-TEST]
GO

CREATE TABLE [dbo].[LichSuCapNhatKhachHang](
    [ID] [bigint] IDENTITY(1,1) NOT NULL,
    [Email] [nvarchar](128) NOT NULL,
    [IDDanhMucKhachHang] [bigint] NOT NULL,
    [ThoiGian] [datetime] NOT NULL DEFAULT (GETDATE()),
    CONSTRAINT [PK_LichSuCapNhatKhachHang] PRIMARY KEY CLUSTERED ([ID] ASC),
    CONSTRAINT [FK_LichSu_DanhMucKhachHang] FOREIGN KEY ([IDDanhMucKhachHang]) 
        REFERENCES [dbo].[DanhMucKhachHang] ([ID])
) ON [PRIMARY]
GO

-- Tạo index theo Email và ThoiGian để truy vấn lịch sử của khách hàng cực nhanh
CREATE NONCLUSTERED INDEX [IX_LichSuCapNhatKhachHang_Email] 
ON [dbo].[LichSuCapNhatKhachHang] ([Email] ASC, [ThoiGian] DESC)
GO

---sp_UpsertDanhMucKhachHang
