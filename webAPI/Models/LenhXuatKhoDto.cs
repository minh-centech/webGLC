using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace webAPI.Models
{
    public class LenhXuatKhoDto
    {
        public string LoaiDuLieu { get; set; } // ONLINE hoặc OFFLINE
        public long ID { get; set; }
        public long IDDanhMucDonVi { get; set; }
        public long IDDanhMucChungTu { get; set; }
        public long IDDanhMucChungTuTrangThai { get; set; }
        public string So { get; set; }
        public DateTime NgayLap { get; set; }
        public DateTime NgayGiaHan { get; set; }
        public long IDctLenhNhapKhoHangNhapKhauChiTiet { get; set; }
        public string HoTenNguoiNhanHang { get; set; }
        public string SoCMND { get; set; }
        public string SoDienThoaiNguoiNhanHang { get; set; }
        public bool NgoaiGio { get; set; }
        public bool HangNguyHiem { get; set; }
        public decimal SoLuongQuaKho { get; set; }
        public decimal SoLuongQuaTai { get; set; }
        public long? IDDanhMucKhachHang { get; set; }
        public string MaDanhMucKhachHang { get; set; }
        public string TenDanhMucKhachHang { get; set; }
        public string DiaChi { get; set; }
        public string MaSoThue { get; set; }
        public int? SoLuongKienXuat { get; set; }
        public decimal? KhoiLuongXuat { get; set; }
        public decimal? CBMXuat { get; set; }
        public long IDDanhMucCuaLamHang { get; set; }
        public string SoLuongBangChu { get; set; }
        public string SoToKhai { get; set; }
        //public byte[] QRCode { get; set; } // Tự động serialize sang Base64 trong JSON
        public string GhiChu { get; set; }
        public long IDDanhMucNguoiSuDungCreate { get; set; }
        public DateTime CreateDate { get; set; }
        public long? IDDanhMucNguoiSuDungEdit { get; set; }
        public DateTime? EditDate { get; set; }
        public long? IDDanhMucKhachHangDoiLenh { get; set; }
        public string TenCuaLamHang { get; set; } // Thêm dòng này
        public string SoXe { get; set; }
    }
}