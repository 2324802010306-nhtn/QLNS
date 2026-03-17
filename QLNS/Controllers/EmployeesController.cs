using QLNS;
using QLNS.Helpers; // nếu bạn dùng PasswordHasher
using QLNS.Models;
using System;
using System.Linq;
using System.Web.Mvc;

public class EmployeesController : Controller
{
    private readonly ql_nhanvienEntities db = new ql_nhanvienEntities();

    // tiện: check login + quyền
    private bool IsLoggedIn() => Session["username"] != null;
    private bool IsManagerOrAdmin()
    {
        var role = Session["role"] as string;           // "Admin" | "Quản lý" | "Nhân viên"
        return role == "Admin" || role == "Quản lý";
    }

    public ActionResult Index(string q = null)
    {
        if (!IsLoggedIn()) return RedirectToAction("Login", "Auth");

        ViewBag.Menu = "emp";
        ViewBag.Title = "Nhân sự";

        var list = db.nhanviens.AsQueryable();
        if (!string.IsNullOrEmpty(q))
            list = list.Where(x => x.hoten.Contains(q) || x.sdt.Contains(q) || x.email.Contains(q));

        return View(list.OrderBy(x => x.hoten).ToList());
    }

    public ActionResult Details(int? id)
    {
        if (!IsLoggedIn()) return RedirectToAction("Login", "Auth");

        var nv = db.nhanviens.Find(id);
        if (nv == null) return HttpNotFound();

        // Tạo ViewModel sạch để tránh DynamicProxies
        var model = new EmployeeDetailVM
        {
            MaNV = nv.manv,
            Hoten = nv.hoten,
            Email = nv.email,
            Sdt = nv.sdt,
            Diachi = nv.diachi,
            TenChucVu = nv.chucvu != null ? nv.chucvu.tenchucvu : "Chưa có chức vụ",
            TrangThai = nv.trangthai
        };

        ViewBag.Menu = "emp";
        ViewBag.Title = "Hồ sơ nhân viên";
        return View(model);
    }

    // ========== ĐĂNG KÝ NHÂN VIÊN ==========

