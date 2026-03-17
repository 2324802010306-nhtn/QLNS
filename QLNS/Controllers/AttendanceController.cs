using QLNS;
using QLNS.Models;
using QLNS.Models.ViewModel;
using QRCoder;                    // <-- THÊM DÒNG NÀY
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Diagnostics;
using System.Drawing;            // <-- THÊM DÒNG NÀY
using System.Drawing.Imaging;     // <-- THÊM DÒNG NÀY
using System.IO;
using System.Linq;
using System.Web.Mvc;

public class AttendanceController : Controller
{
    private ql_nhanvienEntities db = new ql_nhanvienEntities();

    private static readonly DateTime FAKE_NULL = new DateTime(1900, 1, 1);
    public ActionResult Index()
    {
        ViewBag.Menu = "att";
        ViewBag.Title = "Chấm công (QR)";
        return View();
    }
    // === QR ĐỘNG CHO QUẢN LÝ (MỚI THÊM) ===
    public ActionResult DynamicQR()
    {
        string role = Session["role"] as string ?? "";
        int? maNV = Session["manv"] as int?;

        // Mã thời gian thay đổi mỗi 30 giây
        long interval = DateTimeOffset.Now.ToUnixTimeSeconds() / 30;
        string secret = interval.ToString();

        string qrText;
        if (role == "Admin" || role == "Quản lý")
        {
            qrText = $"QLNS_COMMON|{secret}"; // QR chung
        }
        else
        {
            qrText = $"QLNS_EMP:{maNV}|{secret}"; // QR cá nhân
        }

        QRCodeGenerator qrGenerator = new QRCodeGenerator();
        QRCodeData qrCodeData = qrGenerator.CreateQrCode(qrText, QRCodeGenerator.ECCLevel.Q);
        QRCode qrCode = new QRCode(qrCodeData);
        Bitmap bitmap = qrCode.GetGraphic(20);

        using (MemoryStream ms = new MemoryStream())
        {
            bitmap.Save(ms, ImageFormat.Png);
            return File(ms.ToArray(), "image/png");
        }
    }

