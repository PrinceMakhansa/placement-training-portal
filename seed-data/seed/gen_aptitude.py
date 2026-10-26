#!/usr/bin/env python3
"""Generates aptitude MCQs in the PlacePrep seed shape.
Answers are COMPUTED from the parameters, never typed by hand.
Run:  python3 gen_aptitude.py   ->  aptitude.json
"""
import json
import random
from collections import Counter
from math import gcd, hypot

rnd = random.Random(42)  # fixed seed: same output every run
items, seen, counters = [], set(), {}
TL = {"easy": 45, "medium": 60, "hard": 90}
QA, LR, DI = "Quantitative Aptitude", "Logical Reasoning", "Data Interpretation"


def lcm(a, b):
    return a * b // gcd(a, b)


def g(x):
    return f"{x:g}"


def rs(x):
    return f"Rs. {x}"


def add(code, topic, sub, diff, tags, q, ans, wrong, expl):
    opts = [ans] + list(wrong)
    if q in seen or len(opts) != 4 or len(set(opts)) != 4:
        return False
    seen.add(q)
    rnd.shuffle(opts)
    counters[code] = counters.get(code, 0) + 1
    items.append({
        "id": f"apt-{code}-{counters[code]:04d}",
        "category": "aptitude", "type": "mcq",
        "topic": topic, "subtopic": sub,
        "difficulty": diff, "timeLimitSec": TL[diff],
        "tags": tags, "question": q,
        "options": opts, "answerIndex": opts.index(ans),
        "explanation": expl,
        "source": "original-generated", "license": "own",
        "reviewedBy": None,
    })
    return True


def distractors(v, fmt, n=3):
    cands = set()
    if float(v).is_integer():
        v = int(v)
        step = 10 ** (len(str(abs(v))) - 2) if abs(v) >= 10 else 1
        for k in (1, 2, 3, 5, 10):
            cands.add(v + k * step)
            cands.add(v - k * step)
        for m in (0.5, 0.75, 1.25, 1.5, 2):
            cands.add(round(v * m))
    else:
        for d in (0.5, 1, 1.5, 2.5, 5):
            cands.add(round(v + d, 2))
            cands.add(round(v - d, 2))
        for m in (0.8, 0.9, 1.1, 1.2, 1.5):
            cands.add(round(v * m, 2))
    cands.discard(v)
    if v > 0:
        cands = {c for c in cands if c > 0}
    texts = {}
    for c in sorted(cands):
        texts[fmt(c)] = c
    texts.pop(fmt(v), None)
    keys = list(texts)
    rnd.shuffle(keys)
    return keys[:n]


def num(code, topic, sub, diff, tags, q, v, expl, fmt=g):
    return add(code, topic, sub, diff, tags, q, fmt(v), distractors(v, fmt), expl)


def fill(code, n, fn):
    tries = 0
    while counters.get(code, 0) < n and tries < n * 80:
        fn()
        tries += 1


# ───────────────────────── Quantitative ─────────────────────────
def pct_net():
    x, y = rnd.randrange(10, 60, 5), rnd.randrange(5, 45, 5)
    net = round(x - y - x * y / 100, 2)
    if net == 0:
        return
    fmt = lambda t: "No net change" if t == 0 else f"{g(abs(t))}% {'increase' if t > 0 else 'decrease'}"
    num("pct", QA, "Percentages", "medium", ["percentage", "successive-change"],
        f"A number is first increased by {x}% and then decreased by {y}%. What is the net percentage change?",
        net, f"Net change = x − y − xy/100 = {x} − {y} − ({x}×{y})/100 = {g(net)}%.", fmt)


