#!/usr/bin/env python3
"""Validates questions.*.json against the `question` rules in db-schema.md. Exit 1 on errors."""
import glob
import json
import sys

TOPICS = {"quantitative", "logical-reasoning", "verbal", "dsa", "coding", "interview-prompt", "system-design"}
EXTRA_TOPICS = {"cs-fundamentals"}  # not in db-schema.md yet -> reported as a note
TYPES = {"mcq", "coding", "interview-prompt"}
DIFFS = {"easy", "medium", "hard"}

errors, notes = [], {"unreviewed": 0, "extra_topic": 0}
keys, statements = {}, {}
total = 0

for path in sorted(glob.glob("questions.*.json")):
    for it in json.load(open(path, encoding="utf-8")):
        total += 1
        k = it.get("key", "<no key>")

        def err(msg):
            errors.append(f"{k}: {msg}")

        if k in keys:
            err(f"duplicate key (also in {keys[k]})")
        keys[k] = path
        s = it.get("statement", "")
        if s in statements:
            err(f"duplicate statement (same as {statements[s]})")
        statements[s] = k

        if not it.get("title") or len(it["title"]) > 200:
            err("title missing or > 200 chars")
        if not s:
            err("statement missing")
        if it.get("type") not in TYPES:
            err("bad type")
        if it.get("difficulty") not in DIFFS:
            err("bad difficulty")
        t = it.get("topic")
        if t in EXTRA_TOPICS:
            notes["extra_topic"] += 1
        elif t not in TOPICS:
            err(f"unknown topic {t!r}")
        if it.get("status") != "approved" or it.get("source") != "admin":
            err("seed rows should be status=approved, source=admin")

        ty = it.get("type")
        if ty == "mcq":
            o = it.get("options") or []
            if not 2 <= len(o) <= 5 or len(set(o)) != len(o):
                err("options must be 2-5 distinct values")
            i = it.get("correctOptionIndex")
            if not isinstance(i, int) or not 0 <= i < len(o):
                err("correctOptionIndex out of range")
            for f in ("testCases", "expectedPoints", "language", "starterCode"):
                if it.get(f) is not None:
                    err(f"{f} must be null for mcq")
            if not it.get("explanation"):
                err("missing explanation")
        elif ty == "coding":
            tc = it.get("testCases") or []
            if not 1 <= len(tc) <= 10 or not any(c.get("isSample") for c in tc):
                err("coding needs 1-10 testCases with at least one isSample")
            if not it.get("language"):
                err("coding needs language")
            if it.get("options") is not None or it.get("correctOptionIndex") is not None:
                err("options/correctOptionIndex must be null for coding")
        elif ty == "interview-prompt":
            ep = it.get("expectedPoints") or []
            if not 1 <= len(ep) <= 8:
                err("interview-prompt needs 1-8 expectedPoints")

        if not it.get("reviewedBy"):
            notes["unreviewed"] += 1

print(f"Checked {total} items")
print(f"Errors: {len(errors)}")
for e in errors[:50]:
    print("  ", e)
print(f"Unreviewed (reviewedBy null): {notes['unreviewed']}")
print(f"Using topic not in db-schema.md (cs-fundamentals): {notes['extra_topic']}")
sys.exit(1 if errors else 0)
