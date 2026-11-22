import type { AdminQuestion } from "@/features/admin/types";

export type ContributionStatus = "pending" | "approved" | "rejected";

export type ContributionCreated = {
  id: number;
  questionId: number;
  status: ContributionStatus;
};

export type MyContribution = {
  id: number;
  questionId: number;
  title: string;
  topic: string;
  type: string;
  status: ContributionStatus;
  reviewerNote: string | null;
  createdAt: string;
  reviewedAt: string | null;
};

export type AdminContribution = {
  id: number;
  questionId: number;
  submitterNickname: string;
  status: ContributionStatus;
  reviewerNote: string | null;
  createdAt: string;
  reviewedAt: string | null;
  question: AdminQuestion;
};
