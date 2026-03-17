using QLNS;
using QLNS.Common;
using QLNS.Models;
using QLNS.Models.ViewModel;
using System;
using System.Collections.Generic;
using System.Data.Entity.Validation;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Web;
using System.Web.Mvc;

namespace QLNS.Controllers
{
    public class TasksController : Controller
    {
        private readonly ql_nhanvienEntities db = new ql_nhanvienEntities();

        private int? CurrentUserManv() => Session["manv"] as int?;
        private bool IsManagerOrAdmin()
        {
            if (Session["Role"] == null) return false;

            string role = Session["Role"].ToString();
            return role == "Admin" || role == "Quản lý";
        }

        // ============== KANBAN + BỘ LỌC ==============
        public ActionResult Index(
        string trangthai = null,
        string mucdouutien = null,
        int? manv = null,
        DateTime? from = null,
        DateTime? to = null,
        string search = null,
        string loaicv = null)
        {
            // TỰ ĐỘNG CHUYỂN CÔNG VIỆC QUÁ HẠN → "ĐÃ GIAO" (MỖI KHI VÀO TRANG)
            AutoMoveOverdueTasks();

            ViewBag.Menu = "task";
            ViewBag.Title = "Công việc";

            // === SỬA TÊN VIEWBAG ĐÚNG VỚI TÊN TRONG DROPDOWNLIST ===
            ViewBag.trangthai = new SelectList(new[] { "Tất cả", "Chưa làm", "Đang làm" }, trangthai ?? "Tất cả");
            ViewBag.mucdouutien = new SelectList(new[] { "Tất cả", "Thấp", "Trung bình", "Cao" }, mucdouutien ?? "Tất cả");
            ViewBag.loaicv = new SelectList(new[] { "Tất cả", "Dài hạn", "Chia ca" }, loaicv ?? "Tất cả");
            ViewBag.manv = new SelectList(
                db.nhanviens.Where(n => n.trangthai == "Đang làm")
                            .Select(n => new { n.manv, n.hoten })
                            .OrderBy(x => x.hoten),
                "manv", "hoten", manv);
            // === GIỮ LẠI GIÁ TRỊ ĐÃ CHỌN (DÙNG RIÊNG TỪNG BIẾN – RAZOR ĐỌC ĐƯỢC) ===
            ViewBag.from = from?.ToString("yyyy-MM-dd");
            ViewBag.to = to?.ToString("yyyy-MM-dd");
            ViewBag.search = search;
            // Query cơ bản
            var query = from cv in db.congviecs
                        join pc in db.PhanCongs on cv.macv equals pc.macv into pcGroup
                        from pc in pcGroup.DefaultIfEmpty()
                        join nv in db.nhanviens on pc.manv equals nv.manv into nvGroup
                        from nv in nvGroup.DefaultIfEmpty()
                        select new TaskItemVM
                        {
                            macv = cv.macv,
                            tieude = cv.tieude,
                            trangthai = cv.trangthai,
                            mucdo_uutien = cv.mucdo_uutien,
                            tiendo = cv.tiendo ?? 0,
                            thoigian_kt = cv.thoigian_kt,
                            loaicv = cv.loaicv,
                            nguoinhan = nv != null ? nv.hoten : null
                        };
            // === ÁP DỤNG BỘ LỌC ===
            if (!string.IsNullOrWhiteSpace(trangthai) && trangthai != "Tất cả")
                query = query.Where(x => x.trangthai == trangthai);
            if (!string.IsNullOrWhiteSpace(mucdouutien) && mucdouutien != "Tất cả")
                query = query.Where(x => x.mucdo_uutien == mucdouutien);
            if (manv.HasValue)
                query = query.Where(x => x.nguoinhan != null && db.PhanCongs.Any(pc => pc.macv == x.macv && pc.manv == manv));
            if (from.HasValue)
                query = query.Where(x => x.thoigian_kt >= from.Value.Date);
            if (to.HasValue)
                query = query.Where(x => x.thoigian_kt <= to.Value.Date.AddDays(1).AddSeconds(-1));
            if (!string.IsNullOrWhiteSpace(search))
            {
                string keyword = search.Trim().ToLower();
                query = query.Where(x => x.tieude.ToLower().Contains(keyword));
            }
            if (!string.IsNullOrWhiteSpace(loaicv) && loaicv != "Tất cả")
            {
                string type = loaicv == "Dài hạn" ? "DaiHan" : "Ca";
                query = query.Where(x => x.loaicv == type);
            }
            var tasks = query
                .Distinct()
                .OrderBy(x => x.thoigian_kt)
                .ThenBy(x => x.macv)
                .ToList();

            // === CHỈ THÊM 3 DÒNG NÀY (KHÔNG SỬA GÌ KHÁC) ===
            ViewBag.Tasks = tasks;
            ViewBag.Reminders = GetTaskReminders();
            // === KẾT THÚC THÊM ===
            // === THÊM DÒNG NÀY ===
            ViewBag.ReminderCount = GetTaskReminders().Count;
            // === KẾT THÚC THÊM ===

            return View(tasks);
        }

