let recognition = null;
let assistantEnabled = false;

/* =========================
   TEXT TO SPEECH
========================= */
function speak(text) {
    if (!text) return;

    window.speechSynthesis.cancel();

    const speech = new SpeechSynthesisUtterance(text);
    speech.lang = "vi-VN";
    speech.rate = 1;
    speech.pitch = 1;

    const voices = window.speechSynthesis.getVoices();
    const viVoice =
        voices.find(v => v.lang === "vi-VN") ||
        voices.find(v => v.lang && v.lang.includes("vi"));

    if (viVoice) {
        speech.voice = viVoice;
    }

    window.speechSynthesis.speak(speech);
}

/* =========================
   XỬ LÝ LỆNH GIỌNG NÓI
========================= */
function processCommand(command) {
    if (!command) {
        speak("Tôi chưa nghe rõ");
        return;
    }

    command = command.toLowerCase().trim();
    console.log("Voice Command:", command);

    if (
        command.includes("mở trang chủ") ||
        command.includes("trang chủ") ||
        command.includes("mở dashboard") ||
        command.includes("dashboard")
    ) {
        speak("Mở trang chủ");
        window.location = "/Dashboard/Index";
    }

    else if (
        command.includes("mở danh sách nhân viên") ||
        command === "nhân viên" ||
        command === "mở nhân viên"
    ) {
        speak("Mở danh sách nhân viên");
        window.location = "/Employees/Index";
    }

    else if (
        command.includes("xem bảng lương") ||
        command.includes("xem bảng lương tháng này") ||
        command === "lương" ||
        command === "mở lương"
    ) {
        speak("Mở bảng lương");
        window.location = "/Payroll/Index";
    }

    else if (
        command.includes("xem công việc") ||
        command === "công việc" ||
        command === "mở công việc"
    ) {
        speak("Mở trang công việc");
        window.location = "/Tasks/Index";
    }

    else if (
        command.includes("mở lịch làm việc") ||
        command === "lịch" ||
        command === "mở lịch"
    ) {
        speak("Mở lịch làm việc");
        window.location = "/Calendar/Index";
    }

    else if (
        command.includes("xem thông báo") ||
        command.includes("mở thông báo")
    ) {
        speak("Mở thông báo");
        window.location = "/ThongBao/Index";
    }

    else if (
        command.includes("mở báo cáo chấm công") ||
        command.includes("xem báo cáo chấm công") ||
        command.includes("báo cáo chấm công")
    ) {
        speak("Mở báo cáo chấm công");
        window.location = "/Attendance/DailyReport";
    }

    else if (
        command.includes("chấm công") &&
        !command.includes("lịch sử") &&
        !command.includes("báo cáo")
    ) {
        speak("Mở trang chấm công");
        window.location = "/Attendance/Index";
    }

    else if (command.includes("xem lịch sử chấm công")) {
        speak("Mở lịch sử chấm công");
        window.location = "/Attendance/History";
    }

    else if (command.includes("tạo nhân viên mới")) {
        speak("Đang mở form tạo nhân viên");
        window.location = "/Employees/Create";
    }

    else if (command.includes("tìm nhân viên")) {
        let name = command.replace("tìm nhân viên", "").trim();

        if (!name) {
            speak("Bạn chưa nói tên nhân viên cần tìm");
            return;
        }

        speak("Đang tìm nhân viên " + name);
        window.location = "/Employees/Index?search=" + encodeURIComponent(name);
    }

    else if (
        command.includes("đọc danh sách nhân viên") ||
        command.includes("đọc nhân viên")
    ) {
        readEmployeeList();
    }

    else if (command.includes("tạo công việc mới")) {
        speak("Đang mở form tạo công việc");
        window.location = "/Tasks/Create";
    }

    else if (command.includes("giao việc cho")) {
        let name = command.replace("giao việc cho", "").trim();

        if (!name) {
            speak("Bạn chưa nói tên nhân viên");
            return;
        }

        fetch("/TaskAPI/AssignTask", {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                EmployeeName: name
            })
        })
            .then(res => res.json())
            .then(data => {
                if (data.success) {
                    speak("Đã giao công việc cho " + name);
                } else {
                    speak("Không tìm thấy nhân viên");
                }
            })
            .catch(() => {
                speak("Có lỗi khi giao việc");
            });
    }

    else if (command.includes("xem công việc quá hạn")) {
        speak("Mở danh sách công việc quá hạn");
        window.location = "/Tasks/Overdue";
    }

    else if (
        command.includes("tìm công việc") ||
        command.includes("tìm công việc theo tên")
    ) {
        let keyword = command
            .replace("tìm công việc theo tên", "")
            .replace("tìm công việc", "")
            .trim();

        if (!keyword) {
            speak("Bạn chưa nói tên công việc cần tìm");
            return;
        }

        speak("Đang tìm công việc " + keyword);
        window.location = "/Tasks/Index?search=" + encodeURIComponent(keyword);
    }

    else if (command.includes("check in")) {
        speak("Đang chấm công vào ca");

        fetch("/Attendance/CheckIn")
            .then(() => {
                speak("Chấm công thành công");
            })
            .catch(() => {
                speak("Có lỗi khi chấm công");
            });
    }

    else if (
        command.includes("tan ca") ||
        command.includes("check out")
    ) {
        speak("Đang thực hiện check out");

        fetch("/Attendance/CheckOut")
            .then(() => {
                speak("Đã tan ca");
            })
            .catch(() => {
                speak("Có lỗi khi check out");
            });
    }

    else if (
        command.includes("xuất excel bảng lương") ||
        command.includes("xuất file excel bảng lương") ||
        command.includes("xuất excel lương")
    ) {
        speak("Đang xuất file Excel bảng lương");
        window.location = "/Payroll/ExportExcel";
    }

    else if (command.includes("đọc dashboard")) {
        readDashboard();
    }

    else if (command.includes("đọc bảng lương")) {
        readPayroll();
    }

    else if (command.includes("đọc lương của")) {
        let name = command.replace("đọc lương của", "").trim();

        if (!name) {
            speak("Bạn chưa nói tên nhân viên");
            return;
        }

        readPayrollByName(name);
    }

    else if (
        command.includes("đọc trang hiện tại") ||
        command.includes("đọc trang này")
    ) {
        readCurrentPage();
    }

    else if (command.includes("đăng xuất")) {
        speak("Đang đăng xuất");

        setTimeout(() => {
            window.location = "/Auth/Logout";
        }, 1000);
    }

    else {
        speak("Tôi chưa hiểu lệnh này");
    }
}

