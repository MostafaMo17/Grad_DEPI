// The bell counter, the toast and the live list.
// This file is loaded only for logged-in users (see _Layout.cshtml). It needs the SignalR client script.
//
// SECURITY: the browser never gets the user's API token.
// To connect to the hub it asks THIS website (/Notifications/HubToken) for a short 5-minute token.
(function () {
    "use strict";

    const bell = document.getElementById("mc-notification-bell");
    if (!bell) {
        return; // not logged in
    }

    const badge = document.getElementById("mc-notification-count");
    const toastContainer = document.getElementById("mc-toast-container");
    const notificationPage = document.querySelector(".mc-notifications-page");
    let unreadCount = 0;

    function goToLogin() {
        window.location.href = "/Account/Login?expired=true";
    }

    // The header tells the server this is a JavaScript request: it answers 401 with a status code instead of a redirect page.
    async function getJson(url) {
        const response = await fetch(url, { headers: { "X-Requested-With": "XMLHttpRequest" } });

        if (response.status === 401) {
            goToLogin();
            return null;
        }

        if (!response.ok) {
            return null;
        }

        return await response.json();
    }

    //  The bell 

    function showCount() {
        if (!badge) {
            return;
        }

        badge.textContent = unreadCount;
        badge.hidden = unreadCount <= 0;
    }

    function updateUnreadCounters() {
        const total = document.getElementById("mc-notification-unread-total");
        const tab = document.getElementById("mc-notification-unread-tab");
        if (total) total.textContent = String(unreadCount);
        if (tab) tab.textContent = String(unreadCount);
    }

    async function loadUnreadCount() {
        const data = await getJson("/Notifications/UnreadCount");
        if (data) {
            unreadCount = data.count;
            showCount();
            updateUnreadCounters();
        }
    }

    //  Showing a new notification 

    function formatTime(utcText) {
        return new Date(utcText).toLocaleString("en-GB", { timeZone: "Africa/Cairo" });
    }

    function linkLabel(type) {
        switch (type) {
            case "DoctorApplication":
                return "Review application";
            case "AppointmentConfirmed":
            case "AppointmentRescheduled":
            case "AppointmentReminder":
                return "View appointment";
            case "PrescriptionIssued":
                return "View prescription";
            default:
                return "Open";
        }
    }

    function showToast(notification) {
        if (!toastContainer) {
            return;
        }

        const toast = document.createElement("div");
        toast.className = "mc-toast";

        const title = document.createElement("strong");
        title.textContent = notification.title;

        const message = document.createElement("span");
        message.textContent = " " + notification.message;

        toast.appendChild(title);
        toast.appendChild(message);
        toastContainer.appendChild(toast);

        setTimeout(function () { toast.remove(); }, 6000);
    }

    // If the notifications page is open, add the new notification at the top of the list.
    // (textContent is used so the text can never be treated as HTML.)
    function addToList(notification) {
        const list = document.getElementById("mc-notification-list");
        if (!list) {
            return;
        }
        if (list.querySelector('[data-id="' + notification.notificationId + '"]')) {
            return;
        }

        const empty = document.getElementById("mc-notification-empty");
        if (empty) {
            empty.remove();
        }

        list.hidden = false;
        const listHeading = document.getElementById("mc-notification-list-heading");
        if (listHeading) {
            listHeading.hidden = false;
        }

        const filterCount = document.getElementById("mc-notification-filter-count");
        const filterLabel = document.getElementById("mc-notification-filter-label");
        const allCount = document.getElementById("mc-notification-all-count");
        const unreadTab = document.getElementById("mc-notification-unread-tab");
        if (notificationPage) {
            const allValue = Number(allCount?.textContent || 0) + 1;
            if (allCount) allCount.textContent = String(allValue);
            if (unreadTab) unreadTab.textContent = String(Number(unreadTab.textContent || 0) + 1);

            const currentValue = Number(filterCount?.textContent || 0) + 1;
            if (filterCount) filterCount.textContent = String(currentValue);
            if (filterLabel) filterLabel.textContent = currentValue + (currentValue === 1 ? " notification" : " notifications");

            // The page may have started with zero unread, so the server hid this form.
            const markAll = document.getElementById("mc-notification-mark-all");
            if (markAll) markAll.hidden = false;
        }

        const item = document.createElement("li");
        item.className = "mc-notification mc-notification--unread";
        item.dataset.id = notification.notificationId;
        item.dataset.read = "false";

        const icon = document.createElement("span");
        icon.className = "mc-notification-icon";
        icon.setAttribute("aria-hidden", "true");
        icon.textContent = notification.type === "AppointmentConfirmed" || notification.type === "DoctorApproved" ? "✓"
            : notification.type === "AppointmentRejected" || notification.type === "DoctorRejected" || notification.type === "AppointmentCancelled" ? "!"
                : notification.type === "AppointmentReminder" ? "◷"
                    : notification.type === "AppointmentRescheduled" ? "↻"
                        : notification.type === "PrescriptionIssued" ? "+"
                            : notification.type === "DoctorApplication" ? "✚" : "•";

        const content = document.createElement("div");
        content.className = "mc-notification-content";

        const titleRow = document.createElement("div");
        titleRow.className = "mc-notification-title-row";

        const title = document.createElement("strong");
        title.className = "mc-notification-title";
        title.textContent = notification.title;

        const unreadLabel = document.createElement("span");
        unreadLabel.className = "mc-notification-unread-label";
        const unreadDot = document.createElement("span");
        unreadDot.setAttribute("aria-hidden", "true");
        unreadLabel.append(unreadDot, document.createTextNode(" New"));
        titleRow.append(title, unreadLabel);

        const message = document.createElement("span");
        message.className = "mc-notification-message";
        message.textContent = notification.message;

        const time = document.createElement("time");
        time.className = "mc-notification-time";
        time.dateTime = notification.createdAtUtc;
        time.append(document.createTextNode(formatTime(notification.createdAtUtc) + " "));
        const zone = document.createElement("span");
        zone.textContent = "· Cairo time";
        time.appendChild(zone);

        content.append(titleRow, message);

        if (notification.link) {
            const link = document.createElement("a");
            link.className = "mc-notification-link";
            link.href = notification.link;
            link.textContent = linkLabel(notification.type);
            content.appendChild(link);
        }

        content.appendChild(time);

        const form = document.createElement("form");
        form.className = "mc-notification-form";
        form.action = "/Notifications/MarkRead";
        form.method = "post";
        const token = document.querySelector("#mc-notification-token input[name='__RequestVerificationToken']")
            || document.querySelector(".mc-notification-form input[name='__RequestVerificationToken']");
        const values = {
            __RequestVerificationToken: token?.value || "",
            id: notification.notificationId,
            unreadOnly: notificationPage?.dataset.notificationUnreadOnly || "false",
            page: notificationPage?.dataset.notificationPage || "1"
        };
        Object.keys(values).forEach(function (name) {
            const input = document.createElement("input");
            input.type = "hidden";
            input.name = name;
            input.value = String(values[name]);
            form.appendChild(input);
        });
        const markRead = document.createElement("button");
        markRead.type = "submit";
        markRead.className = "mc-notification-read";
        markRead.setAttribute("aria-label", "Mark " + notification.title + " as read");
        markRead.title = "Mark as read";
        markRead.append(document.createTextNode("Mark as read "));
        const check = document.createElement("span");
        check.setAttribute("aria-hidden", "true");
        check.textContent = "✓";
        markRead.appendChild(check);
        form.appendChild(markRead);

        item.append(icon, content, form);
        list.prepend(item);
    }

    // Opening the linked page also clears the unread state. If the request fails,
    // the user still navigates, and the notification can be marked read later.
    document.addEventListener("click", function (event) {
        const link = event.target instanceof Element
            ? event.target.closest(".mc-notification-link")
            : null;
        if (!link) {
            return;
        }

        const item = link.closest(".mc-notification");
        const form = item ? item.querySelector(".mc-notification-form") : null;
        if (!form) {
            return; // already read: normal link navigation
        }

        event.preventDefault();
        const body = new URLSearchParams(new FormData(form));
        const navigate = function () {
            window.location.href = link.href;
        };

        fetch(form.action, {
            method: "POST",
            headers: { "X-Requested-With": "XMLHttpRequest" },
            body: body
        }).then(navigate, navigate);
    });

    //  The live connection 

    const RETRY_DELAY_MS = 5000;
    const POLL_INTERVAL_MS = 30000;
    let connection = null;

    function isConnected() {
        return connection !== null
            && typeof signalR !== "undefined"
            && connection.state === signalR.HubConnectionState.Connected;
    }

    // After a reconnect we may have missed notifications. Reloading the page is the
    // simplest way to bring the server-rendered list, counts and pager back in sync.
    function refreshAfterReconnect() {
        if (notificationPage) {
            window.location.reload();
            return;
        }

        loadUnreadCount();
    }

    async function connectWithRetry() {
        if (!connection || connection.state !== signalR.HubConnectionState.Disconnected) {
            return;
        }

        try {
            await connection.start();
            console.info("Notifications: connected.");
        } catch (error) {
            // The API may be starting or down: keep trying forever.
            console.warn("Notifications: could not connect, retrying in 5 seconds.");
            setTimeout(connectWithRetry, RETRY_DELAY_MS);
        }
    }

    function startConnection() {
        if (typeof signalR === "undefined") {
            console.warn("Notifications: the SignalR script did not load.");
            return;
        }

        const hubUrl = document.body.dataset.hubUrl;
        if (!hubUrl) {
            console.warn("Notifications: the hub URL is not configured on this page.");
            return;
        }

        connection = new signalR.HubConnectionBuilder()
            .withUrl(hubUrl, {
                // Called on every connect and every reconnect, so an expired token is never reused.
                accessTokenFactory: async function () {
                    const data = await getJson("/Notifications/HubToken");
                    return data ? data.token : "";
                }
            })
            .withAutomaticReconnect({
                // The default policy gives up after four attempts. Always retry so a long
                // API or network outage recovers without a manual page refresh.
                nextRetryDelayInMilliseconds: function () {
                    return RETRY_DELAY_MS;
                }
            })
            .build();

        // The server calls this method when a notification arrives for this user.
        connection.on("ReceiveNotification", function (notification) {
            unreadCount += 1;
            showCount();
            updateUnreadCounters();
            showToast(notification);
            addToList(notification);
        });

        connection.onreconnecting(function () {
            console.info("Notifications: connection lost, reconnecting...");
        });

        connection.onreconnected(function () {
            console.info("Notifications: reconnected.");
            refreshAfterReconnect();
        });

        // onclose also runs if the connection is stopped outside the reconnect loop.
        connection.onclose(function () {
            console.warn("Notifications: connection closed, retrying in 5 seconds.");
            setTimeout(connectWithRetry, RETRY_DELAY_MS);
        });

        connectWithRetry();
    }

    // Polling is a fallback for networks that block WebSockets and while SignalR is disconnected.
    setInterval(function () {
        if (!isConnected()) {
            loadUnreadCount();
        }
    }, POLL_INTERVAL_MS);

    loadUnreadCount();
    startConnection();
})();
