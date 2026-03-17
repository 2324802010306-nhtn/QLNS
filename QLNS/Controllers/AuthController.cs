using QLNS.Helpers;
using QLNS.Models;
using System;
using System.Linq;
using System.Threading;
using System.Web.Mvc;

namespace QLNS.Controllers
{
    public class AuthController : Controller
    {
        private ql_nhanvienEntities db = new ql_nhanvienEntities();

        // =========================
        // CẤU HÌNH BẢO VỆ ĐĂNG NHẬP
        // =========================

        // Sai tối đa bao nhiêu lần thì khóa tạm
        private const int MAX_FAILED_ATTEMPTS = 5;

        // Khóa tạm trong bao nhiêu phút
        private const int LOCK_MINUTES = 5;

        // Delay nhẹ khi đăng nhập sai (mili giây)
        private const int FAILED_DELAY_MS = 1200;


        // =========================
        // GET: /Auth/Login
        // =========================
        [HttpGet]
        public ActionResult Login()
        {
            return View();
        }


        // =========================
        // POST: /Auth/Login
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string username, string password)
        {
            // 1. Chuẩn hóa dữ liệu đầu vào
            username = (username ?? "").Trim();
            password = (password ?? "").Trim();

            // 2. Kiểm tra rỗng
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Err = "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.";
                return View();
            }

            // 3. Tìm tài khoản theo username trước
            // Bước này cần thiết để:
            // - biết tài khoản có tồn tại không
            // - kiểm tra khóa tạm
            // - tăng số lần sai đúng tài khoản
            var account = db.dangnhaps.FirstOrDefault(x => x.tendangnhap == username);

            // 4. Nếu không tồn tại tài khoản
            if (account == null)
            {
                LogLoginFail(username, "Không tồn tại tên đăng nhập");

                // Delay nhẹ để hạn chế brute-force
                Thread.Sleep(FAILED_DELAY_MS);

                ViewBag.Err = "Sai tài khoản hoặc mật khẩu.";
                return View();
            }

            // 5. Kiểm tra tài khoản có đang bị khóa tạm không
            if (account.lockUntil != null && account.lockUntil > DateTime.Now)
            {
                int remainMinutes = (int)Math.Ceiling(((DateTime)account.lockUntil - DateTime.Now).TotalMinutes);

                if (remainMinutes < 1)
                    remainMinutes = 1;

                ViewBag.Err = $"Tài khoản đang bị khóa tạm. Vui lòng thử lại sau {remainMinutes} phút.";
                return View();
            }

            // 6. Băm mật khẩu người dùng nhập vào
            // DB của bạn đang lưu hash chữ HOA, nên đổi sang ToUpper() để so sánh cho khớp
            string hash = PasswordHasher.Sha256(password).ToUpper();

            // 7. Giữ cách kiểm tra quen thuộc của bạn:
            // tìm user theo username + mật khẩu đã băm
            var u = db.dangnhaps.FirstOrDefault(x => x.tendangnhap == username && x.matkhauHash == hash);

            // 8. Nếu không tìm thấy => sai mật khẩu
            if (u == null)
            {
                HandleFailedLogin(account, "Sai mật khẩu");

                // Delay nhẹ chống thử mật khẩu liên tục
                Thread.Sleep(FAILED_DELAY_MS);

                // Kiểm tra sau lần sai này tài khoản có vừa bị khóa không
                if (account.lockUntil != null && account.lockUntil > DateTime.Now)
                {
                    ViewBag.Err = $"Bạn đã nhập sai quá {MAX_FAILED_ATTEMPTS} lần. Tài khoản bị khóa tạm {LOCK_MINUTES} phút.";
                }
                else
                {
                    int failCount = account.failedCount ?? 0;
                    ViewBag.Err = $"Sai tài khoản hoặc mật khẩu. Lần sai hiện tại: {failCount}/{MAX_FAILED_ATTEMPTS}.";
                }

                return View();
            }

            // 9. Nếu đăng nhập đúng thì reset số lần sai
            ResetFailedLogin(u);

            // 10. Lấy thông tin nhân viên
            var nv = db.nhanviens.FirstOrDefault(x => x.madangnhap == u.madangnhap);

            // 11. Lưu session
            Session["madangnhap"] = u.madangnhap;
            Session["username"] = u.tennguoidung;
            Session["role"] = u.vaitro?.tenvaitro ?? "User";
            Session["manv"] = nv?.manv;

            // Dòng này giữ nguyên vì hệ thống của bạn đang dùng
            Session["User"] = u;

            // 12. Chuyển vào Dashboard
            return RedirectToAction("Index", "Dashboard");
        }


        // =========================
        // XỬ LÝ ĐĂNG NHẬP SAI
        // =========================
        private void HandleFailedLogin(dangnhap u, string reason)
        {
            // Lấy số lần sai hiện tại
            int currentFailed = u.failedCount ?? 0;

            // Tăng thêm 1 lần sai
            currentFailed++;

            u.failedCount = currentFailed;
            u.lastFailedAt = DateTime.Now;

            // Nếu vượt ngưỡng thì khóa tạm
            if (currentFailed >= MAX_FAILED_ATTEMPTS)
            {
                u.lockUntil = DateTime.Now.AddMinutes(LOCK_MINUTES);
            }

            // Ghi log thất bại
            LogLoginFail(u.tendangnhap, reason);

            // Lưu thay đổi
            db.SaveChanges();
        }


        // =========================
        // RESET KHI ĐĂNG NHẬP ĐÚNG
        // =========================
        private void ResetFailedLogin(dangnhap u)
        {
            u.failedCount = 0;
            u.lockUntil = null;
            u.lastFailedAt = null;

            db.SaveChanges();
        }


        // =========================
        // GHI LOG ĐĂNG NHẬP THẤT BẠI
        // =========================
        private void LogLoginFail(string username, string reason)
        {
            try
            {
                string ip = AuthSecurityHelper.GetClientIp();
                string userAgent = AuthSecurityHelper.GetUserAgent();

                // Lưu ý:
                // Nếu EF của bạn sinh entity là LoginFailLogs thì giữ nguyên như dưới.
                // Nếu EF sinh tên class là LoginFailLog thì đổi lại cho đúng tên class.
                var log = new LoginFailLog
                {
                    Username = username,
                    IpAddress = ip,
                    UserAgent = userAgent,
                    Reason = reason,
                    CreatedAt = DateTime.Now
                };

                db.LoginFailLogs.Add(log);
                db.SaveChanges();
            }
            catch
            {
                // Không để lỗi log làm sập luồng đăng nhập
            }
        }


        // =========================
        // LOGOUT
        // =========================
        public ActionResult Logout()
        {
            Session.Clear();
            return RedirectToAction("Login");
        }


        // =========================
        // DISPOSE
        // =========================
        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}