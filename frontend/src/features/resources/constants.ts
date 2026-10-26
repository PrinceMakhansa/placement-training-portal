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
  dsa: { bg: "bg-transparent", text: "text-muted-foreground", border: "border-border" },
  dbms: { bg: "bg-transparent", text: "text-muted-foreground", border: "border-border" },
  os: { bg: "bg-transparent", text: "text-muted-foreground", border: "border-border" },
  cn: { bg: "bg-transparent", text: "text-muted-foreground", border: "border-border" },
  aptitude: { bg: "bg-transparent", text: "text-muted-foreground", border: "border-border" },
  "system-design": { bg: "bg-transparent", text: "text-muted-foreground", border: "border-border" },
  hr: { bg: "bg-transparent", text: "text-muted-foreground", border: "border-border" },
};

export const DEFAULT_TOPIC_COLOR = {
  bg: "bg-transparent",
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