def pass_marks():
    P, T = rnd.choice([30, 35, 40, 45, 50]), rnd.randrange(200, 1001, 50)
    if T * P % 100:
        return
    pm, F = T * P // 100, rnd.randint(5, 30)
    M = pm - F
    if M <= 0:
        return
    num("pass", QA, "Percentages", "medium", ["percentage", "exam-marks"],
        f"A student scored {M} marks and failed by {F} marks. If the pass mark is {P}%, what are the maximum marks of the exam?",
        T, f"Pass marks = {M} + {F} = {pm}. That is {P}% of the total, so total = {pm} × 100 / {P} = {T}.")


def markup():
    x, y = rnd.randrange(10, 70, 10), rnd.randrange(5, 30, 5)
    net = round(x - y - x * y / 100, 2)
    if net == 0:
        return
    sp = round((100 + x) * (100 - y) / 100, 2)
    fmt = lambda t: f"{g(abs(t))}% {'profit' if t > 0 else 'loss'}"
    num("mk", QA, "Profit and Loss", "medium", ["profit-loss", "discount"],
        f"A shopkeeper marks his goods {x}% above the cost price and then allows a discount of {y}% on the marked price. What is his profit or loss percent?",
        net, f"Take CP = 100. Marked price = {100 + x}. Selling price = {100 + x} × (100 − {y})/100 = {g(sp)}. Result: {g(abs(net))}% {'profit' if net > 0 else 'loss'}.", fmt)


def sell_price():
    cp, p = rnd.randrange(200, 5001, 100), rnd.randrange(5, 45, 5)
    s = cp * (100 + p) // 100
    num("sp", QA, "Profit and Loss", "easy", ["profit-loss"],
        f"An article bought for Rs. {cp} is sold at a profit of {p}%. What is the selling price?",
        s, f"SP = CP × (100 + {p})/100 = {cp} × {100 + p}/100 = Rs. {s}.", rs)


def cost_from_loss():
    cp, l = rnd.randrange(200, 5001, 100), rnd.randrange(5, 35, 5)
    s = cp * (100 - l) // 100
    num("cp", QA, "Profit and Loss", "medium", ["profit-loss"],
        f"By selling an article for Rs. {s}, a trader incurs a loss of {l}%. What is the cost price of the article?",
        cp, f"SP = CP × (100 − {l})/100, so CP = {s} × 100/{100 - l} = Rs. {cp}.", rs)


PAIRS = [(a, b) for a in range(6, 61, 3) for b in range(a + 3, 61, 3) if a * b % (a + b) == 0]


def time_work():
    a, b = rnd.choice(PAIRS)
    if rnd.random() < 0.5:
        a, b = b, a
    t = a * b // (a + b)
    if rnd.random() < 0.5:
        num("tw", QA, "Time and Work", "easy", ["time-work"],
            f"A can complete a piece of work in {a} days and B can complete it in {b} days. In how many days will they finish it working together?",
            t, f"Together, one day's work = 1/{a} + 1/{b} = {a + b}/{a * b}. Days = {a * b}/{a + b} = {t}.")
    else:
        num("tw", QA, "Time and Work", "medium", ["time-work"],
            f"A and B together can finish a work in {t} days. A alone can do it in {a} days. In how many days can B alone finish it?",
            b, f"B's one day work = 1/{t} − 1/{a} = 1/{b}. So B alone takes {b} days.")


