using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace QLNS.Models
{
    public class BaoCaoTapTin
    {
        public int MaTapTin { get; set; }

        public int MaBaoCao { get; set; }

        [Required]
        public string DuongDan { get; set; }

        [StringLength(20)]
        public string Loai { get; set; } = "Khác"; // Hình ảnh, Tài liệu, Khác

        public DateTime NgayTai { get; set; } = DateTime.Now;

        public string GhiChu { get; set; }

        public virtual BaoCaoCongViec BaoCao { get; set; }
    }
}