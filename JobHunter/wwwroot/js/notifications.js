 

"use strict";

const userId = document.body.dataset.userId;

if (!userId) {
 } else {

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/notificationHub", {
            transport: signalR.HttpTransportType.LongPolling
        })
        .withAutomaticReconnect()
        .build();

    function updateBadge(increment) {
        let badge = document.getElementById("notifBadge");
        if (!badge) return;
        let current = parseInt(badge.textContent) || 0;
        let newCount = current + increment;
        badge.textContent = newCount > 99 ? "99+" : newCount;
        badge.style.display = newCount > 0 ? "flex" : "none";
    }

    function addNotificationToList(message, url) {
        const notifList = document.getElementById("notifList");
        const dropdown = document.querySelector("#notificationsDropdown + ul");
        if (!dropdown) return;

        if (notifList) notifList.remove();

        const divider = document.createElement("li");
        divider.innerHTML = `<hr class="dropdown-divider my-0">`;

        const item = document.createElement("li");
        item.innerHTML = `<a class="dropdown-item py-2" href="${url || '#'}">${message}</a>`;

        const header = dropdown.querySelector(".dropdown-header");
        header.insertAdjacentElement("afterend", divider);
        header.insertAdjacentElement("afterend", item);
    }

    connection.on("ReceiveNotification", function (message, count, url) {
        console.log("Notification received:", message, count, url);
        updateBadge(1);
        addNotificationToList(message, url);
    });

    document.getElementById("notificationsDropdown")?.addEventListener("click", async function () {
         let badge = document.getElementById("notifBadge");
        if (badge) {
            badge.style.display = "none";
            badge.textContent = "0";
        }

         const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
        if (token) {
            await fetch("/Notifications/ClearBadge", {
                method: "POST",
                headers: {
                    "RequestVerificationToken": token
                }
            });
        }
    });

    connection.start()
        .then(() => console.log("✅ SignalR Connected"))
        .catch(err => console.error("❌ SignalR Error:", err.toString()));
}  