    [HttpGet]
    public ActionResult Create()
    {
        if (!IsLoggedIn()) return RedirectToAction("Login", "Auth");
        if (!IsManagerOrAdmin()) return RedirectToAction("Index", "Dashboard");

        ViewBag.Menu = "empCreate";
        ViewBag.Title = "Đăng ký nhân viên";
        ViewBag.MaChucVu = new SelectList(db.chucvus.ToList(), "machucvu", "tenchucvu");

        return View(new EmployeeRegisterVM());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public ActionResult Create(EmployeeRegisterVM m)
    {
        if (!IsLoggedIn() || !IsManagerOrAdmin()) return RedirectToAction("Index");

        // 1. Kiểm tra dữ liệu đầu vào
        if (db.dangnhaps.Any(x => x.tendangnhap == m.Username))
            ModelState.AddModelError("Username", "Tên đăng nhập đã tồn tại!");

        //ktra nhậnn diện khuôn mặt 
        if (string.IsNullOrEmpty(m.FaceData))
        {
            ModelState.AddModelError("", "Bạn chưa chụp khuôn mặt");
        }
        if (!ModelState.IsValid)
        {
            ViewBag.MaChucVu = new SelectList(db.chucvus.ToList(), "machucvu", "tenchucvu", m.MaChucVu);
            return View(m);
        }

        using (var transaction = db.Database.BeginTransaction())
        {
            try
            {
                // Bước 1: Tạo tài khoản đăng nhập
                var role = db.vaitroes.FirstOrDefault(x => x.tenvaitro == m.VaiTro);
                var dn = new dangnhap
                {
                    tendangnhap = m.Username,
                    matkhauHash = PasswordHasher.Sha256(m.Password),
                    email = m.Email,
                    tennguoidung = m.Hoten,
                    mavt = role != null ? role.mavt : 3 // Mặc định là nhân viên
                };
                db.dangnhaps.Add(dn);
                db.SaveChanges();

                // Bước 2: Tạo hồ sơ nhân viên
                var nv = new nhanvien
                {
                    madangnhap = dn.madangnhap,
                    hoten = m.Hoten,
                    ngaysinh = m.NgaySinh,
                    gioitinh = m.GioiTinh,
                    sdt = m.Sdt,
                    email = m.Email,
                    diachi = m.Diachi,
                    tenchucvu = m.MaChucVu,
                    face_data = m.FaceData,
                    trangthai = "Đang làm" // Khớp với CHECK CONSTRAINT trong DB
                };
                db.nhanviens.Add(nv);
                db.SaveChanges();

                // Bước 3: Lưu thông tin lương vào bảng NhanVienLuong
                var nvl = new NhanVienLuong
                {
                    Manv = nv.manv,
                    LuongCoBan = m.LuongCoBan,
                    LuongTheoGio = m.LuongTheoGio
                };
                db.NhanVienLuongs.Add(nvl);
                db.SaveChanges();

                transaction.Commit();
                TempData["msg"] = "Đã thêm nhân viên và thiết lập lương thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                ModelState.AddModelError("", "Có lỗi xảy ra trong quá trình lưu: " + ex.Message);
                ViewBag.MaChucVu = new SelectList(db.chucvus.ToList(), "machucvu", "tenchucvu", m.MaChucVu);
                return View(m);
            }
        }
    }

    // ========== CHỈNH SỬA NHÂN VIÊN ==========
    [HttpGet]
    public ActionResult Edit(int? id)
    {
        if (!IsLoggedIn() || !IsManagerOrAdmin()) return RedirectToAction("Index", "Dashboard");

        var nv = db.nhanviens.Find(id);
        if (nv == null) return HttpNotFound();

        // Mapping từ Entity sang ViewModel (Giả sử bạn dùng ViewModel tương tự Register hoặc tạo mới EditVM)
        var m = new EmployeeRegisterVM
        {
            Hoten = nv.hoten,
            Email = nv.email,
            Sdt = nv.sdt,
            Diachi = nv.diachi,
            MaChucVu = nv.tenchucvu, // Lưu ý: Trong db của bạn field này có thể là ID
            NgaySinh = nv.ngaysinh,
            GioiTinh = nv.gioitinh
        };

        ViewBag.MaChucVu = new SelectList(db.chucvus.ToList(), "machucvu", "tenchucvu", nv.tenchucvu);
        return View(m);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public ActionResult Edit(int id, EmployeeRegisterVM m)
    {
        if (!IsLoggedIn()) return RedirectToAction("Login", "Auth");
        if (!IsManagerOrAdmin()) return RedirectToAction("Index"); // Hoặc trả về trang thông báo lỗi
        var nv = db.nhanviens.Find(id);
        if (nv == null) return HttpNotFound();

        if (ModelState.IsValid)
        {
            // 1. Cập nhật bảng NhanVien
            nv.hoten = m.Hoten;
            nv.sdt = m.Sdt;
            nv.email = m.Email;
            nv.diachi = m.Diachi;
            nv.tenchucvu = m.MaChucVu;
            nv.ngaysinh = m.NgaySinh;
            nv.gioitinh = m.GioiTinh;

            // 2. Cập nhật bảng DangNhap liên quan (nếu cần đồng bộ)
            var dn = db.dangnhaps.Find(nv.madangnhap);
            if (dn != null)
            {
                dn.tennguoidung = m.Hoten;
                dn.email = m.Email;
                dn.sdt = m.Sdt;
            }

            db.SaveChanges();
            TempData["msg"] = "Cập nhật thông tin thành công!";
            return RedirectToAction("Index");
        }

        ViewBag.MaChucVu = new SelectList(db.chucvus.ToList(), "machucvu", "tenchucvu", m.MaChucVu);
        return View(m);
    }

    // ========== XÓA NHÂN VIÊN ==========
    // Quan trọng nhất: Chặn Action Xóa
    [HttpPost]
public ActionResult Delete(int id)
{
    if (!IsLoggedIn() || !IsManagerOrAdmin())
        return Json(new { success = false, message = "Bạn không có quyền!" });

    var nv = db.nhanviens.Find(id);
    if (nv == null) return Json(new { success = false, message = "Không tìm thấy nhân viên!" });

    try 
    {
        // Đảm bảo chữ "Nghỉ việc" không vượt quá độ dài cột trong DB
        nv.trangthai = "Nghỉ việc"; 
        db.SaveChanges();
        return Json(new { success = true });
    }
    catch (Exception) 
    {
        return Json(new { success = false, message = "Lỗi khi lưu vào Database. Vui lòng kiểm tra độ dài cột trangthai." });
    }
}

    //chấm công nhận diện khuôn mặt
    [HttpPost]
    public ActionResult SaveFace(string faceImage)
    {
        int manv = 1; // user login

        string base64 = faceImage.Split(',')[1];
        byte[] imageBytes = Convert.FromBase64String(base64);

        var nv = db.nhanviens.Find(manv);

        nv.face_data = faceImage;

        db.SaveChanges();

        return RedirectToAction("Index");
    }

}