/* =========================
   START VOICE ASSISTANT
========================= */
function startAssistant() {
    const SpeechRecognition =
        window.SpeechRecognition || window.webkitSpeechRecognition;

    if (!SpeechRecognition) {
        speak("Trình duyệt không hỗ trợ nhận dạng giọng nói");
        return;
    }

    if (recognition) {
        try {
            recognition.stop();
        } catch (e) {
            console.log("Stop old recognition error:", e);
        }
    }

    recognition = new SpeechRecognition();
    recognition.lang = "vi-VN";
    recognition.continuous = true;
    recognition.interimResults = false;

    recognition.onstart = function () {
        console.log("Voice assistant started");
    };

    recognition.onresult = function (event) {
        let command = event.results[event.results.length - 1][0].transcript;
        processCommand(command);
    };

    recognition.onerror = function (event) {
        console.log("Voice Error:", event.error);
    };

    recognition.onend = function () {
        console.log("Voice assistant ended");

        if (assistantEnabled) {
            try {
                recognition.start();
            } catch (e) {
                console.log("Restart recognition error:", e);
            }
        }
    };

    try {
        recognition.start();
    } catch (e) {
        console.log("Start recognition error:", e);
    }
}

/* =========================
   STOP ASSISTANT
========================= */
function stopAssistant() {
    assistantEnabled = false;

    if (recognition) {
        try {
            recognition.onend = null;
            recognition.stop();
        } catch (e) {
            console.log("Stop assistant error:", e);
        }
    }
}

