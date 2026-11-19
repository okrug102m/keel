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

        // Признак успеха, а не тишина: quota, приватный режим и страница без localStorage отвечают false,
        // и приложение может сказать пользователю, что значение не сохранено.
        export function setItem(key, value) {
            const store = storage();

            if (!store) {
                return false;
            }

            try {
                store.setItem(storagePrefix + key, value);
                return true;
            } catch {
                return false;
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

        // Секреты: AES-GCM ключом WebCrypto. Ключ неизвлекаемый и живёт в IndexedDB браузера, поэтому копия
        // localStorage без профиля браузера не открывает ни одного значения. Это защита от копии хранилища,
        // а не от скрипта того же origin: страница, владеющая ключом, расшифровывает своё.
        const secretDatabase = "keel-secrets";
        const secretStore = "keys";
        const secretRecord = "master";
        const secretIvLength = 12;

        let secretKeyPromise = null;

        const secretEncoder = new TextEncoder();
        const secretDecoder = new TextDecoder();

        function openSecretDatabase() {
            return new Promise((resolve) => {
                try {
                    const request = globalThis.indexedDB?.open(secretDatabase, 1);

                    if (!request) {
                        resolve(null);
                        return;
                    }

                    request.onupgradeneeded = () => {
                        try {
                            request.result.createObjectStore(secretStore);
                        } catch {
                        }
                    };
                    request.onerror = () => resolve(null);
                    request.onsuccess = () => resolve(request.result);
                } catch {
                    resolve(null);
                }
            });
        }

        function readSecretKey(database) {
            return new Promise((resolve) => {
                try {
                    const request = database
                        .transaction(secretStore, "readonly")
                        .objectStore(secretStore)
                        .get(secretRecord);

                    request.onsuccess = () => resolve(request.result ?? null);
                    request.onerror = () => resolve(null);
                } catch {
                    resolve(null);
                }
            });
        }

        function writeSecretKey(database, key) {
            return new Promise((resolve) => {
                try {
                    const request = database
                        .transaction(secretStore, "readwrite")
                        .objectStore(secretStore)
                        .put(key, secretRecord);

                    request.onsuccess = () => resolve(true);
                    request.onerror = () => resolve(false);
                } catch {
                    resolve(false);
                }
            });
        }

        function getSecretKey() {
            if (secretKeyPromise) {
                return secretKeyPromise;
            }

            secretKeyPromise = (async () => {
                const subtle = globalThis.crypto?.subtle;

                if (!subtle) {
                    return null;
                }

                const database = await openSecretDatabase();

                if (!database) {
                    return null;
                }

                const stored = await readSecretKey(database);

                if (stored) {
                    return stored;
                }

                const key = await subtle.generateKey(
                    { name: "AES-GCM", length: 256 },
                    false,
                    ["encrypt", "decrypt"]);

                await writeSecretKey(database, key);

                return key;
            })().catch(() => null);

            // Неудача не залипает в кэше: следующая попытка снова спросит браузер.
            secretKeyPromise = secretKeyPromise.then(key => {
                if (!key) {
                    secretKeyPromise = null;
                }

                return key;
            });

            return secretKeyPromise;
        }

        function toBase64(bytes) {
            let binary = "";

            for (const byte of bytes) {
                binary += String.fromCharCode(byte);
            }

            return globalThis.btoa(binary);
        }

        function fromBase64(text) {
            const binary = globalThis.atob(text);
            const bytes = new Uint8Array(binary.length);

            for (let index = 0; index < binary.length; index++) {
                bytes[index] = binary.charCodeAt(index);
            }

            return bytes;
        }

        // crypto.subtle существует только в защищённом контексте: HTTPS или http://localhost. На http:// по адресу
        // сети его нет, encryptSecret тогда возвращает null, и приложение обязано узнать это до записи, а не после.
        export function hasSubtleCrypto() {
            try {
                return globalThis.crypto?.subtle != null;
            } catch {
                return false;
            }
        }

        export async function encryptSecret(key, text) {
            try {
                const master = await getSecretKey();

                if (!master) {
                    return null;
                }

                const iv = globalThis.crypto.getRandomValues(new Uint8Array(secretIvLength));
                const encrypted = await globalThis.crypto.subtle.encrypt(
                    { name: "AES-GCM", iv, additionalData: secretEncoder.encode(key) },
                    master,
                    secretEncoder.encode(text));

                const payload = new Uint8Array(iv.length + encrypted.byteLength);
                payload.set(iv, 0);
                payload.set(new Uint8Array(encrypted), iv.length);

                return toBase64(payload);
            } catch {
                return null;
            }
        }

        export async function decryptSecret(key, payload) {
            try {
                const master = await getSecretKey();

                if (!master) {
                    return null;
                }

                const bytes = fromBase64(payload);

                if (bytes.length <= secretIvLength) {
                    return null;
                }

                const plain = await globalThis.crypto.subtle.decrypt(
                    {
                        name: "AES-GCM",
                        iv: bytes.subarray(0, secretIvLength),
                        additionalData: secretEncoder.encode(key),
                    },
                    master,
                    bytes.subarray(secretIvLength));

                return secretDecoder.decode(plain);
            } catch {
                return null;
            }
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

        // Системный лист «поделиться»: только защищённый контекст и жест пользователя. Статус — строка,
        // чтобы C# не разбирал исключения браузера: "shared", "cancelled" или "declined".
        export async function share(text, title, link, fileName, contentType, bytesBase64) {
            const navigator = globalThis.navigator;

            if (globalThis.isSecureContext !== true
                || !navigator
                || typeof navigator.share !== "function") {
                return "declined";
            }

            const data = {};

            if (text) {
                data.text = text;
            }

            if (title) {
                data.title = title;
            }

            if (link) {
                data.url = link;
            }

            if (fileName && bytesBase64) {
                try {
                    const binary = globalThis.atob(bytesBase64);
                    const bytes = new Uint8Array(binary.length);

                    for (let index = 0; index < binary.length; index++) {
                        bytes[index] = binary.charCodeAt(index);
                    }

                    const file = new File([bytes], fileName, { type: contentType || "application/octet-stream" });

                    if (typeof navigator.canShare !== "function" || !navigator.canShare({ files: [file] })) {
                        return "declined";
                    }

                    data.files = [file];
                } catch {
                    return "declined";
                }
            }

            try {
                await navigator.share(data);

                return "shared";
            } catch (error) {
                return error?.name === "AbortError" ? "cancelled" : "declined";
            }
        }

        // Фото через <input type="file" accept="image/*" capture>: браузер открывает камеру телефона или
        // выбор файла. Пустая строка — отмена; иначе data URL снимка.
        export function takePhoto() {
            return new Promise(resolve => {
                if (typeof globalThis.document === "undefined") {
                    resolve("");
                    return;
                }

                const input = globalThis.document.createElement("input");

                input.type = "file";
                input.accept = "image/*";
                input.capture = "environment";
                input.style.display = "none";

                let settled = false;

                const finish = value => {
                    if (settled) {
                        return;
                    }

                    settled = true;
                    input.remove();
                    resolve(value);
                };

                input.addEventListener("change", () => {
                    const file = input.files?.[0];

                    if (!file) {
                        finish("");
                        return;
                    }

                    const reader = new FileReader();

                    reader.onload = () => finish(typeof reader.result === "string" ? reader.result : "");
                    reader.onerror = () => finish("");
                    reader.readAsDataURL(file);
                });

                input.addEventListener("cancel", () => finish(""));

                globalThis.document.body.appendChild(input);
                input.click();
            });
        }
        """;
}