        // TỰ ĐỘNG ĐẨY TOÀN BỘ CÔNG VIỆC ĐÃ HẾT HẠN → "ĐÃ GIAO" (LÀM LỊCH SỬ HOÀN TOÀN)
        private void AutoMoveOverdueTasks()
        {
            try
            {
                // ĐÚNG 100%: CÔNG VIỆC HẠN 23/11 00:00:00 → TỪ 24/11 00:00:01 ĐÃ QUÁ HẠN!
                var now = DateTime.Now; // lấy cả giờ phút giây

                var expiredTasks = db.congviecs
                    .Where(cv => cv.thoigian_kt < now &&           // SO SÁNH VỚI THỜI GIAN HIỆN TẠI (có giờ)
                                 cv.trangthai != "Đã giao")
                    .ToList();

                if (expiredTasks.Any())
                {
                    foreach (var cv in expiredTasks)
                        cv.trangthai = "Đã giao";

                    db.SaveChanges();

                    System.Diagnostics.Debug.WriteLine($"[AUTO] ĐÃ ĐẨY {expiredTasks.Count} CÔNG VIỆC QUÁ HẠN SANG 'ĐÃ GIAO' LÚC {DateTime.Now:HH:mm:ss}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Lỗi AutoMoveOverdueTasks: " + ex.ToString());
            }
        }

        // ============== BÁO CÁO CÔNG VIỆC ==============
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult ReportTask(int macv, string tieude, string noidung)
        {
            try
            {
                var user = Session["User"] as dangnhap;
                if (user == null)
                    return Json(new { ok = false, msg = "Vui lòng đăng nhập!" });

                var nv = db.nhanviens.FirstOrDefault(x => x.madangnhap == user.madangnhap);
                if (nv == null)
                    return Json(new { ok = false, msg = "Không tìm thấy nhân viên!" });

                // === KIỂM TRA: NGƯỜI NÀY CÓ ĐƯỢC GIAO CÔNG VIỆC NÀY KHÔNG? ===
                bool daDuocGiao = db.PhanCongs.Any(pc => pc.macv == macv && pc.manv == nv.manv);
                if (!daDuocGiao)
                    return Json(new { ok = false, msg = "Bạn không được giao công việc này nên không thể báo cáo!" });

                // === KIỂM TRA: ĐÃ BÁO CÁO HÔM NAY CHƯA? (TÙY CHÍNH SÁCH CÔNG TY) ===
                // Nếu muốn chỉ được báo cáo 1 lần/ngày:
                // bool daBaoCaoHomNay = db.baocao_congviec.Any(b => b.macv == macv && b.manv == nv.manv && EntityFunctions.TruncateTime(b.ngaybaocao) == DateTime.Today);
                // if (daBaoCaoHomNay) return Json(new { ok = false, msg = "Bạn đã báo cáo công việc này hôm nay rồi!" });

                if (string.IsNullOrWhiteSpace(tieude))
                    return Json(new { ok = false, msg = "Vui lòng nhập tiêu đề!" });

                var baocao = new baocao_congviec
                {
                    macv = macv,
                    manv = nv.manv,
                    tieude = tieude.Trim(),
                    noidung = string.IsNullOrWhiteSpace(noidung) ? null : noidung.Trim(),
                    ngaybaocao = DateTime.Now,
                    trangthai = "Đã nộp"
                };
                db.baocao_congviec.Add(baocao);
                db.SaveChanges();

                // Lấy file từ form
                var file = Request.Files["file"];
                if (file != null && file.ContentLength > 0)
                {
                    var ext = Path.GetExtension(file.FileName).ToLower();
                    if (!new[] { ".pdf", ".jpg", ".jpeg", ".png", ".docx" }.Contains(ext))
                        return Json(new { ok = false, msg = "Chỉ chấp nhận PDF, ảnh, Word!" });

                    if (file.ContentLength > 5 * 1024 * 1024)
                        return Json(new { ok = false, msg = "File quá lớn! Tối đa 5MB." });

                    var fileName = $"{baocao.mabaocao}_{nv.manv}_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                    var folder = Path.Combine(Server.MapPath("~/Uploads/BaoCao"));
                    Directory.CreateDirectory(folder);
                    var path = Path.Combine(folder, fileName);
                    file.SaveAs(path);

                    var loai = (ext == ".jpg" || ext == ".jpeg" || ext == ".png") ? "Hình ảnh" : "Tài liệu";
                    db.baocao_taptin.Add(new baocao_taptin
                    {
                        mabaocao = baocao.mabaocao,
                        duongdan = $"~/Uploads/BaoCao/{fileName}",
                        loai = loai,
                        ngaytai = DateTime.Now
                    });
                    db.SaveChanges();
                }

                return Json(new { ok = true, msg = "Báo cáo đã được gửi thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, msg = "Lỗi: " + ex.Message });
            }
        }
        // ============== GIAO VIỆC DÀI HẠN ==============
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult CreateTask(
            string tieude,
            string mota,
            DateTime? bd,
            DateTime? kt,
            string mucdouutien,
            int[] nhanviens,
            int malv = 0 // 0 => tự sinh lịch
        )
        {
            // ===== CHẶN NHÂN VIÊN =====
            if (!IsManagerOrAdmin())
            {
                Response.StatusCode = 403;
                return Json(new { ok = false, msg = "Bạn không có quyền giao việc." });
            }

            try
            {
                if (string.IsNullOrWhiteSpace(tieude))
                    return Json(new { ok = false, msg = "Thiếu tiêu đề." });

                var start = bd ?? DateTime.Now;
                var end = kt ?? start.AddDays(1);
                if (start > end)
                    return Json(new { ok = false, msg = "Thời gian bắt đầu phải nhỏ hơn thời gian kết thúc." });

                // 1) Tạo lịch nếu chưa có
                int malvToUse = malv;
                if (malvToUse <= 0)
                {
                    int? firstEmp = (nhanviens != null && nhanviens.Length > 0) ? (int?)nhanviens[0] : null;

                    var lv = new lichlamviec
                    {
                        manv = firstEmp,          // null = lịch chung
                        mada = null,
                        tieude = $"[Task] {tieude}".Trim(),
                        loai = "Dự án",           // bắt buộc thuộc tập {Cá nhân, Dự án, Phòng ban, Công ty}
                        ngaybatdau = start.Date,
                        ngayketthuc = end.Date,
                        ghichu = "Auto from CreateTask"
                    };
                    db.lichlamviecs.Add(lv);
                    db.SaveChanges();
                    malvToUse = lv.malv;
                }

                // 2) Tạo công việc
                var cv = new congviec
                {
                    malv = malvToUse,
                    tieude = tieude.Trim(),
                    mota = mota,
                    thoigian_bd = start,
                    thoigian_kt = end,
                    mucdo_uutien = string.IsNullOrWhiteSpace(mucdouutien) ? "Trung bình" : mucdouutien,
                    trangthai = "Chưa làm",
                    tiendo = 0,
                    nguoigiao = CurrentUserManv() ?? 1,
                    // >>> QUAN TRỌNG: set loaicv để thỏa NOT NULL
                    loaicv = "DaiHan"
                };
                db.congviecs.Add(cv);
                db.SaveChanges();

                // 3) Phân công
                if (nhanviens != null && nhanviens.Length > 0)
                {
                    foreach (var id in nhanviens.Distinct())
                        db.PhanCongs.Add(new PhanCong { macv = cv.macv, manv = id, ngaygiao = DateTime.Today });

                    db.SaveChanges();
                }

                return Json(new { ok = true, msg = "Giao việc dài hạn thành công", macv = cv.macv });
            }
            catch (DbEntityValidationException ex)
            {
                return Json(new { ok = false, msg = "Lỗi dữ liệu công việc: " + CollectEfErrors(ex) });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, msg = "Lỗi: " + ex.Message });
            }
        }

        // ============ GIAO VIỆC CHIA CA (PART-TIME) ============
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult CreateShiftTask(
            string tieude,
            string mota,
            DateTime fromDate, DateTime toDate,
            TimeSpan gioBd, TimeSpan gioKt,
            int[] daysOfWeek, // 0=CN..6=Th7
            int[] nhanviens
        )
        {
            // ===== CHẶN NHÂN VIÊN =====
            if (!IsManagerOrAdmin())
            {
                Response.StatusCode = 403;
                return Json(new { ok = false, msg = "Bạn không có quyền giao ca làm việc." });
            }
            try
            {
                if (fromDate.Date > toDate.Date)
                    return Json(new { ok = false, msg = "Khoảng ngày không hợp lệ." });
                if (gioBd >= gioKt)
                    return Json(new { ok = false, msg = "Giờ bắt đầu phải < giờ kết thúc." });
                if (nhanviens == null || nhanviens.Length == 0)
                    return Json(new { ok = false, msg = "Chọn ít nhất 1 nhân viên." });

                // 1) Lịch master
                var lv = new lichlamviec
                {
                    manv = null,
                    mada = null,
                    tieude = "[Ca] " + (string.IsNullOrWhiteSpace(tieude) ? "Ca làm việc" : tieude.Trim()),
                    loai = "Dự án",
                    ngaybatdau = fromDate.Date,
                    ngayketthuc = toDate.Date,
                    ghichu = "Auto from CreateShiftTask"
                };
                db.lichlamviecs.Add(lv);
                db.SaveChanges();

                // 2) Task cha
                var parent = new congviec
                {
                    malv = lv.malv,
                    tieude = string.IsNullOrWhiteSpace(tieude) ? "Ca làm việc" : tieude.Trim(),
                    mota = mota,
                    thoigian_bd = fromDate.Date + gioBd,
                    thoigian_kt = toDate.Date + gioKt,
                    mucdo_uutien = "Trung bình",
                    trangthai = "Chưa làm",
                    tiendo = 0,
                    nguoigiao = CurrentUserManv() ?? 1,
                    // >>> QUAN TRỌNG: set loaicv để thỏa NOT NULL
                    loaicv = "Ca"

                };
                db.congviecs.Add(parent);
                db.SaveChanges();

                // 3) Rải ca vào bảng lichca
                int count = 0;
                var dowSet = (daysOfWeek ?? new int[0]).ToHashSet();
                for (var d = fromDate.Date; d <= toDate.Date; d = d.AddDays(1))
                {
                    if (dowSet.Count > 0 && !dowSet.Contains((int)d.DayOfWeek)) continue;

                    foreach (var manv in nhanviens.Distinct())
                    {
                        bool exist = db.lichcas.Any(x => x.manv == manv && x.ngay == d && x.giobd == gioBd && x.giokt == gioKt);
                        if (exist) continue;

                        db.lichcas.Add(new lichca
                        {
                            manv = manv,
                            ngay = d,
                            giobd = gioBd,
                            giokt = gioKt,
                            macv = parent.macv
                        });
                        count++;
                    }
                }
                db.SaveChanges();

                // 4) Phân công vào task cha
                foreach (var id in nhanviens.Distinct())
                    db.PhanCongs.Add(new PhanCong { macv = parent.macv, manv = id, ngaygiao = DateTime.Today });
                db.SaveChanges();

                return Json(new { ok = true, msg = $"Đã tạo {count} ca làm.", macv = parent.macv });
            }
            catch (DbEntityValidationException ex)
            {
                return Json(new { ok = false, msg = "Lỗi dữ liệu công việc: " + CollectEfErrors(ex) });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, msg = "Lỗi: " + ex.Message });
            }
        }

