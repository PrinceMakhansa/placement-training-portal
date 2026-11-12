import { useCallback, useEffect, useRef, useState } from "react";
import { ArrowRight, Check, X } from "@phosphor-icons/react";
import { cn } from "@/shared/lib/utils";
import { Reveal } from "@/shared/motion/Reveal";
import {
  gsap,
  prefersReducedMotion,
  useGSAP,
} from "@/shared/motion/gsap";
import { DailyQuestionDialog } from "@/features/landing/components/DailyQuestionDialog";

type Feature = {
  title: string;
  description: string;
};

const FEATURES: Feature[] = [
  {
    title: "Coding practice",
    description:
      "Write code in the browser. A sandboxed judge runs it against hidden test cases, and you get partial credit for each one you pass.",
  },
  {
    title: "Configurable timed tests",
    description:
      "Choose the topics, difficulty, question count and time limit. The timer runs on the server, so a refresh buys you nothing. Strict mode locks the screen and logs tab switches.",
  },
  {
    title: "Live leaderboard",
    description: "Every submitted test moves the board in real time.",
  },
  {
    title: "Daily question",
    description: "One MCQ a day for everyone. Answer it and the streak grows.",
  },
  {
    title: "Mock interviews",
    description:
      "Behavioral and system-design prompts with checklists you rate yourself against.",
  },
  {
    title: "Community questions",
    description:
      "Anyone can submit questions. Reviewed before they enter the bank, and flaggable when they are wrong.",
  },
  {
    title: "Resource library",
    description:
      "Curated notes and links per topic, with upvotes, bookmarks and reading progress.",
  },
  {
    title: "Strict mode",
    description:
      "Fullscreen lock, tab detection and clipboard blocking. Three violations flag the attempt.",
  },
];

function CodingPanel() {
  return (
    <div>
      <div className="flex justify-between border-b border-inner-line pb-3 font-mono text-[13px] text-muted-foreground">
        <span>two-sum.js · javascript</span>
        <span>12ms</span>
      </div>
      <pre className="overflow-x-auto py-4 font-mono text-[13.5px] leading-[1.75] text-foreground">
        <span className="text-primary">function</span> twoSum(nums, target) {"{"}
        {"\n  "}
        <span className="text-primary">const</span> seen ={" "}
        <span className="text-primary">new</span> Map();{"\n  "}
        <span className="text-primary">for</span> (
        <span className="text-primary">let</span> i = 0; i &lt; nums.length;
        i++) {"{"}
        {"\n    "}
        <span className="text-primary">const</span> need = target - nums[i];
        {"\n    "}
        <span className="text-primary">if</span> (seen.has(need)){" "}
        <span className="text-primary">return</span> [seen.get(need), i];
        {"\n    "}seen.set(nums[i], i);{"\n  "}
        {"}"}
        {"\n}"}
      </pre>
      <div className="border-t border-inner-line pt-3 font-mono text-[13.5px]">
        {["case 1", "case 2", "case 3", "hidden 01"].map((label) => (
          <div key={label} className="flex justify-between py-1">
            <span>{label}</span>
            <span className="inline-flex items-center gap-1.5 text-primary"><Check weight="bold" className="size-3" aria-hidden />passed</span>
          </div>
        ))}
        <div className="flex justify-between py-1">
          <span>hidden 02</span>
          <span className="inline-flex items-center gap-1.5 text-danger"><X weight="bold" className="size-3" aria-hidden />failed</span>
        </div>
        <div className="mt-2.5 flex items-baseline justify-between border-t border-inner-line pt-3">
          <span className="text-muted-foreground">pass 04/05</span>
          <span className="font-serif text-[40px] leading-none text-primary">
            0.80
          </span>
        </div>
      </div>
    </div>
  );
}

