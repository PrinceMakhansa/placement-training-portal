#!/usr/bin/env python3
"""Converts raw/*.json into files shaped like the `question` table in db-schema.md.

Each output item maps 1:1 to a question row (camelCase of the column names):
  title, type, topic, difficulty, statement, options, correctOptionIndex, explanation, status, source
Two extra keys are SEED-ONLY (not DB columns; the seeder should ignore them):
  key        - stable id for review/traceability and for idempotent seeding
  reviewedBy - who verified the item (null = not yet reviewed)

Run:  python3 to_schema.py
"""
import json

# Aptitude: map generator topic/subtopic -> db topic value (see "Topic values" in db-schema.md)
def apt_topic(it):
    if it["topic"] == "Logical Reasoning" and it["subtopic"] != "Ages":
        return "logical-reasoning"
    return "quantitative"  # Quantitative Aptitude, Ages, and Data Interpretation


def make_title(it):
    last = [l for l in it["question"].split("\n") if l.strip()][-1]
    last = last if len(last) <= 90 else last[:87].rstrip() + "..."
    return f"{it['subtopic']}: {last}"[:200]


def convert(it, topic):
    return {
        "key": it["id"],
        "title": make_title(it),
        "type": "mcq",
        "topic": topic,
        "difficulty": it["difficulty"],
        "statement": it["question"],
        "options": it["options"],
        "correctOptionIndex": it["answerIndex"],
        "explanation": it["explanation"],
        "status": "approved",
        "source": "admin",
        "reviewedBy": it.get("reviewedBy"),
    }


def dump(name, rows):
    with open(name, "w", encoding="utf-8") as f:
        json.dump(rows, f, indent=2, ensure_ascii=False)
    print(f"{name}: {len(rows)}")


if __name__ == "__main__":
    apt = [convert(i, apt_topic(i)) for i in json.load(open("raw/aptitude.json", encoding="utf-8"))]
    cs = [convert(i, "cs-fundamentals") for i in json.load(open("raw/cs_fundamentals.json", encoding="utf-8"))]
    dump("questions.aptitude.json", apt)
    # 'cs-fundamentals' is NOT in your topic table yet; keep it in its own file so you can decide.
    dump("questions.cs-fundamentals.json", cs)
