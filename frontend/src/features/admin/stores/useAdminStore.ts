import { create } from "zustand";
import { ADMIN_UNAUTHORIZED_EVENT } from "@/shared/api/client";
import {
  clearStoredAdminToken,
  getStoredAdminToken,
  setStoredAdminToken,
} from "@/shared/api/session-storage";
import type { AdminState } from "@/features/admin/types";

export const useAdminStore = create<AdminState>()((set) => {
  const initialToken = getStoredAdminToken();

  return {
    token: initialToken,
    isAuthenticated: Boolean(initialToken),
    login: (token: string, expiresInSeconds?: number) => {
      setStoredAdminToken(token, expiresInSeconds);
      set({ token, isAuthenticated: true });
    },
    logout: () => {
      clearStoredAdminToken();
      set({ token: null, isAuthenticated: false });
    },
  };
});

if (typeof window !== "undefined") {
  window.addEventListener(ADMIN_UNAUTHORIZED_EVENT, () => {
    useAdminStore.getState().logout();
  });
}