    // === XỬ LÝ QUÉT QR TỪ ĐIỆN THOẠI (MỚI THÊM) ===
    // === QUÉT QR: Cập nhật logic nhận diện IN/OUT ===
    [HttpGet]
    public ActionResult Scan(string id)
    {
        if (string.IsNullOrEmpty(id)) return Content("<h3 style='color:red'>QR không hợp lệ!</h3>");

        var parts = id.Split('|');
        if (parts.Length != 2) return Content("<h3 style='color:red'>QR sai định dạng!</h3>");

        int empId = 0;
        if (parts[0].StartsWith("QLNS_EMP:"))
            int.TryParse(parts[0].Substring(9), out empId);
        else if (parts[0] == "QLNS_COMMON")
            empId = Session["manv"] != null ? (int)Session["manv"] : 0;

        if (empId == 0) return Content("<h3 style='color:red'>Không xác định được nhân viên!</h3>");

        // Kiểm tra thời gian
        long scanned = long.Parse(parts[1]);
        long expected = DateTimeOffset.Now.ToUnixTimeSeconds() / 30;
        if (Math.Abs(expected - scanned) > 1)
            return Content("<h3 style='color:red'>QR hết hạn! Hãy quét lại mã mới.</h3>");

        var today = DateTime.Today;
        var last = db.TimeLogs
            .Where(t => t.manv == empId && t.batdau >= today)
            .OrderByDescending(t => t.batdau).FirstOrDefault();

        // LOGIC CHUẨN: Nếu chưa có log HOẶC log cũ đã có giờ OUT thực tế (> 5 giây so với lúc vào)
        string type = (last == null || last.ketthuc > last.batdau.AddSeconds(5)) ? "IN" : "OUT";

        var result = Check(empId, type) as JsonResult;
        dynamic data = result.Data;

        return Content($@"
            <div style='text-align:center; padding:50px; font-family:Arial'>
                <h2 style='color:{(data.ok ? "green" : "red")}'>{(data.ok ? "Thành công" : "Thất bại")}</h2>
                <h4>Nhân viên: NV{empId} - Loại: {type}</h4>
                <p>{data.msg}</p>
                <script>setTimeout(()=>location.href='/Attendance/Index', 3000);</script>
            </div>");
    }

    private bool HasTaskToday(int empId, DateTime now)
    {
        var today = now.Date;
        var endToday = today.AddDays(1);

        // 1. Kiểm tra công việc được phân công
        bool hasTask = db.congviecs.Any(cv =>
            cv.trangthai != "Đã huỷ" &&
            db.PhanCongs.Any(pc => pc.macv == cv.macv && pc.manv == empId) &&
            cv.thoigian_bd < endToday &&
            cv.thoigian_kt >= today
        );

        // 2. Kiểm tra ca làm việc
        bool hasShift = db.lichcas.Any(c =>
            c.manv == empId &&
            c.ngay == today
        );

        return hasTask || hasShift;
    }

    [HttpPost]
    public ActionResult Check(int empId, string type)
    {
        var now = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
            DateTime.UtcNow,
            "SE Asia Standard Time"
        );
        var today = now.Date; // Lấy thời điểm 00:00:00 của ngày hôm nay
                              // ===== KIỂM TRA: HÔM NAY NHÂN VIÊN CÓ CÔNG VIỆC HOẶC CA LÀM KHÔNG =====
        if (!HasTaskToday(empId, now))
        {
            return Json(new
            {
                ok = false,
                msg = "Hôm nay bạn không có công việc hoặc ca làm được giao nên không thể chấm công!"
            });
        }

        // Tìm lượt ghi nhận gần nhất của nhân viên này
        // Sử dụng ToList() để tránh lỗi AddSeconds trên SQL như bạn đã gặp
        var lastLog = db.TimeLogs
            .Where(t => t.manv == empId)
            .ToList()
            .OrderByDescending(t => t.batdau)
            .FirstOrDefault();

        // Kiểm tra xem lượt gần nhất đó có phải là đang "Trống" (chưa OUT) hay không
        // (Dựa trên logic của bạn: ketthuc <= batdau + 5 giây)
        bool isStillWorking = lastLog != null && lastLog.ketthuc <= lastLog.batdau.AddSeconds(5);

        if (type == "IN")
        {
            // Kiểm tra nếu đang có lượt chưa OUT trong NGÀY HÔM NAY
            if (isStillWorking && lastLog.batdau.Date == today)
            {
                return Json(new { ok = false, msg = "Bạn chưa Check-out lượt trước của ngày hôm nay!" });
            }

            // Nếu qua ngày mới mà chưa OUT lượt cũ, hoặc đã OUT rồi -> Cho phép IN mới
            db.TimeLogs.Add(new TimeLog
            {
                manv = empId,
                macv = 1,
                batdau = now,
                ketthuc = now.AddSeconds(1), // Đánh dấu chưa OUT
                ghichu = "Check-in"
            });
        }
        else // type == "OUT"
        {
            // 1. Kiểm tra xem có lượt nào đang chờ OUT không
            // 2. Lượt đó phải là của NGÀY HÔM NAY
            if (isStillWorking && lastLog.batdau.Date == today)
            {
                lastLog.ketthuc = now;
                lastLog.ghichu = (lastLog.ghichu ?? "") + " - Check-out";
            }
            else
            {
                if (lastLog != null && lastLog.batdau.Date < today && isStillWorking)
                {
                    return Json(new { ok = false, msg = "Lượt cũ từ hôm trước đã hết hạn Check-out. Vui lòng Check-in mới!" });
                }
                return Json(new { ok = false, msg = "Không tìm thấy lượt vào hợp lệ trong hôm nay để Check-out" });
            }
        }

        db.SaveChanges();
        return Json(new { ok = true, msg = "Dữ liệu đã được ghi nhận thành công" });
    }

