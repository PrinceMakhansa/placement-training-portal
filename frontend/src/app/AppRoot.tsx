import { useEffect, useRef } from "react";
import { Outlet, useLocation } from "react-router-dom";
import { Navbar } from "@/shared/layout/Navbar";
import { Ambient } from "@/shared/motion/Ambient";
import { NicknameModal } from "@/features/session/components/NicknameModal";
import { useSessionStore } from "@/features/session/stores/useSessionStore";

export function AppRoot() {
  const status = useSessionStore((state) => state.status);
  const rehydrate = useSessionStore((state) => state.rehydrate);
  const hasRehydrated = useRef(false);
  const { pathname } = useLocation();
  const isLanding = pathname === "/";

  useEffect(() => {
    if (hasRehydrated.current) {
      return;
    }
    hasRehydrated.current = true;
    void rehydrate();
  }, [rehydrate]);

  return (
    <div className="relative flex min-h-svh flex-col">
      <Ambient />
      {!isLanding && <Navbar />}
      <main className="flex-1">
        <Outlet />
      </main>
      {status !== "authenticated" && <NicknameModal />}
    </div>
  );
}
