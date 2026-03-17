using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace QLNS.Models.ViewModel
{
    public class BaoCaoItemVM
    {
        public int MaBaoCao { get; set; }
        public int MaCV { get; set; }
        public string TieuDeCV { get; set; }
        public string NguoiBaoCao { get; set; }
        public string TieuDeBaoCao { get; set; }
        public DateTime? NgayBaoCao { get; set; }
        public string TrangThai { get; set; }
        public decimal? Diem { get; set; }
        public string NhanXet { get; set; }
    }
}