using QLNS.Common;
using QLNS.Models;
using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web.Mvc;
using System.Web.UI;

namespace QLNS.Controllers
{
    public class PayrollController : Controller
    {
        private ql_nhanvienEntities db = new ql_nhanvienEntities();
        private static readonly DateTime FAKE_NULL = new DateTime(1900, 1, 1);


        // ===============================
        // BẢNG LƯƠNG QUẢN LÝ
        // ===============================
        [HasRole(RolesAllow = "Admin,Quản lý,Nhân viên")]
        public ActionResult Index(int? thang, int? nam, string q, int page = 1)
        {
            // ==========================
            // ===== KIỂM TRA ROLE ======
            // ==========================
            if (Session["Role"] == null)
                return RedirectToAction("Login", "Auth");

            string role = Session["Role"].ToString();

            // ===== NHÂN VIÊN → LƯƠNG CỦA TÔI =====
            if (role == "Nhân viên")
            {
                return RedirectToAction("MySalary");
            }

            // ==========================
            // ===== QUẢN LÝ / ADMIN =====
            // ==========================

            if (!thang.HasValue) thang = DateTime.Now.Month;
            if (!nam.HasValue) nam = DateTime.Now.Year;

            ViewBag.Thang = thang;
            ViewBag.Nam = nam;
            ViewBag.SearchQuery = q;

            var query =
                from nv in db.nhanviens
                join luong in db.NhanVienLuongs
                    on nv.manv equals luong.Manv
                join ct in db.chitietluongs
                    .Where(x => x.Thang == thang && x.Nam == nam)
                    on nv.manv equals ct.Manv into g
                from ct in g.DefaultIfEmpty()
                select new PayVM
                {
                    Manv = nv.manv,
                    Hoten = nv.hoten,
                    ChucVu = nv.chucvu.tenchucvu,
                    PhongBan = nv.phongban.tenphong,
                    Thang = thang.Value,
                    Nam = nam.Value,

                    GioLam = ct != null ? ct.GioLam : 0,
                    LuongCoBan = luong.LuongCoBan,
                    LuongTheoGio = luong.LuongTheoGio,

                    PhuCap = ct != null ? (ct.PhuCap ?? 0) : 0,
                    Thuong = ct != null ? (ct.Thuong ?? 0) : 0,
                    Phat = ct != null ? (ct.Phat ?? 0) : 0,

                    TongLuong =
                        (ct != null && ct.TongLuong.HasValue)
                        ? ct.TongLuong.Value
                        : luong.LuongCoBan +
                          (ct != null ? ct.GioLam : 0) * luong.LuongTheoGio +
                          (ct != null ? (ct.PhuCap ?? 0) : 0) +
                          (ct != null ? (ct.Thuong ?? 0) : 0) -
                          (ct != null ? (ct.Phat ?? 0) : 0),

                    TrangThai = ct != null ? ct.TrangThai : "Chưa TT"
                };

            // ==========================
            // ===== TÌM KIẾM ===========
            // ==========================
            if (!string.IsNullOrEmpty(q))
            {
                query = query.Where(x =>
                    x.Hoten.Contains(q) ||
                    x.ChucVu.Contains(q) ||
                    x.PhongBan.Contains(q));
            }

            var data = query.ToList();

            // ==========================
            // ===== THỐNG KÊ ===========
            // ==========================
            ViewBag.TongNV = data.Count;
            ViewBag.TongLuong = data.Sum(x => x.TongLuong);
            ViewBag.TongGioLam = data.Sum(x => x.GioLam);
            ViewBag.TongThuong = data.Sum(x => x.Thuong);
            ViewBag.TongPhuCap = data.Sum(x => x.PhuCap);
            ViewBag.TongPhat = data.Sum(x => x.Phat);

            ViewBag.DaThanhToan = data.Count(x => x.TrangThai == "Đã TT");
            ViewBag.ChuaThanhToan = data.Count(x => x.TrangThai != "Đã TT");

            // ===== THỐNG KÊ PHÒNG BAN =====
            ViewBag.ThongKePhongBan = data
                .GroupBy(x => x.PhongBan)
                .Select(g => new
                {
                    PhongBan = g.Key,
                    TongLuong = g.Sum(x => x.TongLuong)
                })
                .OrderByDescending(x => x.TongLuong)
                .ToList();

            // ==========================
            // ===== PHÂN TRANG =========
            // ==========================
            int pageSize = 10;
            ViewBag.Page = page;
            ViewBag.TotalPages =
                (int)Math.Ceiling(data.Count / (double)pageSize);

            var result = data
                .OrderBy(x => x.Hoten)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return View(result);
        }