function ConfigPanel() {
  return (
    <div>
      <div className="border-b border-inner-line pb-3 font-mono text-[13px] text-muted-foreground">
        New test
      </div>
      <div className="text-[15.5px]">
        {[
          ["Topics", "Quantitative, Reasoning"],
          ["Difficulty", "Medium"],
          ["Questions", "20"],
          ["Time limit", "30 min"],
        ].map(([label, value]) => (
          <div
            key={label}
            className="flex justify-between gap-4 border-b border-inner-line py-3"
          >
            <span className="text-muted-foreground">{label}</span>
            <span>{value}</span>
          </div>
        ))}
      </div>
      <div className="mt-8">
        <div className="font-mono text-[56px] leading-none tracking-[-0.03em]">
          24:59
        </div>
        <div className="mt-3.5 h-1 rounded-sm bg-border">
          <div className="h-full w-[68%] rounded-sm bg-primary" />
        </div>
        <p className="mt-3 text-[14.5px] text-muted-foreground">
          Counted on the server. Refreshing the page doesn't reset it.
        </p>
      </div>
    </div>
  );
}

function LeaderboardPanel() {
  const rows = [
    { rank: "1", name: "nightowl", width: "100%", score: "842" },
    { rank: "2", name: "you", width: "94%", score: "796", mine: true },
    { rank: "3", name: "kebab_case", width: "90%", score: "754" },
    { rank: "4", name: "prepster", width: "83%", score: "701" },
    { rank: "5", name: "segfault", width: "82%", score: "688" },
  ];

  return (
    <div>
      <div className="border-b border-inner-line pb-3 font-mono text-[13px] text-muted-foreground">
        Leaderboard
      </div>
      <div className="text-[15.5px]">
        {rows.map((row) => (
          <div
            key={row.rank}
            className={cn(
              "flex items-center gap-4 border-b border-inner-line py-3.5",
              row.mine && "-mx-2 rounded-md bg-primary/8 px-2",
            )}
          >
            <span
              className={cn(
                "w-5 font-mono text-[13px]",
                row.mine ? "text-primary" : "text-muted-foreground",
              )}
            >
              {row.rank}
            </span>
            <span
              className={cn("w-[110px] truncate", row.mine && "font-semibold")}
            >
              {row.name}
            </span>
            <span className="h-1 flex-1 rounded-sm bg-border" aria-hidden>
              <span
                className={cn(
                  "block h-full rounded-sm",
                  row.mine ? "bg-primary" : "bg-[#9AA3B8]",
                )}
                style={{ width: row.width }}
              />
            </span>
            <span
              className={cn(
                "w-11 text-right font-mono text-[14px]",
                row.mine && "font-medium",
              )}
            >
              {row.score}
            </span>
          </div>
        ))}
      </div>
      <p className="mt-4 text-[14.5px] text-muted-foreground">
        The board updates the moment a test is submitted.
      </p>
    </div>
  );
}

function DailyPanel() {
  return (
    <div>
      <div className="flex justify-between border-b border-inner-line pb-3 font-mono text-[13px] text-muted-foreground">
        <span>Today's question</span>
        <span>DSA · easy</span>
      </div>
      <p className="mb-4 mt-5 text-[19px] font-medium leading-[1.45]">
        Which data structure gives O(1) average-case lookup by key?
      </p>
      <div className="flex flex-col gap-2 text-[16px]">
        {["Hash table", "Binary search tree", "Linked list", "Binary heap"].map(
          (option, index) => (
            <div
              key={option}
              className="flex items-center gap-3.5 rounded-lg border border-border px-3.5 py-2.5"
            >
              <span className="grid size-7 shrink-0 place-items-center rounded-md border border-border font-mono text-[13px] text-muted-foreground">
                {String.fromCharCode(65 + index)}
              </span>
              {option}
            </div>
          ),
        )}
      </div>
      <div className="mt-6 flex items-center gap-3.5 border-t border-inner-line pt-4">
        <span className="font-serif text-[48px] leading-none text-primary">
          12
        </span>
        <span className="text-[14.5px] text-muted-foreground">day streak</span>
        <span className="ml-auto flex gap-1.5" aria-hidden>
          {Array.from({ length: 7 }, (_, index) => (
            <span key={index} className="size-2.5 rounded-full bg-primary" />
          ))}
        </span>
      </div>
      <DailyQuestionDialog
        trigger={
          <button
            type="button"
            className="mt-4 inline-flex w-full items-center justify-between rounded-md bg-primary px-4 py-3 text-left font-medium text-primary-foreground transition-colors hover:bg-primary-hover focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/30"
          >
            Answer today&apos;s question
            <ArrowRight weight="bold" className="size-4" aria-hidden />
          </button>
        }
      />
    </div>
  );
}

