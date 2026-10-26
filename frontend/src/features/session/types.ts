export type SessionMe = {
  id: number;
  nickname: string;
  isGuest: boolean;
  currentStreak?: number;
  lastStreakDate?: string | null;
  createdAt?: string;
};

export type SessionCreated = {
  id: number;
  nickname: string;
  token: string;
  isGuest?: boolean;
};

export type AuthResponse = {
  id: number;
  nickname: string;
  token: string;
  isGuest: boolean;
};

export type RegisterUserData = {
  username: string;
  password: string;
  email?: string;
};

export type LoginUserData = {
  username: string;
  password: string;
};

export type UpgradeGuestData = {
  username: string;
  password: string;
  email?: string;
};

export type SessionStatus = "loading" | "authenticated" | "guest" | "anonymous";

export type AuthDialogTab = "guest" | "login" | "register";
