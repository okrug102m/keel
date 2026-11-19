namespace Keel.Web;

/// <summary>
/// The module of the bridge, compiled into the assembly and imported as a data URL.
/// </summary>
/// <remarks>
/// A file next to the page would be a static web asset, and the build gives every script a hashed name plus an
/// integrity attribute; C# cannot know either, and a relative import is rewritten by the asset map of the page.
/// A data URL is the one address that stays the same in every application, so a web head imports the module
/// without a single line in the boot script and without copying a file into the project. The price is a page
/// policy that forbids <c>data:</c> in <c>script-src</c>; an application with such a policy registers its own
/// bridge instead of using the package.
/// </remarks>
internal static class WebModule
{
    /// <summary>Source of the module of the bridge.</summary>
    internal const string Source = """
        const storagePrefix = "keel:";

        let backHandler = null;
        let notificationHandler = null;

        const notifications = new Map();

        function storage() {
            try {
                return globalThis.localStorage ?? null;
            } catch {
                return null;
            }
        }

        export function getItem(key) {
            try {
                return storage()?.getItem(storagePrefix + key) ?? null;
            } catch {
                return null;
            }
        }

        export function setItem(key, value) {
            try {
                storage()?.setItem(storagePrefix + key, value);
            } catch {
            }
        }

        export function removeItem(key) {
            try {
                storage()?.removeItem(storagePrefix + key);
            } catch {
            }
        }

        // Только ключи приложения: записи других скриптов той же страницы префикса Keel не имеют.
        export function keys() {
            const store = storage();

            if (!store) {
                return "[]";
            }

            const result = [];

            try {
                for (let index = 0; index < store.length; index++) {
                    const key = store.key(index);

                    if (key !== null && key.startsWith(storagePrefix)) {
                        result.push(key.substring(storagePrefix.length));
                    }
                }
            } catch {
            }

            return JSON.stringify(result);
        }

        // Кнопка «назад» браузера: пока приложение открыто, каждая запись истории остаётся в пределах страницы,
        // а шаг по истории отдаётся цепочке Keel — оверлей, вложенный стек, корневой стек.
        export function enableBack(handler) {
            backHandler = handler;

            if (globalThis.__keelBackInstalled) {
                return;
            }

            globalThis.__keelBackInstalled = true;

            const keep = () => {
                try {
                    globalThis.history.pushState({ keel: true }, "");
                } catch {
                }
            };

            keep();

            let leaving = false;

            globalThis.addEventListener("popstate", () => {
                if (leaving) {
                    return;
                }

                let handled = false;

                try {
                    handled = backHandler?.() === true;
                } catch {
                }

                if (handled) {
                    keep();
                    return;
                }

                // Назад закрывать нечего: пусть браузер уходит со страницы, как он сделал бы без приложения.
                leaving = true;
                globalThis.history.back();
            });
        }

        let connectivityHandler = null;

        // Сеть страницы: navigator.onLine и события online/offline. Браузер сообщает, есть ли у него сеть,
        // а не доступен ли конкретный сервер, поэтому captive portal и упавший бэкенд остаются «онлайн».
        export function isOnline() {
            try {
                return globalThis.navigator?.onLine === true;
            } catch {
                return true;
            }
        }

        export function enableConnectivity(handler) {
            connectivityHandler = handler;

            if (globalThis.__keelConnectivityInstalled) {
                return;
            }

            globalThis.__keelConnectivityInstalled = true;

            const report = () => {
                try {
                    connectivityHandler?.(isOnline());
                } catch {
                }
            };

            globalThis.addEventListener("online", report);
            globalThis.addEventListener("offline", report);
        }

        export function disableConnectivity() {
            connectivityHandler = null;
        }

        export function setNotificationHandler(handler) {
            notificationHandler = handler;
        }

        export async function requestNotificationPermission() {
            if (!("Notification" in globalThis)) {
                return false;
            }

            if (globalThis.Notification.permission === "granted") {
                return true;
            }

            if (globalThis.Notification.permission === "denied") {
                return false;
            }

            try {
                return (await globalThis.Notification.requestPermission()) === "granted";
            } catch {
                return false;
            }
        }

        // Состояние разрешения до диалога: Permissions API отвечает "granted" | "denied" | "prompt",
        // а страница без неё — Notification.permission со значением "default" вместо "prompt".
        // Пустая строка — у страницы нет ни того, ни другого.
        export async function notificationPermissionState() {
            try {
                if ("permissions" in globalThis.navigator) {
                    const status = await globalThis.navigator.permissions.query({ name: "notifications" });

                    if (typeof status?.state === "string") {
                        return status.state;
                    }
                }
            } catch {
            }

            try {
                if ("Notification" in globalThis) {
                    return globalThis.Notification.permission;
                }
            } catch {
            }

            return "";
        }

        export function showNotification(id, title, body, payload, silent) {
            if (!("Notification" in globalThis) || globalThis.Notification.permission !== "granted") {
                return;
            }

            notifications.get(id)?.close();

            const options = {};

            if (body) {
                options.body = body;
            }

            if (silent) {
                options.silent = true;
            }

            const notification = new globalThis.Notification(title, options);

            notification.onclick = () => {
                notification.close();
                notifications.delete(id);

                try {
                    globalThis.focus();
                } catch {
                }

                try {
                    notificationHandler?.(id, payload ?? "");
                } catch {
                }
            };

            notifications.set(id, notification);
        }

        export function closeNotification(id) {
            notifications.get(id)?.close();
            notifications.delete(id);
        }

        export function closeAllNotifications() {
            for (const notification of notifications.values()) {
                notification.close();
            }

            notifications.clear();
        }
        """;
}
