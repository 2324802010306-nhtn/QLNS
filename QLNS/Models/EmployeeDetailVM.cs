using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace QLNS.Models
{
    public class EmployeeDetailVM
    {
        public int MaNV { get; set; }
        public string Hoten { get; set; }
        public string Email { get; set; }
        public string Sdt { get; set; }
        public string Diachi { get; set; }
        public string TenChucVu { get; set; }    // ← Chỉ là string, không bao giờ bị DynamicProxies
        public string TrangThai { get; set; }

    }
}