/* =========================
   READ CURRENT PAGE
========================= */
function readCurrentPage() {
    let title =
        document.querySelector(".fw-semibold") ||
        document.querySelector("h1") ||
        document.querySelector("h2");

    if (title) {
        speak("Bạn đang ở trang " + title.innerText);
    } else {
        speak("Không xác định được tên trang hiện tại");
    }
}

/* =========================
   ĐỌC DỮ LIỆU DASHBOARD
========================= */
function readDashboard() {
    fetch("/Dashboard/VoiceData")
        .then(res => res.json())
        .then(data => {
            let text =
                "Tổng nhân viên là " + data.totalEmployee +
                ". Công việc quá hạn là " + data.overdueTask;

            speak(text);
        })
        .catch(() => {
            speak("Không thể đọc dữ liệu dashboard");
        });
}

/* =========================
   ĐỌC BẢNG LƯƠNG
========================= */
function readPayroll() {
    fetch("/Payroll/VoicePayroll")
        .then(res => res.json())
        .then(data => {
            if (!data || data.length === 0) {
                speak("Không có dữ liệu bảng lương");
                return;
            }

            let text = "Danh sách lương nhân viên. ";

            data.forEach(emp => {
                text += emp.name + " có lương " + emp.salary + " đồng. ";
            });

            speak(text);
        })
        .catch(() => {
            speak("Không thể đọc bảng lương");
        });
}

/* =========================
   ĐỌC LƯƠNG THEO TÊN
========================= */
function readPayrollByName(name) {
    fetch("/Payroll/VoicePayrollByName?name=" + encodeURIComponent(name))
        .then(res => res.json())
        .then(data => {
            if (!data) {
                speak("Không tìm thấy nhân viên");
                return;
            }

            let text = data.name + " có lương " + data.salary + " đồng";
            speak(text);
        })
        .catch(() => {
            speak("Không thể đọc lương của nhân viên này");
        });
}

/* =========================
   ĐỌC DANH SÁCH NHÂN VIÊN
========================= */
function readEmployeeList() {
    fetch("/Employees/VoiceList")
        .then(res => res.json())
        .then(data => {
            if (!data || data.length === 0) {
                speak("Không có dữ liệu nhân viên");
                return;
            }

            let text = "Danh sách nhân viên gồm: ";

            data.forEach((emp, index) => {
                text += emp.hoten || emp.name || ("nhân viên số " + (index + 1));
                if (index < data.length - 1) {
                    text += ", ";
                }
            });

            speak(text);
        })
        .catch(() => {
            speak("Không thể đọc danh sách nhân viên");
        });
}

/* =========================
   TOGGLE ACCESSIBILITY
========================= */
document.addEventListener("DOMContentLoaded", function () {
    const toggle = document.getElementById("voiceToggle");

    console.log("voiceToggle =", toggle);

    if (!toggle) return;

    const savedState = localStorage.getItem("voiceAssistant");
    console.log("voiceAssistant savedState =", savedState);

    if (savedState === "on") {
        toggle.checked = true;
        assistantEnabled = true;
        startAssistant();

        setTimeout(function () {
            readCurrentPage();
        }, 800);
    }

    toggle.addEventListener("change", function () {
        assistantEnabled = this.checked;

        if (assistantEnabled) {
            localStorage.setItem("voiceAssistant", "on");
            speak("Đã bật trợ lý giọng nói");
            startAssistant();

            setTimeout(function () {
                readCurrentPage();
            }, 800);
        } else {
            localStorage.setItem("voiceAssistant", "off");
            speak("Đã tắt trợ lý giọng nói");
            stopAssistant();
        }
    });
});