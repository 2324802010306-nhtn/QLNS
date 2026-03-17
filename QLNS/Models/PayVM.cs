using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace QLNS.Models
{
    public class PayVM
    {
        public int Manv { get; set; }
        public string Hoten { get; set; }
        public string ChucVu { get; set; }
        public string PhongBan { get; set; }

        public string LoaiNhanVien { get; set; } // FullTime | PartTime

        public decimal GioLam { get; set; }
        public decimal LuongCoBan { get; set; }
        public decimal LuongTheoGio { get; set; }

        public decimal PhuCap { get; set; }
        public decimal Thuong { get; set; }
        public decimal Phat { get; set; }

        public decimal TongLuong { get; set; }
        public string TrangThai { get; set; }

        public int Thang { get; set; }
        public int Nam { get; set; }
    }
}