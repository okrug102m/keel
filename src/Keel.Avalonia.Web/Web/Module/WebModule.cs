namespace Keel.Web.Module;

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

        // A success flag rather than silence: a quota, a private window and a page without localStorage
        // answer false, and the application can tell the user the value was not saved.
        export function setItem(key, value) {
            const store = storage();

            if (!store) {
                return false;
            }

            try {
                store.setItem(storagePrefix + key, value);
                return true;
            } catch {
                // A full or read-only store rejects the write; the caller sees the same false as no storage.
                return false;
            }
        }

        export function removeItem(key) {
            try {
                storage()?.removeItem(storagePrefix + key);
            } catch {
                // The store can be revoked after the page loaded; removing a key is best effort.
            }
        }

        // Only application keys: entries of other scripts on the same page carry no Keel prefix.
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
                // A store that throws mid-enumeration still returns the keys seen so far.
            }

            return JSON.stringify(result);
        }

        // Secrets: AES-GCM with a WebCrypto key. The key is non-extractable and lives in the browser's
        // IndexedDB, so a copy of localStorage without the browser profile opens no value. This protects
        // against a copied store, not against a script of the same origin: a page holding the key decrypts its own.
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
                            // The store already exists when a second tab opens the same database version.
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

            // A failure is not cached: the next attempt asks the browser again.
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

        // crypto.subtle exists only in a secure context: HTTPS or http://localhost. On a plain http:// address
        // it is absent, encryptSecret answers null, and the application must learn that before a write.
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

        // The browser back button: while the application is open, every history entry stays within the page,
        // and a history step goes to the Keel chain — overlay, nested stack, root stack.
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
                    // A sandboxed frame can deny pushState; the handler still works with plain history.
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
                    // A broken handler must not trap the user in the app; fall through to browser history.
                }

                if (handled) {
                    keep();
                    return;
                }

                // There is nothing to close: let the browser leave the page as it would without the application.
                leaving = true;
                globalThis.history.back();

                // A new tab has no previous entry, so history.back() does nothing and no pagehide follows.
                // Reset the guard and restore the sentinel entry; a real navigation unloads the page first.
                globalThis.setTimeout(() => {
                    if (!globalThis.document.hidden) {
                        leaving = false;
                        keep();
                    }
                }, 0);
            });
        }

        let connectivityHandler = null;

        // Network of the page: navigator.onLine and the online/offline events. The browser reports whether it
        // has a network, not whether a particular server is reachable, so a captive portal and a dead
        // backend still count as online.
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
                    // A failing handler must not break the browser event dispatch.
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

        // The permission state before the dialog: the Permissions API answers "granted" | "denied" | "prompt",
        // and a page without it uses Notification.permission with "default" instead of "prompt".
        // An empty string means the page has neither.
        export async function notificationPermissionState() {
            try {
                if ("permissions" in globalThis.navigator) {
                    const status = await globalThis.navigator.permissions.query({ name: "notifications" });

                    if (typeof status?.state === "string") {
                        return status.state;
                    }
                }
            } catch {
                // The Permissions API can be absent or reject the query; fall back to Notification.permission.
            }

            try {
                if ("Notification" in globalThis) {
                    return globalThis.Notification.permission;
                }
            } catch {
                // Notification can be absent entirely; an empty string means "no API".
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
                    // focus() can be denied without user activation; the click still counts as handled.
                }

                try {
                    notificationHandler?.(id, payload ?? "");
                } catch {
                    // An activation handler that throws must not break the notification click.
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

        // The system share sheet: a secure context and a user gesture only. The status is a string so C#
        // does not parse browser exceptions: "shared", "cancelled" or "declined".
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

        // A photo through <input type="file" accept="image/*" capture>: the browser opens the phone camera
        // or a file picker. An empty string is a cancel; otherwise a data URL of the shot.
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
                let cleanup = () => {};

                const finish = value => {
                    if (settled) {
                        return;
                    }

                    settled = true;
                    cleanup();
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

                // Safari and some embedded browsers do not fire "cancel" when the picker closes without a
                // file. Returning to the page is the only signal; give change a short grace period first.
                const onFocus = () => {
                    globalThis.setTimeout(() => {
                        if (!settled && !globalThis.document.hidden) {
                            finish("");
                        }
                    }, 500);
                };

                const onVisibility = () => {
                    if (!globalThis.document.hidden) {
                        onFocus();
                    }
                };

                globalThis.addEventListener("focus", onFocus, { once: true });
                globalThis.document.addEventListener("visibilitychange", onVisibility);

                cleanup = () => {
                    globalThis.removeEventListener("focus", onFocus);
                    globalThis.document.removeEventListener("visibilitychange", onVisibility);
                };

                globalThis.document.body.appendChild(input);
                input.click();
            });
        }
        """;
}
