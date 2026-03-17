/*using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace QLNS.Models
{
    public class AttendanceViewModel
    {
        public int MaNV { get; set; }

        public string HoTen { get; set; }

        public DateTime? CheckIn { get; set; }

        public DateTime? CheckOut { get; set; }

        public string TrangThai { get; set; }

        public string GhiChu { get; set; }
    }
}*/
using System;

namespace QLNS.Models
{
    public class AttendanceViewModel
    {
        public int MaNV { get; set; }

        public string HoTen { get; set; }

        public DateTime? CheckIn { get; set; }

        public DateTime? CheckOut { get; set; }

        public string TrangThai { get; set; }

        public string GhiChu { get; set; }

        // ===== THÊM để tránh lỗi khi tính giờ =====
        public int TongPhut { get; set; }

        // ===== hiển thị giờ checkin đẹp =====
        public string CheckInText
        {
            get
            {
                return CheckIn.HasValue
                    ? CheckIn.Value.ToString("HH:mm")
                    : "";
            }
        }

        // ===== hiển thị giờ checkout đẹp =====
        public string CheckOutText
        {
            get
            {
                return CheckOut.HasValue
                    ? CheckOut.Value.ToString("HH:mm")
                    : "";
            }
        }
    }
}