PIPES = [(a, b) for a in range(2, 31) for b in range(a + 1, 61)
         if a * b % (b - a) == 0 and a * b // (b - a) <= 60]


def pipes():
    a, b = rnd.choice(PIPES)
    v = a * b // (b - a)
    num("pipe", QA, "Pipes and Cisterns", "medium", ["pipes-cisterns", "time-work"],
        f"Pipe A can fill a tank in {a} hours and pipe B can empty it in {b} hours. If both are opened together, in how many hours will the empty tank be filled?",
        v, f"Net filling per hour = 1/{a} − 1/{b} = {b - a}/{a * b}. Time = {a * b}/{b - a} = {v} hours.")


def simple_int():
    P, R, T = rnd.randrange(1000, 20001, 500), rnd.randint(4, 12), rnd.randint(2, 6)
    v = P * R * T // 100
    num("si", QA, "Simple Interest", "easy", ["simple-interest"],
        f"Find the simple interest on Rs. {P} at {R}% per annum for {T} years.",
        v, f"SI = P×R×T/100 = {P}×{R}×{T}/100 = Rs. {v}.", rs)


def si_rate():
    P, R, T = rnd.randrange(1000, 20001, 1000), rnd.randint(4, 12), rnd.randint(2, 5)
    I = P * R * T // 100
    num("sir", QA, "Simple Interest", "medium", ["simple-interest"],
        f"A sum of Rs. {P} earns simple interest of Rs. {I} in {T} years. What is the rate of interest per annum?",
        R, f"R = SI×100/(P×T) = {I}×100/({P}×{T}) = {R}%.", lambda t: f"{g(t)}%")


def comp_int():
    P, R = rnd.randrange(1000, 20001, 1000), rnd.choice([5, 8, 10, 12, 15, 20])
    if P * (200 * R + R * R) % 10000:
        return
    ci = P * (200 * R + R * R) // 10000
    num("ci", QA, "Compound Interest", "medium", ["compound-interest"],
        f"Find the compound interest on Rs. {P} at {R}% per annum, compounded annually, for 2 years.",
        ci, f"Amount = {P} × (1 + {R}/100)² = Rs. {P + ci}. CI = {P + ci} − {P} = Rs. {ci}.", rs)


def ci_si_diff():
    P, R = rnd.randrange(1000, 20001, 1000), rnd.choice([5, 10, 20])
    if P * R * R % 10000:
        return
    d = P * R * R // 10000
    num("cid", QA, "Compound Interest", "hard", ["compound-interest", "simple-interest"],
        f"What is the difference between the compound interest and the simple interest on Rs. {P} at {R}% per annum for 2 years?",
        d, f"For 2 years, CI − SI = P × (R/100)² = {P} × ({R}/100)² = Rs. {d}.", rs)


def ratio_two():
    a, b = sorted(rnd.sample(range(1, 10), 2))
    if gcd(a, b) != 1:
        return
    k = rnd.randint(2, 15)
    S, larger = k * (a + b), rnd.random() < 0.5
    v = k * (b if larger else a)
    num("ratio", QA, "Ratio and Proportion", "easy", ["ratio"],
        f"The sum of two numbers is {S} and they are in the ratio {a}:{b}. What is the {'larger' if larger else 'smaller'} number?",
        v, f"Total parts = {a} + {b} = {a + b}. One part = {S}/{a + b} = {k}. The {'larger' if larger else 'smaller'} number = {k} × {b if larger else a} = {v}.")


def ratio_share():
    a, b, c = rnd.sample(range(1, 8), 3)
    if gcd(gcd(a, b), c) != 1:
        return
    k = rnd.randint(2, 20)
    S = 10 * k * (a + b + c)
    v = 10 * k * b
    num("share", QA, "Ratio and Proportion", "medium", ["ratio", "partnership"],
        f"Rs. {S} is divided among A, B and C in the ratio {a}:{b}:{c}. What is B's share?",
        v, f"Total parts = {a + b + c}. One part = {S}/{a + b + c} = Rs. {10 * k}. B's share = {b} × {10 * k} = Rs. {v}.", rs)


def train_pole():
    v, t = rnd.choice([36, 54, 72, 90, 108]), rnd.randint(5, 20)
    L = v * 5 // 18 * t
    num("tp", QA, "Trains", "easy", ["trains", "speed-distance-time"],
        f"A train running at {v} km/h crosses a pole in {t} seconds. What is the length of the train?",
        L, f"Speed = {v} × 5/18 = {v * 5 // 18} m/s. Length = speed × time = {v * 5 // 18} × {t} = {L} m.", lambda x: f"{x} m")


def trains_cross():
    s, t = rnd.choice([54, 72, 90, 108, 126, 144]), rnd.randint(4, 15)
    ms = s * 5 // 18
    tot = ms * t
    if tot < 110:
        return
    v1 = rnd.randrange(18, s - 17, 6)
    v2 = s - v1
    L1 = rnd.randrange(50, tot - 49, 10)
    L2 = tot - L1
    num("tx", QA, "Trains", "medium", ["trains", "relative-speed"],
        f"Two trains of lengths {L1} m and {L2} m run on parallel tracks in opposite directions at {v1} km/h and {v2} km/h. In how many seconds will they cross each other?",
        t, f"Relative speed = {v1} + {v2} = {s} km/h = {ms} m/s. Distance = {L1} + {L2} = {tot} m. Time = {tot}/{ms} = {t} s.", lambda x: f"{x} seconds")


def avg_speed():
    a, b = rnd.randrange(20, 101, 10), rnd.randrange(20, 101, 10)
    if a >= b or 2 * a * b % (a + b):
        return
    v = 2 * a * b // (a + b)
    num("avg", QA, "Speed, Distance and Time", "medium", ["speed-distance-time", "average-speed"],
        f"A man travels from A to B at {a} km/h and returns along the same route at {b} km/h. What is his average speed for the whole journey?",
        v, f"For equal distances, average speed = 2ab/(a+b) = 2×{a}×{b}/({a}+{b}) = {v} km/h.", lambda x: f"{g(x)} km/h")


def boats():
    u = rnd.randint(6, 20)
    s = rnd.randint(1, u - 2)
    d, up = u + s, u - s
    D = lcm(d, up) * rnd.randint(1, 3)
    if D > 240:
        return
    T = D // d + D // up
    num("boat", QA, "Boats and Streams", "hard", ["boats-streams", "speed-distance-time"],
        f"A boat's speed in still water is {u} km/h and the speed of the stream is {s} km/h. It travels {D} km downstream and then returns the same {D} km upstream. What is the total time taken?",
        T, f"Downstream speed = {u}+{s} = {d} km/h; upstream speed = {u}−{s} = {up} km/h. Time = {D}/{d} + {D}/{up} = {D // d} + {D // up} = {T} hours.", lambda x: f"{x} hours")


def seq_str(t):
    return ", ".join(map(str, t)) + ", ?"


def series():
    kind = ["ap", "gp", "di", "sq", "rec"][counters.get("ser", 0) % 5]
    if kind == "ap":
        a, d = rnd.randint(1, 30), rnd.randint(2, 12)
        t = [a + i * d for i in range(6)]
        diff, ex = "easy", f"Each term increases by {d} (arithmetic progression), so the next term is {t[4]} + {d} = {t[5]}."
        tags = ["series", "arithmetic"]
    elif kind == "gp":
        a, r = rnd.randint(1, 5), rnd.choice([2, 3])
        t = [a * r ** i for i in range(6)]
        diff, ex = "easy", f"Each term is multiplied by {r} (geometric progression), so the next term is {t[4]} × {r} = {t[5]}."
        tags = ["series", "geometric"]
    elif kind == "di":
        a, d1, k = rnd.randint(1, 10), rnd.randint(1, 5), rnd.randint(1, 4)
        t = [a]
        for i in range(5):
            t.append(t[-1] + d1 + i * k)
        diffs = [d1 + i * k for i in range(5)]
        diff = "medium"
        ex = f"The differences are {', '.join(map(str, diffs[:4]))}, increasing by {k} each time. The next difference is {diffs[4]}, so the next term is {t[4]} + {diffs[4]} = {t[5]}."
        tags = ["series", "difference-pattern"]
    elif kind == "sq":
        s0, c = rnd.randint(1, 4), rnd.randint(-3, 10)
        t = [n * n + c for n in range(s0, s0 + 6)]
        diff = "medium"
        ex = f"The terms follow n² {'+' if c >= 0 else '−'} {abs(c)} for n = {s0}, {s0 + 1}, {s0 + 2}, … The next term is {s0 + 5}² {'+' if c >= 0 else '−'} {abs(c)} = {t[5]}."
        tags = ["series", "squares"]
    else:
        m, c, t0 = rnd.choice([2, 3]), rnd.choice([-3, -2, -1, 1, 2, 3, 4, 5]), rnd.randint(1, 5)
        t = [t0]
        for _ in range(5):
            t.append(t[-1] * m + c)
        diff = "hard"
        ex = f"Each term = previous × {m} {'+' if c > 0 else '−'} {abs(c)}. So the next term is {t[4]} × {m} {'+' if c > 0 else '−'} {abs(c)} = {t[5]}."
        tags = ["series", "recurrence"]
    if len(set(t)) < 6 or min(t) < 0:
        return
    num("ser", QA, "Number Series", diff, tags, f"Find the next number in the series: {seq_str(t[:5])}", t[5], ex)


# ───────────────────────── Logical ─────────────────────────
WORDS = ["CAT", "DOG", "SUN", "MOON", "STAR", "BOOK", "PLAN", "CODE", "TREE", "FISH", "LAMP", "ROAD",
         "RAIN", "WIND", "BIRD", "MILK", "CAKE", "RING", "DESK", "GOLD", "HAND", "IRON", "JUMP", "KING",
         "LION", "NAIL", "OPEN", "PINE", "QUIZ", "ROSE", "SHIP", "TOWN", "WAVE", "YARN", "ZONE", "BELL"]


def enc(w, k):
    return "".join(chr((ord(c) - 65 + k) % 26 + 65) for c in w)


def coding():
    w1, w2 = rnd.sample(WORDS, 2)
    k = rnd.randint(1, 5)
    ans = enc(w2, k)
    add("cd", LR, "Coding-Decoding", "easy", ["coding-decoding", "letter-shift"],
        f"In a certain code language, {w1} is written as {enc(w1, k)}. How will {w2} be written in the same code?",
        ans, [enc(w2, k + 1), enc(w2, k - 1), enc(w2, -k)],
        f"Each letter is shifted {k} place(s) forward ({w1[0]} → {enc(w1, k)[0]}). Applying the same rule to {w2} gives {ans}.")


TRIPLES = [(3, 4), (6, 8), (5, 12), (8, 15), (9, 12), (12, 5), (15, 8), (12, 16), (15, 20), (20, 15), (8, 6)]


def direction():
    n, e = rnd.choice(TRIPLES)
    d3 = rnd.randint(1, 10)
    d1 = n + d3
    f, b = rnd.choice([("north", "south"), ("south", "north")])
    h = int(round(hypot(n, e)))
    num("dir", LR, "Direction Sense", "medium", ["direction-sense", "pythagoras"],
        f"Ravi walks {d1} km {f}, then {e} km east, and then {d3} km {b}. How far is he from his starting point?",
        h, f"Net {f}ward displacement = {d1} − {d3} = {n} km. Eastward displacement = {e} km. Distance = √({n}² + {e}²) = {h} km.", lambda x: f"{x} km")


def clock():
    h, m = rnd.randint(1, 12), rnd.randrange(0, 60, 5)
    raw = abs(30 * h - 5.5 * m)
    ang = min(raw, 360 - raw)
    if ang == 0:
        return
    ex = f"Angle = |30×{h} − 5.5×{m}| = {g(raw)}°."
    if raw > 180:
        ex += f" The smaller angle is 360° − {g(raw)}° = {g(ang)}°."
    num("clk", LR, "Clocks", "medium", ["clocks", "angles"],
        f"What is the angle between the hour hand and the minute hand of a clock at {h}:{m:02d}?",
        ang, ex, lambda x: f"{g(x)}°")


def ages():
    B, n, k = rnd.randint(8, 30), rnd.randint(2, 10), rnd.randint(2, 4)
    x = (k - 1) * (B + n)
    if x > 60:
        return
    num("age", LR, "Ages", "hard", ["ages", "linear-equations"],
        f"A is {x} years older than B. After {n} years, A will be {k} times as old as B. What is B's present age?",
        B, f"Let B = b. Then A = b + {x}. After {n} years: b + {x} + {n} = {k}(b + {n}), so {k - 1}b = {x + n - k * n} and b = {B}.", lambda t: f"{t} years")


# ───────────────────────── Data Interpretation ─────────────────────────
PLANTS = ["Plant A", "Plant B", "Plant C", "Plant D"]


def di_table():
    y0 = rnd.randint(2015, 2020)
    years = [y0 + i for i in range(4)]
    data = {p: [rnd.randrange(20, 101, 5) for _ in years] for p in PLANTS}
    totals = [sum(data[p][i] for p in PLANTS) for i in range(4)]
    if totals.count(max(totals)) > 1:
        return
    hdr = "| Plant | " + " | ".join(map(str, years)) + " |\n|---|" + "---|" * 4 + "\n"
    rows = "".join(f"| {p} | " + " | ".join(map(str, data[p])) + " |\n" for p in PLANTS)
    head = f"The table shows the car production (in thousands) of four plants over four years.\n\n{hdr}{rows}\n"
    best = years[totals.index(max(totals))]
    add("di", DI, "Tables", "easy", ["table", "totals"],
        head + "In which year was the combined production of all four plants the highest?",
        str(best), [str(y) for y in years if y != best],
        "Yearly totals: " + ", ".join(f"{y}: {t}" for y, t in zip(years, totals)) + f". The highest is {max(totals)} in {best}.")
    p = rnd.choice(PLANTS)
    num("di", DI, "Tables", "easy", ["table", "sum"],
        head + f"What is the total production of {p} over the four years (in thousands)?",
        sum(data[p]), f"{p}: " + " + ".join(map(str, data[p])) + f" = {sum(data[p])}.")
    c = [(q, i) for q in PLANTS for i in range(3)
         if data[q][i + 1] > data[q][i] and (data[q][i + 1] - data[q][i]) * 100 % data[q][i] == 0]
    if c:
        q, i = rnd.choice(c)
        a, b = data[q][i], data[q][i + 1]
        pct = (b - a) * 100 // a
        num("di", DI, "Tables", "medium", ["table", "percentage-change"],
            head + f"By what percent did the production of {q} increase from {years[i]} to {years[i + 1]}?",
            pct, f"Increase = {b} − {a} = {b - a}. Percentage increase = {b - a}/{a} × 100 = {pct}%.", lambda t: f"{g(t)}%")


PLAN = [("pct", 20, pct_net), ("pass", 12, pass_marks), ("mk", 20, markup), ("sp", 15, sell_price),
        ("cp", 12, cost_from_loss), ("tw", 20, time_work), ("pipe", 10, pipes), ("si", 20, simple_int),
        ("sir", 10, si_rate), ("ci", 15, comp_int), ("cid", 10, ci_si_diff), ("ratio", 20, ratio_two),
        ("share", 12, ratio_share), ("tp", 15, train_pole), ("tx", 15, trains_cross), ("avg", 12, avg_speed),
        ("boat", 12, boats), ("ser", 45, series), ("cd", 20, coding), ("dir", 15, direction),
        ("clk", 15, clock), ("age", 15, ages), ("di", 60, di_table)]

if __name__ == "__main__":
    for code, n, fn in PLAN:
        fill(code, n, fn)
    with open("raw/aptitude.json", "w", encoding="utf-8") as f:
        json.dump(items, f, indent=2, ensure_ascii=False)
    print(f"Wrote {len(items)} questions")
    print("By generator:", dict(counters))
    print("By difficulty:", dict(Counter(i["difficulty"] for i in items)))
