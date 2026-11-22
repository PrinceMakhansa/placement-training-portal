export type ChecklistSelfScore = { point: string; score: number };

export type MockInterviewCreated = {
  id: number;
  questionCount: number;
  topics: string[];
  startedAt: string;
};

export type MockInterviewPrompt = {
  questionId: number;
  orderIndex: number;
  title: string;
  topic: string;
  difficulty: string;
  statement: string;
  expectedPoints: string[];
};

export type MockInterviewAnswer = {
  questionId: number;
  responseNotes: string | null;
  checklistSelfScores: ChecklistSelfScore[] | null;
  selfRating: number | null;
  durationSeconds: number | null;
};

export type MockInterviewDetail = {
  id: number;
  topics: string[];
  questionCount: number;
  questions: MockInterviewPrompt[];
  answers: MockInterviewAnswer[];
  totalSelfScore: number | null;
  startedAt: string;
  completedAt: string | null;
};

export type MockInterviewHistory = {
  id: number;
  topics: string[];
  questionCount: number;
  totalSelfScore: number | null;
  startedAt: string;
  completedAt: string | null;
};

export type SaveAnswerPayload = {
  responseNotes?: string | null;
  checklistSelfScores?: ChecklistSelfScore[] | null;
  selfRating?: number | null;
  durationSeconds?: number | null;
};

export type CompleteResult = { totalSelfScore: number | null; ratedCount: number };
