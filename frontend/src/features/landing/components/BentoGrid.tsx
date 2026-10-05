import type { ReactNode } from "react";
import {
  BookOpenText,
  Flame,
  Hourglass,
  MicrophoneStage,
  ShieldWarning,
  TerminalWindow,
  Trophy,
  UsersThree,
} from "@phosphor-icons/react";
import { Reveal } from "@/shared/motion/Reveal";
import { cn } from "@/shared/lib/utils";
import { SectionHead } from "@/features/landing/components/SectionHead";

type BentoDetail = "code" | "rows" | "streak";
type BentoSpan = "3" | "2";
type BentoTone = "green" | "blue" | "yellow" | "red";

type BentoCardData = {
  span: BentoSpan;
  tone: BentoTone;
  icon: ReactNode;
  title: string;
  body: string;
  detail?: BentoDetail;
};

const TONE: Record<BentoTone, string> = {
  green: "bg-success-bg text-success",
  blue: "bg-info-bg text-info",
  yellow: "bg-warning-bg text-warning",
  red: "bg-danger-bg text-danger",
};

const ICON_CLASS = "size-5";

const CARDS: BentoCardData[] = [
  {
    span: "3",
    tone: "green",
    icon: <TerminalWindow weight="bold" className={ICON_CLASS} />,
    title: "Coding practice",
    body: "Write code in the browser. A sandboxed judge runs it against hidden test cases, and you get partial credit for each one you pass.",
    detail: "code",
  },
  {
    span: "3",
    tone: "blue",
    icon: <Hourglass weight="bold" className={ICON_CLASS} />,
    title: "Configurable timed tests",
    body: "Choose the topics, difficulty, question count and time limit. The timer runs on the server, so a refresh buys you nothing. Strict mode locks the screen and logs tab switches.",
  },
  {
    span: "2",
    tone: "yellow",
    icon: <Trophy weight="bold" className={ICON_CLASS} />,
    title: "Live leaderboard",
    body: "Every submitted test moves the board in real time.",
    detail: "rows",
  },
  {
    span: "2",
    tone: "red",
    icon: <Flame weight="bold" className={ICON_CLASS} />,
    title: "Daily question",
    body: "One MCQ a day for everyone. Answer it and the streak grows.",
    detail: "streak",
  },
  {
    span: "2",
    tone: "blue",
    icon: <MicrophoneStage weight="bold" className={ICON_CLASS} />,
    title: "Mock interviews",
    body: "Behavioral and system-design prompts with checklists you rate yourself against.",
  },
  {
    span: "2",
    tone: "green",
    icon: <UsersThree weight="bold" className={ICON_CLASS} />,
    title: "Community questions",
    body: "Anyone can submit questions. Reviewed before they enter the bank, and flaggable when they're wrong.",
  },
  {
    span: "2",
    tone: "yellow",
    icon: <BookOpenText weight="bold" className={ICON_CLASS} />,
    title: "Resource library",
    body: "Curated notes and links per topic, with upvotes, bookmarks and reading progress.",
  },
  {
    span: "2",
    tone: "red",
    icon: <ShieldWarning weight="bold" className={ICON_CLASS} />,
    title: "Strict mode",
    body: "Fullscreen lock, tab detection and clipboard blocking. Three violations flag the attempt.",
  },
];

const MINI_ROWS = [
  { label: "01 · nightowl", points: "842" },
  { label: "02 · you", points: "796", highlight: true },
  { label: "03 · prepster", points: "701" },
];

function CodeNote() {
  return (
    <div className="mt-auto rounded-md border border-border bg-background px-4 py-3.5 font-mono text-[11.5px] leading-[1.8] text-muted-foreground">
      twoSum.js — javascript
      <br />
      <span className="text-success">pass 04/05</span> — score 0.80 — 12ms
    </div>
  );
}

function MiniRows() {
  return (
    <div className="mt-auto">
      {MINI_ROWS.map((row) => (
        <div
          key={row.label}
          className={cn(
            "flex justify-between border-b border-border py-1.5 font-mono text-xs last:border-b-0",
            row.highlight
              ? "rounded-[6px] border-b-0 bg-warning-bg px-2 py-1.5 font-medium text-foreground"
              : "text-muted-foreground",
          )}
        >
          <span>{row.label}</span>
          <span>{row.points}</span>
        </div>
      ))}
    </div>
  );
}

function StreakFigure() {
  return (
    <div className="mt-auto flex items-baseline gap-2.5">
      <span className="font-mono text-[40px] font-medium tracking-[-0.03em] text-foreground">
        12
      </span>
      <span className="font-mono text-[11px] uppercase tracking-[0.1em] text-muted-foreground">
        day streak
      </span>
    </div>
  );
}

function BentoDetailBlock({ detail }: { detail: BentoDetail }) {
  if (detail === "code") {
    return <CodeNote />;
  }
  if (detail === "rows") {
    return <MiniRows />;
  }
  return <StreakFigure />;
}

export function BentoGrid() {
  return (
    <section
      id="inside"
      className="mx-auto w-full max-w-[1120px] px-6 py-10"
    >
      <SectionHead
        title="Everything the season throws at you."
        body="Aptitude, coding, interviews and a scoreboard — small daily sessions instead of panic marathons."
      />
      <div className="grid grid-cols-6 gap-3.5 max-[940px]:grid-cols-2 max-[640px]:grid-cols-1">
        {CARDS.map((card, index) => (
          <Reveal
            key={card.title}
            index={index + 1}
            className={cn(
              "flex flex-col rounded-lg border border-border bg-card p-7 transition-shadow hover:shadow-hover max-[940px]:col-span-1",
              card.span === "3" ? "col-span-3" : "col-span-2",
            )}
          >
            <span
              className={cn(
                "mb-4 grid size-10 place-items-center rounded-md",
                TONE[card.tone],
              )}
            >
              {card.icon}
            </span>
            <h3 className="mb-2 text-base font-semibold tracking-[-0.01em] text-foreground">
              {card.title}
            </h3>
            <p className="text-[13.5px] leading-[1.65] text-muted-foreground">
              {card.body}
            </p>
            {card.detail ? <BentoDetailBlock detail={card.detail} /> : null}
          </Reveal>
        ))}
      </div>
    </section>
  );
}
