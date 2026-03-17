using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace QLNS.Helpers
{
    public class AuthSecurityHelper
    {
        // Lấy IP của người dùng
        public static string GetClientIp()
        {
            try
            {
                var request = HttpContext.Current?.Request;
                if (request == null) return "Unknown";

                string ip = request.ServerVariables["HTTP_X_FORWARDED_FOR"];

                if (!string.IsNullOrEmpty(ip))
                {
                    string[] addresses = ip.Split(',');
                    if (addresses.Length > 0)
                        return addresses[0].Trim();
                }

                return request.ServerVariables["REMOTE_ADDR"] ?? "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        // Lấy User-Agent trình duyệt
        public static string GetUserAgent()
        {
            try
            {
                return HttpContext.Current?.Request?.UserAgent ?? "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }
    }
}