        private IQueryable<PayVM> GetPayroll(int thang, int nam, string q)
        {
            var query =
                from nv in db.nhanviens
                join luong in db.NhanVienLuongs
                    on nv.manv equals luong.Manv

                join ct in db.chitietluongs
                    .Where(x => x.Thang == thang && x.Nam == nam)
                    on nv.manv equals ct.Manv into ctg
                from ct in ctg.DefaultIfEmpty()

                select new PayVM
                {
                    Manv = nv.manv,
                    Hoten = nv.hoten,

                    ChucVu = nv.chucvu.tenchucvu,
                    PhongBan = nv.phongban.tenphong,

                    GioLam = ct != null ? ct.GioLam : 0,

                    LuongCoBan = ct != null && ct.LuongCoBan.HasValue
                                    ? ct.LuongCoBan.Value
                                    : luong.LuongCoBan,

                    LuongTheoGio = ct != null && ct.LuongTheoGio.HasValue
                                    ? ct.LuongTheoGio.Value
                                    : luong.LuongTheoGio,

                    PhuCap = ct != null ? ct.PhuCap ?? 0 : 0,
                    Thuong = ct != null ? ct.Thuong ?? 0 : 0,
                    Phat = ct != null ? ct.Phat ?? 0 : 0,

                    TongLuong =
                        luong.LuongCoBan +
                        (ct != null ? ct.GioLam : 0) * luong.LuongTheoGio +
                        (ct != null ? ct.PhuCap ?? 0 : 0) +
                        (ct != null ? ct.Thuong ?? 0 : 0) -
                        (ct != null ? ct.Phat ?? 0 : 0),

                    TrangThai = ct != null ? ct.TrangThai : "Chưa TT",
                    Thang = thang,
                    Nam = nam
                };

            if (!string.IsNullOrEmpty(q))
                query = query.Where(x => x.Hoten.Contains(q));

            return query;
        }


        // ===============================
        // CẬP NHẬT THƯỞNG / PHỤ CẤP / PHẠT
        // ===============================
        [HasRole(RolesAllow = "Admin,Quản lý")]
        [HttpPost]
        public JsonResult UpdateBonus(PayVM model)
        {
            var ct = db.chitietluongs
                .FirstOrDefault(x =>
                    x.Manv == model.Manv &&
                    x.Thang == model.Thang &&
                    x.Nam == model.Nam);

            if (ct == null)
            {
                ct = new chitietluong
                {
                    Manv = model.Manv,
                    Thang = model.Thang,
                    Nam = model.Nam,
                    GioLam = model.GioLam,
                    PhuCap = model.PhuCap,
                    Thuong = model.Thuong,
                    Phat = model.Phat,
                    TrangThai = "Chưa TT"
                };
                db.chitietluongs.Add(ct);
            }
            else
            {
                ct.PhuCap = model.PhuCap;
                ct.Thuong = model.Thuong;
                ct.Phat = model.Phat;
            }

            ct.TongLuong =
                model.LuongCoBan +
                model.GioLam * model.LuongTheoGio +
                model.PhuCap +
                model.Thuong -
                model.Phat;

            db.SaveChanges();
            return Json(new { success = true });
        }

