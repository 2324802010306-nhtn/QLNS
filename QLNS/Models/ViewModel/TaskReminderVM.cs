using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace QLNS.Models.ViewModel
{
    public class TaskReminderVM
    {
        public int MaCV { get; set; }
        public string TenCV { get; set; }
        public DateTime? NgayKetThuc { get; set; }
        public string TrangThai { get; set; } // "Sắp hết hạn", "Quá hạn"
        public int SoNgayConLai { get; set; }
    }
}