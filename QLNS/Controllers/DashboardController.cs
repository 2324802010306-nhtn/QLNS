using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using QLNS.Models;

namespace QLNS.Controllers
{
    public class DashboardController : Controller
    {
        // GET: Dashboard
        private ql_nhanvienEntities db = new ql_nhanvienEntities();
        public ActionResult Index()
        {
            // =========================
            // KPI NHÂN SỰ
            // =========================
            ViewBag.TongNhanVien = db.nhanviens.Count();

            ViewBag.DangLam = db.nhanviens
                .Count(x => x.trangthai == "Đang làm");

            // =========================
            // KPI CÔNG VIỆC
            // =========================
            ViewBag.CVHoanThanh = db.congviecs
                .Count(x => x.trangthai == "Hoàn thành");

            ViewBag.CVQuaHan = db.congviecs
                .Count(x => x.trangthai != "Hoàn thành"
                         && x.thoigian_kt < DateTime.Now);

            // =========================
            // NHÂN VIÊN XUẤT SẮC (THEO ĐIỂM TB)
            // =========================
            var nvxs = db.baocao_congviec
                .GroupBy(x => x.manv)
                .Select(g => new
                {
                    Manv = g.Key,
                    DiemTB = g.Average(x => x.diem_danhgia)
                })
                .OrderByDescending(x => x.DiemTB)
                .FirstOrDefault();

            if (nvxs != null)
            {
                var nv = db.nhanviens.Find(nvxs.Manv);
                ViewBag.TenNVXS = nv != null ? nv.hoten : "—";
                ViewBag.DiemTB = Math.Round(nvxs.DiemTB ?? 0, 2);
            }
            else
            {
                ViewBag.TenNVXS = "—";
                ViewBag.DiemTB = 0;
            }

            ViewBag.CurrentMonth = DateTime.Now.Month;

            // =========================
            // TỶ LỆ CHUYÊN CẦN
            // =========================
            int tongNgayCong = db.nhanviens.Count(x => x.trangthai == "Đang làm") * 25;

            int chuyenCan = db.Attendances.Count(x =>
                x.CheckTime.Month == DateTime.Now.Month &&
                x.CheckTime.Year == DateTime.Now.Year &&
                x.CheckType == "IN"
);

            ViewBag.ChuyenCan = chuyenCan;

            // =========================
            // CÔNG VIỆC ĐÚNG HẠN
            // =========================
            ViewBag.CVDungHan = db.congviecs
                .Where(cv => cv.trangthai == "Hoàn thành")
                .Count(cv =>
                cv.baocao_congviec.Any(bc =>
                    bc.trangthai == "Đã duyệt" &&
                    bc.ngaydanhgia <= cv.thoigian_kt
        )
    );

            // =========================
            // BIỂU ĐỒ PHÒNG BAN
            // =========================
            var phongban = db.phongbans
                .Select(pb => new
                {
                    Ten = pb.tenphong,
                    SL = pb.nhanviens.Count(nv => nv.trangthai == "Đang làm")
                })
                .ToList();

            ViewBag.PhongBanLabels = Newtonsoft.Json.JsonConvert.SerializeObject(
                phongban.Select(x => x.Ten).ToList());

            ViewBag.PhongBanData = Newtonsoft.Json.JsonConvert.SerializeObject(
                phongban.Select(x => x.SL).ToList());

             //=========================
            // BIỂU ĐỒ TĂNG TRƯỞNG NHÂN SỰ (12 THÁNG)
            // =========================
            var thang = Enumerable.Range(1, 12)
                .Select(i => "Tháng " + i)
                .ToList();

            var soluong = Enumerable.Range(1, 12)
                .Select(i => db.nhanviens.Count(nv =>
                    nv.ngayvaolam.HasValue &&
                    nv.ngayvaolam.Value.Month <= i &&
                    nv.ngayvaolam.Value.Year <= DateTime.Now.Year))
                .ToList();

            ViewBag.Thang = Newtonsoft.Json.JsonConvert.SerializeObject(thang);
            ViewBag.SoLuongNhanSu = Newtonsoft.Json.JsonConvert.SerializeObject(soluong);

            return View();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();
            base.Dispose(disposing);
        }
    }
}