        // ============== CẬP NHẬT TRẠNG THÁI ==============
        [HttpPost]
        public ActionResult UpdateStatus(int macv, string trangthai, byte? tiendo)
        {
            var cv = db.congviecs.Find(macv);
            if (cv == null) return HttpNotFound();
            if (!string.IsNullOrEmpty(trangthai)) cv.trangthai = trangthai;
            if (tiendo.HasValue) cv.tiendo = tiendo.Value;
            db.SaveChanges();
            return Json(new { ok = true });
        }

        // ============== DROPDOWN ==============
        public ActionResult EmployeeOptions()
        {
            var list = db.nhanviens
                .Where(n => n.trangthai == "Đang làm")
                .Select(n => new { n.manv, n.hoten })
                .OrderBy(x => x.hoten)
                .ToList();
            return Json(list, JsonRequestBehavior.AllowGet);
        }

        public ActionResult LichOptions()
        {
            var list = db.lichlamviecs
                .Select(l => new { l.malv, l.tieude })
                .ToList();
            return Json(list, JsonRequestBehavior.AllowGet);
        }


        // ============== CHI TIẾT CÔNG VIỆC ==============
        [HttpGet]
        public JsonResult GetTaskDetail(int macv)
        {
            var cv = db.v_ChiTietCongViec.FirstOrDefault(x => x.macv == macv);
            if (cv == null)
                return Json(new { error = "Không tìm thấy công việc" }, JsonRequestBehavior.AllowGet);

            return Json(new
            {
                tieude = cv.tieude,
                mota = cv.mota ?? "Không có mô tả",
                mucdo_uutien = cv.mucdo_uutien,
                // >>> Format ISO 8601
                thoigian_kt = cv.thoigian_kt.ToString("yyyy-MM-dd HH:mm:ss"),
                tiendo = cv.tiendo,
                nguoigiao_hoten = cv.ten_nguoi_giao ?? "Không rõ",
                nguoinhan_danhsach = cv.tendangnhap_nguoi_nhan ?? "Chưa giao"
            }, JsonRequestBehavior.AllowGet);
        }


