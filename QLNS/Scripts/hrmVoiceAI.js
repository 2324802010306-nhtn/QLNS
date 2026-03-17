/* ================================
   HRM VOICE AI ASSISTANT
   ================================ */

let recognition;


/* ================================
   START VOICE AI
   ================================ */

function startVoiceAI() {

    if (!('webkitSpeechRecognition' in window)) {

        alert("Trình duyệt không hỗ trợ voice recognition");
        return;

    }

    recognition = new webkitSpeechRecognition();

    recognition.lang = "vi-VN";
    recognition.continuous = true;
    recognition.interimResults = false;

    recognition.onresult = function (event) {

        let command =
            event.results[event.results.length - 1][0]
                .transcript.toLowerCase().trim();

        console.log("Voice:", command);

        processAICommand(command);

    };

    recognition.onerror = function (e) {

        console.log("Voice error:", e);

    };

    recognition.start();

}


/* ================================
   TEXT TO SPEECH
   ================================ */

function speak(text) {

    let speech = new SpeechSynthesisUtterance(text);

    speech.lang = "vi-VN";
    speech.rate = 1;

    speechSynthesis.cancel();
    speechSynthesis.speak(speech);

}



/* ================================
   INTENT DETECTION
   ================================ */

function understand(command) {

    command = command.toLowerCase();

    /* ===== EMPLOYEE ===== */

    if (command.includes("đọc danh sách nhân viên"))
        return { intent: "EMPLOYEE_LIST" };

    if (command.includes("bao nhiêu nhân viên"))
        return { intent: "EMPLOYEE_COUNT" };

    if (command.includes("tìm nhân viên"))
        return {
            intent: "FIND_EMPLOYEE",
            name: command.replace("tìm nhân viên", "").trim()
        };


    /* ===== PAYROLL ===== */

    if (command.includes("đọc bảng lương"))
        return { intent: "PAYROLL_LIST" };

    if (command.includes("lương của"))
        return {
            intent: "PAYROLL_BY_NAME",
            name: command.replace("lương của", "").trim()
        };

    if (command.includes("lương cao nhất"))
        return { intent: "HIGHEST_SALARY" };

    if (command.includes("lương thấp nhất"))
        return { intent: "LOWEST_SALARY" };

    if (command.includes("tổng quỹ lương"))
        return { intent: "TOTAL_PAYROLL" };

    if (command.includes("lương trung bình"))
        return { intent: "AVG_SALARY" };


    /* ===== ATTENDANCE ===== */

    if (command.includes("đi làm chưa"))
        return {
            intent: "CHECK_ATTENDANCE",
            name: command.replace("đi làm chưa", "").trim()
        };

    if (command.includes("sớm hay muộn"))
        return {
            intent: "CHECK_LATE",
            name: command.replace("sớm hay muộn", "").trim()
        };

    if (command.includes("ai đi làm muộn"))
        return { intent: "LATE_EMPLOYEES" };

    if (command.includes("bao nhiêu người đi làm"))
        return { intent: "ATTENDANCE_COUNT" };

    if (command.includes("ai chưa chấm công"))
        return { intent: "NOT_CHECKED_IN" };


    /* ===== TASK ===== */

    if (command.includes("công việc của"))
        return {
            intent: "TASK_BY_NAME",
            name: command.replace("công việc của", "").trim()
        };

    if (command.includes("bao nhiêu công việc hôm nay"))
        return { intent: "TODAY_TASK_COUNT" };

    if (command.includes("công việc quá hạn"))
        return { intent: "OVERDUE_TASK" };

    if (command.includes("nhiều công việc nhất"))
        return { intent: "MOST_TASK_EMPLOYEE" };


    /* ===== DASHBOARD ===== */

    if (command.includes("đọc báo cáo"))
        return { intent: "DASHBOARD_REPORT" };

    if (command.includes("nhân viên xuất sắc"))
        return { intent: "BEST_EMPLOYEE" };


    return { intent: "UNKNOWN" };

}



/* ================================
   PROCESS COMMAND
   ================================ */

