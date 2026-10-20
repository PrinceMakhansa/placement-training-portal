export type TestMode = "normal" | "strict";
export type TestQuestionType = "mcq" | "coding";
export type TestDifficulty = "easy" | "medium" | "hard";

export type TestSummary = {
  id: number;
  topics: string[];
  type: TestQuestionType;
  difficulty: TestDifficulty | null;
  questionCount: number;
  timeLimitMinutes: number;
  mode: TestMode;
  createdAt: string;
};

export type CreateTestInput = {
  topics: string[];
  type: TestQuestionType;
  difficulty: TestDifficulty | null;
  questionCount: number;
  timeLimitMinutes: number;
  mode: TestMode;
};

export type TestConfigBounds = {
  minQuestions: number;
  maxQuestions: number;
  minMinutes: number;
  maxMinutes: number;
};

export const TEST_CONFIG_BOUNDS: TestConfigBounds = {
  minQuestions: 5,
  maxQuestions: 50,
  minMinutes: 5,
  maxMinutes: 120,
};
