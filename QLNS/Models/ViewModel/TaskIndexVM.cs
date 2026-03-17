using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace QLNS.Models.ViewModel
{
    public class TaskIndexVM
    {
        public List<TaskItemVM> Tasks { get; set; } = new List<TaskItemVM>();
        public List<TaskReminderVM> TaskReminderVM { get; set; } = new List<TaskReminderVM>();
    }
}