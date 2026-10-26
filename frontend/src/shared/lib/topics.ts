export type Topic =
  | "quantitative"
  | "logical-reasoning"
  | "verbal"
  | "dsa"
  | "coding"
  | "interview-prep"
  | "system-design"
  | "cs-fundamentals";

export type TopicPastel = "info" | "success" | "warning";

export const TOPIC_PASTEL: Record<Topic, TopicPastel> = {
  quantitative: "info",
  "logical-reasoning": "info",
  verbal: "info",
  dsa: "success",
  coding: "success",
  "interview-prep": "warning",
  "system-design": "warning",
  "cs-fundamentals": "success",
};

export const TOPIC_LABEL: Record<Topic, string> = {
  quantitative: "Quantitative",
  "logical-reasoning": "Reasoning",
  verbal: "Verbal",
  dsa: "DSA",
  coding: "Coding",
  "interview-prep": "Interviews",
  "system-design": "System design",
  "cs-fundamentals": "CS fundamentals",
};

export const ALL_TOPICS: Topic[] = [
  "quantitative",
  "logical-reasoning",
  "verbal",
  "dsa",
  "coding",
  "interview-prep",
  "system-design",
  "cs-fundamentals",
];

const PASTEL_CLASSES: Record<TopicPastel, { bg: string; fg: string }> = {
  info: { bg: "bg-info-bg", fg: "text-info" },
  success: { bg: "bg-success-bg", fg: "text-success" },
  warning: { bg: "bg-warning-bg", fg: "text-warning" },
};

export function topicPastelClasses(t: Topic): { bg: string; fg: string } {
  return PASTEL_CLASSES[TOPIC_PASTEL[t]];
}
