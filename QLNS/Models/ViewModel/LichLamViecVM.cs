using System;
using System.ComponentModel.DataAnnotations;

namespace QLNS.Models.ViewModel
{
    public class LichLamViecVM
    {
        public int malv { get; set; }

        public int? manv { get; set; }
        public int mada { get; set; }

        [Required]
        public string tieude { get; set; }

        [Required]
        public string loai { get; set; }

        [Required]
        public DateTime ngaybatdau { get; set; }

        [Required]
        public DateTime ngayketthuc { get; set; }

        public string ghichu { get; set; }
    }
}
