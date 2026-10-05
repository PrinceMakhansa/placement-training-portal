export type SessionMe = {
  id: number;
  nickname: string;
  currentStreak?: number;
  lastStreakDate?: string | null;
  createdAt?: string;
};

export type SessionCreated = {
  id: number;
  nickname: string;
  token: string;
};

export type SessionStatus = "loading" | "authenticated" | "anonymous";
