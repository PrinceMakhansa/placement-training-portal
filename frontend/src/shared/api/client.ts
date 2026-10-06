import axios from "axios";
import { toApiError } from "@/shared/api/errors";
import {
  clearStoredAdminToken,
  clearStoredToken,
  getStoredAdminToken,
  getStoredToken,
} from "@/shared/api/session-storage";

export const UNAUTHORIZED_EVENT = "placeprep:unauthorized";
export const ADMIN_UNAUTHORIZED_EVENT = "placeprep:admin_unauthorized";

const SESSION_CREATE_PATTERN = /\/session\/?$/;
const AUTH_LOGIN_PATTERN = /\/auth\/login\/?$/;

function isAdminRequest(url?: string): boolean {
  if (!url) {
    return false;
  }

  const path = url.split("?")[0] ?? "";
  return path.startsWith("/admin") || path.startsWith("admin") || path.includes("/admin/");
}

function isSessionCreate(error: unknown): boolean {
  if (!axios.isAxiosError(error)) {
    return false;
  }

  const method = error.config?.method?.toUpperCase();
  const url = error.config?.url?.split("?")[0] ?? "";

  return method === "POST" && SESSION_CREATE_PATTERN.test(url);
}

function isAuthLogin(error: unknown): boolean {
  if (!axios.isAxiosError(error)) {
    return false;
  }

  const method = error.config?.method?.toUpperCase();
  const url = error.config?.url?.split("?")[0] ?? "";

  return method === "POST" && AUTH_LOGIN_PATTERN.test(url);
}

export const apiClient = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ?? "/api/v1",
});

apiClient.interceptors.request.use((config) => {
  if (isAdminRequest(config.url)) {
    const adminToken = getStoredAdminToken();
    if (adminToken) {
      config.headers.set("Authorization", `Bearer ${adminToken}`);
    }
  } else {
    const token = getStoredToken();
    if (token) {
      config.headers.set("X-Session-Token", token);
    }
  }

  return config;
});

apiClient.interceptors.response.use(
  (response) => response,
  (error: unknown) => {
    const apiError = toApiError(error);

    if (apiError.status === 401) {
      const url = axios.isAxiosError(error) ? error.config?.url : undefined;

      if (isAdminRequest(url)) {
        clearStoredAdminToken();
        if (typeof window !== "undefined") {
          window.dispatchEvent(new CustomEvent(ADMIN_UNAUTHORIZED_EVENT));
        }
      } else if (!isSessionCreate(error) && !isAuthLogin(error)) {
        clearStoredToken();
        if (typeof window !== "undefined") {
          window.dispatchEvent(new CustomEvent(UNAUTHORIZED_EVENT));
        }
      }
    }

    return Promise.reject(apiError);
  },
);

