export type TestCaseSample = {
  input: string;
  expectedOutput: string;
  isSample: boolean;
};

export type SanitizedQuestion = {
  id: number;
  title: string;
  type: "mcq" | "coding";
  topic: string;
  difficulty: string;
  statement: string;
  options?: string[] | null;
  language?: string | null;
  starterCode?: string | null;
  sampleTestCases?: TestCaseSample[] | null;
};

export type StartAttemptResponse = {
  attemptId: number;
  testId: number;
  status: string;
  serverTime: string;
  expiresAt: string;
  timeLimitMinutes: number;
  mode: string;
  questions: SanitizedQuestion[];
};

export type UserAnswerProgress = {
  questionId: number;
  selectedOptionIndex?: number | null;
  code?: string | null;
  language?: string | null;
  answeredAt: string;
  updatedAt: string;
};

export type AttemptProgressResponse = {
  attemptId: number;
  testId: number;
  status: string;
  serverTime: string;
  expiresAt: string;
  remainingSeconds: number;
  questions: SanitizedQuestion[];
  answers: UserAnswerProgress[];
  mode?: string;
  violationCount?: number;
  isFlagged?: boolean;
};

export type ViolationType =
  | "tab-switch"
  | "fullscreen-exit"
  | "copy-attempt"
  | "paste-attempt"
  | "context-menu"
  | "devtools"
  | "other";

export type RecordViolationResponse = {
  violationCount: number;
  isFlagged: boolean;
};

export type SaveAnswerInput = {
  selectedOptionIndex?: number | null;
  code?: string | null;
  language?: string | null;
};

export type TestCaseExecution = {
  caseIndex: number;
  input: string;
  expectedOutput: string;
  actualOutput: string;
  passed: boolean;
  error?: string | null;
  isSample: boolean;
};

export type SubmitAttemptResponse = {
  attemptId: number;
  score: number;
  maxScore: number;
  isAutoSubmitted: boolean;
  isFlagged: boolean;
  submittedAt: string;
};
