export type DailyQuestion = {
  id: number;
  title: string;
  statement: string;
  topic: string;
  difficulty: string;
  options: string[];
};

export type DailyChallenge = {
  date: string;
  question: DailyQuestion;
  completedToday: boolean;
  wasCorrect: boolean | null;
  currentStreak: number;
  selectedOptionIndex?: number | null;
  correctOptionIndex?: number | null;
  explanation?: string | null;
};

export type DailyAnswerResult = {
  wasCorrect: boolean;
  correctOptionIndex: number;
  explanation: string | null;
  currentStreak: number;
};
