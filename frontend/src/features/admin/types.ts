import type { CodingTestCase } from "@/features/questions/types";

export type AdminLoginRequest = {
  username: string;
  password: string;
};

export type AdminLoginResponse = {
  token: string;
  expiresIn: number;
};

export type AdminState = {
  token: string | null;
  isAuthenticated: boolean;
  login: (token: string, expiresInSeconds?: number) => void;
  logout: () => void;
};

export type AdminQuestion = {
  id: number;
  title: string;
  type: "mcq" | "coding" | "interview-prompt";
  topic: string;
  difficulty: "easy" | "medium" | "hard";
  statement: string;
  options?: string[] | null;
  correctOptionIndex?: number | null;
  language?: string | null;
  starterCode?: string | null;
  testCases?: CodingTestCase[] | null;
  expectedPoints?: string[] | null;
  explanation?: string | null;
  status: "approved" | "pending" | "rejected";
  source: "admin" | "community";
  createdAt: string;
  updatedAt: string;
};

export type AdminQuestionQueryParams = {
  status?: string;
  source?: string;
  topic?: string;
  difficulty?: string;
  type?: string;
  q?: string;
  page?: number;
  pageSize?: number;
};

export type CreateQuestionPayload = {
  title: string;
  type: "mcq" | "coding" | "interview-prompt";
  topic: string;
  difficulty: "easy" | "medium" | "hard";
  statement: string;
  options?: string[] | null;
  correctOptionIndex?: number | null;
  language?: string | null;
  starterCode?: string | null;
  testCases?: CodingTestCase[] | null;
  expectedPoints?: string[] | null;
  explanation?: string | null;
  status?: string | null;
  source?: string | null;
};

export type UpdateQuestionPayload = CreateQuestionPayload;

export type BulkImportFailedItem = {
  index: number;
  reason: string;
};

export type BulkImportResult = {
  imported: number;
  failed: BulkImportFailedItem[];
};
