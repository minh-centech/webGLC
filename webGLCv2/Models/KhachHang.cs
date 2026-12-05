namespace webGLCv2.Models
{
    public class KhachHangUpsertRequest
    {
        public string MaSoThue { get; set; }
        public string TenCongTy { get; set; }
        public string DiaChi { get; set; }
        public string EmailNguoiCapNhat { get; set; }
    }

    public class LichSuCapNhatResponse
    {
        public long IDLichSu { get; set; }
        public string Email { get; set; }
        public long IDDanhMucKhachHang { get; set; }
        public DateTime ThoiGian { get; set; }
        public string MaSoThue { get; set; }
        public string TenCongTy { get; set; }
        public string DiaChi { get; set; }
    }
}
