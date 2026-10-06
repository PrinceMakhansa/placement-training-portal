export type CodingTestCase = {
  input: string;
  expectedOutput: string;
  isSample: boolean;
};

export type QuestionType = "mcq" | "coding" | "interview-prompt";
export type QuestionDifficulty = "easy" | "medium" | "hard";
export type QuestionStatus = "approved" | "pending" | "rejected";
export type QuestionSource = "admin" | "community";

export type PublicQuestion = {
  id: number;
  title: string;
  type: QuestionType;
  topic: string;
  difficulty: QuestionDifficulty;
  statement: string;
  options?: string[] | null;
  language?: string | null;
  starterCode?: string | null;
  testCases?: CodingTestCase[] | null;
  expectedPoints?: string[] | null;
  status: string;
  createdAt: string;
};

export type PaginationMeta = {
  total: number;
  page: number;
  pageSize: number;
};

export type QuestionQueryParams = {
  topic?: string;
  difficulty?: QuestionDifficulty;
  type?: QuestionType;
  q?: string;
  page?: number;
  pageSize?: number;
};
