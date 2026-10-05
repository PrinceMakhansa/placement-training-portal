import axios from "axios";
import { toApiError } from "@/shared/api/errors";
import { clearStoredToken, getStoredToken } from "@/shared/api/session-storage";

export const UNAUTHORIZED_EVENT = "placeprep:unauthorized";

const SESSION_CREATE_PATTERN = /\/session\/?$/;

export const apiClient = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ?? "/api/v1",
});

apiClient.interceptors.request.use((config) => {
  const token = getStoredToken();
  if (token) {
    config.headers.set("X-Session-Token", token);
  }
  return config;
});

function isSessionCreate(error: unknown): boolean {
  if (!axios.isAxiosError(error)) {
    return false;
  }

  const method = error.config?.method?.toUpperCase();
  const url = error.config?.url?.split("?")[0] ?? "";

  return method === "POST" && SESSION_CREATE_PATTERN.test(url);
}

apiClient.interceptors.response.use(
  (response) => response,
  (error: unknown) => {
    const apiError = toApiError(error);

    if (apiError.status === 401 && !isSessionCreate(error)) {
      clearStoredToken();
      window.dispatchEvent(new CustomEvent(UNAUTHORIZED_EVENT));
    }

    return Promise.reject(apiError);
  },
);
