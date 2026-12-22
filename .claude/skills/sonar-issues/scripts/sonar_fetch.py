#!/usr/bin/env python3
"""Turn a SonarCloud issues or coverage URL into a plain work list.

Usage: sonar_fetch.py '<sonarcloud url>'

Reads the public SonarCloud API. Set SONAR_TOKEN for a private project.
"""

import html
import json
import os
import re
import subprocess
import sys
import urllib.parse

API = "https://sonarcloud.io/api"
PAGE_SIZE = 500

# Query parameters the web UI and the issues API share.
ISSUE_FILTERS = (
    "pullRequest", "branch", "issueStatuses", "severities", "types", "rules",
    "impactSeverities", "impactSoftwareQualities", "cleanCodeAttributeCategories",
    "tags", "languages", "resolved", "createdAfter", "sinceLeakPeriod", "inNewCodePeriod",
)


def get(endpoint, **params):
    # curl rather than urllib: python.org builds on macOS ship without root certificates.
    url = f"{API}/{endpoint}?{urllib.parse.urlencode(params)}"
    command = ["curl", "--silent", "--show-error", "--max-time", "60",
               "--write-out", "\n%{http_code}", "--config", "-", url]
    # The token goes in on stdin so it never shows in the process list.
    token = os.environ.get("SONAR_TOKEN")
    config = f'user = "{token}:"\n' if token else ""
    result = subprocess.run(command, input=config, capture_output=True, text=True)
    if result.returncode:
        sys.exit(f"Could not reach SonarCloud: {result.stderr.strip()}")
    body, _, status = result.stdout.rpartition("\n")
    if status != "200":
        sys.exit(f"SonarCloud returned {status} for {url}\n{body[:500]}")
    return json.loads(body)


def paged(endpoint, key, **params):
    page = 1
    while True:
        data = get(endpoint, ps=PAGE_SIZE, p=page, **params)
        yield from data[key]
        total = data.get("paging", {}).get("total", data.get("total", 0))
        if page * PAGE_SIZE >= total:
            return
        page += 1


def path_of(component_key):
    return component_key.split(":", 1)[-1]


def scope_of(query):
    return {k: query[k] for k in ("pullRequest", "branch") if k in query}


def issues(project, query):
    params = {k: query[k] for k in ISSUE_FILTERS if k in query}
    params["componentKeys"] = project
    if "open" in query:  # link to one issue
        params["issues"] = query["open"]
    params.setdefault("resolved", "false")

    found = list(paged("issues/search", "issues", **params))
    print(f"ISSUES: {len(found)}")
    for issue in found:
        print(f"\n{path_of(issue['component'])}:{issue.get('line', '-')}")
        print(f"  {issue['rule']} [{issue.get('severity', '?')}] {issue['message']}")
        for flow in issue.get("flows", []):
            for location in flow.get("locations", []):
                span = location.get("textRange", {})
                print(f"    see {path_of(location['component'])}:"
                      f"{span.get('startLine')}-{span.get('endLine')} {location.get('msg', '')}")


def measure(component, name):
    for item in component.get("measures", []):
        if item["metric"] == name:
            period = item.get("period") or (item.get("periods") or [{}])[0]
            return item.get("value", period.get("value"))
    return None


def coverage(project, query):
    new_code = (
        "pullRequest" in query
        or query.get("metric", "").startswith("new_")
        or "true" in (query.get("sinceLeakPeriod"), query.get("inNewCodePeriod"))
    )
    prefix = "new_" if new_code else ""
    metrics = ",".join(prefix + m for m in ("coverage", "uncovered_lines", "uncovered_conditions"))
    scope = scope_of(query)

    total = get("measures/component", component=project, metricKeys=metrics, **scope)
    print(f"COVERAGE ({'new code' if new_code else 'all code'}): "
          f"{measure(total['component'], prefix + 'coverage')}%")

    root = query.get("selected", project)
    files = list(paged("measures/component_tree", "components", component=root,
                       metricKeys=metrics, strategy="leaves", **scope))
    # A selected single file has no leaves; ask for the file itself.
    if not files and root != project:
        files = [get("measures/component", component=root, metricKeys=metrics, **scope)["component"]]

    gaps = []
    for file in files:
        lines = int(measure(file, prefix + "uncovered_lines") or 0)
        conditions = int(measure(file, prefix + "uncovered_conditions") or 0)
        if lines or conditions:
            gaps.append((lines, conditions, file["key"]))

    print(f"FILES WITH GAPS: {len(gaps)}")
    for lines, conditions, key in sorted(gaps, reverse=True):
        print(f"\n{path_of(key)}  (uncovered lines: {lines}, uncovered conditions: {conditions})")
        for line in get("sources/lines", key=key, **scope)["sources"]:
            if new_code and not line.get("isNew"):
                continue
            missed = line.get("lineHits") == 0
            partial = line.get("coveredConditions", 0) < line.get("conditions", 0)
            if not (missed or partial):
                continue
            code = html.unescape(re.sub(r"<[^>]+>", "", line.get("code", ""))).strip()
            label = "not run" if missed else (
                f"branches {line.get('coveredConditions', 0)}/{line['conditions']}")
            print(f"  {line['line']:>5} [{label}] {code}")


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    url = urllib.parse.urlparse(sys.argv[1])
    if url.hostname not in ("sonarcloud.io", "www.sonarcloud.io"):
        sys.exit("Not a sonarcloud.io URL.")
    query = dict(urllib.parse.parse_qsl(url.query))
    project = query.get("id")
    if not project:
        sys.exit("The URL has no 'id' (project key) parameter.")

    path = url.path.rstrip("/")
    metric = query.get("metric", "")
    if path.endswith("/project/issues"):
        kind, run = "issues", issues
    elif "coverage" in metric or "uncovered" in metric or metric.endswith("to_cover"):
        kind, run = "coverage", coverage
    else:
        sys.exit(f"Unsupported link: path '{url.path}', metric '{metric}'. "
                 "Only issues and coverage links are handled.")

    print(f"KIND: {kind}\nPROJECT: {project}")
    for name, value in scope_of(query).items():
        print(f"{name}: {value}")
    run(project, query)


if __name__ == "__main__":
    main()