function processAICommand(command) {

    let result = understand(command);

    switch (result.intent) {


        /* ===== EMPLOYEE ===== */

        case "EMPLOYEE_LIST":

            fetch("/Employees/VoiceEmployees")
                .then(r => r.json())
                .then(data => {

                    let text = "Danh sách nhân viên. ";

                    data.forEach(e => {

                        text += e.name + ". ";

                    });

                    speak(text);

                });

            break;


        case "EMPLOYEE_COUNT":

            fetch("/Employees/VoiceEmployeeCount")
                .then(r => r.json())
                .then(d => {

                    speak("Công ty có " + d.count + " nhân viên");

                });

            break;



        /* ===== PAYROLL ===== */

        case "PAYROLL_LIST":

            fetch("/Payroll/VoicePayroll")
                .then(r => r.json())
                .then(data => {

                    let text = "Danh sách lương nhân viên. ";

                    data.forEach(e => {

                        text += e.name + " lương " + e.luongCoBan + ". ";

                    });

                    speak(text);

                });

            break;



        case "PAYROLL_BY_NAME":

            fetch("/Payroll/VoicePayrollByName?name=" + result.name)
                .then(r => r.json())
                .then(d => {

                    if (!d) {

                        speak("Không tìm thấy nhân viên");
                        return;

                    }

                    speak(d.name + " có lương " + d.salary);

                });

            break;



        case "HIGHEST_SALARY":

            fetch("/Payroll/HighestSalary")
                .then(r => r.json())
                .then(d => {

                    speak(d.name + " có lương cao nhất " + d.salary);

                });

            break;



        case "LOWEST_SALARY":

            fetch("/Payroll/LowestSalary")
                .then(r => r.json())
                .then(d => {

                    speak(d.name + " có lương thấp nhất " + d.salary);

                });

            break;



        /* ===== ATTENDANCE ===== */

        case "CHECK_ATTENDANCE":

            fetch("/Attendance/CheckAttendance?name=" + result.name)
                .then(r => r.json())
                .then(d => {

                    if (d.message)
                        speak(d.message);
                    else
                        speak(d.name + " đi làm lúc " + d.checkin);

                });

            break;



        case "CHECK_LATE":

            fetch("/Attendance/CheckLate?name=" + result.name)
                .then(r => r.json())
                .then(d => {

                    speak(d.name + " " + d.status);

                });

            break;



        case "ATTENDANCE_COUNT":

            fetch("/Attendance/TodayCount")
                .then(r => r.json())
                .then(d => {

                    speak("Hôm nay có " + d.count + " người đi làm");

                });

            break;



        case "NOT_CHECKED_IN":

            fetch("/Attendance/NotCheckedIn")
                .then(r => r.json())
                .then(d => {

                    let text = "Nhân viên chưa chấm công gồm ";

                    d.forEach(e => {

                        text += e.name + " ";

                    });

                    speak(text);

                });

            break;



        /* ===== TASK ===== */

        case "TASK_BY_NAME":

            fetch("/Tasks/VoiceTask?name=" + result.name)
                .then(r => r.json())
                .then(d => {

                    speak(result.name + " có " + d.count + " công việc");

                });

            break;



        case "TODAY_TASK_COUNT":

            fetch("/Tasks/TodayTaskCount")
                .then(r => r.json())
                .then(d => {

                    speak("Hôm nay có " + d.count + " công việc");

                });

            break;



        case "OVERDUE_TASK":

            fetch("/Tasks/OverdueTask")
                .then(r => r.json())
                .then(d => {

                    speak("Có " + d.count + " công việc quá hạn");

                });

            break;



        /* ===== DASHBOARD ===== */

        case "DASHBOARD_REPORT":

            fetch("/Dashboard/VoiceData")
                .then(r => r.json())
                .then(d => {

                    let text =
                        "Tổng nhân viên " + d.totalEmployee +
                        ". Công việc quá hạn " + d.overdueTask;

                    speak(text);

                });

            break;



        default:

            speak("Tôi chưa hiểu câu hỏi");

    }

}