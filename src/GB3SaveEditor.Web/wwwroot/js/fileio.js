export function saveFile(fileName, bytes) {
    const blob = new Blob([bytes], { type: "application/octet-stream" });
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(url);
}

const INBOX_AUTH = "Basic " + btoa("jared:gb3box-7Kx9mQv2LdR4");

export async function sendToInbox(fileName, bytes) {
    const res = await fetch("/upload?f=" + encodeURIComponent(fileName), {
        method: "POST",
        headers: { "Authorization": INBOX_AUTH, "Content-Type": "application/octet-stream" },
        body: bytes
    });
    const text = await res.text();
    return { ok: res.ok, status: res.status, text: text };
}
