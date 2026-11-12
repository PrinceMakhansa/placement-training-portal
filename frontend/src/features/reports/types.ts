export type ReportReason = "wrong-answer" | "typo" | "ambiguous" | "duplicate" | "other";

export const REPORT_REASONS: { value: ReportReason; label: string }[] = [
  { value: "wrong-answer", label: "Wrong answer" },
  { value: "typo", label: "Typo or broken formatting" },
  { value: "ambiguous", label: "Ambiguous / unclear" },
  { value: "duplicate", label: "Duplicate question" },
  { value: "other", label: "Something else" },
];

export type MyQuestionReport = {
  questionId: number;
  reason: string;
  status: string;
};

export type AdminQuestionReport = {
  id: number;
  questionId: number;
  questionTitle: string;
  questionTopic: string;
  questionStatus: string;
  reason: string;
  details: string | null;
  status: string;
  reporterNickname: string;
  createdAt: string;
  resolvedAt: string | null;
  questionStatement: string | null;
  openReportsOnQuestion: number;
};
