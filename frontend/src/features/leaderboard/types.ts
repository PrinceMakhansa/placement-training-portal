export type LeaderboardEntry = {
  nickname: string;
  score: number;
  attemptCount: number;
  lastAttemptAt: string;
};

export type YourRank = {
  rank: number;
  score: number;
};

export type LeaderboardResponse = {
  topic: string;
  period: string;
  mode: string;
  entries: LeaderboardEntry[];
  yourRank: YourRank | null;
};

export type LeaderboardUpdate = {
  topic: string;
  period: string;
  mode: string;
  entries: LeaderboardEntry[];
};

export type ActivityItem = {
  nickname: string;
  score: number;
  topics: string[];
  mode: string;
  at: string;
};

export type LeaderboardPeriod = "all" | "week" | "today";
export type LeaderboardMode = "all" | "normal" | "strict";

export type LeaderboardFilter = {
  topic: string;
  period: LeaderboardPeriod;
  mode: LeaderboardMode;
};

export type LiveStatus = "connecting" | "live" | "reconnecting" | "offline";