        // =======================
        // TÍNH LẠI LƯƠNG THEO CHẤM CÔNG
        // =======================
        [HasRole(RolesAllow = "Admin,Quản lý")]
        [HttpPost]
        public JsonResult RecalculateSalary(int manv, int thang, int nam)
        {
            var start = new DateTime(nam, thang, 1);
            var end = start.AddMonths(1);

            // 1. TÍNH GIỜ LÀM TỪ TIMELOG
            var totalMinutes = db.TimeLogs
                .Where(x =>
                    x.manv == manv &&
                    x.batdau >= start &&
                    x.batdau < end &&
                    x.ketthuc != FAKE_NULL)
                .Sum(x => (int?)DbFunctions.DiffMinutes(x.batdau, x.ketthuc)) ?? 0;

            decimal gioLam = totalMinutes / 60m;

            // 2. LẤY LƯƠNG GỐC
            var baseSalary = db.NhanVienLuongs.First(x => x.Manv == manv);

            // 3. LẤY / TẠO CHI TIẾT LƯƠNG
            var ct = db.chitietluongs
                .FirstOrDefault(x => x.Manv == manv && x.Thang == thang && x.Nam == nam);

            if (ct == null)
            {
                ct = new chitietluong
                {
                    Manv = manv,
                    Thang = thang,
                    Nam = nam,
                    GioLam = gioLam,
                    LuongCoBan = baseSalary.LuongCoBan,
                    LuongTheoGio = baseSalary.LuongTheoGio,
                    PhuCap = 0,
                    Thuong = 0,
                    Phat = 0,
                    TrangThai = "Chưa TT"
                };
                db.chitietluongs.Add(ct);
            }
            else
            {
                // ⚠️ CHỈ UPDATE GIỜ LÀM – KHÔNG ĐỤNG THƯỞNG / PHẠT
                ct.GioLam = gioLam;
            }

            // 4. TÍNH TỔNG LƯƠNG
            ct.TongLuong =
                ct.LuongCoBan +
                ct.GioLam * ct.LuongTheoGio +
                (ct.PhuCap ?? 0) +
                (ct.Thuong ?? 0) -
                (ct.Phat ?? 0);

            db.SaveChanges();

            return Json(new
            {
                success = true,
                gioLam = gioLam,
                tongLuong = ct.TongLuong
            });
        }


        // ===============================
        // ĐÁNH DẤU ĐÃ THANH TOÁN
        // ===============================
        [HasRole(RolesAllow = "Admin,Quản lý")]
        [HttpPost]
        public JsonResult MarkAsPaid(int manv, int thang, int nam)
        {
            var ct = db.chitietluongs
                .FirstOrDefault(x => x.Manv == manv && x.Thang == thang && x.Nam == nam);

            if (ct == null)
                return Json(new { success = false });

            ct.TrangThai = "Đã TT";
            db.SaveChanges();

            return Json(new { success = true });
        }

        // ===============================
        // XUẤT EXCEL
        // ===============================
        [HasRole(RolesAllow = "Admin,Quản lý")]
        public ActionResult ExportExcel(int thang, int nam, string q = "")
        {
            var data = GetPayroll(thang, nam, q).ToList();

            var grid = new System.Web.UI.WebControls.GridView();
            grid.DataSource = data.Select(x => new
            {
                Nhân_viên = x.Hoten,
                Chức_vụ = x.ChucVu,
                Phòng_ban = x.PhongBan,
                Loại_NV = x.LoaiNhanVien,
                Giờ_làm = x.GioLam,
                Lương_cơ_bản = x.LuongCoBan,
                Lương_giờ = x.LuongTheoGio,
                Phụ_cấp = x.PhuCap,
                Thưởng = x.Thuong,
                Phạt = x.Phat,
                Tổng_lương = x.TongLuong,
                Trạng_thái = x.TrangThai
            }).ToList();

            grid.DataBind();

            Response.ClearContent();
            Response.Buffer = true;
            Response.AddHeader(
                "content-disposition",
                $"attachment; filename=BangLuong_{thang}_{nam}.html"
            );
            Response.ContentType = "application/vnd.ms-excel";
            Response.Charset = "";

            using (var sw = new System.IO.StringWriter())
            using (var htw = new System.Web.UI.HtmlTextWriter(sw))
            {
                grid.RenderControl(htw);
                Response.Output.Write(sw.ToString());
                Response.Flush();
                Response.End();
            }

            return null;
        }