    public ActionResult DailyReport(DateTime? date)
    {
        string role = Session["role"] as string ?? "";
        if (role != "Admin" && role != "Quản lý")
        {
            return Content("<script>alert('Bạn không có quyền truy cập trang này!'); location.href='/';</script>");
        }

        DateTime day = date ?? DateTime.Today;

        DateTime startDay = day.Date;
        DateTime endDay = startDay.AddDays(1);

        ViewBag.SelectedDate = day.ToString("yyyy-MM-dd");

        var result = new List<AttendanceViewModel>();


        // lấy toàn bộ nhân viên
        var employees = db.nhanviens.ToList();


        foreach (var nv in employees)
        {
            // lấy ca làm hôm đó
            var ca = db.lichcas
                .FirstOrDefault(c => c.manv == nv.manv && DbFunctions.TruncateTime(c.ngay) == startDay.Date);

            // lấy log chấm công
            var log = db.TimeLogs
                .Where(t => t.manv == nv.manv && t.batdau >= startDay && t.batdau < endDay)
                .OrderByDescending(t => t.batdau)
                .FirstOrDefault();

            string status = "";
            string note = "";

            DateTime? checkin = log?.batdau;
            DateTime? checkout = log?.ketthuc;

            if (ca == null)
            {
                status = "Không có ca";
            }
            else
            {
                DateTime shiftStart = ca.ngay.Date.Add(ca.giobd);
                DateTime shiftEnd = ca.ngay.Date.Add(ca.giokt);

                if (log == null)
                {
                    status = "Vắng mặt";
                }
                else
                {
                    if (checkin == null)
                    {
                        status = "Quên checkin";
                    }
                    else
                    {
                        if (checkin < shiftStart)
                        {
                            int early = (int)(shiftStart - checkin.Value).TotalMinutes;
                            status = "Đi sớm " + early + " phút";
                        }
                        else if (checkin > shiftStart)
                        {
                            int late = (int)(checkin.Value - shiftStart).TotalMinutes;
                            status = "Đi muộn " + late + " phút";
                        }
                        else
                        {
                            status = "Đúng giờ";
                        }
                    }

                    if (checkout == null || checkout <= checkin.Value.AddSeconds(5))
                    {
                        status += " | Quên checkout";
                    }
                    else
                    {
                        if (checkout < shiftEnd)
                        {
                            int earlyLeave = (int)(shiftEnd - checkout.Value).TotalMinutes;
                            status += " | Về sớm " + earlyLeave + " phút";
                        }
                    }
                }
            }

            result.Add(new AttendanceViewModel
            {
                MaNV = nv.manv,
                HoTen = nv.hoten,
                CheckIn = checkin,
                CheckOut = checkout,
                TrangThai = status,
                GhiChu = log?.ghichu
            });
        }

        return View(result);
    }

    [HttpGet]
    public ActionResult GetStatus(int empId)
    {
        var today = DateTime.Today;
        // Tìm bản ghi mới nhất của nhân viên trong ngày hôm nay
        var lastLog = db.TimeLogs
            .Where(t => t.manv == empId && t.batdau >= today)
            .OrderByDescending(t => t.batdau)
            .FirstOrDefault();

        if (lastLog == null)
        {
            return Json(new { status = "CHUA_CHAM_CONG", msg = "Hôm nay bạn chưa chấm công." }, JsonRequestBehavior.AllowGet);
        }

        // Logic: Nếu ketthuc trùng với FAKE_NULL hoặc nhỏ hơn batdau + 5s (như code Check của bạn)
        if (lastLog.ketthuc <= lastLog.batdau.AddSeconds(5))
        {
            return Json(new { status = "DA_IN", msg = "Bạn đang trong ca làm việc (đã Check-in)." }, JsonRequestBehavior.AllowGet);
        }
        else
        {
            return Json(new { status = "DA_OUT", msg = "Bạn đã hoàn thành ca làm việc (đã Check-out)." }, JsonRequestBehavior.AllowGet);
        }
    }

    public ActionResult DailyStatus()
    {
        var today = DateTime.Today;

        // Lấy tất cả nhân viên và kèm theo log của họ trong ngày hôm nay
        var query = from nv in db.nhanviens
                    join log in db.TimeLogs.Where(t => t.batdau >= today)
                    on nv.manv equals log.manv into joined
                    from subLog in joined.DefaultIfEmpty()
                    select new
                    {
                        MaNV = nv.manv,
                        Ten = nv.hoten,
                        Log = subLog
                    };

        // Từ đây bạn có thể hiển thị: AI ĐÃ ĐẾN, AI ĐANG LÀM, AI CHƯA THẤY ĐẾN
        return View(query.ToList());
    }

