using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace QLNS.Helpers
{
    public class AccessibilityHelper
    {
        public static IHtmlString Speak(string text)
        {
            string script = $"<script>speak('{text}');</script>";

            return new HtmlString(script);
        }
    }
}