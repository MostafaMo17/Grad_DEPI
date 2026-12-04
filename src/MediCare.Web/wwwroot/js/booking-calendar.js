(function () {
    "use strict";

    var calendarElement = document.getElementById("mc-calendar");
    if (!calendarElement) {
        return;
    }

    var errorBox = document.getElementById("mc-calendar-error");
    var loadingIndicator = document.getElementById("mc-calendar-loading");
    var slotOptions = document.getElementById("mc-slot-options");
    var slotHint = document.getElementById("mc-slot-hint");
    var slotCount = document.getElementById("mc-slot-count");
    var startInput = document.getElementById("mc-selected-start");
    var continueButton = document.getElementById("mc-continue-button");
    var selectedText = document.getElementById("mc-selected-text");
    var doctorId = calendarElement.dataset.doctorId;
    var today = calendarElement.dataset.today;
    var selectedDate = today;
    var availableEvents = [];
    var calendar;

    function showError(message) {
        errorBox.textContent = message;
        errorBox.hidden = false;
    }

    function hideError() {
        errorBox.hidden = true;
    }

    function getDateKey(dateText) {
        return (dateText || "").slice(0, 10);
    }

    function formatDate(dateText, options) {
        var date = new Date(dateText + "T12:00:00Z");
        var dateOptions = {
            timeZone: "UTC", weekday: "long", day: "numeric", month: "long", year: "numeric"
        };
        Object.keys(options || {}).forEach(function (key) {
            if (options[key] !== undefined && options[key] !== null) {
                dateOptions[key] = options[key];
            }
        });
        return date.toLocaleDateString("en-GB", dateOptions);
    }

    function formatTime(date) {
        return date.toLocaleTimeString("en-GB", {
            timeZone: "UTC", hour: "2-digit", minute: "2-digit", hour12: false
        });
    }

    function updateDayMarkers() {
        calendarElement.querySelectorAll(".fc-daygrid-day").forEach(function (dayCell) {
            dayCell.classList.remove("mc-has-slots", "mc-selected-day");
        });

        var slotDates = new Set(availableEvents.map(function (event) {
            return getDateKey(event.startStr);
        }));

        slotDates.forEach(function (date) {
            var cell = calendarElement.querySelector('.fc-daygrid-day[data-date="' + date + '"]');
            if (cell) {
                cell.classList.add("mc-has-slots");
            }
        });

        var selectedCell = calendarElement.querySelector('.fc-daygrid-day[data-date="' + selectedDate + '"]');
        if (selectedCell) {
            selectedCell.classList.add("mc-selected-day");
        }
    }

    function clearSelection() {
        startInput.value = "";
        selectedText.textContent = "Choose a date and time to continue.";
        continueButton.disabled = true;
        slotOptions.querySelectorAll(".mc-slot-option").forEach(function (button) {
            button.setAttribute("aria-pressed", "false");
            button.classList.remove("is-selected");
        });
    }

    function selectTime(event, button) {
        startInput.value = event.extendedProps.startUtc;
        selectedText.textContent = formatDate(selectedDate) + " · " + formatTime(event.start)
            + (event.end ? " – " + formatTime(event.end) : "") + " · Cairo time";
        continueButton.disabled = false;
        slotOptions.querySelectorAll(".mc-slot-option").forEach(function (option) {
            var selected = option === button;
            option.setAttribute("aria-pressed", selected ? "true" : "false");
            option.classList.toggle("is-selected", selected);
        });
        updateDayMarkers();
    }

    function renderSlots() {
        if (!slotOptions || !selectedDate) {
            return;
        }

        slotOptions.replaceChildren();
        var daySlots = availableEvents.filter(function (event) {
            return getDateKey(event.startStr) === selectedDate;
        }).sort(function (left, right) {
            return left.start - right.start;
        });

        slotCount.textContent = daySlots.length
            ? daySlots.length + (daySlots.length === 1 ? " time available" : " times available")
            : "No times";

        if (!daySlots.length) {
            slotHint.textContent = "No appointments are open on this date. Choose another highlighted day.";
            slotOptions.hidden = true;
            clearSelection();
            return;
        }

        slotHint.textContent = "Available times for " + formatDate(selectedDate, { weekday: undefined }) + ". Select one to continue.";
        slotOptions.hidden = false;

        daySlots.forEach(function (event) {
            var button = document.createElement("button");
            button.type = "button";
            button.className = "mc-slot-option";
            button.setAttribute("aria-pressed", "false");

            var time = document.createElement("strong");
            time.textContent = formatTime(event.start);
            var duration = document.createElement("span");
            var minutes = event.end ? Math.round((event.end - event.start) / 60000) : 0;
            duration.textContent = minutes ? minutes + " min" : "Available";
            var check = document.createElement("span");
            check.className = "mc-slot-option-check";
            check.setAttribute("aria-hidden", "true");
            check.textContent = "✓";

            button.append(time, duration, check);
            button.addEventListener("click", function () { selectTime(event, button); });
            slotOptions.appendChild(button);
        });
    }

    if (typeof FullCalendar === "undefined") {
        showError("The appointment calendar could not load. Refresh the page and try again.");
        return;
    }

    calendar = new FullCalendar.Calendar(calendarElement, {
        initialView: "dayGridMonth",
        initialDate: today,
        timeZone: "UTC",
        validRange: { start: today },
        fixedWeekCount: false,
        dayMaxEvents: false,
        eventDisplay: "none",
        height: "auto",
        headerToolbar: { left: "prev,next today", center: "title", right: "" },
        dateClick: function (info) {
            if (info.dateStr < today) {
                return;
            }
            selectedDate = getDateKey(info.dateStr);
            clearSelection();
            renderSlots();
            updateDayMarkers();
        },
        dayCellClassNames: function (info) {
            return getDateKey(info.date.toISOString()) === selectedDate ? ["mc-selected-day"] : [];
        },
        events: function (info, successCallback, failureCallback) {
            loadingIndicator.hidden = false;
            calendarElement.setAttribute("aria-busy", "true");
            var url = calendarElement.dataset.slotsUrl
                + "?doctorId=" + encodeURIComponent(doctorId)
                + "&start=" + encodeURIComponent(info.startStr)
                + "&end=" + encodeURIComponent(info.endStr);

            fetch(url, {
                credentials: "same-origin",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            })
                .then(function (response) {
                    if (!response.ok) {
                        return response.json().catch(function () { return {}; }).then(function (body) {
                            throw new Error(body.message || "The available appointments could not be loaded.");
                        });
                    }
                    return response.json();
                })
                .then(function (events) {
                    loadingIndicator.hidden = true;
                    calendarElement.removeAttribute("aria-busy");
                    hideError();
                    successCallback(events);
                })
                .catch(function (error) {
                    loadingIndicator.hidden = true;
                    calendarElement.removeAttribute("aria-busy");
                    showError(error.message);
                    failureCallback(error);
                });
        },
        eventsSet: function (events) {
            availableEvents = events;
            renderSlots();
            updateDayMarkers();
        }
    });

    calendar.render();
})();
