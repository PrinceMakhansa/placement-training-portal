import type { ResourceTopic } from "./types";

export type ResourceTopicOption = {
  value: ResourceTopic;
  label: string;
  fullLabel: string;
};

export const RESOURCE_TOPIC_OPTIONS: ResourceTopicOption[] = [
  { value: "dsa", label: "DSA", fullLabel: "Data Structures & Algorithms" },
  { value: "dbms", label: "DBMS", fullLabel: "Database Management Systems" },
  { value: "os", label: "OS", fullLabel: "Operating Systems" },
  { value: "cn", label: "CN", fullLabel: "Computer Networks" },
  { value: "aptitude", label: "Aptitude", fullLabel: "Aptitude" },
  { value: "system-design", label: "System Design", fullLabel: "System Design" },
  { value: "hr", label: "HR", fullLabel: "HR Preparation" },
];

export const RESOURCE_TOPIC_COLORS: Record<
  string,
  { bg: string; text: string; border: string }
> = {
  dsa: {
    bg: "bg-emerald-500/10",
    text: "text-emerald-600 dark:text-emerald-400",
    border: "border-emerald-500/20",
  },
  dbms: {
    bg: "bg-sky-500/10",
    text: "text-sky-600 dark:text-sky-400",
    border: "border-sky-500/20",
  },
  os: {
    bg: "bg-purple-500/10",
    text: "text-purple-600 dark:text-purple-400",
    border: "border-purple-500/20",
  },
  cn: {
    bg: "bg-blue-500/10",
    text: "text-blue-600 dark:text-blue-400",
    border: "border-blue-500/20",
  },
  aptitude: {
    bg: "bg-amber-500/10",
    text: "text-amber-600 dark:text-amber-400",
    border: "border-amber-500/20",
  },
  "system-design": {
    bg: "bg-rose-500/10",
    text: "text-rose-600 dark:text-rose-400",
    border: "border-rose-500/20",
  },
  hr: {
    bg: "bg-pink-500/10",
    text: "text-pink-600 dark:text-pink-400",
    border: "border-pink-500/20",
  },
};

export const DEFAULT_TOPIC_COLOR = {
  bg: "bg-muted",
  text: "text-muted-foreground",
  border: "border-border",
};

export function getTopicColor(topic: string) {
  return RESOURCE_TOPIC_COLORS[topic] ?? DEFAULT_TOPIC_COLOR;
}

export function getTopicDisplayName(
  topic: string,
  style: "badge" | "chip" = "badge"
): string {
  const opt = RESOURCE_TOPIC_OPTIONS.find((o) => o.value === topic);
  if (!opt) return topic;
  if (style === "badge") {
    // For badge, use "Computer Networks" for cn, or label for others
    return opt.value === "cn" ? "Computer Networks" : opt.label;
  }
  return opt.label;
}

export function formatRelativeTime(dateString: string): string {
  try {
    const date = new Date(dateString);
    const now = new Date();
    const diffInSeconds = Math.floor((now.getTime() - date.getTime()) / 1000);

    if (isNaN(diffInSeconds) || diffInSeconds < 0) return "just now";
    if (diffInSeconds < 60) return "just now";
    const diffInMinutes = Math.floor(diffInSeconds / 60);
    if (diffInMinutes < 60) return `${diffInMinutes}m ago`;
    const diffInHours = Math.floor(diffInMinutes / 60);
    if (diffInHours < 24) return `${diffInHours}h ago`;
    const diffInDays = Math.floor(diffInHours / 24);
    if (diffInDays < 30) return `${diffInDays}d ago`;
    const diffInMonths = Math.floor(diffInDays / 30);
    if (diffInMonths < 12) return `${diffInMonths}mo ago`;
    const diffInYears = Math.floor(diffInMonths / 12);
    return `${diffInYears}y ago`;
  } catch {
    return dateString;
  }
}
