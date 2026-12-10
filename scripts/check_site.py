#!/usr/bin/env python3
"""Check every page in wwwroot over HTTP against a running site.

Usage: scripts/check_site.py <base-url> [webroot]

<base-url> is the site root and must end in "/", for example http://localhost:8080/ or
https://islo-trial-terry.github.io/SimpleWebApp/. Every wwwroot/**/*.html page is found on
disk and requested at its extensionless URL (index.html at its folder URL). For each page:

- the page returns HTTP 200 text/html;
- it links exactly one stylesheet, which resolves (relative to the page URL) to
  <base-url>css/site.css and is served as text/css;
- it has the shared header and footer, and every nav link resolves inside <base-url>
  and returns HTTP 200;
- the same URL with a trailing "/" does not return a page, because the page's relative
  links would resolve to the wrong folder there.

Exits non-zero, listing every failure. Uses only the standard library.
"""

import re
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

RETRIES = 6
RETRY_DELAY = 5


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *args, **kwargs):
        return None


OPENER = urllib.request.build_opener(NoRedirect)


def fetch(url):
    """Return (status, content type, body). Retries network errors and 5xx."""
    for attempt in range(RETRIES):
        try:
            with OPENER.open(url, timeout=30) as resp:
                return resp.status, resp.headers.get_content_type(), resp.read().decode("utf-8", "replace")
        except urllib.error.HTTPError as err:
            if err.code < 500:
                return err.code, err.headers.get_content_type(), ""
        except (urllib.error.URLError, TimeoutError, ConnectionError):
            pass
        if attempt < RETRIES - 1:
            time.sleep(RETRY_DELAY)
    return 0, "", ""


def routes(webroot):
    for file in sorted(webroot.rglob("*.html")):
        rel = file.relative_to(webroot).as_posix()
        if rel == "index.html":
            yield rel, ""
        elif rel.endswith("/index.html"):
            yield rel, rel[: -len("index.html")]
        else:
            yield rel, rel[: -len(".html")]


def main():
    if len(sys.argv) not in (2, 3) or not sys.argv[1].endswith("/"):
        print(__doc__, file=sys.stderr)
        return 2
    base = sys.argv[1]
    webroot = Path(sys.argv[2] if len(sys.argv) == 3 else Path(__file__).resolve().parent.parent / "src/SimpleWebApp/wwwroot")
    stylesheet = base + "css/site.css"
    failures = []
    pages = list(routes(webroot))
    if not pages:
        failures.append(f"no pages found in {webroot}")

    status, ctype, css = fetch(stylesheet)
    if status != 200 or ctype != "text/css" or ".site-header" not in css:
        failures.append(f"{stylesheet}: expected 200 text/css with the shared styles, got {status} {ctype}")

    checked_links = {}
    for rel, route in pages:
        url = base + route
        status, ctype, body = fetch(url)
        if status != 200 or ctype != "text/html":
            failures.append(f"{url} ({rel}): expected 200 text/html, got {status} {ctype}")
            continue
        hrefs = re.findall(r'<link rel="stylesheet" href="([^"]+)">', body)
        resolved = [urllib.parse.urljoin(url, h) for h in hrefs]
        if resolved != [stylesheet]:
            failures.append(f"{url}: stylesheet links {hrefs} resolve to {resolved}, expected only {stylesheet}")
        for marker in ('<header class="site-header">', '<nav class="site-nav" aria-label="Main">', '<footer class="site-footer">'):
            if marker not in body:
                failures.append(f"{url}: missing {marker}")
        if "<style" in body or ' style="' in body:
            failures.append(f"{url}: has inline styles")
        nav = re.search(r'<nav class="site-nav"[^>]*>(.*?)</nav>', body, re.S)
        for href in re.findall(r'href="([^"]+)"', nav.group(1) if nav else ""):
            target = urllib.parse.urljoin(url, href)
            if not target.startswith(base):
                failures.append(f"{url}: nav link {href} resolves outside the site to {target}")
                continue
            if target not in checked_links:
                checked_links[target] = fetch(target)[0]
            if checked_links[target] != 200:
                failures.append(f"{url}: nav link {href} -> {target} returned {checked_links[target]}")
        if route and not route.endswith("/"):
            slash_status = fetch(url + "/")[0]
            if slash_status == 200:
                failures.append(f"{url}/: returned 200, but relative links on that URL would point into {route}/")
        print(f"{url} -> 200, stylesheet {resolved[0] if resolved else 'missing'}")

    for failure in failures:
        print(f"::error::{failure}")
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