        // ============== HỖ TRỢ LỖI EF ==============
        private static string CollectEfErrors(DbEntityValidationException ex)
        {
            var sb = new StringBuilder();
            foreach (var eve in ex.EntityValidationErrors)
                foreach (var ve in eve.ValidationErrors)
                    sb.Append($"{ve.PropertyName}: {ve.ErrorMessage}; ");
            return sb.ToString().TrimEnd(' ', ';');
        }

        private List<TaskReminderVM> GetTaskReminders()
        {
            // === TEST: BỎ QUA manv, lấy tất cả công việc sắp hết hạn ===
            DateTime today = DateTime.Today;
            var reminders = new List<TaskReminderVM>();

            var tasks = db.congviecs
                .Where(t => t.trangthai != "Hoàn thành" && t.thoigian_kt != null)
                .ToList();

            foreach (var t in tasks)
            {
                DateTime endDate = t.thoigian_kt.Date;
                int daysLeft = (endDate - today).Days;
                if (daysLeft > 1) continue;

                reminders.Add(new TaskReminderVM
                {
                    MaCV = t.macv,
                    TenCV = t.tieude ?? "Không có tiêu đề",
                    NgayKetThuc = t.thoigian_kt,
                    TrangThai = daysLeft < 0 ? "Quá hạn" : "Sắp hết hạn",
                    SoNgayConLai = daysLeft < 0 ? -daysLeft : daysLeft
                });
            }

            return reminders;
        }

