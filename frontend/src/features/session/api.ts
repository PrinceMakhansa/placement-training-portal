import { apiClient } from "@/shared/api/client";
import type {
  AuthResponse,
  LoginUserData,
  RegisterUserData,
  SessionCreated,
  SessionMe,
  UpgradeGuestData,
} from "@/features/session/types";

type Envelope<T> = {
  data: T;
};

/**
 * Legacy session creation endpoint.
 */
export async function createSession(nickname: string): Promise<SessionCreated> {
  const response = await apiClient.post<Envelope<SessionCreated>>("/session", {
    nickname,
  });

  return response.data.data;
}

/**
 * Creates an ephemeral guest session scoped to the current browser tab.
 */
export async function createGuestSession(nickname?: string): Promise<AuthResponse> {
  const response = await apiClient.post<Envelope<AuthResponse>>("/session/guest", {
    nickname: nickname?.trim() || undefined,
  });

  return response.data.data;
}

/**
 * Registers a new permanent account with username, password, and optional email.
 */
export async function registerUser(data: RegisterUserData): Promise<AuthResponse> {
  const response = await apiClient.post<Envelope<AuthResponse>>("/auth/user/register", {
    username: data.username.trim(),
    password: data.password,
    email: data.email?.trim() || undefined,
  });

  return response.data.data;
}

/**
 * Authenticates an existing user with username and password.
 */
export async function loginUser(data: LoginUserData): Promise<AuthResponse> {
  const response = await apiClient.post<Envelope<AuthResponse>>("/auth/user/login", {
    username: data.username.trim(),
    password: data.password,
  });

  return response.data.data;
}

/**
 * Upgrades the current active guest session to a permanent account,
 * transferring all test attempts and scores seamlessly.
 */
export async function upgradeGuest(data: UpgradeGuestData): Promise<AuthResponse> {
  const response = await apiClient.post<Envelope<AuthResponse>>("/auth/user/upgrade", {
    username: data.username.trim(),
    password: data.password,
    email: data.email?.trim() || undefined,
  });

  return response.data.data;
}

/**
 * Fetches the current session identity, streak, and guest status.
 */
export async function fetchMe(): Promise<SessionMe> {
  const response = await apiClient.get<Envelope<SessionMe>>("/session/me");

  return response.data.data;
}
