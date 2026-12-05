using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace webAPI.Models
{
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