        //lấy từ BaoCaoController
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(baocao_congviec bc, HttpPostedFileBase[] files)
        {
            var user = Session["User"] as dangnhap;
            var nv = db.nhanviens.FirstOrDefault(x => x.madangnhap == user.madangnhap);

            bc.manv = nv.manv;
            bc.ngaybaocao = DateTime.Now;
            bc.trangthai = "Đã nộp";

            if (bc.macv <= 0)
            {
                TempData["Error"] = "Bạn phải chọn công việc!";
                return RedirectToAction("Create");
            }


            if (ModelState.IsValid)
            {
                db.baocao_congviec.Add(bc);
                db.SaveChanges();

                // UPLOAD FILE
                if (files != null && files.Any(f => f != null && f.ContentLength > 0))
                {
                    string path = Server.MapPath("~/Uploads/BaoCao/" + bc.mabaocao + "/");
                    Directory.CreateDirectory(path);

                    if (files != null && files.Length > 5)
                    {
                        TempData["Error"] = "Chỉ được tải tối đa 5 file.";
                        return RedirectToAction("Create");
                    }


                    foreach (var f in files.Where(f => f != null && f.ContentLength > 0))
                    {
                        string fileName = Path.GetFileName(f.FileName);
                        string fullPath = Path.Combine(path, fileName);
                        f.SaveAs(fullPath);

                        if (f.ContentLength > 10 * 1024 * 1024)
                        {
                            TempData["Error"] = "File vượt quá 10MB.";
                            return RedirectToAction("Create");
                        }


                        string ext = Path.GetExtension(f.FileName).ToLower();
                        string loai = (ext == ".jpg" || ext == ".jpeg" || ext == ".png")
                                        ? "Hình ảnh"
                                        : (ext == ".pdf" || ext == ".doc" || ext == ".docx")
                                            ? "Tài liệu"
                                            : "Khác";


                        db.baocao_taptin.Add(new baocao_taptin
                        {
                            mabaocao = bc.mabaocao,
                            duongdan = "/Uploads/BaoCao/" + bc.mabaocao + "/" + fileName,
                            loai = loai
                        });
                    }
                    db.SaveChanges();
                }

                // GỬI THÔNG BÁO CHO QUẢN LÝ
                var cv = db.congviecs.Find(bc.macv);
                if (cv?.nguoigiao != null)
                {
                    db.thongbaos.Add(new thongbao
                    {
                        nguoinhan = cv.nguoigiao.Value,
                        nguoi_gui = nv.manv,
                        loaithongbao = "BaoCaoCongViec",
                        tieude = "Báo cáo mới từ " + nv.hoten,
                        noidung = "Công việc: " + cv.tieude,
                        lienket = bc.mabaocao.ToString(),
                        thoigiantao = DateTime.Now
                    });
                    db.SaveChanges();
                }

                TempData["Success"] = "Báo cáo đã được gửi thành công!";
                return RedirectToAction("Index", "CongViec");
            }

            ViewBag.MaCV = new SelectList(db.congviecs, "MaCV", "TieuDe", bc.macv);
            return View(bc);
        }


