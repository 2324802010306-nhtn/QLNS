using QLNS.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace QLNS.Controllers
{
    public class TaskAPIController : Controller
    {
        private ql_nhanvienEntities db = new ql_nhanvienEntities();

        [HttpPost]
        public JsonResult AssignTask(TaskRequest request)
        {

            var nv = db.nhanviens
                       .FirstOrDefault(x => x.hoten.Contains(request.EmployeeName));

            if (nv == null)
            {
                return Json(new { success = false, message = "Không tìm thấy nhân viên" });
            }

            congviec cv = new congviec();

            cv.malv = 1; // id lịch làm việc (tạm thời)

            cv.tieude = "Công việc giao bằng giọng nói";

            cv.mota = "Công việc được giao bởi Voice Assistant";

            cv.thoigian_bd = DateTime.Now;

            cv.thoigian_kt = DateTime.Now.AddDays(1);

            cv.mucdo_uutien = "Trung bình";

            cv.trangthai = "Chưa hoàn thành";

            cv.nguoigiao = 1; // id quản lý

            cv.tiendo = 0;

            cv.loaicv = "Voice";

            db.congviecs.Add(cv);

            db.SaveChanges();

            return Json(new { success = true });

        }

    }

}