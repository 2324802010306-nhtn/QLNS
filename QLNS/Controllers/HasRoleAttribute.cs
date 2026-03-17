using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace QLNS.Controllers
{
    public class HasRoleAttribute : AuthorizeAttribute
    {
        public string RolesAllow { get; set; }

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            if (httpContext.Session["Role"] == null)
                return false;

            string userRole = httpContext.Session["Role"].ToString();

            var roles = RolesAllow.Split(',')
                                  .Select(r => r.Trim());

            return roles.Contains(userRole);
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            filterContext.Result = new RedirectResult("~/Home/AccessDenied");
        }
    }

}