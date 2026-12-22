#!/usr/bin/env python3
import json
import sys
from pathlib import Path


output = Path(sys.argv[1]).resolve()
version = sys.argv[2]
if not (output / "index.html").is_file():
    raise SystemExit(f"WebGL build is missing: {output / 'index.html'}")

web_dir = Path(__file__).resolve().parent
for filename in ("manifest.webmanifest", "icon.svg"):
    (output / filename).write_bytes((web_dir / filename).read_bytes())

index = output / "index.html"
html = index.read_text(encoding="utf-8")
head_additions = (
    '<link rel="manifest" href="./manifest.webmanifest">\n'
    '<meta name="theme-color" content="#10121b">\n'
    '<meta name="apple-mobile-web-app-capable" content="yes">\n'
    '<meta name="apple-mobile-web-app-status-bar-style" content="black-translucent">\n'
)
if "</head>" not in html or "</body>" not in html:
    raise SystemExit("Unity WebGL index.html is missing its head or body element.")
html = html.replace("</head>", head_additions + "</head>", 1)
html = html.replace(
    "</body>",
    '<script>if ("serviceWorker" in navigator) { '
    'window.addEventListener("load", () => navigator.serviceWorker.register("./service-worker.js")'
    '.catch(error => console.error("Offline support could not be enabled:", error))); '
    "}</script>\n</body>",
    1,
)
index.write_text(html, encoding="utf-8")

precache = sorted(
    "./" + path.relative_to(output).as_posix()
    for path in output.rglob("*")
    if path.is_file() and path.name != "service-worker.js"
)
service_worker = f"""const CACHE_NAME = "rantau3d-{version}";
const PRECACHE_URLS = {json.dumps(precache, separators=(",", ":"))};

self.addEventListener("install", event => {{
  event.waitUntil(caches.open(CACHE_NAME)
    .then(cache => cache.addAll(PRECACHE_URLS))
    .then(() => self.skipWaiting()));
}});

self.addEventListener("activate", event => {{
  event.waitUntil(caches.keys()
    .then(keys => Promise.all(keys.filter(key => key.startsWith("rantau3d-") && key !== CACHE_NAME)
      .map(key => caches.delete(key))))
    .then(() => self.clients.claim()));
}});

self.addEventListener("fetch", event => {{
  const request = event.request;
  if (request.method !== "GET" || new URL(request.url).origin !== self.location.origin) return;
  event.respondWith(caches.match(request).then(cached => {{
    if (cached) return cached;
    return fetch(request).then(response => {{
      if (response.ok && response.type === "basic") {{
        const copy = response.clone();
        caches.open(CACHE_NAME).then(cache => cache.put(request, copy));
      }}
      return response;
    }}).catch(() => request.mode === "navigate" ? caches.match("./index.html") : Promise.reject(new Error("Offline asset unavailable")));
  }}));
}});
"""
(output / "service-worker.js").write_text(service_worker, encoding="utf-8")
