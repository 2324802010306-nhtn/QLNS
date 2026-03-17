using QLNS.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace QLNS.Controllers
{
    public class ThongBaoController : Controller
    {
        // GET: ThongBao
        private readonly ql_nhanvienEntities db = new ql_nhanvienEntities();

        // Lấy danh sách + số lượng thông báo chưa đọc
        public ActionResult GetNotifications()
        {
            var user = Session["User"] as dangnhap;
            if (user == null)
                return Json(new { success = false }, JsonRequestBehavior.AllowGet);

            var nv = db.nhanviens.FirstOrDefault(x => x.madangnhap == user.madangnhap);
            if (nv == null)
                return Json(new { success = false }, JsonRequestBehavior.AllowGet);

            var notifications = db.thongbaos
                .Where(t => t.nguoinhan == nv.manv)
                .OrderByDescending(t => t.thoigiantao)
                .Take(10)
                .AsEnumerable() // QUAN TRỌNG: CHUYỂN SANG LINQ TO OBJECTS
                .Select(t => new
                {
                    t.mathongbao,
                    t.tieude,
                    t.noidung,
                    t.lienket,
                    thoigian = t.thoigiantao.GetValueOrDefault().ToString("HH:mm - dd/MM/yyyy"),
                    daxem = t.daxem ?? false,
                    isNew = !(t.daxem ?? false)
                })
                .ToList();

            var countUnread = notifications.Count(x => x.isNew);

            return Json(new
            {
                success = true,
                notifications,
                count = countUnread
            }, JsonRequestBehavior.AllowGet);
        }

        // Đánh dấu 1 thông báo đã đọc
        [HttpPost]
        public JsonResult MarkAsRead(int id)
        {
            var tb = db.thongbaos.Find(id);
            if (tb == null) return Json(new { success = false });

            var user = Session["User"] as dangnhap;
            var nv = db.nhanviens.FirstOrDefault(x => x.madangnhap == user.madangnhap);
            if (nv == null || tb.nguoinhan != nv.manv)
                return Json(new { success = false });

            tb.daxem = true;
            db.SaveChanges();

            return Json(new { success = true });
        }

        // Đánh dấu tất cả đã đọc
        [HttpPost]
        public JsonResult MarkAllAsRead()
        {
            var user = Session["User"] as dangnhap;
            var nv = db.nhanviens.FirstOrDefault(x => x.madangnhap == user.madangnhap);
            if (nv == null) return Json(new { success = false });

            var list = db.thongbaos
                .Where(t => t.nguoinhan == nv.manv && (t.daxem == null || t.daxem == false))
                .ToList(); // Vẫn cần ToList() để sửa entity

            foreach (var t in list)
                t.daxem = true;

            db.SaveChanges();
            return Json(new { success = true });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}