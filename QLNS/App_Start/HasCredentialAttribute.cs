// File: Common/HasCredentialAttribute.cs
using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using QLNS.Models; // thay bằng namespace đúng của bạn nếu khác

namespace QLNS.Common
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public class HasCredentialAttribute : AuthorizeAttribute
    {
        public string RoleID { get; set; }

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            var session = httpContext.Session["User"] as dangnhap;
            if (session == null) return false;

            try
            {
                using (var db = new ql_nhanvienEntities())
                {
                    var nv = db.nhanviens
                        .FirstOrDefault(x => x.madangnhap == session.madangnhap);

                    if (nv == null) return false;

                    // LẤY TÊN CHỨC VỤ TỪ BẢNG chucvu (navigation property)
                    string chucVu = nv.chucvu?.tenchucvu?.Trim() ?? "";
                    // Nếu bạn dùng kiểu string trực tiếp trong nhanvien thì dùng dòng dưới:
                    // string chucVu = (nv.chucvu ?? "").Trim();

                    // === PHÂN QUYỀN THEO CHỨC VỤ ===
                    switch (RoleID)
                    {
                        case "BAOCAO_XEM":
                        case "BAOCAO_DANHGIA":
                        case "TASK_GIAO":
                            return chucVu == "Quản lý" ||
                                   chucVu == "Nhân viên";

                        case "TASK_XEM":
                            return true;

                        case "ADMIN":
                            return chucVu == "Quản lý" || chucVu == "Admin";

                        default:
                            return false;
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            filterContext.Result = new ViewResult
            {
                ViewName = "~/Views/Shared/AccessDenied.cshtml"
            };
        }
    }
}