        // GET: Xem chi tiết báo cáo
        public ActionResult Details(int id)
        {
            var bc = db.baocao_congviec
                .Include("nhanvien")
                .Include("congviec")
                .Include("baocao_taptin")
                .FirstOrDefault(x => x.mabaocao == id);

            if (bc == null) return HttpNotFound();
            return View(bc);
        }

        // POST: Đánh giá báo cáo
        [HttpPost]
        public ActionResult DanhGia(int id, string danhgia, decimal diem, string nhanxet)
        {
            var bc = db.baocao_congviec.Find(id);
            if (diem < 1 || diem > 10)
                return Json(new { success = false, msg = "Điểm phải từ 1 → 10." });

            if (string.IsNullOrWhiteSpace(danhgia))
                return Json(new { success = false, msg = "Vui lòng chọn mức đánh giá." });

            if (bc == null) return Json(new { success = false });

            var user = Session["User"] as dangnhap;
            var nv = db.nhanviens.FirstOrDefault(x => x.madangnhap == user.madangnhap);

            bc.danhgia = danhgia;
            bc.diem_danhgia = diem;
            bc.nhanxet = nhanxet;
            bc.nguoidaidanhgia = nv.manv;
            bc.ngaydanhgia = DateTime.Now;
            bc.trangthai = "Đã đánh giá";

            var cv = db.congviecs.Find(bc.macv);
            if (cv != null) cv.trangthai = "Hoàn thành";

            // THÔNG BÁO CHO NHÂN VIÊN
            db.thongbaos.Add(new thongbao
            {
                nguoinhan = bc.nhanvien.manv,  // Lấy ID (int) của nhân viên
                nguoi_gui = nv.manv,
                loaithongbao = "DanhGiaBaoCao",
                tieude = "Báo cáo đã được đánh giá",
                noidung = $"Điểm: {diem}/10\nĐánh giá: {danhgia}\nNhận xét: {nhanxet}",
                lienket = bc.mabaocao.ToString(),
                thoigiantao = DateTime.Now
            });

            db.SaveChanges();
            return Json(new { success = true });
        }
        // === HÀM ĐÚNG – KHÔNG LỖI, KHÔNG DÙNG .Value, .HasValue, ?.
        // === KẾT THÚC THÊM ===

