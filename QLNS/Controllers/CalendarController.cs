using QLNS;
using QLNS.Models;
using System;
using System.Linq;
using System.Web.Mvc;
using System.Collections.Generic; // Thêm thư viện này để dùng List<object>

public class CalendarController : Controller
{

    public ActionResult Index()
    {
        ViewBag.Menu = "cal"; ViewBag.Title = "Lịch làm việc";
        return View();
    }

    //public ActionResult Events(int? manv)
    //{
    //    var q = db.lichlamviecs.AsQueryable();
    //    if (manv.HasValue) q = q.Where(x => x.manv == manv.Value);
    //    var list = q.Select(x => new {
    //        id = x.malv,
    //        title = x.tieude,
    //        start = x.ngaybatdau,
    //        end = x.ngayketthuc
    //    }).ToList();
    //    return Json(list, JsonRequestBehavior.AllowGet);
    //}

    public ActionResult EmployeeOptions()
    {
        using (var db = new ql_nhanvienEntities())
        {
            var list = db.nhanviens.Select(n => new { n.manv, n.hoten }).ToList();
            return Json(list, JsonRequestBehavior.AllowGet);
        }
    }
    [HttpGet]
    public ActionResult GetEvents(int? manv)
    {
        using (var db = new ql_nhanvienEntities())
        {
            // Tạo một danh sách tổng hợp tất cả sự kiện
            var allEvents = new List<object>();

            // === 1. LỊCH CHUNG: CHỈ HIỆN KHI CHƯA CHỌN NHÂN VIÊN ===
            if (!manv.HasValue)
            {
                var lichChung = db.lichlamviecs
                    .Where(x => x.manv == null)
                    .ToList()
                    .Select(x => new {
                        id = "L" + x.malv,
                        title = "[Chung] " + (x.tieude ?? "Sự kiện"),
                        start = x.ngaybatdau.ToString("yyyy-MM-dd"),
                        end = x.ngayketthuc.AddDays(1).ToString("yyyy-MM-dd"),
                        color = "#1976d2",
                        textColor = "white",
                        allDay = true
                    });
                allEvents.AddRange(lichChung);
            }

            // === 2. CÔNG VIỆC: CHỈ HIỆN KHI ĐÃ CHỌN NHÂN VIÊN ===
            if (manv.HasValue)
            {
                var queryCongViec = db.congviecs
                    .Where(cv => cv.trangthai != "Đã huỷ" &&
                                 db.PhanCongs.Any(pc => pc.macv == cv.macv && pc.manv == manv.Value))
                    .ToList()
                    .Select(cv => new {
                        id = "CV" + cv.macv,
                        title = "[Việc] " + (cv.tieude ?? "Công việc"),
                        start = cv.thoigian_bd.ToString("yyyy-MM-ddTHH:mm:ss"),
                        end = cv.thoigian_kt.ToString("yyyy-MM-ddTHH:mm:ss"),
                        color = (cv.mucdo_uutien == "Cao") ? "#d32f2f" : "#2e7d32",
                        textColor = "white",
                        allDay = false
                    });
                allEvents.AddRange(queryCongViec);
            }

            // === 3. CA LÀM VIỆC: CHỈ HIỆN KHI ĐÃ CHỌN NHÂN VIÊN ===
            if (manv.HasValue)
            {
                var calams = db.lichcas
                    .Where(c => c.manv == manv.Value)
                    .ToList()
                    .Select(ca => new {
                        id = $"CA_{ca.manv}_{ca.ngay:yyyyMMdd}_{ca.giobd}",
                        title = "[Ca] " + ca.giobd.ToString(@"hh\:mm") + " - " + ca.giokt.ToString(@"hh\:mm"),
                        start = ca.ngay.Date.Add(ca.giobd).ToString("yyyy-MM-ddTHH:mm:ss"),
                        end = ca.ngay.Date.Add(ca.giokt).ToString("yyyy-MM-ddTHH:mm:ss"),
                        color = "#ef6c00",
                        textColor = "white",
                        allDay = false
                    });
                allEvents.AddRange(calams);
            }

            return Json(allEvents, JsonRequestBehavior.AllowGet);
        }
    }

}
