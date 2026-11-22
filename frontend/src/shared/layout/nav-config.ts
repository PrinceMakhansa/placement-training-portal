import type { Icon } from "@phosphor-icons/react";
import {
  BookmarkSimple,
  BookOpenText,
  ClipboardText,
  Flame,
  MicrophoneStage,
  NotePencil,
  Question,
  SquaresFour,
  Trophy,
} from "@phosphor-icons/react";

export type NavItemStatus = "live" | "soon";

export type NavItem = {
  label: string;
  to: string;
  /** Shown in the single-column panel. */
  description: string;
  /** Shown in the all-features panel, where each column is narrower. */
  shortDescription: string;
  icon: Icon;
  status: NavItemStatus;
  /** Route prefixes that light this item up. */
  match: string[];
};

export type NavAside = {
  title: string;
  items: Array<{ label: string; description: string }>;
};

export type NavGroup = {
  id: string;
  label: string;
  summary: string;
  items: NavItem[];
  aside?: NavAside;
  note?: string;
};

export const NAV_GROUPS: NavGroup[] = [
  {
    id: "practice",
    label: "Practice",
    summary: "Questions, timed tests and everything you saved for the next session.",
    items: [
      {
        label: "Question bank",
        to: "/questions",
        description:
          "Aptitude, reasoning, verbal, CS fundamentals and coding — filter by topic and difficulty.",
        shortDescription: "Aptitude, reasoning and coding, by topic.",
        icon: Question,
        status: "live",
        match: ["/questions"],
      },
      {
        label: "Test studio",
        to: "/tests/new",
        description:
          "Set the topics, difficulty, question count and time limit, then start the clock.",
        shortDescription: "Topics, difficulty and a time limit.",
        icon: ClipboardText,
        status: "live",
        match: ["/tests"],
      },
      {
        label: "Bookmarks",
        to: "/me/bookmarks",
        description: "Questions and resources you saved, waiting where you left them.",
        shortDescription: "Everything you saved, in one place.",
        icon: BookmarkSimple,
        status: "live",
        match: ["/me/bookmarks"],
      },
      {
        label: "Dashboard",
        to: "/dashboard",
        description:
          "Score history, per-topic accuracy and the trend line across every submitted attempt.",
        shortDescription: "Score history and topic accuracy.",
        icon: SquaresFour,
        status: "live",
        match: ["/dashboard", "/attempts"],
      },
    ],
    aside: {
      title: "Arriving with the test runner",
      items: [
        {
          label: "Strict mode",
          description: "Tab detection and clipboard blocking. Three violations flags the attempt.",
        },
        {
          label: "Question reports",
          description: "Flag a wrong answer and send it to the review queue.",
        },
      ],
    },
    note: "Every attempt is timed on the server, so a refresh buys nothing.",
  },
  {
    id: "learn",
    label: "Learn",
    summary: "The reading side of placement prep, plus the way back in.",
    items: [
      {
        label: "Resource library",
        to: "/resources",
        description:
          "Curated notes and links per topic, with upvotes, bookmarks and reading progress.",
        shortDescription: "Curated notes and links per topic.",
        icon: BookOpenText,
        status: "live",
        match: ["/resources"],
      },
      {
        label: "Mock interviews",
        to: "/mock-interviews",
        description:
          "Behavioural, system-design and DSA prompts with a rubric you rate yourself against.",
        shortDescription: "Self-rated behavioural and design rounds.",
        icon: MicrophoneStage,
        status: "live",
        match: ["/mock-interviews", "/me/mock-interviews"],
      },
      {
        label: "Contribute",
        to: "/contribute",
        description:
          "Suggest a question and follow it through review before it joins the bank.",
        shortDescription: "Send in questions for review.",
        icon: NotePencil,
        status: "live",
        match: ["/contribute", "/me/contributions"],
      },
    ],
    note: "Upvotes decide what floats to the top of each topic.",
  },
  {
    id: "compete",
    label: "Compete",
    summary: "A board that moves when you do, and one question a day to keep the habit.",
    items: [
      {
        label: "Leaderboard",
        to: "/leaderboard",
        description:
          "Points from submitted attempts and daily streaks, ranked as they land.",
        shortDescription: "Ranked points from every attempt.",
        icon: Trophy,
        status: "live",
        match: ["/leaderboard"],
      },
      {
        label: "Daily challenge",
        to: "/daily",
        description:
          "One question a day for everyone. Answer it before midnight to keep the streak.",
        shortDescription: "One question a day, and a streak to keep.",
        icon: Flame,
        status: "live",
        match: ["/daily"],
      },
    ],
    note: "Attempts flagged in strict mode are left off the board.",
  },
];

export function isItemActive(pathname: string, item: NavItem): boolean {
  return item.match.some(
    (prefix) => pathname === prefix || pathname.startsWith(`${prefix}/`),
  );
}

export function isGroupActive(pathname: string, group: NavGroup): boolean {
  return group.items.some((item) => isItemActive(pathname, item));
}