        //form chỉnh lương
        [HasRole(RolesAllow = "Admin,Quản lý")]
        public ActionResult EditSalary(int manv, int thang, int nam)
        {
            var ct = db.chitietluongs
                .FirstOrDefault(x => x.Manv == manv && x.Thang == thang && x.Nam == nam);

            if (ct == null)
            {
                var baseLuong = db.NhanVienLuongs.First(x => x.Manv == manv);

                ct = new chitietluong
                {
                    Manv = manv,
                    Thang = thang,
                    Nam = nam,
                    LuongCoBan = baseLuong.LuongCoBan,
                    LuongTheoGio = baseLuong.LuongTheoGio,
                    PhuCap = 0,
                    Thuong = 0,
                    Phat = 0
                };
            }

            return View(ct);
        }

        //post chỉnh lương
        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasRole(RolesAllow = "Admin,Quản lý")]
        public ActionResult EditSalary(chitietluong model)
        {
            var ct = db.chitietluongs
                .FirstOrDefault(x => x.Manv == model.Manv && x.Thang == model.Thang && x.Nam == model.Nam);

            if (ct == null)
            {
                db.chitietluongs.Add(model);
            }
            else
            {
                ct.LuongCoBan = model.LuongCoBan;
                ct.LuongTheoGio = model.LuongTheoGio;
                ct.PhuCap = model.PhuCap;
                ct.Thuong = model.Thuong;
                ct.Phat = model.Phat;
            }

            db.SaveChanges();
            return RedirectToAction("Index");
        }

        //form tăng lương
        [HasRole(RolesAllow = "Admin,Quản lý")]
        public ActionResult IncreaseSalary(int manv)
        {
            var luong = db.NhanVienLuongs
                          .Include(x => x.nhanvien)
                          .FirstOrDefault(x => x.Manv == manv);

            if (luong == null) return HttpNotFound();

            return View(luong);
        }

        //xử lý tăng lương
        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasRole(RolesAllow = "Admin,Quản lý")]
        public ActionResult IncreaseSalary(
    int Manv,
    decimal LuongMoi,
    string LyDo,
    DateTime NgayApDung
)
        {
            var luong = db.NhanVienLuongs.FirstOrDefault(x => x.Manv == Manv);
            if (luong == null) return HttpNotFound();

            // Lưu lịch sử
            db.LichSuTangLuongs.Add(new LichSuTangLuong
            {
                Manv = Manv,
                LuongCu = luong.LuongCoBan,
                LuongMoi = LuongMoi,
                LyDo = LyDo,
                NgayApDung = NgayApDung
            });

            // Cập nhật lương hiện tại
            luong.LuongCoBan = LuongMoi;

            db.SaveChanges();

            return RedirectToAction("Index");
        }


        // nhân viên xem lương cá nhân
        [HasRole(RolesAllow = "Nhân viên")]
        public ActionResult MySalary()
        {
            if (Session["manv"] == null)
                return RedirectToAction("Login", "Auth");

            int manv = (int)Session["manv"];

            var data = db.chitietluongs
                .Where(x => x.Manv == manv)
                .OrderByDescending(x => x.Nam)
                .ThenByDescending(x => x.Thang)
                .ToList();

            return View(data);
        }

        //đọc lương nhân viên 
        public JsonResult VoicePayroll()
        {

            var data = db.NhanVienLuongs
                .Select(x => new
                {
                    name = x.nhanvien.hoten,
                    luongCoBan = x.LuongCoBan,
                    luongTheoGio = x.LuongTheoGio
                })
                .Take(10)
                .ToList();

            return Json(data, JsonRequestBehavior.AllowGet);

        }

        public JsonResult VoicePayrollByName(string name)
        {

            var nv = db.NhanVienLuongs
                .Where(x => x.nhanvien.hoten.Contains(name))
                .Select(x => new
                {
                    name = x.nhanvien.hoten,
                    luongCoBan = x.LuongCoBan,
                    luongTheoGio = x.LuongTheoGio
                })
                .FirstOrDefault();

            return Json(nv, JsonRequestBehavior.AllowGet);

        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db?.Dispose();
            base.Dispose(disposing);
        }
    }
}