        //nhân viên xem lịch sử báo cáo
        [HasCredential(RoleID = "BAOCAO_XEM")]
        public ActionResult DanhSachBaoCao(DateTime? from, DateTime? to, string dg = "", decimal? diem = null, string trangthai = "Đã nộp")
        {
            ViewBag.Menu = "baocao";
            ViewBag.Title = "Danh sách báo cáo công việc";

            var user = Session["User"] as dangnhap;
            if (user == null) return RedirectToAction("Login", "Account");

            var nv = db.nhanviens.FirstOrDefault(x => x.madangnhap == user.madangnhap);
            if (nv == null) return HttpNotFound();

            var query = from bc in db.baocao_congviec
                        join cv in db.congviecs on bc.macv equals cv.macv
                        join nvbc in db.nhanviens on bc.manv equals nvbc.manv
                        where bc.manv == nv.manv
                        select new BaoCaoItemVM
                        {
                            MaBaoCao = bc.mabaocao,
                            MaCV = bc.macv,
                            TieuDeCV = cv.tieude,
                            NguoiBaoCao = nvbc.hoten,
                            TieuDeBaoCao = bc.tieude,
                            NgayBaoCao = bc.ngaybaocao,
                            TrangThai = bc.trangthai,
                            Diem = bc.diem_danhgia,
                            NhanXet = bc.nhanxet
                        };

            // ====== Lọc theo ngày ======

            // từ ngày
            if (from.HasValue)
            {
                DateTime start = from.Value;
                query = query.Where(x => x.NgayBaoCao >= start);
            }

            // đến ngày (23:59:59)
            if (to.HasValue)
            {
                DateTime end = to.Value.AddDays(1).AddMilliseconds(-1);
                query = query.Where(x => x.NgayBaoCao <= end);
            }

            // ----------- Lọc theo đánh giá (đã/ chưa đánh giá) -----------
            if (dg == "1") // đã đánh giá
                query = query.Where(x => x.Diem != null);
            else if (dg == "0") // chưa đánh giá
                query = query.Where(x => x.Diem == null);

            // --- LỌC THEO ĐIỂM (CHÍNH XÁC) ---
            // nếu diem != null => chỉ lấy những dòng có Diem = diem
            if (diem.HasValue)
            {
                // lưu ý: Diem trong DB là decimal(4,2), so sánh trực tiếp là OK
                decimal target = Math.Round(diem.Value, 2);
                query = query.Where(x => x.Diem != null && x.Diem == target);
            }


            var model = query.OrderByDescending(x => x.NgayBaoCao).ToList();

            // Truyền lại giá trị filter cho View
            ViewBag.From = from?.ToString("yyyy-MM-dd");
            ViewBag.To = to?.ToString("yyyy-MM-dd");
            ViewBag.TrangThai = trangthai;
            ViewBag.DG = dg;
            ViewBag.Diem = diem?.ToString() ?? "";

            return View(model);
        }

        // =========================================
        // QUẢN LÝ: XEM CHI TIẾT BÁO CÁO
        // =========================================
        [HasCredential(RoleID = "BAOCAO_XEM")]
        public ActionResult ChiTietBaoCao(int? id)
        {
            //var bc = db.baocao_congviec
            //    .Include("nhanvien")
            //    .Include("congviec")
            //    .Include("baocao_taptin")
            //    .FirstOrDefault(x => x.mabaocao == id);

            //if (bc == null) return HttpNotFound();

            //var user = Session["User"] as dangnhap;
            //if (user == null) return RedirectToAction("Login", "Account");

            //var nv = db.nhanviens.FirstOrDefault(x => x.madangnhap == user.madangnhap);
            //if (nv == null || bc.congviec.nguoigiao != nv.manv)
            //    return new HttpStatusCodeResult(HttpStatusCode.Forbidden); // 403

            //return View(bc);


            var bc = db.baocao_congviec
           .Include("nhanvien")
           .Include("congviec")
           .Include("baocao_taptin")
           .FirstOrDefault(x => x.mabaocao == id);

            if (bc == null) return HttpNotFound();

            return View(bc);


        }

        [HasCredential(RoleID = "BAOCAO_XEM")]
        public ActionResult ChiTietBaoCaoTheoTask(int idTask)
        {
            var bc = db.baocao_congviec
                       .Include("nhanvien")
                       .Include("congviec")
                       .Include("baocao_taptin")
                       .FirstOrDefault(x => x.macv == idTask);

            if (bc == null)
                return Json(new
                {
                    success = false,
                    status = "no_report",
                    message = "Công việc này hiện chưa có báo cáo nào."
                }, JsonRequestBehavior.AllowGet);

            return Json(new
            {
                success = true,
                status = "redirect",
                url = Url.Action("ChiTietBaoCao", "Tasks", new { id = bc.mabaocao })
            }, JsonRequestBehavior.AllowGet);
        }


        // =========================================
        // QUẢN LÝ: ĐÁNH GIÁ BÁO CÁO (JSON)
        // =========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasCredential(RoleID = "BAOCAO_DANHGIA")]
        public JsonResult DanhGiaBaoCao(int mabaocao, string danhgia, decimal diem, string nhanxet = "")
        {
            var bc = db.baocao_congviec
                .Include("congviec")
                .FirstOrDefault(x => x.mabaocao == mabaocao);

            if (bc == null)
                return Json(new { success = false, msg = "Không tìm thấy báo cáo!" });

            var user = Session["User"] as dangnhap;
            if (user == null)
                return Json(new { success = false, msg = "Phiên đăng nhập hết hạn!" });

            var nv = db.nhanviens.FirstOrDefault(x => x.madangnhap == user.madangnhap);
            if (nv == null)
                return Json(new { success = false, msg = "Không tìm thấy người đánh giá!" });

            // Quản lý giao việc mới được đánh giá
            if (bc.congviec == null || bc.congviec.nguoigiao != nv.manv)
                return Json(new { success = false, msg = "Bạn không có quyền đánh giá!" });


            // --- CẬP NHẬT ĐÚNG TÊN CỘT TRONG DB ---
            bc.danhgia = danhgia;
            bc.diem_danhgia = diem;
            bc.nhanxet = nhanxet;
            bc.nguoidaidanhgia = nv.manv;
            bc.ngaydanhgia = DateTime.Now;
            bc.trangthai = "Đã đánh giá";

            // Hoàn thành công việc
            if (bc.congviec.trangthai != "Hoàn thành")
                bc.congviec.trangthai = "Hoàn thành";

            db.SaveChanges();

            return Json(new
            {
                success = true,
                msg = "Đánh giá thành công!",
                diem = diem,
                danhgia = danhgia
            });
        }