    //xem lại lịch sử chấm công
    public ActionResult History(DateTime? date)
    {
        DateTime day = date ?? DateTime.Today;

        DateTime start = day.Date;
        DateTime end = start.AddDays(1);

        var logs = db.TimeLogs
            .Include("nhanvien")
            .Where(t => t.batdau >= start && t.batdau < end)
            .OrderByDescending(t => t.batdau)
            .ToList();

        ViewBag.SelectedDate = day.ToString("yyyy-MM-dd");

        return View(logs);
    }

    //chấm công bằng khuôn mặt
    [HttpPost]
    public ActionResult VerifyFace(FaceModel model)
    {
        string pathCheck = null;
        string pathDb = null;

        try
        {
            // 1. Kiểm tra phiên đăng nhập
            if (Session["manv"] == null)
                return Content("Phiên đăng nhập đã hết. Vui lòng đăng nhập lại.");

            int manv = Convert.ToInt32(Session["manv"]);

            // 2. Lấy nhân viên
            var nv = db.nhanviens.Find(manv);
            if (nv == null)
                return Content("Không tìm thấy nhân viên.");

            // 3. Kiểm tra ảnh gửi lên
            if (model == null || string.IsNullOrWhiteSpace(model.image))
                return Content("Không có ảnh chấm công.");

            // 4. Kiểm tra khuôn mặt đã đăng ký
            if (string.IsNullOrWhiteSpace(nv.face_data))
                return Content("Bạn chưa đăng ký khuôn mặt.");

            // 5. Tạo thư mục temp
            string tempDir = Server.MapPath("~/temp");
            if (!Directory.Exists(tempDir))
                Directory.CreateDirectory(tempDir);

            // 6. Tạo tên file riêng để tránh ghi đè
            string uid = Guid.NewGuid().ToString("N");
            pathCheck = Path.Combine(tempDir, $"check_{uid}.png");
            pathDb = Path.Combine(tempDir, $"dbface_{uid}.png");

            // 7. Chuyển base64 sang bytes
            string imgBase64 = model.image.Contains(",") ? model.image.Split(',')[1] : model.image;
            string dbBase64 = nv.face_data.Contains(",") ? nv.face_data.Split(',')[1] : nv.face_data;

            byte[] checkImgBytes = Convert.FromBase64String(imgBase64);
            byte[] dbImgBytes = Convert.FromBase64String(dbBase64);

            System.IO.File.WriteAllBytes(pathCheck, checkImgBytes);
            System.IO.File.WriteAllBytes(pathDb, dbImgBytes);

            // 8. Đường dẫn tuyệt đối tới file python
            // Đặt file face_verify.py trong thư mục ~/Python/
            string scriptPath = Server.MapPath("~/Python/face_verify.py");
            if (!System.IO.File.Exists(scriptPath))
                return Content("Không tìm thấy file face_verify.py. Hãy kiểm tra thư mục ~/Python/");

            // 9. Gọi Python
            Process p = new Process();
            p.StartInfo.FileName = "python";
            p.StartInfo.Arguments = $"\"{scriptPath}\" \"{pathCheck}\" \"{pathDb}\"";
            p.StartInfo.RedirectStandardOutput = true;
            p.StartInfo.RedirectStandardError = true;
            p.StartInfo.UseShellExecute = false;
            p.StartInfo.CreateNoWindow = true;

            p.Start();

            string result = p.StandardOutput.ReadToEnd().Trim();
            string error = p.StandardError.ReadToEnd().Trim();

            p.WaitForExit();

            // 10. Nếu Python lỗi thì báo rõ
            if (!string.IsNullOrWhiteSpace(error))
            {
                return Content("Lỗi Python: " + error);
            }

            // 11. Nếu match thì gọi logic chấm công chuẩn
            if (result.IndexOf("MATCH", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var today = DateTime.Today;

                var lastLog = db.TimeLogs
                    .Where(t => t.manv == manv && t.batdau >= today)
                    .OrderByDescending(t => t.batdau)
                    .FirstOrDefault();

                string type = (lastLog == null || lastLog.ketthuc > lastLog.batdau.AddSeconds(5))
                    ? "IN"
                    : "OUT";

                // Gọi lại hàm Check để dùng chung logic QR + Face
                return Check(manv, type);
            }

            return Content("Khuôn mặt không khớp. Python trả về: " + result);
        }
        catch (FormatException)
        {
            return Content("Dữ liệu ảnh không đúng định dạng Base64.");
        }
        catch (Exception ex)
        {
            return Content("Lỗi xử lý ảnh: " + ex.Message);
        }
        finally
        {
            // 12. Dọn file tạm
            try
            {
                if (!string.IsNullOrEmpty(pathCheck) && System.IO.File.Exists(pathCheck))
                    System.IO.File.Delete(pathCheck);

                if (!string.IsNullOrEmpty(pathDb) && System.IO.File.Exists(pathDb))
                    System.IO.File.Delete(pathDb);
            }
            catch
            {
                // bỏ qua lỗi xóa file tạm
            }
        }
    }
    //nhận diện khuôn mặt
    [HttpPost]
    public ActionResult CheckIn(string FaceData)
    {
        if (string.IsNullOrEmpty(FaceData))
        {
            return Content("Không phát hiện khuôn mặt");
        }

        // so sánh AI
        return Content("Đã nhận ảnh chấm công");
    }

}
/*
using QLNS.Models;
using QRCoder;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Web.Mvc;
using System.Linq;
using System.Diagnostics;

public class AttendanceController : Controller
{
    private ql_nhanvienEntities db = new ql_nhanvienEntities();

    public ActionResult Index()
    {
        ViewBag.Menu = "att";
        ViewBag.Title = "Chấm công QR";
        return View();
    }

    // ================= QR ĐỘNG =================
    public ActionResult DynamicQR()
    {
        string role = Session["role"] as string ?? "";
        int? maNV = Session["manv"] as int?;

        long interval = DateTimeOffset.Now.ToUnixTimeSeconds() / 30;
        string secret = interval.ToString();

        string qrText;

        if (role == "Admin" || role == "Quản lý")
            qrText = $"QLNS_COMMON|{secret}";
        else
            qrText = $"QLNS_EMP:{maNV}|{secret}";

        QRCodeGenerator qrGenerator = new QRCodeGenerator();
        QRCodeData qrCodeData = qrGenerator.CreateQrCode(qrText, QRCodeGenerator.ECCLevel.Q);
        QRCode qrCode = new QRCode(qrCodeData);

        Bitmap bitmap = qrCode.GetGraphic(20);

        using (MemoryStream ms = new MemoryStream())
        {
            bitmap.Save(ms, ImageFormat.Png);
            return File(ms.ToArray(), "image/png");
        }
    }

    // ================= QUÉT QR =================
    public ActionResult Scan(string id)
    {
        if (string.IsNullOrEmpty(id))
            return Content("QR không hợp lệ");

        var parts = id.Split('|');

        if (parts.Length != 2)
            return Content("QR sai định dạng");

        int empId = 0;

        if (parts[0].StartsWith("QLNS_EMP:"))
        {
            int.TryParse(parts[0].Substring(9), out empId);
        }
        else if (parts[0] == "QLNS_COMMON")
        {
            if (Session["manv"] == null)
                return Content("Bạn chưa đăng nhập");

            empId = Convert.ToInt32(Session["manv"]);
        }

        if (empId == 0)
            return Content("Không xác định nhân viên");

        long scanned = Convert.ToInt64(parts[1]);
        long expected = DateTimeOffset.Now.ToUnixTimeSeconds() / 30;

        if (Math.Abs(expected - scanned) > 1)
            return Content("QR đã hết hạn");

        var today = DateTime.Today;

        var last = db.TimeLogs
            .Where(t => t.manv == empId && t.batdau >= today)
            .OrderByDescending(t => t.batdau)
            .FirstOrDefault();

        string type = "IN";

        if (last != null && last.ketthuc <= last.batdau.AddSeconds(5))
            type = "OUT";

        var result = DoCheck(empId, type);

        return Content($@"
        <div style='text-align:center;padding:50px'>
        <h2 style='color:{(result.ok ? "green" : "red")}'>{(result.ok ? "Thành công" : "Thất bại")}</h2>
        <h4>Nhân viên: NV{empId}</h4>
        <p>{result.msg}</p>
        <script>setTimeout(()=>location.href='/Attendance',3000);</script>
        </div>");
    }

    // ================= LOGIC CHẤM CÔNG =================
    private (bool ok, string msg) DoCheck(int empId, string type)
    {
        var now = DateTime.Now;
        var today = now.Date;

        var lastLog = db.TimeLogs
            .Where(t => t.manv == empId)
            .OrderByDescending(t => t.batdau)
            .FirstOrDefault();

        bool isWorking = lastLog != null && lastLog.ketthuc <= lastLog.batdau.AddSeconds(5);

        if (type == "IN")
        {
            if (isWorking && lastLog.batdau.Date == today)
                return (false, "Bạn chưa checkout");

            db.TimeLogs.Add(new TimeLog
            {
                manv = empId,
                macv = 1,
                batdau = now,
                ketthuc = now.AddSeconds(1),
                ghichu = "Check-in QR"
            });
        }
        else
        {
            if (!isWorking)
                return (false, "Không tìm thấy lượt vào");

            lastLog.ketthuc = now;
            lastLog.ghichu = "Check-out QR";
        }

        db.SaveChanges();

        return (true, "Chấm công thành công");
    }

    // ================= FACE RECOGNITION =================
    [HttpPost]
    public ActionResult VerifyFace(FaceModel model)
    {
        if (Session["manv"] == null)
            return Content("Bạn chưa đăng nhập");

        int manv = Convert.ToInt32(Session["manv"]);

        var nv = db.nhanviens.Find(manv);

        if (nv == null)
            return Content("Không tìm thấy nhân viên");

        if (string.IsNullOrEmpty(nv.face_data))
            return Content("Bạn chưa đăng ký khuôn mặt");

        if (model == null || string.IsNullOrEmpty(model.image))
            return Content("Không nhận được dữ liệu khuôn mặt");

        string temp = Server.MapPath("~/temp");

        if (!Directory.Exists(temp))
            Directory.CreateDirectory(temp);

        string path1 = Path.Combine(temp, "check.png");
        string path2 = Path.Combine(temp, "dbface.png");

        byte[] img = Convert.FromBase64String(model.image.Split(',')[1]);
        System.IO.File.WriteAllBytes(path1, img);

        byte[] dbImg = Convert.FromBase64String(nv.face_data.Split(',')[1]);
        System.IO.File.WriteAllBytes(path2, dbImg);

        Process p = new Process();

        p.StartInfo.FileName = "python";
        p.StartInfo.Arguments = $"face_verify.py \"{path1}\" \"{path2}\"";
        p.StartInfo.RedirectStandardOutput = true;
        p.StartInfo.UseShellExecute = false;
        p.StartInfo.CreateNoWindow = true;

        p.Start();

        string result = p.StandardOutput.ReadToEnd();

        p.WaitForExit();

        if (result.Contains("MATCH"))
        {
            var today = DateTime.Today;

            var lastLog = db.TimeLogs
                .Where(t => t.manv == manv && t.batdau >= today)
                .OrderByDescending(t => t.batdau)
                .FirstOrDefault();

            if (lastLog != null && lastLog.ketthuc <= lastLog.batdau.AddSeconds(5))
            {
                lastLog.ketthuc = DateTime.Now;
                lastLog.ghichu = "Check-out FaceID";
            }
            else
            {
                db.TimeLogs.Add(new TimeLog
                {
                    manv = manv,
                    macv = 1,
                    batdau = DateTime.Now,
                    ketthuc = DateTime.Now.AddSeconds(1),
                    ghichu = "Check-in FaceID"
                });
            }

            db.SaveChanges();

            return Content("Chấm công FaceID thành công");
        }

        return Content("Khuôn mặt không khớp");
    }
}*/