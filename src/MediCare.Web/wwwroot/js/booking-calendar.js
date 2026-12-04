
(function () {
    var calendarElement = document.getElementById('mc-calendar');
    if (!calendarElement || typeof FullCalendar === 'undefined') {
        return;
    }

    var slotsUrl = calendarElement.getAttribute('data-slots-url');
    var doctorId = calendarElement.getAttribute('data-doctor-id');
    var today = calendarElement.getAttribute('data-today');

    var errorBox = document.getElementById('mc-calendar-error');
    var startInput = document.getElementById('mc-selected-start');
    var continueButton = document.getElementById('mc-continue-button');
    var selectedText = document.getElementById('mc-selected-text');

    function showError(message) {
        errorBox.textContent = message;
        errorBox.hidden = false;
    }

    function hideError() {
        errorBox.hidden = true;
    }

    // Sunday, 06 Dec 2026, 09:30 - 10:00 (Cairo time)
    function formatRange(start, end) {
        var day = start.toLocaleDateString('en-GB', {
            timeZone: 'UTC', weekday: 'long', day: '2-digit', month: 'short', year: 'numeric'
        });
        var timeOptions = { timeZone: 'UTC', hour: '2-digit', minute: '2-digit', hour12: false };
        var from = start.toLocaleTimeString('en-GB', timeOptions);
        var to = end ? end.toLocaleTimeString('en-GB', timeOptions) : '';

        return day + ', ' + from + (to ? ' - ' + to : '') + ' (Cairo time)';
    }

    function slotClasses(startUtc) {
        if (startUtc === startInput.value) {
            return ['mc-slot-event', 'mc-slot-event--selected'];
        }

        return ['mc-slot-event'];
    }

    var calendar = new FullCalendar.Calendar(calendarElement, {
        initialView: 'timeGridWeek',
        initialDate: today,
        timeZone: 'UTC',
        validRange: { start: today },
        allDaySlot: false,
        height: 'auto',
        slotMinTime: '06:00:00',
        slotMaxTime: '23:00:00',
        headerToolbar: {
            left: 'prev,next today',
            center: 'title',
            right: 'timeGridWeek,listWeek'
        },

        events: function (info, successCallback, failureCallback) {
            var url = slotsUrl
                + '?doctorId=' + encodeURIComponent(doctorId)
                + '&start=' + encodeURIComponent(info.startStr)
                + '&end=' + encodeURIComponent(info.endStr);

            // X-Requested-With lets the server answer 401/403 with a status code instead of a redirect
            fetch(url, { credentials: 'same-origin', headers: { 'X-Requested-With': 'XMLHttpRequest' } })
                .then(function (response) {
                    if (!response.ok) {
                        return response.json().catch(function () { return {}; }).then(function (body) {
                            throw new Error(body.message || 'The free times could not be loaded.');
                        });
                    }

                    return response.json();
                })
                .then(function (events) {
                    hideError();
                    successCallback(events);
                })
                .catch(function (error) {
                    showError(error.message);
                    failureCallback(error);
                });
        },

        eventClassNames: function (arg) {
            return slotClasses(arg.event.extendedProps.startUtc);
        },

        eventClick: function (info) {
            startInput.value = info.event.extendedProps.startUtc;
            selectedText.textContent = 'Selected: ' + formatRange(info.event.start, info.event.end);
            continueButton.disabled = false;

            // show the new selection on the calendar
            calendar.getEvents().forEach(function (calendarEvent) {
                calendarEvent.setProp('classNames', slotClasses(calendarEvent.extendedProps.startUtc));
            });
        }
    });

    calendar.render();
})();