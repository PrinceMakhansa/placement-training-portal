export type AttemptHistoryItem = {
  id: number;
  testId: number;
  testTopics: string[];
  type: string;
  mode: string;
  score: number | null;
  maxScore: number | null;
  status: string;
  flagged: boolean;
  submittedAt: string | null;
  timeTakenMinutes: number | null;
};

export type TopicStat = {
  topic: string;
  attempted: number;
  correct: number;
  accuracyPercent: number;
};

export type MeStats = {
  attemptsTotal: number;
  questionsAnswered: number;
  correctCount: number;
  avgScorePercent: number;
  bestScorePercent: number;
  perTopic: TopicStat[];
  recentAttempts: AttemptHistoryItem[];
};

export type TestCaseExecution = {
  caseIndex: number;
  input: string;
  expectedOutput: string;
  actualOutput: string;
  passed: boolean;
  error: string | null;
  isSample: boolean;
};

export type AttemptViolation = {
  type: string;
  occurredAt: string;
};

export type FullUserAnswer = {
  questionId: number;
  selectedOptionIndex: number | null;
  code: string | null;
  language: string | null;
  isCorrect: boolean | null;
  scoreAwarded: number | null;
  executionOutput: TestCaseExecution[] | null;
  explanation: string | null;
  correctOptionIndex: number | null;
  title?: string;
  type?: string;
  topic?: string;
  difficulty?: string;
  statement?: string;
  options?: string[] | null;
};

export type FullAttemptResult = {
  attemptId: number;
  testId: number;
  status: string;
  score: number | null;
  maxScore: number | null;
  isAutoSubmitted: boolean;
  isFlagged: boolean;
  violationCount: number;
  startedAt: string;
  expiresAt: string;
  submittedAt: string | null;
  answers: FullUserAnswer[];
  testTopics?: string[];
  testType?: string;
  mode?: string;
  violations?: AttemptViolation[];
};
