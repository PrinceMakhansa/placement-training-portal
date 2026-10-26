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

const AUTH_MUTATION_PATTERN =
  /(\/session(\/guest)?|\/auth\/user\/(login|register|upgrade))\/?$/;

// ---------------------------------------------------------------------------
// Session client — used by all public / student features
// ---------------------------------------------------------------------------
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

apiClient.interceptors.response.use(
  (response) => response,
  (error: unknown) => {
    const apiError = toApiError(error);

    if (apiError.status === 401) {
      const isAuthMutation = (() => {
        if (!axios.isAxiosError(error)) return false;
        const method = error.config?.method?.toUpperCase();
        const url = error.config?.url?.split("?")[0] ?? "";
        return method === "POST" && AUTH_MUTATION_PATTERN.test(url);
      })();

      if (!isAuthMutation) {
        clearStoredToken();
        if (typeof window !== "undefined") {
          window.dispatchEvent(new CustomEvent(UNAUTHORIZED_EVENT));
        }
      }
    }

    return Promise.reject(apiError);
  },
);

// ---------------------------------------------------------------------------
// Admin client — used exclusively by features/admin, attaches JWT Bearer
// ---------------------------------------------------------------------------
export const adminApiClient = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ?? "/api/v1",
});

adminApiClient.interceptors.request.use((config) => {
  const token = getStoredAdminToken();
  if (token) {
    config.headers.set("Authorization", `Bearer ${token}`);
  }
  return config;
});

adminApiClient.interceptors.response.use(
  (response) => response,
  (error: unknown) => {
    const apiError = toApiError(error);

    // Skip clearing the token on the login request itself (401 = bad credentials)
    const isLoginRequest = (() => {
      if (!axios.isAxiosError(error)) return false;
      const method = error.config?.method?.toUpperCase();
      const url = error.config?.url?.split("?")[0] ?? "";
      return method === "POST" && /\/auth\/login\/?$/.test(url);
    })();

    if (apiError.status === 401 && !isLoginRequest) {
      clearStoredAdminToken();
      if (typeof window !== "undefined") {
        window.dispatchEvent(new CustomEvent(ADMIN_UNAUTHORIZED_EVENT));
      }
    }

    return Promise.reject(apiError);
  },
);