function InterviewPanel() {
  const checklist = [
    { done: true, text: "Set the situation in one or two sentences" },
    { done: true, text: 'Said what you did, not what "we" did' },
    { done: false, text: "Gave a result you can measure" },
    { done: false, text: "Named what you would do differently" },
  ];

  return (
    <div>
      <div className="border-b border-inner-line pb-3 font-mono text-[13px] text-muted-foreground">
        Behavioral prompt
      </div>
      <p className="mb-5 mt-5 font-serif text-[30px] leading-[1.15]">
        Tell me about a time you disagreed with a teammate.
      </p>
      <div className="text-[15.5px]">
        {checklist.map((item) => (
          <div
            key={item.text}
            className="flex items-center gap-3 border-t border-inner-line py-2.5"
          >
            <span
              className={cn(
                "grid size-[18px] shrink-0 place-items-center rounded-[4px] text-[12px]",
                item.done
                  ? "bg-primary text-primary-foreground"
                  : "border-[1.5px] border-[#9AA3B8]",
              )}
            >
              {item.done ? <Check weight="bold" className="size-3 text-white" aria-hidden /> : null}
            </span>
            {item.text}
          </div>
        ))}
      </div>
      <p className="mt-4 text-[14.5px] text-muted-foreground">
        You rate yourself against the checklist. Nothing is auto-scored.
      </p>
    </div>
  );
}

function CommunityPanel() {
  return (
    <div>
      <div className="border-b border-inner-line pb-3 font-mono text-[13px] text-muted-foreground">
        Suggest a question
      </div>
      <div className="mt-4 text-[13px] text-muted-foreground">Question</div>
      <div className="mt-1.5 rounded-lg border border-border px-3.5 py-3 text-[16px]">
        What is the time complexity of building a binary heap from n elements?
      </div>
      <div className="mt-4 flex flex-wrap gap-4">
        {[
          ["Topic", "DSA"],
          ["Difficulty", "Medium"],
        ].map(([label, value]) => (
          <div key={label} className="min-w-[140px] flex-1">
            <div className="text-[13px] text-muted-foreground">{label}</div>
            <div className="mt-1.5 rounded-lg border border-border px-3.5 py-2.5 text-[15.5px]">
              {value}
            </div>
          </div>
        ))}
      </div>
      <div className="mt-5 rounded-lg bg-primary/8 p-4 text-[15px]">
        Pending review — it enters the bank once it's been checked.
      </div>
      <p className="mt-4 text-[14.5px] text-muted-foreground">
        Spotted a wrong answer in the bank? Any question can be flagged.
      </p>
    </div>
  );
}

function ResourcesPanel() {
  const notes = [
    { title: "Binary search: the three templates", meta: "24 · bookmarked · 60% read", progress: 60 },
    { title: "Two pointers, with worked examples", meta: "17 · 20% read", progress: 20 },
    { title: "Big-O cheat sheet", meta: "31 · not started", progress: 0 },
  ];

  return (
    <div>
      <div className="border-b border-inner-line pb-3 font-mono text-[13px] text-muted-foreground">
        DSA · notes and links
      </div>
      {notes.map((note, index) => (
        <div
          key={note.title}
          className={cn(
            "py-4",
            index < notes.length - 1 && "border-b border-inner-line",
          )}
        >
          <div className="text-[17px] font-medium">{note.title}</div>
          <div className="mt-1 font-mono text-[12.5px] text-muted-foreground">
            {note.meta}
          </div>
          <div className="mt-2.5 h-[3px] rounded-sm bg-border">
            <div
              className="h-full rounded-sm bg-primary"
              style={{ width: `${note.progress}%` }}
            />
          </div>
        </div>
      ))}
    </div>
  );
}

