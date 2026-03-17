using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace QLNS.Models.ViewModel
{
    public class DashboardVM
    {
        // KPI tổng
        public int TongNhanVien { get; set; }
        public int DangLam { get; set; }
        public int CVHoanThanh { get; set; }
        public int CVQuaHan { get; set; }


        // Nhân viên xuất sắc
        public string TenNVXS { get; set; }
        public decimal DiemTB { get; set; }


        // KPI %
        public double TyLeChuyenCan { get; set; }
        public double TyLeDungHan { get; set; }


        // So sánh tháng
        public int NVThangNay { get; set; }
        public int NVThangTruoc { get; set; }
        public int CVThangNay { get; set; }
        public int CVThangTruoc { get; set; }


        // Chart JSON
        public string PhongBanLabels { get; set; }
        public string PhongBanData { get; set; }
        public string Thang { get; set; }
        public string SoLuongNhanSu { get; set; }
    }
}
