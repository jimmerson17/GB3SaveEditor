#!/usr/bin/env python3
"""Tiny inbox server for gb3.thatguyfrom.work: POST /upload?f=NAME saves the
raw request body to /inbox/<UTC-timestamp>_<sanitized-name>."""
import datetime
import os
import re
import urllib.parse
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

INBOX = "/inbox"
MAX_BYTES = 8 * 1024 * 1024


def sanitize(name: str) -> str:
    name = os.path.basename(name).replace("\\", "_")
    name = re.sub(r"[^A-Za-z0-9 .()\[\]-]", "_", name)
    return name[:64] or "SAVEDATA.DAT"


class Handler(BaseHTTPRequestHandler):
    def do_GET(self):
        if self.path == "/health":
            self.send_response(200)
            self.send_header("Content-Type", "text/plain")
            self.end_headers()
            self.wfile.write(b"ok")
        else:
            self.send_response(404)
            self.end_headers()

    def do_POST(self):
        query = urllib.parse.urlparse(self.path).query
        params = urllib.parse.parse_qs(query)
        if not self.path.startswith("/upload"):
            self.send_response(404)
            self.end_headers()
            return
        length = int(self.headers.get("Content-Length") or 0)
        if length <= 0 or length > MAX_BYTES:
            self.send_response(413 if length > MAX_BYTES else 400)
            self.end_headers()
            self.wfile.write(b"bad content length")
            return
        body = self.rfile.read(length)
        name = sanitize(params.get("f", ["SAVEDATA.DAT"])[0])
        ts = datetime.datetime.now(datetime.UTC).strftime("%Y%m%d-%H%M%S")
        os.makedirs(INBOX, exist_ok=True)
        path = os.path.join(INBOX, f"{ts}_{name}")
        with open(path, "wb") as fh:
            fh.write(body)
        self.send_response(200)
        self.send_header("Content-Type", "text/plain")
        self.end_headers()
        self.wfile.write(path.encode())

    def log_message(self, format, *args):  # noqa: A002 (matches BaseHTTPRequestHandler signature)
        print("upload: " + (format % args), flush=True)


if __name__ == "__main__":
    ThreadingHTTPServer(("0.0.0.0", 80), Handler).serve_forever()