function StrictPanel() {
  return (
    <div>
      <div className="flex justify-between border-b border-inner-line pb-3 font-mono text-[13px] text-muted-foreground">
        <span>Strict mode</span>
        <span>Fullscreen on</span>
      </div>
      <div className="mt-2 font-mono text-[13.5px]">
        {[
          ["10:42:07  Tab switch", "1 of 3", false],
          ["10:44:31  Paste blocked", "2 of 3", false],
          ["10:47:15  Left fullscreen", "3 of 3", true],
        ].map(([event, count, final]) => (
          <div
            key={event as string}
            className="flex justify-between gap-3 border-b border-inner-line py-3"
          >
            <span>{event}</span>
            <span className={final ? "text-danger" : "text-muted-foreground"}>
              {count}
            </span>
          </div>
        ))}
      </div>
      <div className="mt-5 rounded-lg bg-danger-bg px-4 py-3.5 text-[15px] text-[#6B3118]">
        Attempt flagged and excluded from the leaderboard.
      </div>
    </div>
  );
}

const PANELS = [
  CodingPanel,
  ConfigPanel,
  LeaderboardPanel,
  DailyPanel,
  InterviewPanel,
  CommunityPanel,
  ResourcesPanel,
  StrictPanel,
];

export function FeatureShowcase() {
  const [active, setActive] = useState(0);
  const sectionRef = useRef<HTMLElement>(null);
  const listRef = useRef<HTMLDivElement>(null);
  const markerRef = useRef<HTMLSpanElement>(null);
  const panelShellRef = useRef<HTMLDivElement>(null);
  const panelRef = useRef<HTMLDivElement>(null);
  const Panel = PANELS[active];

  const moveMarker = useCallback(
    (animate: boolean) => {
      const list = listRef.current;
      const marker = markerRef.current;
      if (!list || !marker) {
        return;
      }

      const row = list.querySelectorAll<HTMLElement>("[data-feature-row]")[active];
      if (!row) {
        return;
      }

      if (!animate || prefersReducedMotion()) {
        gsap.set(marker, { y: row.offsetTop, height: row.offsetHeight });
        return;
      }

      gsap.to(marker, {
        y: row.offsetTop,
        height: row.offsetHeight,
        duration: 0.58,
        ease: "power1.out",
        overwrite: true,
      });
    },
    [active],
  );

  useGSAP(
    () => {
      const list = listRef.current;
      const panel = panelShellRef.current;
      if (!list || !panel) {
        return;
      }

      const rows = list.querySelectorAll<HTMLElement>("[data-feature-row]");

      if (prefersReducedMotion()) {
        moveMarker(false);
        return;
      }

      moveMarker(false);

      const marker = markerRef.current;
      const timeline = gsap.timeline({
        scrollTrigger: {
          trigger: list,
          start: "top 84%",
          once: true,
        },
      });

      timeline
        .fromTo(
          rows,
          { autoAlpha: 0, y: 12, force3D: true },
          {
            autoAlpha: 1,
            y: 0,
            duration: 1.05,
            stagger: 0.045,
            ease: "power1.out",
            clearProps: "transform,opacity,visibility",
          },
        )
        .fromTo(
          panel,
          { autoAlpha: 0, y: 14, force3D: true },
          {
            autoAlpha: 1,
            y: 0,
            duration: 1.1,
            ease: "power1.out",
            clearProps: "transform,opacity,visibility",
          },
          "-=0.82",
        );

      if (marker) {
        timeline.fromTo(
          marker,
          { scaleY: 0, transformOrigin: "top center" },
          { scaleY: 1, duration: 0.55, ease: "power1.out" },
          "-=0.88",
        );
      }
    },
    { scope: sectionRef },
  );

  useGSAP(
    () => {
      const node = panelRef.current;
      moveMarker(true);
      if (!node || prefersReducedMotion()) {
        return;
      }

      const content = node.querySelector<HTMLElement>("[data-panel-content]");
      if (content) {
        const blocks = content.firstElementChild
          ? Array.from(content.firstElementChild.children)
          : Array.from(content.children);

        gsap.fromTo(
          blocks,
          { autoAlpha: 0, y: 8 },
          {
            autoAlpha: 1,
            y: 0,
            duration: 0.5,
            stagger: 0.04,
            ease: "power1.out",
            overwrite: true,
          },
        );
      }

      const description = listRef.current?.querySelector<HTMLElement>(
        "[data-active-description]",
      );
      if (description) {
        gsap.fromTo(
          description,
          { autoAlpha: 0, y: -3 },
          { autoAlpha: 1, y: 0, duration: 0.4, ease: "power1.out" },
        );
      }
    },
    { dependencies: [active], scope: sectionRef, revertOnUpdate: true },
  );

  useEffect(() => {
    function handleResize() {
      moveMarker(false);
    }

    window.addEventListener("resize", handleResize);
    return () => window.removeEventListener("resize", handleResize);
  }, [moveMarker]);

  return (
    <section ref={sectionRef} id="features" className="border-t border-border">
      <div className="mx-auto w-full max-w-[1200px] px-5 py-16 sm:px-8 lg:py-24">
        <div className="flex flex-wrap items-end justify-between gap-6">
          <div>
            <Reveal>
              <p className="font-mono text-[13px] text-primary">Features</p>
            </Reveal>
            <Reveal index={1}>
              <h2 className="mt-3 max-w-[700px] font-serif text-[clamp(38px,4.8vw,64px)] leading-none tracking-[-0.02em]">
                Everything the season throws at you.
              </h2>
            </Reveal>
          </div>
          <Reveal index={2}>
            <p className="max-w-[320px] text-[16.5px] leading-[1.6] text-body">
              Aptitude, coding, interviews and a scoreboard — small daily sessions
              instead of panic marathons.
            </p>
          </Reveal>
        </div>

        <div className="mt-14 flex flex-col items-start gap-10 lg:flex-row lg:gap-14">
          <div
            ref={listRef}
            className="relative w-full max-w-[400px] flex-1 border-t border-foreground"
          >
            <span
              ref={markerRef}
              aria-hidden
              className="absolute left-0 top-0 w-[2px] rounded-full bg-primary"
            />
            {FEATURES.map((feature, index) => {
              const isActive = active === index;
              return (
                <div
                  key={feature.title}
                  data-feature-row
                  className="border-b border-border"
                >
                  <button
                    type="button"
                    aria-pressed={isActive}
                    onClick={() => setActive(index)}
                    className="flex min-h-11 w-full items-baseline gap-4 py-4 pl-4 text-left outline-none focus-visible:ring-2 focus-visible:ring-primary/30"
                  >
                    <span
                      className={cn(
                        "w-6 shrink-0 font-mono text-[12px]",
                        isActive ? "text-primary" : "text-muted-foreground",
                      )}
                    >
                      {String(index + 1).padStart(2, "0")}
                    </span>
                    <span className="min-w-0 flex-1">
                      <span
                        className={cn(
                          "block text-[18px] transition-colors",
                          isActive
                            ? "font-semibold text-foreground"
                            : "font-medium text-muted-foreground",
                        )}
                      >
                        {feature.title}
                      </span>
                      {isActive && (
                        <span
                          data-active-description
                          className="mt-1.5 block text-[15.5px] leading-[1.5] text-body"
                        >
                          {feature.description}
                        </span>
                      )}
                    </span>
                  </button>
                </div>
              );
            })}
          </div>

          <div ref={panelShellRef} className="w-full min-w-0 flex-[2]">
            <div
              ref={panelRef}
              className="min-h-[500px] rounded-xl border border-border bg-card p-5 sm:p-7 lg:p-8"
            >
              <div data-panel-content>
                <Panel />
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
}