        //public JsonResult DanhGiaBaoCao(int mabaocao, string danhgia, decimal diem, string nhanxet = "")
        //{
        //    var bc = db.baocao_congviec.Find(mabaocao);

        //    if (bc == null)
        //        return Json(new { success = false, msg = "Không tìm thấy báo cáo!" });

        //    if (diem < 1 || diem > 10)
        //        return Json(new { success = false, msg = "Điểm phải từ 1 đến 10!" });

        //    var user = Session["User"] as dangnhap;
        //    if (user == null)
        //        return Json(new { success = false, msg = "Phiên đăng nhập hết hạn!" });

        //    var nv = db.nhanviens.FirstOrDefault(x => x.madangnhap == user.madangnhap);
        //    if (nv == null)
        //        return Json(new { success = false, msg = "Không tìm thấy thông tin người đánh giá!" });

        //    // Chỉ quản lý giao việc mới được đánh giá
        //    if (bc.congviec == null || bc.congviec.nguoigiao != nv.manv)
        //        return Json(new { success = false, msg = "Bạn không có quyền đánh giá báo cáo này!" });

        //    // Cập nhật đánh giá
        //    bc.danhgia = danhgia;
        //    bc.diem_danhgia = diem;
        //    bc.nhanxet = nhanxet;
        //    bc.nguoidaidanhgia = nv.manv;   // đúng theo DB của bạn
        //    bc.ngaydanhgia = DateTime.Now;
        //    bc.trangthai = "Đã đánh giá";

        //    // Tự động hoàn thành công việc
        //    var cv = bc.congviec;
        //    if (cv != null && cv.trangthai != "Hoàn thành")
        //        cv.trangthai = "Hoàn thành";

        //    // Gửi thông báo
        //    db.thongbaos.Add(new thongbao
        //    {
        //        nguoinhan = bc.manv,
        //        nguoi_gui = nv.manv,
        //        loaithongbao = "DanhGiaBaoCao",
        //        tieude = "Báo cáo của bạn đã được đánh giá",
        //        noidung = $"Điểm: {diem}/10 | {danhgia}\nNhận xét: {nhanxet}".Trim(),
        //        lienket = mabaocao.ToString(),
        //        thoigiantao = DateTime.Now,
        //        daxem = false
        //    });

        //    db.SaveChanges();

        //    return Json(new
        //    {
        //        success = true,
        //        msg = "Đánh giá thành công!",
        //        danhgia = danhgia,
        //        diem = diem,
        //        nhanxet = nhanxet,
        //        ngay = DateTime.Now.ToString("dd/MM/yyyy HH:mm")
        //    });
        //}






        ////Lưu báo cáo
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public ActionResult GuiBaoCao(int macv, string tieude, string noidung)
        //{
        //    try
        //    {
        //        var user = Session["User"] as dangnhap;
        //        if (user == null)
        //            return Json(new { ok = false, msg = "Bạn chưa đăng nhập!" });

        //        var nv = db.nhanviens.FirstOrDefault(x => x.madangnhap == user.madangnhap);
        //        if (nv == null)
        //            return Json(new { ok = false, msg = "Không tìm thấy nhân viên!" });

        //        var bc = new baocao_congviec
        //        {
        //            macv = macv,
        //            tieude = tieude,
        //            noidung = noidung,
        //            manv = nv.manv,
        //            ngaybaocao = DateTime.Now
        //        };

        //        db.baocao_congviec.Add(bc);
        //        db.SaveChanges();

        //        return Json(new { ok = true, msg = "Gửi báo cáo thành công!" });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { ok = false, msg = "Lỗi: " + ex.Message });
        //    }
        //}

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
