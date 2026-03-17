using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;


namespace QLNS.Models
{
    public class BaoCaoCongViec
    {
        public int MaBaoCao { get; set; }

        [Required(ErrorMessage = "Chọn công việc")]
        public int MaCV { get; set; }

        [Required(ErrorMessage = "Nhập tiêu đề")]
        [StringLength(200)]
        public string TieuDe { get; set; }

        public string NoiDung { get; set; }

        public DateTime? NgayBaoCao { get; set; } = DateTime.Now;

        [StringLength(30)]
        public string TrangThai { get; set; } = "Đã nộp";

        public string DanhGia { get; set; }
        public decimal? DiemDanhGia { get; set; }
        public string NhanXet { get; set; }
        public int? NguoiDaiDanhGia { get; set; }
        public DateTime? NgayDanhGia { get; set; }


        // Navigation
        public virtual congviec CongViec { get; set; }


        public virtual nhanvien NhanVien { get; set; }
        public int NhanVienId { get; set; }
        public virtual ICollection<BaoCaoTapTin> TapTin { get; set; } = new List<BaoCaoTapTin>();


    }
}